using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace WhiteSparrow.Shared.Logging.Console.Tests
{
	/// <summary>The Performance tab and the overlay: when they are on screen, when they measure, and what they cost.</summary>
	public class PerformancePlayTests
	{
		private const string c_OverlayKey = "chirp.console/console.performance-overlay";
		private const string c_CornerKey = "chirp.console/console.overlay-corner";

		private sealed class FakeHost : IConsoleHost
		{
			public List<string> Calls { get; } = new List<string>();

			public void SetInputBlocked(bool blocked) => Calls.Add(blocked ? "block" : "unblock");

			public void SetPaused(bool paused) => Calls.Add(paused ? "pause" : "resume");
		}

		private MemoryOptionStorage Storage => TestStorageSetUp.Storage;

		[SetUp]
		public void SetUp()
		{
			ChirpConsole.Uninstall();
			Reset();
		}

		[TearDown]
		public void TearDown()
		{
			ChirpConsole.SceneReady = true;
			Reset();
			ChirpConsole.ScaleOverride = 0;
			ChirpConsole.Uninstall();
		}

		private void Reset()
		{
			ConsoleSettings.PerformanceOverlay = OverlayMode.Off;
			ConsoleSettings.OverlayCorner = OverlayCorner.TopRight;
			ConsoleSettings.GreenFps = 60;
			ConsoleSettings.RedFps = 30;
			Storage.Values.Clear();
		}

		private static void Install()
		{
			ChirpConsole.Install(new ChirpConsoleSettings { LineCapacity = 256, TextCapacity = 1 << 16 });
			ChirpConsole.ScaleOverride = 1;
		}

		private static ConsoleBehaviour Behaviour() => Object.FindAnyObjectByType<ConsoleBehaviour>(FindObjectsInactive.Include);

		private static IEnumerator Frames(int count = 4)
		{
			for (int i = 0; i < count; i++)
				yield return null;
		}

		// Long enough for the figures to have been worked out.
		private static IEnumerator Measured()
		{
			yield return Frames(6);
			yield return new WaitForSecondsRealtime(PerformanceMonitor.c_RefreshInterval * 2);
			yield return Frames(2);
		}

		private static ConsoleEntry Entry(string name)
		{
			Assert.IsTrue(ConsoleRegistry.TryGet(name, out ConsoleEntry entry), name);
			return entry;
		}

		private static void Click(Button button)
		{
			using NavigationSubmitEvent submit = NavigationSubmitEvent.GetPooled();
			submit.target = button;
			button.SendEvent(submit);
		}

		private static void AssertOverlayOnly()
		{
			ConsoleBehaviour behaviour = Behaviour();
			Assert.IsNotNull(behaviour);
			Assert.IsTrue(behaviour.isActiveAndEnabled);
			Assert.IsNotNull(behaviour.Overlay.panel, "the overlay is on screen");
			Assert.IsNull(behaviour.Window.panel, "the window is not");
			Assert.IsFalse(ChirpConsole.IsOpen);
		}

		[UnityTest]
		public IEnumerator ASettingThatIsOnShowsTheOverlayOnInstallWithoutOpening()
		{
			ConsoleSettings.PerformanceOverlay = OverlayMode.FiguresAndGraph;
			Assert.IsNull(Behaviour(), "nothing without a console");
			int changes = 0;
			Install();
			ChirpConsole.OpenChanged += _ => changes++;
			yield return Measured();

			AssertOverlayOnly();
			Assert.AreEqual(0, changes);
			Assert.IsTrue(Behaviour().Monitor.Profiler.IsRunning);
		}

		[UnityTest]
		public IEnumerator ASettingTurnedOnAfterInstallShowsTheOverlayAndTellsNoOne()
		{
			var host = new FakeHost();
			Install();
			ChirpConsole.Host = host;
			Assert.IsNull(Behaviour(), "nothing is made until there is something to show");
			int changes = 0;
			ChirpConsole.OpenChanged += _ => changes++;

			ChirpConsole.Run(Entry("console.performance-overlay"), ConsoleValue.FromEnum((long)OverlayMode.Figures));
			yield return Frames();

			AssertOverlayOnly();
			Assert.AreEqual(DisplayStyle.None, Behaviour().Overlay.Graph.resolvedStyle.display);
			Assert.AreEqual(0, changes);
			CollectionAssert.IsEmpty(host.Calls);
		}

		[UnityTest]
		public IEnumerator ASettingFromBeforeTheFirstSceneShowsTheOverlayWhenObjectsCanBeMade()
		{
			Assert.IsTrue(ChirpConsole.SceneReady, "startup says so");
			ChirpConsole.SceneReady = false;
			Install();
			ConsoleSettings.PerformanceOverlay = OverlayMode.Figures;
			Assert.IsNull(Behaviour());

			ChirpConsole.OnBeforeSceneLoad();
			yield return Frames();

			AssertOverlayOnly();
		}

		[UnityTest]
		public IEnumerator WithoutInstallTheSettingShowsNothing()
		{
			// The console of the test before is destroyed at the end of its frame.
			yield return null;
			ConsoleSettings.PerformanceOverlay = OverlayMode.FiguresAndGraph;
			ChirpConsole.OnBeforeSceneLoad();
			yield return null;

			Assert.IsNull(Behaviour());
		}

		[UnityTest]
		public IEnumerator TheOverlayGoesWithTheSessionAndComesWithTheNext()
		{
			Install();
			ConsoleSettings.PerformanceOverlay = OverlayMode.FiguresAndGraph;
			yield return Frames();
			PerformanceMonitor first = Behaviour().Monitor;

			ChirpConsole.EndSession();
			Assert.IsFalse(first.Profiler.IsRunning, "at once, not when the object is destroyed");
			yield return null;
			Assert.IsNull(Behaviour());

			ChirpConsole.BeginSession();
			yield return Frames();
			AssertOverlayOnly();
		}

		[UnityTest]
		public IEnumerator ClosedAndOffNothingIsEnabledAndNothingRecords()
		{
			Install();
			ChirpConsole.Open();
			yield return Frames();
			ConsoleBehaviour behaviour = Behaviour();
			Assert.IsFalse(behaviour.Monitor.IsRunning, "the log tab measures nothing");
			Assert.IsFalse(behaviour.Monitor.Profiler.IsRunning);

			behaviour.Window.Show(behaviour.Window.Performance);
			yield return Frames();
			Assert.IsTrue(behaviour.Monitor.Profiler.IsRunning);

			behaviour.Window.Show(behaviour.Window.Logs);
			yield return Frames();
			Assert.IsFalse(behaviour.Monitor.Profiler.IsRunning);

			behaviour.Window.Show(behaviour.Window.Performance);
			yield return Frames();
			ChirpConsole.Close();

			Assert.IsFalse(behaviour.gameObject.activeSelf, "so no update runs");
			Assert.IsFalse(behaviour.Monitor.IsRunning);
			Assert.IsFalse(behaviour.Monitor.Profiler.IsRunning);
		}

		[UnityTest]
		public IEnumerator TurningTheOverlayOffStopsIt()
		{
			Install();
			ConsoleSettings.PerformanceOverlay = OverlayMode.Figures;
			yield return Frames();
			ConsoleBehaviour behaviour = Behaviour();

			ConsoleSettings.PerformanceOverlay = OverlayMode.Off;

			Assert.IsFalse(behaviour.gameObject.activeSelf);
			Assert.IsFalse(behaviour.Monitor.Profiler.IsRunning);
			Assert.IsNull(behaviour.Overlay.panel);
		}

		[UnityTest]
		public IEnumerator TheConsoleOpensAndClosesOverTheOverlayAsItDoesWithout()
		{
			var host = new FakeHost();
			Install();
			ChirpConsole.Host = host;
			ConsoleSettings.PerformanceOverlay = OverlayMode.FiguresAndGraph;
			string changes = "";
			ChirpConsole.OpenChanged += open => changes += open ? "+" : "-";
			yield return Frames();

			ChirpConsole.Open();
			yield return Frames();
			ConsoleBehaviour behaviour = Behaviour();
			Assert.IsTrue(ChirpConsole.IsOpen);
			Assert.IsNotNull(behaviour.Window.panel);
			Assert.Less(behaviour.Overlay.parent.IndexOf(behaviour.Overlay), behaviour.Window.parent.IndexOf(behaviour.Window), "under the window");

			ChirpConsole.Write(LogLevel.Info, "a line");
			yield return Frames();
			long line = behaviour.Window.Logs.List.Rows.ToArray().Max(row => row.Sequence);
			behaviour.Window.Logs.List.Select(line);

			ChirpConsole.Close();
			yield return Frames();
			AssertOverlayOnly();
			Assert.IsNull(behaviour.Overlay.panel.focusController.focusedElement, "nothing keeps the keys");

			// The overlay keeps the object enabled, so the window goes back onto the same root and not a new one.
			ChirpConsole.Toggle();
			yield return Frames();
			ConsoleWindow window = behaviour.Window;
			Assert.IsNotNull(window.panel);
			Assert.AreEqual(line, window.Logs.List.Selected);
			var focused = (VisualElement)window.panel.focusController.focusedElement;
			TextField command = window.Q<TextField>("chirp-console-command");
			Assert.IsTrue(command == focused || command.Contains(focused), $"the command line has the keys, not {focused}");
			ChirpConsole.Toggle();

			Assert.AreEqual("+-+-", changes);
			CollectionAssert.AreEqual(new[] { "block", "unblock", "block", "unblock" }, host.Calls);
		}

		[UnityTest]
		public IEnumerator TheOverlayTakesNoPointerAndNoKeys()
		{
			Install();
			ConsoleSettings.PerformanceOverlay = OverlayMode.FiguresAndGraph;
			yield return Frames();
			PerformanceOverlay overlay = Behaviour().Overlay;
			Rect bounds = overlay.worldBound;
			Assert.Greater(bounds.width, 100);
			Assert.Greater(bounds.height, 50);

			for (float x = bounds.xMin + 1; x < bounds.xMax; x += 8)
			{
				for (float y = bounds.yMin + 1; y < bounds.yMax; y += 6)
					Assert.IsNull(overlay.panel.Pick(new Vector2(x, y)), $"at {x}, {y}");
			}

			Assert.IsNull(overlay.panel.focusController.focusedElement);
		}

		[UnityTest]
		public IEnumerator TheLogIsNotBoundBehindTheOverlay()
		{
			Install();
			ConsoleSettings.PerformanceOverlay = OverlayMode.FiguresAndGraph;
			ChirpConsole.Open();
			ChirpConsole.Write(LogLevel.Info, "a line");
			yield return Frames();
			LogListView list = Behaviour().Window.Logs.List;
			ChirpConsole.Close();
			yield return Frames();
			int binds = list.BindCount;

			for (int i = 0; i < 20; i++)
			{
				ChirpConsole.Write(LogLevel.Info, "line " + i);
				yield return null;
			}

			Assert.AreEqual(binds, list.BindCount);
		}

		[UnityTest]
		public IEnumerator TheOverlayShowsFiguresInTheChosenCorner()
		{
			Install();
			ConsoleSettings.PerformanceOverlay = OverlayMode.FiguresAndGraph;
			yield return Measured();
			PerformanceOverlay overlay = Behaviour().Overlay;
			PerformanceFigures figures = Behaviour().Monitor.Figures;

			Assert.Greater(figures.Fps, 0);
			Assert.Greater(figures.OnePercentLow, 0);
			Assert.Greater(figures.TotalBytes, 1 << 20);
			Assert.Greater(figures.GcUsedBytes, 1 << 20);
			Assert.Greater(overlay.Graph.Bars, 100);
			foreach (Label label in overlay.Query<Label>(className: "chirp-figure__value").ToList())
				Assert.IsNotEmpty(label.text);
			Rect screen = overlay.parent.layout;
			Assert.AreEqual(screen.width - 4, overlay.layout.xMax, 1);
			Assert.AreEqual(4, overlay.layout.yMin, 1);

			ConsoleSettings.OverlayCorner = OverlayCorner.BottomLeft;
			yield return Frames();

			Assert.AreEqual(4, overlay.layout.xMin, 1);
			Assert.AreEqual(screen.height - 4, overlay.layout.yMax, 1);
		}

		[UnityTest]
		public IEnumerator TheTabShowsFiguresAndItsControlsSetAndStoreTheOptions()
		{
			Install();
			ChirpConsole.Write(LogLevel.Warning, "careful");
			ChirpConsole.Open();
			yield return Frames();
			ConsoleWindow window = Behaviour().Window;
			Click(window.Q<Button>("chirp-console-tab-performance"));
			yield return Measured();
			PerformanceTab tab = window.Performance;
			Assert.AreSame(tab, window.Current);
			List<Figure> figures = tab.Query<Figure>().ToList();
			foreach (Figure figure in figures)
				Assert.IsNotEmpty(figure.Text);
			Assert.IsTrue(figures.Exists(figure => figure.Q<Label>(className: "chirp-figure__title")?.text == "warning" && figure.Text == "1"), "the log's counts");
			Assert.Greater(tab.FrameGraph.Bars, 100);
			Assert.Greater(tab.MemoryGraph.Bars, 100);

			Click(tab.Q<Button>("chirp-console-overlay-figuresandgraph"));
			yield return Frames();
			Assert.AreEqual(OverlayMode.FiguresAndGraph, ConsoleSettings.PerformanceOverlay);
			Assert.IsNotNull(Behaviour().Overlay.panel);
			Assert.AreEqual("FiguresAndGraph", Storage.Values[c_OverlayKey].AsString);

			tab.Q<DropdownField>("chirp-console-overlay-corner").value = "Bottom right";
			yield return Frames();
			Assert.AreEqual(OverlayCorner.BottomRight, ConsoleSettings.OverlayCorner);
			Assert.AreEqual("BottomRight", Storage.Values[c_CornerKey].AsString);

			IntegerField green = tab.Q<IntegerField>("chirp-console-green-fps");
			green.value = 500;
			yield return Frames();
			Assert.AreNotEqual(500, ConsoleSettings.GreenFps, "out of range");
			Assert.AreEqual(ConsoleSettings.GreenFps, green.value);

			green.value = 90;
			yield return Frames();
			Assert.AreEqual(90, ConsoleSettings.GreenFps);
		}

		[UnityTest]
		public IEnumerator EscapeClosesTheConsoleFromTheTab()
		{
			Install();
			ChirpConsole.Open();
			yield return Frames();
			ConsoleWindow window = Behaviour().Window;
			window.Show(window.Performance);
			yield return Frames();
			Assert.AreSame(window.Performance, window.panel.focusController.focusedElement);

			using (KeyDownEvent escape = KeyDownEvent.GetPooled('\0', KeyCode.Escape, EventModifiers.None))
			{
				escape.target = window.Performance;
				window.Performance.SendEvent(escape);
			}

			Assert.IsFalse(ChirpConsole.IsOpen);
		}

		[UnityTest]
		public IEnumerator TheOverlayWithItsGraphAllocatesNothing() => AllocatesNothing(() => ConsoleSettings.PerformanceOverlay = OverlayMode.FiguresAndGraph);

		[UnityTest]
		public IEnumerator TheTabAllocatesNothingWhileItMeasures() =>
			AllocatesNothing(() =>
			{
				ChirpConsole.Open();
				ConsoleWindow window = Behaviour().Window;
				window.Show(window.Performance);
			});

		private static IEnumerator AllocatesNothing(Action show)
		{
			const int c_Frames = 300;
			Install();
			using (var allocations = new FrameAllocations())
			{
				yield return allocations.MeasureUntilSettled(c_Frames, 10, 1);
				int off = allocations.Count;

				show();
				yield return Measured();
				int revision = Behaviour().Monitor.Revision;
				yield return allocations.MeasureUntilSettled(c_Frames, 40, 3);

				TestContext.WriteLine($"Allocations over {c_Frames} frames: {off} with it off; {allocations.Rounds}with it on.");
				Assert.Greater(Behaviour().Monitor.Revision, revision, "the figures were written again while counted");
				Assert.IsTrue(allocations.Settled, allocations.Rounds);
				Assert.AreEqual(0, off);
			}
		}
	}
}
