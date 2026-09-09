using System;
using System.Collections.Generic;
using System.Reflection;

namespace GeometryArenaJP
{
	/// <summary>One translatable slot: an English reference value and the Chinese slot we overwrite.</summary>
	internal class Entry
	{
		public string Key;
		public string En;
		public string Cn;
		public Action<string> Write;
	}

	/// <summary>
	/// Walks the game's serialized data assets and collects every localized string slot.
	/// Two shapes exist. LanguageText ships as two parallel assets, one per language, so those are
	/// walked in lockstep. DataBase keeps both languages inside one string[] indexed by EnumLanguage.
	/// </summary>
	internal class Collector
	{
		private const int MaxDepth = 16;
		private const BindingFlags Fields = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

		private readonly Assembly gameAssembly;
		private readonly HashSet<object> visited = new HashSet<object>(ReferenceComparer.Instance);
		public readonly List<Entry> Entries = new List<Entry>();
		public readonly List<string> Warnings = new List<string>();

		public Collector(Assembly gameAssembly)
		{
			this.gameAssembly = gameAssembly;
		}

		/// <summary>LanguageText: two assets of identical shape, one string per slot.</summary>
		public void WalkPaired(object en, object cn, string path)
		{
			WalkPaired(en, cn, path, 0);
		}

		/// <summary>DataBase: one asset, each localized slot is a string[] indexed by language.</summary>
		public void WalkIndexed(object root, string path)
		{
			WalkIndexed(root, path, 0);
		}

		private void WalkPaired(object en, object cn, string path, int depth)
		{
			if (en == null || cn == null || depth > MaxDepth) return;
			if (!visited.Add(cn)) return;

			foreach (FieldInfo f in en.GetType().GetFields(Fields))
			{
				if (f.IsStatic || f.IsLiteral) continue;
				object ve = f.GetValue(en);
				object vc = f.GetValue(cn);
				string p = path + "." + f.Name;

				if (f.FieldType == typeof(string))
				{
					FieldInfo captured = f;
					object target = cn;
					Add(p, (string)ve, (string)vc, s => captured.SetValue(target, s));
				}
				else if (f.FieldType == typeof(string[]))
				{
					PairStringArrays(p, (string[])ve, (string[])vc);
				}
				else if (f.FieldType == typeof(List<string>))
				{
					PairStringLists(p, (List<string>)ve, (List<string>)vc);
				}
				else if (f.FieldType.IsArray && IsGameType(f.FieldType.GetElementType()))
				{
					var ae = (Array)ve;
					var ac = (Array)vc;
					if (ae == null || ac == null) continue;
					if (ae.Length != ac.Length)
						Warnings.Add(p + ": array length differs between languages (" + ae.Length + " vs " + ac.Length + ")");
					int n = Math.Min(ae.Length, ac.Length);
					for (int i = 0; i < n; i++)
						WalkPaired(ae.GetValue(i), ac.GetValue(i), p + "[" + i + "]", depth + 1);
				}
				else if (IsGameType(f.FieldType))
				{
					WalkPaired(ve, vc, p, depth + 1);
				}
			}
		}

		private void PairStringArrays(string path, string[] en, string[] cn)
		{
			if (en == null || cn == null) return;
			if (en.Length != cn.Length)
				Warnings.Add(path + ": array length differs between languages (" + en.Length + " vs " + cn.Length + ")");
			int n = Math.Min(en.Length, cn.Length);
			for (int i = 0; i < n; i++)
			{
				int index = i;
				string[] target = cn;
				Add(path + "[" + i + "]", en[i], cn[i], s => target[index] = s);
			}
		}

		private void PairStringLists(string path, List<string> en, List<string> cn)
		{
			if (en == null || cn == null) return;
			if (en.Count != cn.Count)
				Warnings.Add(path + ": list length differs between languages (" + en.Count + " vs " + cn.Count + ")");
			int n = Math.Min(en.Count, cn.Count);
			for (int i = 0; i < n; i++)
			{
				int index = i;
				List<string> target = cn;
				Add(path + "[" + i + "]", en[i], cn[i], s => target[index] = s);
			}
		}

		private void WalkIndexed(object obj, string path, int depth)
		{
			if (obj == null || depth > MaxDepth) return;
			if (!visited.Add(obj)) return;

			foreach (FieldInfo f in obj.GetType().GetFields(Fields))
			{
				if (f.IsStatic || f.IsLiteral) continue;
				object v = f.GetValue(obj);
				string p = path + "." + f.Name;

				if (f.FieldType == typeof(string[]))
				{
					var arr = (string[])v;
					if (arr == null) continue;
					if (arr.Length < 2)
					{
						if (arr.Length == 1) Warnings.Add(p + ": single-element string[], not a language slot");
						continue;
					}
					string[] target = arr;
					Add(p, arr[0], arr[1], s => target[1] = s);
				}
				else if (f.FieldType.IsArray && IsGameType(f.FieldType.GetElementType()))
				{
					var arr = (Array)v;
					if (arr == null) continue;
					for (int i = 0; i < arr.Length; i++)
						WalkIndexed(arr.GetValue(i), p + "[" + i + "]", depth + 1);
				}
				else if (IsGameType(f.FieldType))
				{
					WalkIndexed(v, p, depth + 1);
				}
			}
		}

		private void Add(string key, string en, string cn, Action<string> write)
		{
			Entries.Add(new Entry { Key = key, En = en, Cn = cn, Write = write });
		}

		/// <summary>True for the game's own serializable classes, which is where all text lives.</summary>
		private bool IsGameType(Type t)
		{
			if (t == null || t.IsPrimitive || t.IsEnum || t == typeof(string)) return false;
			return t.Assembly == gameAssembly;
		}

		private class ReferenceComparer : IEqualityComparer<object>
		{
			public static readonly ReferenceComparer Instance = new ReferenceComparer();
			public new bool Equals(object a, object b) => ReferenceEquals(a, b);
			public int GetHashCode(object o) => System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(o);
		}
	}
}
