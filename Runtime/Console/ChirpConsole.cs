using System;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.UIElements;
using WhiteSparrow.Shared.Logging.Core;

namespace WhiteSparrow.Shared.Logging.Console
{
	/// <summary>
	/// The in-game console: <see cref="Install"/> it once at startup, and it keeps every line Chirp submits while the game runs. Main thread only.
	/// </summary>
	/// <remarks>
	/// The store and its Chirp output live for the whole domain, across Play sessions when domain reload is off, because adding an output while
	/// another thread logs is not safe. What belongs to one Play session (the lines, the window, <see cref="OpenChanged"/>) ends with it.
	/// </remarks>
	public static partial class ChirpConsole
	{
		private const string c_TextFieldClass = "unity-base-text-field";

		[NoAutoStaticsCleanup]
		private static LogStore s_Store;

		[NoAutoStaticsCleanup]
		private static ConsoleOutput s_Output;

		[NoAutoStaticsCleanup]
		private static float s_SortingOrder;

		// Reset in EndSession, in an order that lets the listeners hear the console close.
		[NoAutoStaticsCleanup]
		private static ConsoleBehaviour s_Behaviour;

		[NoAutoStaticsCleanup]
		private static bool s_InSession;

		[NoAutoStaticsCleanup]
		private static bool s_IsOpen;

		// The channel of the lines the console writes itself.
		[NoAutoStaticsCleanup]
		private static readonly ChirpLogger s_Channel = new ChirpLogger("Console");

		/// <summary>Raised after the console opens (true) or closes (false). Forgets its listeners when Play mode ends.</summary>
		[NoAutoStaticsCleanup]
		public static event Action<bool> OpenChanged;

		/// <summary>Whether <see cref="Install"/> has run. Until then the console cannot open.</summary>
		public static bool IsInstalled => s_Store != null;

		/// <summary>Whether the console is on screen.</summary>
		public static bool IsOpen => s_IsOpen;

		/// <summary>The kept lines; null until installed.</summary>
		internal static LogStore Store => s_Store;

		/// <summary>The panel's scale when over 0; otherwise it follows the screen's density.</summary>
		[AutoStaticsCleanup]
		internal static float ScaleOverride { get; set; }

		/// <summary>The character the opening key types, which no text field of the console accepts; 0 for none.</summary>
		[AutoStaticsCleanup]
		internal static char ToggleCharacter { get; set; }

		/// <summary>UTC ticks of the moment the game started.</summary>
		[NoAutoStaticsCleanup]
		internal static long LaunchTicks { get; private set; }

		/// <summary>
		/// Makes the store and connects it to Chirp, once per domain; calling it again does nothing. Lines are kept from here on while the game runs.
		/// </summary>
		/// <param name="settings">Null for the defaults.</param>
		public static void Install(ChirpConsoleSettings settings = null)
		{
			if (s_Store != null)
				return;

			settings ??= new ChirpConsoleSettings();
			var store = new LogStore(settings.LineCapacity, settings.TextCapacity);
			var output = new ConsoleOutput(store) { Recording = false };
			Chirp.AddPlugin(output);
			s_Store = store;
			s_Output = output;
			s_SortingOrder = settings.SortingOrder;

			// Either one: the earliest startup methods run after the session has started, and Unity may not call that playing yet.
			if (s_InSession || Application.isPlaying)
			{
				s_InSession = false;
				BeginSession();
				MarkLaunch();
			}
		}

		/// <summary>Shows the console. Does nothing outside Play mode or before <see cref="Install"/>.</summary>
		public static void Open()
		{
			if (s_IsOpen || s_Store == null || !s_InSession)
				return;

			if (s_Behaviour == null)
				s_Behaviour = ConsoleBehaviour.Create(s_Store, s_SortingOrder);

			s_Behaviour.gameObject.SetActive(true);
			s_IsOpen = true;
			OpenChanged?.Invoke(true);
		}

		/// <summary>Hides the console. It keeps its place in the log and its selected line for the next time.</summary>
		public static void Close()
		{
			if (!s_IsOpen || s_Behaviour == null)
				return;

			s_Behaviour.Window.OnClosing();
			s_Behaviour.gameObject.SetActive(false);
		}

