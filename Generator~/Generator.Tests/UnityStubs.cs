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
	public enum FindObjectsInactive { Exclude, Include }
	public class Object
	{
		public string name;
		public static Object[] FindObjectsByType(Type type, FindObjectsInactive inactive) => new Object[0];
		public static bool operator ==(Object a, Object b) => ReferenceEquals(a, b);
		public static bool operator !=(Object a, Object b) => !ReferenceEquals(a, b);
		public override bool Equals(object other) => ReferenceEquals(this, other);
		public override int GetHashCode() => 0;
	}
	public struct Scene { public bool IsValid() => true; }
	public class GameObject : Object { public Scene scene; public Transform transform; }
	public class Component : Object { public GameObject gameObject; }
	public class Transform : Component { public Transform parent; }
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
