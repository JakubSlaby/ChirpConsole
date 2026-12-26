using System;
using NUnit.Framework;
using UnityEngine.TestTools.Constraints;
using WhiteSparrow.Shared.Logging.Core;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace WhiteSparrow.Shared.Logging.Console.Tests
{
	public class LogStoreAllocationTests
	{
		private const int c_Iterations = 100;

		private static readonly string s_Message = "Sword landed on Grunt (3)";
		private static readonly string s_Other = "'Coin' has no visual, using the fallback";
		private static readonly string s_Trace = "ComboRunner:Advance() (at Packages/com.jakubslaby.combos/ComboRunner.cs:88)";
		private static readonly string s_NonAscii = "żółć € 中文 \uD83D\uDE00 \uD800";

		[Test]
		public void AppendingDoesNotAllocate()
		{
			var store = new LogStore();
			AssertNoAllocation(() =>
			{
				store.Append(LogLevel.Log, 0, 1, s_Message.AsSpan(), default);
				store.Append(LogLevel.Log, 0, 2, s_Other.AsSpan(), default);
			});
			Assert.Greater(store.Count, c_Iterations);
		}

		[Test]
		public void AppendingWithATraceDoesNotAllocate()
		{
			var store = new LogStore();
			AssertNoAllocation(() =>
			{
				store.Append(LogLevel.Error, 0, 1, s_Message.AsSpan(), s_Trace.AsSpan());
				store.Append(LogLevel.Error, 0, 2, s_Other.AsSpan(), s_Trace.AsSpan());
			});
		}

		[Test]
		public void ARepeatDoesNotAllocate()
		{
			var store = new LogStore();
			AssertNoAllocation(() => store.Append(LogLevel.Log, 0, 1, s_Message.AsSpan(), s_Trace.AsSpan()));
			Assert.AreEqual(1, store.Count);
		}

		[Test]
		public void NonAsciiTextDoesNotAllocate()
		{
			var store = new LogStore();
			AssertNoAllocation(() =>
			{
				store.Append(LogLevel.Log, 0, 1, s_NonAscii.AsSpan(), default);
				store.Append(LogLevel.Log, 0, 2, s_Message.AsSpan(), s_NonAscii.AsSpan());
			});
		}

		[Test]
		public void DroppingOldLinesDoesNotAllocate()
		{
			var store = new LogStore(8, 256, 64);
			AssertNoAllocation(() =>
			{
				store.Append(LogLevel.Log, 0, 1, s_Message.AsSpan(), default);
				store.Append(LogLevel.Warning, 0, 2, s_Other.AsSpan(), s_Trace.AsSpan());
			});
			Assert.Greater(store.Dropped, c_Iterations);
		}

		[Test]
		public void AKnownChannelAndReadingDoNotAllocate()
		{
			var store = new LogStore();
			var logger = new ChirpLogger("Allocation");
			var buffer = new byte[64];
			AssertNoAllocation(() =>
			{
				store.Append(LogLevel.Log, store.Channels.GetOrAdd(logger), 1, s_Message.AsSpan(), default);
				store.TryGetEntry(0, out _);
				store.CopyMessage(0, buffer);
				store.CopyTrace(0, buffer);
			});
		}

		internal static void AssertNoAllocation(TestDelegateNoArgs action)
		{
			action();
			action();
			TestDelegate repeated = () =>
			{
				for (int i = 0; i < c_Iterations; i++)
					action();
			};

			Assert.That(repeated, Is.Not.AllocatingGCMemory());
		}

		internal delegate void TestDelegateNoArgs();
	}
}