		/// <summary>Opens the console, or closes it when it is open.</summary>
		public static void Toggle()
		{
			if (s_IsOpen)
				Close();
			else
				Open();
		}

		/// <summary>
		/// Puts a line of the console's own on the <c>Console</c> channel, straight into the store: it is not logged, so Unity's log and Chirp's other
		/// outputs never see it. Main thread only.
		/// </summary>
		internal static void Write(LogLevel level, string text) => s_Store?.Append(level, s_Store.Channels.GetOrAdd(s_Channel), DateTime.UtcNow.Ticks, text.AsSpan(), default);

		/// <summary>
		/// Runs an entry with values, as a row of the Options tab or a hotkey does: the line that would do it and its result go into the log.
		/// </summary>
		internal static CommandResult Run(ConsoleEntry entry, params ConsoleValue[] arguments)
		{
			Write(LogLevel.Log, "> " + CommandRunner.Describe(entry, arguments));
			CommandResult result = CommandRunner.Run(entry, arguments);
			Report(result);
			return result;
		}

		/// <summary>Writes what a run gave. What was thrown is logged already.</summary>
		internal static void Report(in CommandResult result)
		{
			if (result.Text == null)
				return;

			if (result.Status == CommandStatus.Done)
				Write(LogLevel.Info, "  " + result.Text);
			else if (result.Status == CommandStatus.Failed)
				Write(LogLevel.Error, "  " + result.Text);
			else if (result.Status == CommandStatus.NeedsTarget)
				Write(LogLevel.Warning, "  " + result.Text);
		}

		/// <summary>Whether a text field of the console has the keys, so that no key press is a hotkey.</summary>
		internal static bool IsTyping
		{
			get
			{
				if (!s_IsOpen || s_Behaviour == null)
					return false;

				for (var focused = s_Behaviour.Window.focusController?.focusedElement as VisualElement; focused != null; focused = focused.parent)
				{
					// Every text and number field of UI Toolkit has this class.
					if (focused.ClassListContains(c_TextFieldClass))
						return true;
				}

				return false;
			}
		}

		/// <summary>
		/// The name of the opening key, set by what reads the keys; <c>None</c> for no key, and null while nothing reads keys, so that hotkeys do
		/// nothing.
		/// </summary>
		[AutoStaticsCleanup]
		internal static string ToggleKeyName { get; set; }

		/// <summary>Called when the window's object is disabled, whether by <see cref="Close"/> or because something destroyed it.</summary>
		internal static void OnWindowDisabled()
		{
			if (!s_IsOpen)
				return;

			s_IsOpen = false;
			OpenChanged?.Invoke(false);
		}

		/// <summary>Starts a Play session with an empty log.</summary>
		internal static void BeginSession()
		{
			if (s_InSession)
				return;

			s_InSession = true;
			if (s_Store == null)
				return;

			s_Store.Clear();
			s_Output.Recording = true;
		}

		/// <summary>Ends the Play session: the console closes and no line is kept until the next one starts.</summary>
		internal static void EndSession()
		{
			Close();
			if (s_Behaviour != null)
				UnityEngine.Object.Destroy(s_Behaviour.gameObject);
			s_Behaviour = null;
			s_IsOpen = false;
			s_InSession = false;
			OpenChanged = null;
			if (s_Output != null)
				s_Output.Recording = false;
		}

		/// <summary>Takes the console out of Chirp, for tests. Not safe while other threads log.</summary>
		internal static void Uninstall()
		{
			EndSession();
			if (s_Output != null)
				Chirp.RemovePlugin(s_Output);
			s_Output = null;
			s_Store = null;
		}

#if UNITY_EDITOR
		// Before any startup method, so that a line logged by one of them is not cleared away.
		[OnEnteringPlayMode]
		private static void OnEnteringPlayMode() => BeginSession();

		[OnExitingPlayMode]
		private static void OnExitingPlayMode() => EndSession();
#endif

		[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
		private static void OnStartup()
		{
			BeginSession();
			MarkLaunch();
		}

		private static void MarkLaunch() => LaunchTicks = DateTime.UtcNow.Ticks - (long)(Time.realtimeSinceStartupAsDouble * TimeSpan.TicksPerSecond);
	}
}
