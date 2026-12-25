using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.InputSystem;

namespace WhiteSparrow.Shared.Logging.Console
{
	/// <summary>
	/// Opens and closes the console with a key. It is on a hidden object of its own, made at startup, so it goes on listening while the console is
	/// closed. Compiled only when the Input System package is installed.
	/// </summary>
	[AddComponentMenu("")]
	public sealed partial class ConsoleKeyTrigger : MonoBehaviour
	{
		private const Key c_DefaultKey = Key.Backquote;

		/// <summary>
		/// The key, by its place on a US keyboard; <see cref="Key.None"/> for no key. Backquote again after each Play session, so set it in code that
		/// runs in every one.
		/// </summary>
		[NoAutoStaticsCleanup]
		public static Key Key { get; set; } = c_DefaultKey;

		// So that the name is made once and not every frame.
		private Key m_Shown = Key.None;
		private string m_ShownName = nameof(Key.None);

		[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
		private static void Create()
		{
			// The same symbols as in ChirpConsole.IsAvailable: a build without the console listens to no key, hotkeys included.
#pragma warning disable UAC0009
#if UNITY_EDITOR || DEVELOPMENT_BUILD || CHIRP_CONSOLE
			var target = new GameObject("Chirp Console Key") { hideFlags = HideFlags.HideInHierarchy };
			DontDestroyOnLoad(target);
			target.AddComponent<ConsoleKeyTrigger>();
			target.AddComponent<HotkeyTrigger>();
#endif
#pragma warning restore UAC0009
		}

#if UNITY_EDITOR
		[OnExitingPlayMode]
		private static void OnExitingPlayMode() => Key = c_DefaultKey;
#endif

		private void Update()
		{
			if (m_Shown != Key)
			{
				m_Shown = Key;
				m_ShownName = Key.ToString();
			}

			ChirpConsole.ToggleKeyName = m_ShownName;

			Keyboard keyboard = Keyboard.current;
			if (keyboard == null || Key == Key.None)
			{
				ChirpConsole.ToggleCharacter = '\0';
				return;
			}

			// The layout decides what the key types, and it can change while the game runs.
			string typed = keyboard[Key].displayName;
			ChirpConsole.ToggleCharacter = typed != null && typed.Length == 1 ? typed[0] : '\0';

			if (keyboard[Key].wasPressedThisFrame)
				ChirpConsole.Toggle();
		}
	}
}
