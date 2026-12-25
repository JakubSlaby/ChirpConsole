using System;
using System.Collections;
using System.Text;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace WhiteSparrow.Shared.Logging.Console.Tests
{
	/// <summary>
	/// What the row design rests on: giving a label new text every frame costs no managed memory, layout, glyphs and rendering included. Measured
	/// against the same panel left alone.
	/// </summary>
	/// <remarks>
	/// The warm-up shows every text on every label several times. Until then the UI renderer still allocates now and then: its mesh allocator keeps
	/// 72-byte records of free ranges, and makes more of them until it has met the longest texts.
	/// The still panel is measured last, because a pause moves the renderer to another of its buffers, which then grows once as well.
	/// </remarks>
	public class TextAllocationPlayTests
	{
		private const int c_Labels = 50;
		private const int c_WarmUpFrames = 300;
		private const int c_Frames = 120;
		private const int c_Texts = 100;

		private GameObject m_Object;
		private PanelSettings m_Settings;
		private Label[] m_Labels;
		private byte[][] m_Utf8;
		private char[][] m_Utf16;
		private FrameAllocations m_Allocations;

		[UnitySetUp]
		public IEnumerator SetUp()
		{
			m_Settings = Object.Instantiate(Resources.Load<PanelSettings>("ChirpConsole/ChirpConsolePanel"));
			m_Object = new GameObject("TextAllocation");
			m_Object.SetActive(false);
			UIDocument document = m_Object.AddComponent<UIDocument>();
			document.panelSettings = m_Settings;
			m_Object.SetActive(true);

			m_Labels = new Label[c_Labels];
			for (int i = 0; i < c_Labels; i++)
			{
				var label = new Label { enableRichText = false };
				label.style.position = Position.Absolute;
				label.style.top = i * 16;
				label.style.height = 16;
				label.style.width = 600;
				label.style.fontSize = 11;
				label.style.whiteSpace = WhiteSpace.NoWrap;
				label.style.overflow = Overflow.Hidden;
				label.EnsureTextCapacity(512);
				document.rootVisualElement.Add(label);
				m_Labels[i] = label;
			}

			m_Utf8 = new byte[c_Texts][];
			m_Utf16 = new char[c_Texts][];
			for (int i = 0; i < c_Texts; i++)
			{
				string text = $"Sword landed on Grunt ({i}) żółć {i * 7919 % 1000}" + new string('x', i % 40);
				m_Utf8[i] = Encoding.UTF8.GetBytes(text);
				m_Utf16[i] = text.ToCharArray();
			}

			m_Allocations = new FrameAllocations();
			yield return null;
		}

		[TearDown]
		public void TearDown()
		{
			m_Allocations.Dispose();
			Object.Destroy(m_Object);
			Object.Destroy(m_Settings);
		}

		[UnityTest]
		public IEnumerator Utf8TextAllocatesNothing() => Compare("SetTextUtf8", SetUtf8);

		[UnityTest]
		public IEnumerator CharacterTextAllocatesNothing() => Compare("SetText(ReadOnlySpan<char>)", SetUtf16);

		[UnityTest]
		public IEnumerator NumberTextAllocatesNothing() => Compare("SetText(int)", SetNumber);

		[UnityTest]
		public IEnumerator TheCounterSeesAnAllocation()
		{
			byte[] kept = null;
			m_Allocations.OnFrame = null;
			yield return m_Allocations.Measure(c_Frames);
			int idle = m_Allocations.Count;

			m_Allocations.OnFrame = _ => kept = new byte[16];
			yield return m_Allocations.Measure(c_Frames);

			Assert.IsNotNull(kept);
			Assert.AreEqual(idle + c_Frames, m_Allocations.Count);
		}

		private void SetUtf8(int frame)
		{
			for (int i = 0; i < c_Labels; i++)
				m_Labels[i].SetTextUtf8(m_Utf8[(frame * 7 + i) % c_Texts]);
		}

		private void SetUtf16(int frame)
		{
			for (int i = 0; i < c_Labels; i++)
				m_Labels[i].SetText(m_Utf16[(frame * 7 + i) % c_Texts].AsSpan());
		}

		private void SetNumber(int frame)
		{
			for (int i = 0; i < c_Labels; i++)
				m_Labels[i].SetText((frame * 7 + i) % c_Texts * 13);
		}

		private IEnumerator Compare(string call, Action<int> set)
		{
			m_Allocations.OnFrame = set;
			yield return m_Allocations.Measure(c_WarmUpFrames);
			yield return m_Allocations.Measure(c_Frames);
			int changing = m_Allocations.Count;

			m_Allocations.OnFrame = null;
			yield return m_Allocations.Measure(c_Frames);
			int idle = m_Allocations.Count;

			TestContext.WriteLine($"{call}: {changing} allocations in {c_Frames} frames of {c_Labels} labels, {idle} in the same panel left alone.");
			Assert.AreEqual(idle, changing, call);
		}
	}
}
