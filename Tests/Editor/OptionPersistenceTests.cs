using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace WhiteSparrow.Shared.Logging.Console.Tests
{
	/// <summary>What happens to a stored option, moment by moment. A session is started and ended here by hand, as Unity and Play mode do.</summary>
	public class OptionPersistenceTests
	{
		private const string c_Number = "chirp.console/chirp-stored.number";
		private const string c_Real = "chirp.console/chirp-stored.real";
		private const string c_Flag = "chirp.console/chirp-stored.flag";
		private const string c_Text = "chirp.console/chirp-stored.text";
		private const string c_Mode = "chirp.console/chirp-stored.mode";
		private const string c_Late = "chirp.console/chirp-stored.late";

		private MemoryOptionStorage m_Storage;

		[SetUp]
		public void SetUp()
		{
			ConsoleRegistry.Reset();
			ConsoleTable_WhiteSparrow_Logging_Console_Tests_Editor.Register();
			ConsoleRegistry.CompleteTables();
			m_Storage = new MemoryOptionStorage();
			ConsoleStorage.Register(StoredTestOptions.c_Storage, m_Storage);
			StoredTestMembers.SetBack = 1;
			StoredTestMembers.Kept = 1;
		}

		[TearDown]
		public void TearDown()
		{
			ConsoleStorage.Unregister(StoredTestOptions.c_Storage);
			ConsoleRegistry.Reset();
		}

		private void StoreEveryKind()
		{
			m_Storage.Values[c_Number] = ConsoleValue.From(42);
			m_Storage.Values[c_Real] = ConsoleValue.From(2.5f);
			m_Storage.Values[c_Flag] = ConsoleValue.From(true);
			m_Storage.Values[c_Text] = ConsoleValue.From("stored");
			m_Storage.Values[c_Mode] = ConsoleValue.From("VerySlow");
		}

		private static void AssertStored(StoredTestOptions options)
		{
			Assert.AreEqual(42, options.Number);
			Assert.AreEqual(2.5f, options.Real);
			Assert.IsTrue(options.Flag);
			Assert.AreEqual("stored", options.Text);
			Assert.AreEqual(StoredTestMode.VerySlow, options.Mode);
		}

		private static void AssertDefaults(StoredTestOptions options)
		{
			Assert.AreEqual(5, options.Number);
			Assert.AreEqual(0.5f, options.Real);
			Assert.IsFalse(options.Flag);
			Assert.AreEqual("start", options.Text);
			Assert.AreEqual(StoredTestMode.Fast, options.Mode);
		}

		private static ConsoleEntry Entry(string name)
		{
			Assert.IsTrue(ConsoleRegistry.TryGet(name, out ConsoleEntry entry), name);
			return entry;
		}

		private static StoredTestOptions Registered()
		{
			var options = new StoredTestOptions();
			ConsoleRegistry.Register(options);
			return options;
		}

		private static void ResetAll()
		{
			foreach (string name in new[] { "number", "real", "flag", "text", "mode" })
				Assert.AreEqual(CommandStatus.Done, CommandRunner.Reset(Entry("chirp-stored." + name)).Status, name);
		}

		[Test]
		public void AStoredValueIsAppliedOnRegistrationAndTheValueBeforeItIsTheDefault()
		{
			OptionPersistence.StartSession();
			StoreEveryKind();

			StoredTestOptions options = Registered();
			AssertStored(options);

			ResetAll();
			AssertDefaults(options);
			Assert.IsEmpty(m_Storage.Values, "a reset deletes what is stored");
		}

		[Test]
		public void AnObjectRegisteredBeforeTheSessionStartsGetsItsValuesThen()
		{
			StoreEveryKind();
			StoredTestOptions options = Registered();
			AssertDefaults(options);

			OptionPersistence.StartSession();

			AssertStored(options);
		}

		[Test]
		public void AnObjectRegisteredBeforeItsTableGetsItsValuesWithIt()
		{
			ConsoleRegistry.Reset();
			OptionPersistence.StartSession();
			StoreEveryKind();
			StoredTestOptions options = Registered();
			AssertDefaults(options);

			ConsoleTable_WhiteSparrow_Logging_Console_Tests_Editor.Register();

			AssertStored(options);
		}

		[Test]
		public void AnOptionForAfterTheSceneLoadWaitsForItAtStartupOnly()
		{
			m_Storage.Values[c_Late] = ConsoleValue.From(9);
			OptionPersistence.StartSession();
			StoredTestOptions first = Registered();
			Assert.AreEqual(1, first.Late);

			// What a scene's Awake may do, which is then the default.
			first.Late = 2;
			OptionPersistence.OnSceneLoaded();
			Assert.AreEqual(9, first.Late);
			CommandRunner.Reset(Entry("chirp-stored.late"));
			Assert.AreEqual(2, first.Late);

			ConsoleRegistry.Unregister(first);
			m_Storage.Values[c_Late] = ConsoleValue.From(9);
			Assert.AreEqual(9, Registered().Late, "after the scene, on registration like any other");
		}

		[Test]
		public void AStorageRegisteredLaterAppliesItsValuesThen()
		{
			ConsoleStorage.Unregister(StoredTestOptions.c_Storage);
			OptionPersistence.StartSession();
			StoredTestOptions options = Registered();
			AssertDefaults(options);

			StoreEveryKind();
			ConsoleStorage.Register(StoredTestOptions.c_Storage, m_Storage);
			AssertStored(options);

			options.Number = 7;
			ConsoleStorage.Register(StoredTestOptions.c_Storage, m_Storage);
			Assert.AreEqual(7, options.Number, "the same storage again changes nothing");

			ResetAll();
			AssertDefaults(options);
		}

		[Test]
		public void AChangeInTheConsoleIsWritten()
		{
			OptionPersistence.StartSession();
			Registered();

			CommandRunner.Run(Entry("chirp-stored.number"), ConsoleValue.From(8));
			CommandRunner.Run("chirp-stored.real 1.25");
			CommandRunner.Run("chirp-stored.flag true");
			CommandRunner.Run("chirp-stored.text written");
			CommandRunner.Run("chirp-stored.mode veryslow");

			Assert.AreEqual(8, m_Storage.Values[c_Number].AsInt);
			Assert.AreEqual(1.25f, m_Storage.Values[c_Real].AsFloat);
			Assert.IsTrue(m_Storage.Values[c_Flag].AsBool);
			Assert.AreEqual("written", m_Storage.Values[c_Text].AsString);
			Assert.AreEqual("VerySlow", m_Storage.Values[c_Mode].AsString, "an enum by its name");
			Assert.AreEqual(5, m_Storage.Writes);
			Assert.AreEqual(0, m_Storage.Flushes, "not with every change");

			CommandRunner.Run("chirp-stored.number");
			CommandRunner.Run("chirp-stored.number 500");
			CommandRunner.Preview(Entry("chirp-stored.number"), ConsoleValue.From(9));
			CommandRunner.Run("chirp-stored.unstored 4");
			Assert.AreEqual(5, m_Storage.Writes, "a read, a refused value, a step of a drag and an option with no storage write nothing");

			OptionPersistence.Flush();
			OptionPersistence.Flush();
			Assert.AreEqual(1, m_Storage.Flushes, "once, and only with something written");
		}

		[Test]
		public void AChangeByGameCodeIsWrittenOnlyWithSave()
		{
			OptionPersistence.StartSession();
			StoredTestOptions options = Registered();

			options.Number = 61;
			options.Mode = StoredTestMode.VerySlow;
			Assert.AreEqual(0, m_Storage.Writes);

			Assert.IsTrue(ConsoleRegistry.Save("chirp-stored.number"));
			Assert.IsTrue(ConsoleRegistry.Save("chirp-stored.mode"));
			Assert.AreEqual(61, m_Storage.Values[c_Number].AsInt);
			Assert.AreEqual("VerySlow", m_Storage.Values[c_Mode].AsString);
			Assert.IsFalse(ConsoleRegistry.Save("chirp-stored.unstored"));
			Assert.IsFalse(ConsoleRegistry.Save("chirp-stored.nothing"));
		}

		[Test]
		public void AnOptionWithNoStorageCannotBeReset()
		{
			OptionPersistence.StartSession();
			Registered();

			Assert.AreEqual(CommandStatus.Failed, CommandRunner.Reset(Entry("chirp-stored.unstored")).Status);
		}

		[Test]
		public void AStoredValueThatDoesNotFitIsIgnoredWithOneWarningEach()
		{
			m_Storage.Values[c_Number] = ConsoleValue.From(500);
			m_Storage.Values[c_Real] = ConsoleValue.From("a text");
			m_Storage.Values[c_Flag] = ConsoleValue.From(1);
			m_Storage.Values[c_Text] = ConsoleValue.From(3);
			m_Storage.Values[c_Mode] = ConsoleValue.From("Gone");
			// In the order of the entries, which the generator sorts by path.
			foreach (string name in new[] { "flag", "mode", "number", "real", "text" })
				LogAssert.Expect(LogType.Warning, new Regex($"'chirp-stored.{name}'"));

			OptionPersistence.StartSession();
			StoredTestOptions options = Registered();
			AssertDefaults(options);

			// Applied again, and no second warning.
			ConsoleRegistry.Unregister(options);
			AssertDefaults(Registered());
			LogAssert.NoUnexpectedReceived();
		}

		[Test]
		public void AThrowingStorageIsLoggedOnceAndTheOptionsGoOnWorking()
		{
			m_Storage.Throws = true;
			LogAssert.Expect(LogType.Exception, new Regex("thrown on purpose"));

			OptionPersistence.StartSession();
			StoredTestOptions options = Registered();
			AssertDefaults(options);
			Assert.AreEqual(CommandStatus.Done, CommandRunner.Run("chirp-stored.number 8").Status);
			Assert.AreEqual(8, options.Number);
			Assert.AreEqual(CommandStatus.Done, CommandRunner.Reset(Entry("chirp-stored.number")).Status);
			Assert.AreEqual(5, options.Number);
			OptionPersistence.Flush();
			LogAssert.NoUnexpectedReceived();
		}

		[Test]
		public void TheNextSessionAppliesTheStoredValueAgainAndKeepsTheDefault()
		{
			m_Storage.Values["chirp.console/chirp-stored-static.set-back"] = ConsoleValue.From(5);
			m_Storage.Values["chirp.console/chirp-stored-static.kept"] = ConsoleValue.From(5);
			OptionPersistence.StartSession();
			Assert.AreEqual(5, StoredTestMembers.SetBack);
			Assert.AreEqual(5, StoredTestMembers.Kept);

			// Play mode ends. With domain reload off the entries stay, one member is set back and the other still holds the stored value.
			OptionPersistence.EndSession();
			StoredTestMembers.SetBack = 1;

			OptionPersistence.StartSession();
			Assert.AreEqual(5, StoredTestMembers.SetBack);
			Assert.AreEqual(5, StoredTestMembers.Kept);

			CommandRunner.Reset(Entry("chirp-stored-static.set-back"));
			CommandRunner.Reset(Entry("chirp-stored-static.kept"));
			Assert.AreEqual(1, StoredTestMembers.SetBack);
			Assert.AreEqual(1, StoredTestMembers.Kept);
		}

		[Test]
		public void AnObjectRegisteredAgainKeepsItsFirstDefault()
		{
			OptionPersistence.StartSession();
			StoredTestOptions options = Registered();
			CommandRunner.Run("chirp-stored.number 8");
			ConsoleRegistry.Unregister(options);

			ConsoleRegistry.Register(options);
			Assert.AreEqual(8, options.Number);
			CommandRunner.Reset(Entry("chirp-stored.number"));

			Assert.AreEqual(5, options.Number);
		}
	}
}
