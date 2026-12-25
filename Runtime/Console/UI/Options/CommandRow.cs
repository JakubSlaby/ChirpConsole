using System;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace WhiteSparrow.Shared.Logging.Console
{
	/// <summary>One command: a field for each parameter, filled with its default, and <i>Run</i>. The values stay for the session.</summary>
	internal sealed class CommandRow : EntryRow
	{
		private readonly ValueField[] m_Fields;
		private readonly Button m_Run;

		public CommandRow(OptionsTab tab, ConsoleEntry entry)
			: base(tab, entry)
		{
			m_Fields = new ValueField[entry.Parameters.Count];
			for (int i = 0; i < m_Fields.Length; i++)
			{
				ConsoleParameter parameter = entry.Parameters[i];
				var argument = new VisualElement();
				argument.AddToClassList("chirp-option__argument");
				var label = new Label(parameter.Name) { enableRichText = false, pickingMode = PickingMode.Ignore };
				label.AddToClassList("chirp-option__parameter");
				argument.Add(label);

				var field = new ValueField(parameter, OptionRow.Initial(parameter), false);
				field.PickRequested += () => Pick(field, parameter, false);
				m_Fields[i] = field;
				argument.Add(field);
				Controls.Add(argument);
			}

			m_Run = new Button(Run) { text = "Run", focusable = false };
			m_Run.AddToClassList("chirp-console__button");
			m_Run.AddToClassList("chirp-option__run");
			Controls.Add(m_Run);
		}

		/// <summary>The fields, one for each parameter. For tests.</summary>
		internal ValueField[] Fields => m_Fields;

		/// <summary>Runs the command with what is in the fields. A scene object that is needed and not picked is asked for first.</summary>
		public void Run()
		{
			// First, so that no object is asked for while something else is wrong.
			foreach (ValueField field in m_Fields)
			{
				if (field.Problem != null)
				{
					ShowResult(field.Problem, true);
					return;
				}
			}

			var values = new ConsoleValue[m_Fields.Length];
			for (int i = 0; i < m_Fields.Length; i++)
			{
				ConsoleParameter parameter = Entry.Parameters[i];
				ValueField field = m_Fields[i];
				if (parameter.Kind == ConsoleValueKind.Object && field.Value.AsObject == null)
				{
					// Destroyed or never picked.
					field.Show(ConsoleValue.From((Object)null));
					if (!parameter.IsOptional)
					{
						Pick(field, parameter, true);
						return;
					}
				}

				values[i] = field.Value;
			}

			ShowResult(ChirpConsole.Run(Entry, values));
		}

		public override void Read(float time)
		{
			base.Read(time);
			for (int i = 0; i < m_Fields.Length; i++)
			{
				ValueField field = m_Fields[i];
				if (Entry.Parameters[i].Kind != ConsoleValueKind.Object)
					continue;

				// A destroyed object is equal to null, but its field still has its name.
				Object target = field.Value.AsObject;
				if (!ReferenceEquals(target, null) && target == null)
					field.Show(ConsoleValue.From((Object)null));
			}
		}

		private void Pick(ValueField field, ConsoleParameter parameter, bool thenRun) =>
			Tab.Picker.Open(
				parameter,
				found =>
				{
					field.Choose(found.Target);
					// Unless the object the command acts on was unregistered meanwhile.
					if (thenRun && ConsoleRegistry.TryGet(Entry.TypedName, out ConsoleEntry current) && current == Entry)
						Run();
				},
				Tab
			);
	}
}
