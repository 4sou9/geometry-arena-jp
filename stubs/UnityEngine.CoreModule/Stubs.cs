// Declarations only, so that the mod compiles without the game. They are never shipped or run:
// at run time the references resolve to the game's own UnityEngine assemblies.
// Add a member here when the mod starts using it; the signature has to match Unity's exactly.
using System;

#pragma warning disable CS0660, CS0661 // Equals and GetHashCode are irrelevant in a stub.

namespace UnityEngine
{
	public class Object
	{
		public static bool operator ==(Object x, Object y) { throw null; }
		public static bool operator !=(Object x, Object y) { throw null; }
		public static void DontDestroyOnLoad(Object target) { throw null; }
		public static Object[] FindObjectsOfType(Type type) { throw null; }
	}

	public class Component : Object
	{
		public T[] GetComponentsInChildren<T>(bool includeInactive) { throw null; }
	}

	public class Behaviour : Component { }

	public class MonoBehaviour : Behaviour { }

	public sealed class GameObject : Object
	{
		public GameObject(string name) { throw null; }
		public T AddComponent<T>() where T : Component { throw null; }
	}

	public class Application
	{
		public static string dataPath { get { throw null; } }
	}

	public class Debug
	{
		public static void Log(object message) { throw null; }
	}

	public class Time
	{
		public static float unscaledTime { get { throw null; } }
	}
}
