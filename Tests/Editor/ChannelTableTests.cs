using NUnit.Framework;
using UnityEngine;
using WhiteSparrow.Shared.Logging.Core;

namespace WhiteSparrow.Shared.Logging.Console.Tests
{
	public class ChannelTableTests
	{
		[Test]
		public void NoSourceAndTheDefaultLoggerAreTheDefaultChannel()
		{
			var channels = new ChannelTable();

			Assert.AreEqual(ChannelTable.c_Default, channels.GetOrAdd(null));
			Assert.AreEqual(ChannelTable.c_Default, channels.GetOrAdd(Chirp.Logger));
			Assert.IsNull(channels.GetName(ChannelTable.c_Default));
			Assert.AreEqual(1, channels.Count);
		}

		[Test]
		public void LoggersWithOneNameShareANumber()
		{
			var channels = new ChannelTable();
			var first = new ChirpLogger("Hits", Color.red);

			ushort number = channels.GetOrAdd(first);

			Assert.AreEqual(number, channels.GetOrAdd(new ChirpLogger("Hits", Color.blue)));
			Assert.AreEqual(number, channels.GetOrAdd(first));
			Assert.AreNotEqual(number, channels.GetOrAdd(new ChirpLogger("Combos")));
			Assert.AreEqual("Hits", channels.GetName(number));
			Assert.AreEqual(Color.red, channels.GetColor(number));
			Assert.AreSame(first, channels.GetLogger(number));
		}

		[Test]
		public void PastTheLimitChannelsShareOther()
		{
			var channels = new ChannelTable();
			for (int i = 1; i < ChannelTable.c_MaxChannels; i++)
				Assert.AreEqual(i, channels.GetOrAdd(new ChirpLogger("channel " + i)));
			Assert.IsFalse(channels.HasOther);

			Assert.AreEqual(ChannelTable.c_Other, channels.GetOrAdd(new ChirpLogger("one too many")));
			Assert.AreEqual(ChannelTable.c_Other, channels.GetOrAdd(new ChirpLogger("another")));
			Assert.AreEqual("Other", channels.GetName(ChannelTable.c_Other));
			Assert.IsTrue(channels.HasOther);
			Assert.AreEqual(1, channels.GetOrAdd(new ChirpLogger("channel 1")), "a known name is still found with the table full");
		}
	}
}
