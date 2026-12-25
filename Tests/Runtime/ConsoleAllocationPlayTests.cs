using System;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using WhiteSparrow.Shared.Logging.Core;
using Object = UnityEngine.Object;

namespace WhiteSparrow.Shared.Logging.Console.Tests
{
	/// <summary>
	/// The promise the console makes: open and following, it shows new lines without allocating. Through the whole window on purpose, so that a
	/// <c>ChangeEvent&lt;string&gt;</c> callback anywhere above the rows fails it.
	/// </summary>
	public class ConsoleAllocationPlayTests
	{
		private const int c_LinesPerFrame = 10;
		private const int c_Frames = 100;

		[SetUp]
		public void SetUp()
		{
			ChirpConsole.Uninstall();
			ChirpConsole.Install(new ChirpConsoleSettings { LineCapacity = 256, TextCapacity = 1 << 16 });
			ChirpConsole.ScaleOverride = 1;
		}

		[TearDown]
		public void TearDown()
		{
			ChirpConsole.ScaleOverride = 0;
			ChirpConsole.Uninstall();
		}

		[UnityTest]
		public IEnumerator NewLinesAllocateNothingWhileOpenAndFollowing() => NewLinesAllocateNothing(false);

		[UnityTest]
		public IEnumerator NewLinesAllocateNothingWithAFilterOn() => NewLinesAllocateNothing(true);

		// With the filter on: a level off, a channel hidden and a search text, which some of the new lines pass.
		private static IEnumerator NewLinesAllocateNothing(bool filtered)
		{
			LogStore store = ChirpConsole.Store;
			ushort[] channels = { ChannelTable.c_Default, store.Channels.GetOrAdd(new ChirpLogger("Hits")), store.Channels.GetOrAdd(new ChirpLogger("Pickups")) };
			string[] messages = Enumerable.Range(0, c_LinesPerFrame * c_Frames).Select(i => $"<b>Sword</b> **landed** on Grunt ({i}) żółć" + new string('x', i % 60)).ToArray();
			long launch = DateTime.UtcNow.Ticks;
			ChirpConsole.Open();
			yield return null;
			LogListView list = Object.FindAnyObjectByType<ConsoleBehaviour>().Window.Logs.List;
			if (filtered)
			{
				list.Filter.LevelMask &= ~(1 << (int)LogLevel.Debug);
				list.Filter.SetChannelShown(channels[1], false);
				list.Filter.Search = "GRUNT";
				yield return null;
			}

			using (var allocations = new FrameAllocations())
			{
				allocations.OnFrame = frame =>
				{
					for (int i = 0; i < c_LinesPerFrame; i++)
					{
						int number = frame * c_LinesPerFrame + i;
						LogFlags flags = number % 5 == 0 ? LogFlags.Markdown : LogFlags.None;
						// Every seventh line repeats.
						for (int time = number % 7 == 0 ? 2 : 1; time > 0; time--)
							store.Append((LogLevel)(number % 7), channels[number % 3], launch + number * TimeSpan.TicksPerMillisecond, messages[number].AsSpan(), default, flags);
					}
				};
				int bindsBefore = list.BindCount;
				yield return allocations.MeasureUntilSettled(c_Frames, 40, 3);
				bool settled = allocations.Settled;
				int binds = list.BindCount - bindsBefore;

				allocations.OnFrame = null;
				yield return allocations.Measure(c_Frames);

				TestContext.WriteLine($"Allocations per {messages.Length} lines over {c_Frames} frames: {allocations.Rounds}; {allocations.Count} with no lines.");
				Assert.IsTrue(list.Following, $"the list stopped following the newest line: {binds} rows were bound and {store.Dropped} lines dropped; {allocations.Rounds}");
				Assert.Greater(store.Dropped, 0, "the store must be full");
				Assert.GreaterOrEqual(binds, filtered ? messages.Length / 4 : messages.Length, $"the lines must have reached the rows, but {binds} rows were bound; following: {list.Following}");
				Assert.IsTrue(settled, $"the frames with lines never stopped allocating: {allocations.Rounds}");
			}
		}
	}
}
