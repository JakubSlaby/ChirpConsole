using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using NUnit.Framework;
using PackageInfo = UnityEditor.PackageManager.PackageInfo;

namespace WhiteSparrow.Shared.Logging.Console.Tests
{
	/// <summary>The committed generator is the one its sources describe.</summary>
	public class GeneratorDllTests
	{
		[Test]
		public void TheDllWasBuiltFromTheSourcesBesideIt()
		{
			string root = PackageInfo.FindForAssembly(typeof(ConsoleRegistry).Assembly).resolvedPath;
			string dll = Path.Combine(root, "Runtime/Commands/Generator/WhiteSparrow.Logging.Console.Generator.dll");

			// Unity does not load the DLL as an assembly, so the version build.sh gave it is looked up in its bytes.
			Match stamp = Regex.Match(Encoding.ASCII.GetString(File.ReadAllBytes(dll)), @"\+src\.([0-9a-f]{64})");
			Assert.IsTrue(stamp.Success, "The DLL has no source hash. Build it with Generator~/build.sh.");
			Assert.AreEqual(HashOfSources(Path.Combine(root, "Generator~")), stamp.Groups[1].Value, "The generator's sources have changed. Run Generator~/build.sh and commit the DLL.");
		}

		/// <summary>The same as in build.sh: the contents in the order of the paths, without carriage returns.</summary>
		private static string HashOfSources(string folder)
		{
			var files = Directory
				.GetFiles(Path.Combine(folder, "Generator"), "*", SearchOption.AllDirectories)
				.Select(f => f.Substring(folder.Length + 1).Replace('\\', '/'))
				.Where(f => (f.EndsWith(".cs") || f.EndsWith(".csproj")) && !f.Contains("/bin/") && !f.Contains("/obj/"))
				.Append("../Runtime/Commands/ConsoleNames.cs")
				.OrderBy(f => f, StringComparer.Ordinal);

			using SHA256 sha = SHA256.Create();
			byte[] contents = files.SelectMany(f => File.ReadAllBytes(Path.Combine(folder, f))).Where(b => b != '\r').ToArray();
			return string.Concat(sha.ComputeHash(contents).Select(b => b.ToString("x2")));
		}
	}
}
