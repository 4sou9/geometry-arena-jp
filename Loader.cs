using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using UnityEngine;

namespace GeometryArenaJP
{
	/// <summary>
	/// Entry point called from the start of AssetManager.Awake, injected into Assembly-CSharp.
	/// The instance is handed in directly because AssetManager.inst is not assigned yet at that point.
	/// Everything below goes through reflection so this assembly never has to reference the game,
	/// which would make the two assemblies reference each other in a circle.
	/// </summary>
	public static class Loader
	{
		private const BindingFlags Fields = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

		private static bool done;
		private static bool dumpRequested;
		private static Dictionary<string, string> sceneText;
		private static readonly List<string> dumpedScene = new List<string>();

		public static void Init(object assetManager)
		{
			if (done) return;
			done = true;
			try
			{
				Run(assetManager);
			}
			catch (Exception e)
			{
				Log("failed: " + e);
			}
		}

		private static void Run(object assetManager)
		{
			if (assetManager == null)
			{
				Log("AssetManager was null; nothing to translate.");
				return;
			}

			string dir = ModDirectory();

			Type type = assetManager.GetType();
			var collector = new Collector(type.Assembly);

			var languageTexts = (Array)Field(type, assetManager, "languageTexts");
			if (languageTexts != null && languageTexts.Length >= 2)
				collector.WalkPaired(languageTexts.GetValue(0), languageTexts.GetValue(1), "LanguageText");
			else
				Log("languageTexts is missing or too short; UI strings will not be translated.");

			collector.WalkIndexed(Field(type, assetManager, "dataBase"), "DataBase");
			collector.WalkIndexed(Field(type, assetManager, "UI_Setting"), "UI_Setting");
			collector.WalkIndexed(Field(type, assetManager, "gameParameters"), "GameParameters");

			Log("collected " + collector.Entries.Count + " localized string slots");
			foreach (string w in collector.Warnings) Log("warning: " + w);

			dumpRequested = File.Exists(dir + "dump.enabled");
			if (dumpRequested) Dump(dir, collector.Entries);
			Apply(dir, collector.Entries);
			LoadSceneText(dir);

			SwapLogo(type, assetManager);
		}

		/// <summary>
		/// Called at the end of Panel_WordsFromDeveloper.UpdateLanguage. That panel is not driven by
		/// LanguageText: it holds one child object per language, each with its own Text components,
		/// and picks one by language index. Since Japanese lives in the Chinese slot, its texts are
		/// translated in place here, keyed by their original Chinese wording.
		/// </summary>
		public static void OnDeveloperPanel(object panel)
		{
			TranslateSceneText(panel);
		}

		/// <summary>
		/// Called at the end of MainCanvas.Start, for labels that live in the scene rather than in
		/// LanguageText — the language picker among them, which would otherwise still read 简体中文.
		/// </summary>
		public static void OnMainCanvas(object canvas)
		{
			TranslateSceneText(canvas);
			SceneTextRunner.Ensure();
		}

		/// <summary>
		/// Some scene labels are still empty when MainCanvas.Start runs, so the pass is repeated over
		/// the first few seconds of each scene. Only exact matches are replaced, which makes a repeat
		/// pass harmless for text the game writes itself.
		/// </summary>
		private class SceneTextRunner : MonoBehaviour
		{
			private static SceneTextRunner instance;
			private float nextSweep;
			private int sweepsLeft;

			public static void Ensure()
			{
				if (instance != null)
				{
					// The host outlives scenes, so a new scene has to start the sweeps again.
					instance.Restart();
					return;
				}
				var host = new GameObject("GeometryArenaJP.SceneText");
				DontDestroyOnLoad(host);
				instance = host.AddComponent<SceneTextRunner>();
			}

			private void OnEnable()
			{
				Restart();
			}

			private void Restart()
			{
				sweepsLeft = 6;
				nextSweep = 0f;
			}

			private void Update()
			{
				if (sweepsLeft <= 0) return;
				if (Time.unscaledTime < nextSweep) return;
				nextSweep = Time.unscaledTime + 0.5f;
				sweepsLeft--;
				foreach (UnityEngine.Object canvas in FindObjectsOfType(typeof(Canvas))) TranslateSceneText(canvas);
			}
		}

		private static void TranslateSceneText(object panel)
		{
			try
			{
				if (panel == null || sceneText == null) return;
				var component = panel as Component;
				if (component == null) return;

				Type textType = FindType("UnityEngine.UI.Text");
				if (textType == null)
				{
					Log("UnityEngine.UI.Text not found; the developer panel stays as it is");
					return;
				}
				PropertyInfo textProperty = textType.GetProperty("text");
				if (textProperty == null) return;

				var dumped = new List<string>();
				foreach (Component text in component.GetComponentsInChildren<Component>(true))
				{
					if (text == null || !textType.IsInstanceOfType(text)) continue;
					var original = (string)textProperty.GetValue(text, null);
					if (string.IsNullOrEmpty(original)) continue;
					dumped.Add(original);
					string jp;
					if (sceneText.TryGetValue(original, out jp)) textProperty.SetValue(text, jp, null);
				}

				if (dumpRequested && dumped.Count > 0) DumpSceneText(dumped);
			}
			catch (Exception e)
			{
				Log("could not translate scene text: " + e.Message);
			}
		}

