using NUnit.Framework;
using UnityEngine;

namespace WhiteSparrow.Shared.Logging.Console.Tests
{
	/// <summary>The built-in storage, under keys no option has. It runs on the PlayerPrefs of whoever runs the tests, so it leaves nothing.</summary>
	public class PlayerPrefsOptionStorageTests
	{
		private const string c_Key = "chirp.console/test-only.value";

		private readonly PlayerPrefsOptionStorage m_Storage = new PlayerPrefsOptionStorage();

		[SetUp]
		[TearDown]
		public void DeleteTheKey()
		{
			PlayerPrefs.DeleteKey(c_Key);
			PlayerPrefs.Save();
		}

		[Test]
		public void EveryKindComesBack()
		{
			foreach (ConsoleValue value in new[]
			{
				ConsoleValue.From(int.MinValue),
				ConsoleValue.From(int.MaxValue),
				ConsoleValue.From(-1.5f),
				ConsoleValue.From(true),
				ConsoleValue.From(false),
				ConsoleValue.From(""),
				ConsoleValue.From("0"),
				ConsoleValue.From("VerySlow żółć"),
			})
			{
				m_Storage.Write(c_Key, value);
				m_Storage.Flush();

				Assert.IsTrue(m_Storage.TryRead(c_Key, value.Kind, out ConsoleValue read), value.ToString());
				Assert.AreEqual(value, read);
				m_Storage.Delete(c_Key);
				Assert.IsFalse(m_Storage.TryRead(c_Key, value.Kind, out _), "deleted");
			}
		}

		[Test]
		public void AValueOfAnotherKindComesBackAsNoneOfTheOneAsked()
		{
			AssertNotRead(ConsoleValue.From("text"), ConsoleValueKind.Int, ConsoleValueKind.Float, ConsoleValueKind.Bool);
			AssertNotRead(ConsoleValue.From(2), ConsoleValueKind.Float, ConsoleValueKind.String, ConsoleValueKind.Bool);
			AssertNotRead(ConsoleValue.From(2.5f), ConsoleValueKind.Int, ConsoleValueKind.String, ConsoleValueKind.Bool);
		}

		private void AssertNotRead(ConsoleValue written, params ConsoleValueKind[] kinds)
		{
			m_Storage.Delete(c_Key);
			m_Storage.Write(c_Key, written);
			foreach (ConsoleValueKind kind in kinds)
			{
				Assert.IsTrue(m_Storage.TryRead(c_Key, kind, out ConsoleValue read), "something is there");
				Assert.AreNotEqual(kind, read.Kind, $"{written} read as {kind}");
			}
		}
	}
}
