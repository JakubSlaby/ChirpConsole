using System;
using NUnit.Framework;

namespace WhiteSparrow.Shared.Logging.Console.Tests
{
	/// <summary>
	/// Installing around the start of a Play session, in Edit mode because <c>Application.isPlaying</c> is false there, as it may be in the
	/// earliest startup methods.
	/// </summary>
	public class ChirpConsoleSessionTests
	{
		[SetUp]
		public void SetUp() => ChirpConsole.Uninstall();

		[TearDown]
		public void TearDown() => ChirpConsole.Uninstall();

		[Test]
		public void InstallingAfterTheSessionHasStartedKeepsLinesFromThenOn()
		{
			ChirpConsole.BeginSession();
			ChirpConsole.Install();

			Assert.AreEqual(1, StoredAfterALog());
		}

		[Test]
		public void InstallingBeforeTheSessionKeepsLinesOnlyInIt()
		{
			ChirpConsole.Install();
			Assert.AreEqual(0, StoredAfterALog(), "before");

			ChirpConsole.BeginSession();
			Assert.AreEqual(1, StoredAfterALog(), "during");

			ChirpConsole.EndSession();
			Assert.AreEqual(0, StoredAfterALog(), "after");
		}

		/// <summary>How often a line logged now is stored.</summary>
		private static int StoredAfterALog()
		{
			string token = Guid.NewGuid().ToString("N");
			Chirp.Logger.Log(token);
			return Array.FindAll(ChirpConsole.Store.Messages(), message => message == token).Length;
		}
	}
}
