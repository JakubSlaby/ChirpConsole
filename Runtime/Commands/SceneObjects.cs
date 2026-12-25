using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace WhiteSparrow.Shared.Logging.Console
{
	/// <summary>An object of a loaded scene that a command can take.</summary>
	internal readonly struct SceneObject
	{
		public SceneObject(Object target, string name, string path)
		{
			Target = target;
			Name = name;
			Path = path;
		}

		/// <summary>The <c>GameObject</c> or the component.</summary>
		public Object Target { get; }

		/// <summary>The game object's name.</summary>
		public string Name { get; }

		/// <summary>The names from the root of its scene down, with slashes between: <c>Enemies/Grunt (3)</c>. Two objects can have the same.</summary>
		public string Path { get; }
	}

	/// <summary>The objects in the loaded scenes, inactive ones included. Assets and prefabs are never among them.</summary>
	internal static class SceneObjects
	{
		/// <summary>Clears <paramref name="target"/> and fills it with the objects of this type, sorted by path.</summary>
		/// <param name="type"><c>GameObject</c>, or a type of component.</param>
		/// <param name="target">The list to fill.</param>
		public static void Find(Type type, List<SceneObject> target)
		{
			target.Clear();
			foreach (Object found in Object.FindObjectsByType(type, FindObjectsInactive.Include))
			{
				GameObject gameObject = found is Component component ? component.gameObject : found as GameObject;
				if (gameObject != null && gameObject.scene.IsValid())
					target.Add(new SceneObject(found, gameObject.name, PathOf(gameObject.transform)));
			}

			target.Sort((left, right) => string.Compare(left.Path, right.Path, StringComparison.OrdinalIgnoreCase));
		}

		/// <summary>
		/// Clears <paramref name="target"/> and fills it with those of this type that <paramref name="text"/> names, case ignored: the ones at that path, or
		/// when there is none, the ones of that name.
		/// </summary>
		public static void Match(Type type, string text, List<SceneObject> target)
		{
			Find(type, target);
			bool byPath = target.Exists(found => string.Equals(found.Path, text, StringComparison.OrdinalIgnoreCase));
			target.RemoveAll(found => !string.Equals(byPath ? found.Path : found.Name, text, StringComparison.OrdinalIgnoreCase));
		}

		internal static string PathOf(Transform transform)
		{
			string path = transform.name;
			for (Transform parent = transform.parent; parent != null; parent = parent.parent)
				path = parent.name + "/" + path;
			return path;
		}
	}
}
