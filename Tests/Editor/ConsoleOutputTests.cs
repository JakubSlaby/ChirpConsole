using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.TestTools.Constraints;
using WhiteSparrow.Shared.Logging.Core;
using WhiteSparrow.Shared.Logging.Outputs;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace WhiteSparrow.Shared.Logging.Console.Tests
{
	/// <summary>
	/// The store fed by Chirp's public calls. Needs the <c>CHIRP</c> define and Chirp's Unity output, which a project that logs through Chirp has
	/// registered. Every line carries a token of its own, so other logging in the Editor does not count.
	/// </summary>
	public class ConsoleOutputTests
	{
		private sealed class ProbeOutput : AbstractChirpOutput
		{
			public readonly List<string> Messages = new List<string>();

			protected override void OnInitialize() { }

			protected override bool Filter(ChirpLog logEvent) => true;

			protected override void Process(ChirpLog logEvent) => Messages.Add(logEvent.Message);
		}

		private readonly List<string> m_UnityLog = new List<string>();
		private LogStore m_Store;
		private ConsoleOutput m_Output;
		private ProbeOutput m_Probe;
		private UnityConsolePlugin m_Unity;
		private bool m_UnityRemoved;
		private string m_Token;

		[SetUp]
		public void SetUp()
		{
			m_Unity = Debug.unityLogger.logHandler as UnityConsolePlugin;
			Assert.IsNotNull(m_Unity, "Chirp's UnityConsolePlugin must be registered before these tests run.");

			m_Token = Guid.NewGuid().ToString("N");
			m_Store = new LogStore();
			m_Output = new ConsoleOutput(m_Store);
			Chirp.AddPlugin(m_Output);
			// After the console's output on purpose: Chirp stops at the first output that throws.
			m_Probe = new ProbeOutput();
			Chirp.AddPlugin(m_Probe);

			m_UnityLog.Clear();
			Application.logMessageReceived += OnUnityLog;
		}

		[TearDown]
		public void TearDown()
		{
			Application.logMessageReceived -= OnUnityLog;
			Chirp.RemovePlugin(m_Output);
			Chirp.RemovePlugin(m_Probe);
			if (m_UnityRemoved)
				Chirp.AddPlugin(m_Unity);
			m_UnityRemoved = false;
		}

		[Test]
		public void AChannelLineArrivesOnceOnItsChannel()
		{
			new ChirpLogger("ConsoleTest").Info(m_Token);

			long line = TheOnlyLine();
			Assert.AreEqual("ConsoleTest", m_Store.Channels.GetName(m_Store.Entry(line).Channel));
			Assert.AreEqual((byte)LogLevel.Info, m_Store.Entry(line).Level);
			Assert.AreEqual(m_Token, m_Store.Message(line));
			AssertUnityGotItOnce();
		}

		[Test]
		public void ADefaultLineArrivesOnceOnTheDefaultChannel()
		{
			Chirp.Logger.Log(m_Token);

			Assert.AreEqual(ChannelTable.c_Default, m_Store.Entry(TheOnlyLine()).Channel);
			AssertUnityGotItOnce();
		}

		[Test]
		public void ADebugLogWarningArrivesOnceOnTheUnityChannel()
		{
			Debug.LogWarning(m_Token);

			LogEntry entry = m_Store.Entry(TheOnlyLine());
			Assert.AreEqual("Unity", m_Store.Channels.GetName(entry.Channel));
			Assert.AreEqual((byte)LogLevel.Warning, entry.Level);
			AssertUnityGotItOnce();
		}

		[Test]
		public void AnErrorCarriesItsTrace()
		{
			LogAssert.Expect(LogType.Error, new Regex(m_Token));

			new ChirpLogger("ConsoleTest").Error(m_Token);

			long line = TheOnlyLine();
			Assert.AreEqual((byte)LogLevel.Error, m_Store.Entry(line).Level);
			Assert.IsNotEmpty(m_Store.Trace(line));
			AssertUnityGotItOnce();
		}

		[Test]
		public void AMarkdownLineCarriesItsFlag()
		{
			Chirp.Logger.Log(("**" + m_Token + "**").AsMarkdownLog());

			Assert.AreEqual(LogFlags.Markdown, m_Store.Entry(TheOnlyLine()).Flags);
		}

		[Test]
		public void AStoreThatThrowsStopsNeitherTheOtherOutputsNorTheNextLine()
		{
			m_Store.BeforeAppend = () => throw new InvalidOperationException("test");

			Assert.DoesNotThrow(() => Chirp.Logger.Log(m_Token));

			Assert.AreEqual(1, m_Output.FailureCount);
			Assert.AreEqual(0, m_Store.Count);
			CollectionAssert.Contains(m_Probe.Messages, m_Token);
			AssertUnityGotItOnce();

			m_Store.BeforeAppend = null;
			Chirp.Logger.Log(m_Token + " again");

			Assert.AreEqual(m_Token + " again", m_Store.Message(TheOnlyLine()));
			Assert.AreEqual(1, m_Output.FailureCount);
		}

		[Test]
		public void NotRecordingStoresNothing()
		{
			m_Output.Recording = false;
			Chirp.Logger.Log(m_Token);

			Assert.AreEqual(0, m_Store.Count);
			AssertUnityGotItOnce();
		}

		[Test]
		public void SubmittingAPlainLineAllocatesNothing()
		{
			// Unity's output builds a string for every line, and the probe keeps a list: measured without both.
			Chirp.RemovePlugin(m_Probe);
			Chirp.RemovePlugin(m_Unity);
			m_UnityRemoved = true;

			var channel = new ChirpLogger("ConsoleTest");
			string first = m_Token + " default";
			string second = m_Token + " channel";
			TestDelegate submit = () =>
			{
				for (int i = 0; i < 100; i++)
				{
					Chirp.Logger.Log(first);
					channel.Info(second);
				}
			};
			submit();

			Assert.That(submit, Is.Not.AllocatingGCMemory());
			Assert.GreaterOrEqual(m_Store.GetLevelCount(LogLevel.Info), 200, "the lines must have reached the store");
			Assert.AreEqual(0, m_Output.FailureCount);
		}

		private void OnUnityLog(string message, string stackTrace, LogType type)
		{
			if (message.Contains(m_Token))
				m_UnityLog.Add(message);
		}

		private void AssertUnityGotItOnce() => Assert.AreEqual(1, m_UnityLog.Count, "lines in Unity's log");

		private long TheOnlyLine()
		{
			m_Store.GetRange(out long first, out int count);
			long found = -1;
			for (long sequence = first; sequence < first + count; sequence++)
			{
				if (!m_Store.Message(sequence).Contains(m_Token))
					continue;

				Assert.AreEqual(-1, found, "stored twice");
				Assert.AreEqual(1, m_Store.Entry(sequence).RepeatCount, "stored twice");
				found = sequence;
			}

			Assert.AreNotEqual(-1, found, "not stored. Is CHIRP defined?");
			return found;
		}
	}
}
