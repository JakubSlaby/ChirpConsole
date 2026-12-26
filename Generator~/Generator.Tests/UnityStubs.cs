namespace WhiteSparrow.Shared.Logging.Console.Generator.Tests
{
	/// <summary>As much of Unity as the package's Commands assembly and a generated table need, as source.</summary>
	internal static class UnityStubs
	{
		public const string c_Source =
			@"
using System;

namespace UnityEngine
{
	public class Object { public string name; }
	public class GameObject : Object { }
	public class Component : Object { }
	public class Transform : Component { }
	public class Behaviour : Component { }
	public class MonoBehaviour : Behaviour { }
	public struct Vector3 { }

	public static class Debug
	{
		public static void LogWarning(object message) { }
		public static void LogError(object message) { }
	}

	public enum RuntimeInitializeLoadType { AfterSceneLoad, BeforeSceneLoad, AfterAssembliesLoaded, BeforeSplashScreen, SubsystemRegistration }

	[AttributeUsage(AttributeTargets.Method)]
	public class RuntimeInitializeOnLoadMethodAttribute : Attribute
	{
		public RuntimeInitializeOnLoadMethodAttribute(RuntimeInitializeLoadType loadType) { }
	}
}

namespace Unity.Scripting.LifecycleManagement
{
	public class AutoStaticsCleanupAttribute : Attribute { }
	public class NoAutoStaticsCleanupAttribute : Attribute { }
}
";
	}
}
