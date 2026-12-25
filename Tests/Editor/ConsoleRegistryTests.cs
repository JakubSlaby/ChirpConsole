using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.TestTools.Constraints;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace WhiteSparrow.Shared.Logging.Console.Tests
{
	/// <summary>The registry, filled by the table the generator wrote for this assembly.</summary>
	public class ConsoleRegistryTests
	{
		[SetUp]
		public void SetUp()
		{
			ConsoleRegistry.Reset();
			AddTable();
			ConsoleTestMembers.Reset();
		}

		[TearDown]
		public void TearDown() => ConsoleRegistry.Reset();

		[Test]
		public void AStaticOptionIsReadAndSetByItsTypedName()
		{
			ConsoleEntry count = Find("chirp-tests.count");
			count.Set(ConsoleValue.From(7));
			Assert.AreEqual(7, ConsoleTestMembers.Count);
			Assert.AreEqual(7, count.Get().AsInt);

			Find("Chirp-Tests.SPEED").Set(ConsoleValue.From(0.5f));
			Assert.AreEqual(0.5f, ConsoleTestMembers.s_Speed);

			Find("chirp-tests.is-on").Set(ConsoleValue.From(true));
			Assert.IsTrue(ConsoleTestMembers.IsOn);

			Find("chirp-tests.text").Set(ConsoleValue.From("a b"));
			Assert.AreEqual("a b", ConsoleTestMembers.Text);

			ConsoleEntry mode = Find("chirp-tests.mode");
			mode.Set(ConsoleValue.FromEnum(-1));
			Assert.AreEqual(ConsoleTestMode.Fast, ConsoleTestMembers.Mode);
			Assert.AreEqual("Fast", mode.Value.ToText(mode.Get()));
			CollectionAssert.AreEquivalent(new[] { "Off", "Slow", "Fast" }, mode.Value.EnumNames);
		}

		[Test]
		public void AnEntryKnowsWhatWasWrittenOnTheMember()
		{
			ConsoleEntry count = Find("chirp-tests.count");
			Assert.AreEqual("Chirp Tests/Count", count.Path);
			Assert.AreEqual("Chirp Tests", count.Group);
			Assert.AreEqual("Count", count.Label);
			Assert.AreEqual("Counts.", count.Description);
			Assert.IsTrue(count.IsOption);
			Assert.IsNull(count.Target);
			Assert.IsTrue(count.Value.IsInRange(ConsoleValue.From(100)));
			Assert.IsFalse(count.Value.IsInRange(ConsoleValue.From(101)));

			ConsoleEntry speed = Find("chirp-tests.speed");
			Assert.IsTrue(speed.Value.IsInRange(ConsoleValue.From(0.1f)), "the limit itself, as a float");
			Assert.IsFalse(speed.Value.IsInRange(ConsoleValue.From(float.NaN)));

			Assert.AreEqual("Ctrl+F9", Find("chirp-tests.is-on").Hotkey);
		}

		[Test]
		public void AnOptionWithoutASetterCannotBeSet()
		{
			ConsoleEntry entry = Find("chirp-tests.fixed");
			Assert.IsFalse(entry.CanSet);
			Assert.AreEqual(23, entry.Get().AsInt);
			Assert.Throws<InvalidOperationException>(() => entry.Set(ConsoleValue.From(1)));
		}

		[Test]
		public void ACommandRunsWithItsArgumentsAndDefaults()
		{
			ConsoleEntry describe = Find("chirp-tests.describe");
			Assert.IsFalse(describe.IsOption);
			Assert.AreEqual("3 1.5 True x y Fast none", describe.Invoke(ConsoleValue.From(3)));

			var target = new GameObject("Target") { hideFlags = HideFlags.HideAndDontSave };
			try
			{
				string result = describe.Invoke(ConsoleValue.From(-1), ConsoleValue.From(2.25f), ConsoleValue.From(false), ConsoleValue.From("z"), ConsoleValue.FromEnum(5), ConsoleValue.From(target));
				Assert.AreEqual("-1 2.25 False z Slow Target", result);
			}
			finally
			{
				UnityEngine.Object.DestroyImmediate(target);
			}
		}

		[Test]
		public void ACommandGivesItsResultAsTextOrNull()
		{
			Assert.IsNull(Find("chirp-tests.reset").Invoke());
			Assert.AreEqual("0.25", Find("chirp-tests.half").Invoke(ConsoleValue.From(0.5f)));
		}

		[Test]
		public void WhatDoesNotFitIsRefused()
		{
			ConsoleEntry describe = Find("chirp-tests.describe");
			Assert.Throws<ArgumentException>(() => describe.Invoke(), "missing");
			Assert.Throws<ArgumentException>(() => describe.Invoke(ConsoleValue.From("3")), "of another kind");
			Assert.Throws<ArgumentException>(() => Find("chirp-tests.reset").Invoke(ConsoleValue.From(1)), "too many");
			Assert.Throws<ArgumentException>(() => Find("chirp-tests.count").Set(ConsoleValue.From(1f)));
			Assert.Throws<InvalidOperationException>(() => describe.Get());
			Assert.Throws<InvalidOperationException>(() => Find("chirp-tests.count").Invoke());
			Assert.Throws<NotSupportedException>(() => Find("chirp-tests.throw").Invoke());
		}

		[Test]
		public void AnObjectsEntriesComeAndGoWithIt()
		{
			var options = new ConsoleTestObjectOptions();
			int before = ConsoleRegistry.Count;
			int changes = 0;
			ConsoleRegistry.Changed += () => changes++;

			ConsoleRegistry.Register(options);
			Assert.AreEqual(before + 2, ConsoleRegistry.Count);
			Assert.AreEqual(1, changes);

			ConsoleEntry amount = Find("console-test-object.amount");
			Assert.AreSame(options, amount.Target);
			amount.Set(ConsoleValue.From(4));
			Assert.AreEqual("9", Find("console-test-object.add-to").Invoke(ConsoleValue.From(5)));
			Assert.AreEqual(9, options.Amount);

			ConsoleRegistry.Unregister(options);
			Assert.AreEqual(before, ConsoleRegistry.Count);
			Assert.AreEqual(2, changes);
			Assert.IsFalse(ConsoleRegistry.TryGet("console-test-object.amount", out _));

			ConsoleRegistry.Unregister(options);
			Assert.AreEqual(2, changes, "removing it again");
		}

		[Test]
		public void TwoObjectsOfAClassFitUnderTwoGroups()
		{
			var first = new ConsoleTestObjectOptions();
			var second = new ConsoleTestObjectOptions();
			ConsoleRegistry.Register(first, "Spawner/North");
			ConsoleRegistry.Register(second, "Spawner/South");

			Find("spawner.south.amount").Set(ConsoleValue.From(1));
			Assert.AreEqual(10, first.Amount);
			Assert.AreEqual(1, second.Amount);
			Assert.AreEqual("Spawner/South", Find("spawner.south.amount").Group);

			ConsoleRegistry.Unregister(first);
			Assert.IsTrue(ConsoleRegistry.TryGet("spawner.south.amount", out _));
			Assert.IsFalse(ConsoleRegistry.TryGet("spawner.north.amount", out _));
		}

		[Test]
		public void WhatCannotBeRegisteredThrowsAndAddsNothing()
		{
			ConsoleRegistry.CompleteTables();
			var options = new ConsoleTestObjectOptions();
			ConsoleRegistry.Register(options);
			int count = ConsoleRegistry.Count;

			Assert.Throws<ArgumentNullException>(() => ConsoleRegistry.Register(null));
			Assert.Throws<ArgumentException>(() => ConsoleRegistry.Register(new ConsoleTestObjectOptions(), " / "));
			StringAssert.Contains("already registered", Assert.Throws<InvalidOperationException>(() => ConsoleRegistry.Register(options, "Other")).Message);
			StringAssert.Contains("console-test-object.", Assert.Throws<InvalidOperationException>(() => ConsoleRegistry.Register(new ConsoleTestObjectOptions())).Message);
			StringAssert.Contains("[ConsoleOptions]", Assert.Throws<InvalidOperationException>(() => ConsoleRegistry.Register(new object())).Message);
			Assert.AreEqual(count, ConsoleRegistry.Count);
		}

		[Test]
		public void AClassWithNoEntriesCanBeRegistered()
		{
			ConsoleRegistry.CompleteTables();
			int count = ConsoleRegistry.Count;
			ConsoleRegistry.Register(new ConsoleTestEmptyOptions());
			Assert.AreEqual(count, ConsoleRegistry.Count);
		}

		[Test]
		public void AnObjectRegisteredBeforeItsTableGetsItsEntriesWithIt()
		{
			ConsoleRegistry.Reset();
			var options = new ConsoleTestObjectOptions();
			ConsoleRegistry.Register(options, "Early");
			var removed = new ConsoleTestObjectOptions();
			ConsoleRegistry.Register(removed);
			ConsoleRegistry.Unregister(removed);
			Assert.AreEqual(0, ConsoleRegistry.Count);

			AddTable();
			ConsoleRegistry.CompleteTables();

			Assert.AreSame(options, Find("early.amount").Target);
			Assert.IsFalse(ConsoleRegistry.TryGet("console-test-object.amount", out _));
			Assert.AreEqual(1, Names().Count(n => n == "early.amount"));
		}

		[Test]
		public void AnObjectWhoseTableNeverComesIsReported()
		{
			ConsoleRegistry.Reset();
			ConsoleRegistry.Register(new object());
			LogAssert.Expect(LogType.Error, new Regex(@"System\.Object cannot be registered"));
			ConsoleRegistry.CompleteTables();
		}

		[Test]
		public void RunningTheStartupMethodAgainChangesNothing()
		{
			List<string> before = Names();
			ConsoleRegistry.Changed += () => Assert.Fail("changed");
			AddTable();
			CollectionAssert.AreEqual(before, Names());
			CollectionAssert.AllItemsAreUnique(before);
		}

		[Test]
		public void AStaticNameAlreadyTakenKeepsTheFirstAndWarns()
		{
			ConsoleEntry first = Find("chirp-tests.reset");
			LogAssert.Expect(LogType.Warning, new Regex("'chirp-tests.reset' .* of Other .*Tests.Editor already"));

			Assert.IsTrue(ConsoleRegistry.BeginTable("Other"));
			ConsoleRegistry.Add(new ConsoleEntry("chirp tests/RESET", Array.Empty<ConsoleParameter>(), (object target, in ConsoleArguments arguments) => null));
			ConsoleRegistry.EndTable();

			Assert.AreSame(first, Find("chirp-tests.reset"));
		}

		[Test]
		public void ReadingAnOptionDoesNotAllocate()
		{
			var options = new ConsoleTestObjectOptions();
			ConsoleRegistry.Register(options);
			var entries = new[] { Find("chirp-tests.count"), Find("chirp-tests.speed"), Find("chirp-tests.is-on"), Find("chirp-tests.mode"), Find("console-test-object.amount") };
			float sum = 0;
			TestDelegate read = () =>
			{
				sum += entries[0].Get().AsInt + entries[1].Get().AsFloat + (entries[2].Get().AsBool ? 1 : 0) + entries[3].Get().AsEnum + entries[4].Get().AsInt;
			};
			read();
			Assert.That(read, Is.Not.AllocatingGCMemory());
		}

		[Test]
		public void SettingAnOptionDoesNotAllocate()
		{
			ConsoleEntry count = Find("chirp-tests.count");
			TestDelegate set = () => count.Set(ConsoleValue.From(3));
			set();
			Assert.That(set, Is.Not.AllocatingGCMemory());
		}

		// What Unity calls at startup, in Play mode only.
		private static void AddTable() => ConsoleTable_WhiteSparrow_Logging_Console_Tests_Editor.Register();

		private static ConsoleEntry Find(string name)
		{
			Assert.IsTrue(ConsoleRegistry.TryGet(name, out ConsoleEntry entry), name);
			return entry;
		}

		private static List<string> Names()
		{
			var entries = new List<ConsoleEntry>();
			ConsoleRegistry.GetEntries(entries);
			Assert.AreEqual(ConsoleRegistry.Count, entries.Count);
			return entries.Select(e => e.TypedName).ToList();
		}
	}
}