		private static Type FindType(string fullName)
		{
			Type type = Type.GetType(fullName + ", UnityEngine.UI");
			if (type != null) return type;
			foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
			{
				type = assembly.GetType(fullName);
				if (type != null) return type;
			}
			return null;
		}

		/// <summary>Accumulates across call sites, since several panels are dumped one after another.</summary>
		private static void DumpSceneText(List<string> texts)
		{
			foreach (string text in texts)
				if (!dumpedScene.Contains(text)) dumpedScene.Add(text);

			var sb = new StringBuilder();
			sb.Append("{\n");
			for (int i = 0; i < dumpedScene.Count; i++)
			{
				sb.Append("  ");
				Json.Escape(sb, dumpedScene[i]);
				sb.Append(": \"\"");
				if (i < dumpedScene.Count - 1) sb.Append(',');
				sb.Append('\n');
			}
			sb.Append("}\n");
			string path = ModDirectory() + "scene_dump.json";
			using (var writer = new StreamWriter(path)) writer.Write(sb.ToString());
			Log("wrote " + dumpedScene.Count + " scene strings to " + path);
		}

		/// <summary>Loads scene_japanese.json, a plain original-text to Japanese mapping.</summary>
		private static void LoadSceneText(string dir)
		{
			sceneText = new Dictionary<string, string>();
			string path = dir + "scene_japanese.json";
			if (!File.Exists(path)) return;
			try
			{
				string text;
				using (var reader = new StreamReader(path)) text = reader.ReadToEnd();
				foreach (Dictionary<string, string> row in Json.ReadObjectArray("[" + text + "]"))
					foreach (var pair in row)
						if (!string.IsNullOrEmpty(pair.Value)) sceneText[pair.Key] = pair.Value;
				Log("loaded " + sceneText.Count + " scene translations");
			}
			catch (Exception e)
			{
				Log("scene_japanese.json could not be parsed: " + e.Message);
			}
		}

		/// <summary>
		/// &lt;game root&gt;/JapaneseMod/, next to the _Data folder. Built by concatenation and used with
		/// StreamReader/StreamWriter only, because Unity stripped most of System.IO from this build.
		/// </summary>
		private static string ModDirectory()
		{
			return Application.dataPath + "/../JapaneseMod/";
		}

		private static void Dump(string dir, List<Entry> entries)
		{
			string path = dir + "dump.json";
			var sb = new StringBuilder();
			sb.Append("[\n");
			for (int i = 0; i < entries.Count; i++)
			{
				Entry e = entries[i];
				sb.Append("  {\"key\": ");
				Json.Escape(sb, e.Key);
				sb.Append(", \"en\": ");
				Json.Escape(sb, e.En);
				sb.Append(", \"cn\": ");
				Json.Escape(sb, e.Cn);
				sb.Append(", \"jp\": \"\"}");
				if (i < entries.Count - 1) sb.Append(',');
				sb.Append('\n');
			}
			sb.Append("]\n");
			using (var writer = new StreamWriter(path))
			{
				writer.Write(sb.ToString());
			}
			Log("wrote " + entries.Count + " entries to " + path);
		}

		private static void Apply(string dir, List<Entry> entries)
		{
			string path = dir + "japanese.json";
			if (!File.Exists(path))
			{
				Log("no japanese.json at " + path + "; leaving the game untranslated");
				return;
			}

			List<Dictionary<string, string>> rows;
			try
			{
				string text;
				using (var reader = new StreamReader(path)) text = reader.ReadToEnd();
				rows = Json.ReadObjectArray(text);
			}
			catch (Exception e)
			{
				Log("japanese.json could not be parsed: " + e.Message);
				return;
			}

			var byKey = new Dictionary<string, string>();
			foreach (Dictionary<string, string> row in rows)
			{
				string key, jp;
				if (!row.TryGetValue("key", out key) || key == null) continue;
				if (!row.TryGetValue("jp", out jp) || string.IsNullOrEmpty(jp)) continue;
				byKey[key] = jp;
			}

			int written = 0;
			foreach (Entry e in entries)
			{
				string jp;
				if (!byKey.TryGetValue(e.Key, out jp)) continue;
				e.Write(jp);
				written++;
			}

			Log("applied " + written + " of " + byKey.Count + " translations across " + entries.Count + " slots");
			if (written < byKey.Count)
				Log("warning: " + (byKey.Count - written) + " translations had no matching slot; game data may have changed");
		}

		/// <summary>The Chinese slot now holds Japanese, so the Chinese title logo would be wrong.</summary>
		private static void SwapLogo(Type type, object assetManager)
		{
			try
			{
				object library = Field(type, assetManager, "resourceLibrary");
				if (library == null) return;
				Type lib = library.GetType();
				FieldInfo cn = lib.GetField("logoCN", Fields);
				FieldInfo eng = lib.GetField("logoENG", Fields);
				if (cn == null || eng == null) return;
				object english = eng.GetValue(library);
				if (english != null) cn.SetValue(library, english);
			}
			catch (Exception e)
			{
				Log("could not swap the title logo: " + e.Message);
			}
		}

		private static object Field(Type type, object instance, string name)
		{
			FieldInfo f = type.GetField(name, Fields);
			if (f != null) return f.GetValue(instance);
			Log("field not found: " + name);
			return null;
		}

		internal static void Log(string message)
		{
			Debug.Log("[JapaneseMod] " + message);
		}
	}
}
