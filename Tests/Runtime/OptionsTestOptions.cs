using System;

namespace WhiteSparrow.Shared.Logging.Console.Tests
{
	internal enum PanelTestMode
	{
		Off,
		Slow = 5,
		Fast = -1,
	}

	/// <summary>A row of each kind. It is in the console only while a test has registered it.</summary>
	[ConsoleOptions("Chirp Panel")]
	internal sealed class PanelTestOptions
	{
		internal int Pressed;
		internal int Healed;
		internal ConsoleTestTarget HealedTarget;
		internal int Reads;

		[ConsoleOption(Description = "Draws them.")]
		public bool Draw { get; set; }

		[ConsoleOption, ConsoleRange(0, 100)]
		public int Damage { get; set; } = 5;

		[ConsoleOption, ConsoleRange(0, 2)]
		public float Speed { get; set; } = 1;

		[ConsoleOption]
		public int Free { get; set; }

		[ConsoleOption]
		public string Title { get; set; } = "start";

		[ConsoleOption]
		public PanelTestMode Mode { get; set; }

		[ConsoleOption]
		public int Alive => 23;

		[ConsoleCommand]
		public void Press() => Pressed++;

		[ConsoleCommand]
		public void Heal(ConsoleTestTarget target, [ConsoleRange(0, 50)] int amount = 10)
		{
			HealedTarget = target;
			Healed += amount;
		}
	}

	/// <summary>A getter and a setter that throw.</summary>
	[ConsoleOptions("Chirp Broken")]
	internal sealed class BrokenTestOptions
	{
		internal int Gets;

		[ConsoleOption]
		public int Bad
		{
			get
			{
				Gets++;
				throw new InvalidOperationException("the getter broke");
			}
			set { }
		}

		[ConsoleOption]
		public int Good { get; set; } = 3;

		[ConsoleOption]
		public int Stubborn
		{
			get => 1;
			set => throw new NotSupportedException("the setter broke");
		}
	}

	/// <summary>Entries with hotkeys.</summary>
	[ConsoleOptions("Chirp Keys")]
	internal sealed class HotkeyTestOptions
	{
		internal int Fired;
		internal int Toggled;
		internal int Opened;

		private bool m_Flag;

		[ConsoleCommand(Hotkey = "Ctrl+F7")]
		public void Fire() => Fired++;

		[ConsoleOption(Hotkey = "Ctrl+Shift+F7")]
		public bool Flag
		{
			get => m_Flag;
			set
			{
				m_Flag = value;
				Toggled++;
			}
		}

		[ConsoleCommand(Hotkey = "F8")]
		public void OnOpeningKey() => Opened++;
	}

	/// <summary>Twenty entries, so that ten of these are two hundred.</summary>
	[ConsoleOptions("Chirp Many")]
	internal sealed class ManyTestOptions
	{
		[ConsoleOption]
		public bool Flag0 { get; set; }

		[ConsoleOption, ConsoleRange(0, 10)]
		public int Number0 { get; set; }

		[ConsoleOption]
		public string Text0 { get; set; } = "text";

		[ConsoleCommand]
		public void Press0(int times = 1) { }

		[ConsoleOption]
		public bool Flag1 { get; set; }

		[ConsoleOption, ConsoleRange(0, 10)]
		public int Number1 { get; set; }

		[ConsoleOption]
		public string Text1 { get; set; } = "text";

		[ConsoleCommand]
		public void Press1(int times = 1) { }

		[ConsoleOption]
		public bool Flag2 { get; set; }

		[ConsoleOption, ConsoleRange(0, 10)]
		public int Number2 { get; set; }

		[ConsoleOption]
		public string Text2 { get; set; } = "text";

		[ConsoleCommand]
		public void Press2(int times = 1) { }

		[ConsoleOption]
		public bool Flag3 { get; set; }

		[ConsoleOption, ConsoleRange(0, 10)]
		public int Number3 { get; set; }

		[ConsoleOption]
		public string Text3 { get; set; } = "text";

		[ConsoleCommand]
		public void Press3(int times = 1) { }

		[ConsoleOption]
		public bool Flag4 { get; set; }

		[ConsoleOption, ConsoleRange(0, 10)]
		public int Number4 { get; set; }

		[ConsoleOption]
		public string Text4 { get; set; } = "text";

		[ConsoleCommand]
		public void Press4(int times = 1) { }
	}
}
