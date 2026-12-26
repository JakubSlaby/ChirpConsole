using System;
using Unity.Collections;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.UIElements;

namespace WhiteSparrow.Shared.Logging.Console
{
	/// <summary>
	/// A ring of samples as bars, the newest at the right, drawn as one mesh: a bar per sample and at most one per unit of width. The height of the
	/// graph is one of a few levels, so that it does not move with every sample.
	/// </summary>
	/// <remarks>The mesh has the same size whatever the ring holds, so the renderer's buffers do not grow with it.</remarks>
	internal sealed class GraphElement : VisualElement
	{
		public const int c_MaxBars = 512;

		[NoAutoStaticsCleanup]
		private static readonly Color32 s_Good = new Color32(88, 190, 104, 255);
		[NoAutoStaticsCleanup]
		private static readonly Color32 s_Middle = new Color32(222, 186, 66, 255);
		[NoAutoStaticsCleanup]
		private static readonly Color32 s_Poor = new Color32(222, 84, 74, 255);
		[NoAutoStaticsCleanup]
		private static readonly Color32 s_Plain = new Color32(94, 150, 214, 255);
		[NoAutoStaticsCleanup]
		private static readonly Color32 s_Guide = new Color32(230, 233, 238, 110);

		// Seconds, from 120 frames a second down to one.
		[NoAutoStaticsCleanup]
		private static readonly float[] s_TimeLevels = { 1f / 120, 1f / 60, 1f / 30, 1f / 15, 1f / 8, 1f / 4, 1f / 2, 1 };

		// Bytes, from 16 MB up to 32 GB.
		[NoAutoStaticsCleanup]
		private static readonly float[] s_ByteLevels = MakeByteLevels();

		private readonly SampleRing m_Ring;
		private readonly bool m_IsFrameTime;
		private readonly float[] m_Levels;
		private int m_Level;

		/// <param name="ring">What it draws.</param>
		/// <param name="isFrameTime">Whether the samples are frame times in seconds, coloured by the thresholds; otherwise they are bytes.</param>
		public GraphElement(SampleRing ring, bool isFrameTime)
		{
			m_Ring = ring;
			m_IsFrameTime = isFrameTime;
			m_Levels = isFrameTime ? s_TimeLevels : s_ByteLevels;
			AddToClassList("chirp-graph");
			pickingMode = PickingMode.Ignore;
			generateVisualContent = Draw;
		}

		/// <summary>The sample that reaches the top, as last drawn.</summary>
		internal float Top => m_Levels[m_Level];

		/// <summary>The bars of the last mesh. For tests.</summary>
		internal int Bars { get; private set; }

		/// <summary>
		/// The level for a graph whose largest sample is <paramref name="max"/>: up at once, and down only when that sample is well under the level
		/// below, so that one near a level does not move the graph back and forth.
		/// </summary>
		public static int NextLevel(float[] levels, int current, float max)
		{
			int wanted = 0;
			while (wanted < levels.Length - 1 && levels[wanted] < max)
				wanted++;

			if (wanted >= current)
				return wanted;

			return max < levels[current - 1] * 0.9f ? wanted : current;
		}

		private static float[] MakeByteLevels()
		{
			var levels = new float[12];
			for (int i = 0; i < levels.Length; i++)
				levels[i] = (16L << 20) * (float)(1 << i);
			return levels;
		}

		private void Draw(MeshGenerationContext context)
		{
			Rect area = contentRect;
			if (!(area.width >= 1) || !(area.height >= 1))
				return;

			int bars = Math.Min(c_MaxBars, (int)area.width);
			Bars = bars;
			m_Level = NextLevel(m_Levels, m_Level, m_Ring.MaxOfNewest(bars));
			float top = m_Levels[m_Level];
			// As whole frames a second, so that a steady 60 that is a little late is still 60.
			float good = 1 / (ConsoleSettings.GreenFps - 0.5f);
			float poor = 1 / (ConsoleSettings.RedFps - 0.5f);

			// One more than the bars, for the guide line.
			context.AllocateTempMesh((bars + 1) * 4, (bars + 1) * 6, out NativeSlice<Vertex> vertices, out NativeSlice<ushort> indices);
			float width = area.width / bars;
			for (int i = 0; i < bars; i++)
			{
				int age = bars - 1 - i;
				float sample = age < m_Ring.Count ? m_Ring.FromNewest(age) : 0;
				float height = Mathf.Clamp01(sample / top) * area.height;
				Color32 color = !m_IsFrameTime ? s_Plain : sample <= good ? s_Good : sample <= poor ? s_Middle : s_Poor;
				Quad(vertices, indices, i, area.x + i * width, area.yMax - height, width, height, color);
			}

			if (m_IsFrameTime && good <= top)
				Quad(vertices, indices, bars, area.x, area.yMax - good / top * area.height, area.width, 1, s_Guide);
			else
				Quad(vertices, indices, bars, area.x, area.yMax, 0, 0, s_Guide);
			context.DrawMesh(vertices, indices, null);
		}

		private static void Quad(
			NativeSlice<Vertex> vertices,
			NativeSlice<ushort> indices,
			int number,
			float x,
			float y,
			float width,
			float height,
			Color32 color
		)
		{
			int first = number * 4;
			vertices[first] = new Vertex { position = new Vector3(x, y + height, Vertex.nearZ), tint = color };
			vertices[first + 1] = new Vertex { position = new Vector3(x, y, Vertex.nearZ), tint = color };
			vertices[first + 2] = new Vertex { position = new Vector3(x + width, y, Vertex.nearZ), tint = color };
			vertices[first + 3] = new Vertex { position = new Vector3(x + width, y + height, Vertex.nearZ), tint = color };

			int index = number * 6;
			indices[index] = (ushort)first;
			indices[index + 1] = (ushort)(first + 1);
			indices[index + 2] = (ushort)(first + 2);
			indices[index + 3] = (ushort)(first + 2);
			indices[index + 4] = (ushort)(first + 3);
			indices[index + 5] = (ushort)first;
		}
	}
}
