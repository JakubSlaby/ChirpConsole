using System;
using System.Collections;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace WhiteSparrow.Shared.Logging.Console.Tests
{
	/// <summary>What the console asks of the game while it is open, and that it undoes it.</summary>
	public class ConsoleHostPlayTests
	{
		private const string c_PauseKey = "chirp.console/console.pause-game";

		private sealed class FakeHost : IConsoleHost
		{
			public List<string> Calls { get; } = new List<string>();

			public bool Throws { get; set; }

			public void SetInputBlocked(bool blocked) => Call(blocked ? "block" : "unblock");

			public void SetPaused(bool paused) => Call(paused ? "pause" : "resume");

			private void Call(string what)
			{
				Calls.Add(what);
				if (Throws)
					throw new InvalidOperationException("thrown on purpose");
			}
		}

		private FakeHost m_Host;

		[SetUp]
		public void SetUp()
		{
			ChirpConsole.Uninstall();
			ChirpConsole.Install(new ChirpConsoleSettings { LineCapacity = 256, TextCapacity = 1 << 16 });
			ChirpConsole.ScaleOverride = 1;
			TestStorageSetUp.Storage.Values.Clear();
			m_Host = new FakeHost();
		}

		[TearDown]
		public void TearDown()
		{
			ChirpConsole.ScaleOverride = 0;
			ChirpConsole.Uninstall();
			TestStorageSetUp.Storage.Values.Clear();
		}

		private void AssertCalls(params string[] calls)
		{
			CollectionAssert.AreEqual(calls, m_Host.Calls);
			m_Host.Calls.Clear();
		}

		private static void SetPauseGame(bool value)
		{
			Assert.IsTrue(ConsoleRegistry.TryGet("console.pause-game", out ConsoleEntry entry));
			ChirpConsole.Run(entry, ConsoleValue.From(value));
		}

		[Test]
		public void ThePauseOptionIsThereOnlyWhileAHostIsSet()
		{
			Assert.IsFalse(ConsoleRegistry.TryGet("console.pause-game", out _));

			ChirpConsole.Host = m_Host;
			Assert.IsTrue(ConsoleRegistry.TryGet("console.pause-game", out ConsoleEntry entry));
			Assert.IsFalse(entry.Get().AsBool, "off by default");

			ChirpConsole.Host = null;
			Assert.IsFalse(ConsoleRegistry.TryGet("console.pause-game", out _));
		}

		[Test]
		public void InputIsBlockedAndFreedOnceForEachOpeningAndTheGameRuns()
		{
			ChirpConsole.Host = m_Host;
			AssertCalls();

			for (int i = 0; i < 2; i++)
			{
				ChirpConsole.Open();
				ChirpConsole.Open();
				AssertCalls("block");
				ChirpConsole.Close();
				ChirpConsole.Close();
				AssertCalls("unblock");
			}
		}

		[Test]
		public void WithPauseGameOnTheGameIsPausedWhileOpen()
		{
			ChirpConsole.Host = m_Host;
			SetPauseGame(true);
			AssertCalls();

			ChirpConsole.Open();
			AssertCalls("block", "pause");
			ChirpConsole.Close();
			AssertCalls("resume", "unblock");
			Assert.IsTrue(TestStorageSetUp.Storage.Values[c_PauseKey].AsBool, "kept");
		}

		[Test]
		public void TheToggleActsAtOnceWhileOpen()
		{
			ChirpConsole.Host = m_Host;
			ChirpConsole.Open();
			m_Host.Calls.Clear();

			SetPauseGame(true);
			AssertCalls("pause");
			SetPauseGame(true);
			AssertCalls();
			SetPauseGame(false);
			AssertCalls("resume");
			ChirpConsole.Close();
			AssertCalls("unblock");
		}

		[Test]
		public void AHostSetReplacedOrClearedWhileOpenIsBroughtUpToDate()
		{
			TestStorageSetUp.Storage.Values[c_PauseKey] = ConsoleValue.From(true);
			ChirpConsole.Open();

			ChirpConsole.Host = m_Host;
			AssertCalls("block", "pause");

			FakeHost first = m_Host;
			m_Host = new FakeHost();
			ChirpConsole.Host = m_Host;
			CollectionAssert.AreEqual(new[] { "resume", "unblock" }, first.Calls);
			AssertCalls("block", "pause");

			ChirpConsole.Host = null;
			AssertCalls("resume", "unblock");
			ChirpConsole.Close();
			AssertCalls();
		}

		[Test]
		public void AStoredPauseIsAppliedWhileClosedWithoutPausing()
		{
			TestStorageSetUp.Storage.Values[c_PauseKey] = ConsoleValue.From(true);

			ChirpConsole.Host = m_Host;
			AssertCalls();

			ChirpConsole.Open();
			AssertCalls("block", "pause");
		}

		[UnityTest]
		public IEnumerator AWindowDestroyedWhileOpenUndoesBothOnce()
		{
			ChirpConsole.Host = m_Host;
			SetPauseGame(true);
			ChirpConsole.Open();
			m_Host.Calls.Clear();

			Object.Destroy(Object.FindAnyObjectByType<ConsoleBehaviour>().gameObject);
			yield return null;

			AssertCalls("resume", "unblock");
			ChirpConsole.Close();
			AssertCalls();
		}

		[Test]
		public void TheEndOfPlayModeUndoesBothOnceAndForgetsTheHost()
		{
			ChirpConsole.Host = m_Host;
			SetPauseGame(true);
			ChirpConsole.Open();
			m_Host.Calls.Clear();

			ChirpConsole.EndSession();

			AssertCalls("resume", "unblock");
			Assert.IsNull(ChirpConsole.Host);
			Assert.IsFalse(ConsoleRegistry.TryGet("console.pause-game", out _));
		}

		[Test]
		public void AThrowingHostIsLoggedOnceAndTheConsoleStillOpensAndCloses()
		{
			ChirpConsole.Host = m_Host;
			SetPauseGame(true);
			m_Host.Throws = true;
			LogAssert.Expect(LogType.Exception, new Regex("thrown on purpose"));

			ChirpConsole.Open();
			Assert.IsTrue(ChirpConsole.IsOpen);
			ChirpConsole.Close();
			Assert.IsFalse(ChirpConsole.IsOpen);

			AssertCalls("block", "pause", "resume", "unblock");
			LogAssert.NoUnexpectedReceived();
		}
	}
}
