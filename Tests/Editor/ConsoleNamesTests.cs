using NUnit.Framework;

namespace WhiteSparrow.Shared.Logging.Console.Tests
{
	public class ConsoleNamesTests
	{
		[TestCase("DrawCasts", "Draw Casts")]
		[TestCase("drawCasts", "Draw Casts")]
		[TestCase("m_drawCasts", "Draw Casts")]
		[TestCase("s_DrawCasts", "Draw Casts")]
		[TestCase("Draw_casts_", "Draw casts")]
		[TestCase("NPCSpawner", "NPC Spawner")]
		[TestCase("ShowFPS", "Show FPS")]
		[TestCase("HP", "HP")]
		[TestCase("X", "X")]
		[TestCase("Vector2", "Vector2")]
		[TestCase("Grunt3Kill", "Grunt3 Kill")]
		[TestCase("2DMode", "2D Mode")]
		[TestCase("Use2DPhysics", "Use2D Physics")]
		[TestCase("_", "_")]
		public void AMembersNameBecomesWords(string name, string expected) => Assert.AreEqual(expected, ConsoleNames.ToWords(name));

		[TestCase("HitOptions", "Hit")]
		[TestCase("NPCSpawnerCommands", "NPC Spawner")]
		[TestCase("Options", "Options")]
		[TestCase("Spawner", "Spawner")]
		public void AClassesNameBecomesAGroup(string name, string expected) => Assert.AreEqual(expected, ConsoleNames.ToGroup(name));

		[TestCase("Hits/Draw Casts", "hits.draw-casts")]
		[TestCase("Game/NPC Spawner/Level 10", "game.npc-spawner.level-10")]
		[TestCase(" Hits / Draw   Casts! ", "hits.draw-casts")]
		[TestCase("/Hits//Don't_stop/", "hits.don-t-stop")]
		[TestCase("Quit", "quit")]
		[TestCase("Żółw/Ślad", "żółw.ślad")]
		[TestCase("?/!", "")]
		public void APathBecomesATypedName(string path, string expected) => Assert.AreEqual(expected, ConsoleNames.ToTypedName(path));

		[TestCase(" Hits // Draw Casts /", "Hits/Draw Casts")]
		[TestCase("Quit", "Quit")]
		[TestCase("?/!", null)]
		[TestCase("", null)]
		[TestCase(null, null)]
		public void APathIsTidied(string path, string expected) => Assert.AreEqual(expected, ConsoleNames.NormalizePath(path));

		[TestCase("A/B/C", "A/B", "C")]
		[TestCase("C", "", "C")]
		public void APathIsAGroupAndALabel(string path, string group, string label)
		{
			Assert.AreEqual(group, ConsoleNames.GroupOf(path));
			Assert.AreEqual(label, ConsoleNames.LabelOf(path));
		}
	}
}
