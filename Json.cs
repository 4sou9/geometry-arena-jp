using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace GeometryArenaJP
{
	/// <summary>Minimal JSON writer/reader. Only what the translation file needs.</summary>
	internal static class Json
	{
		public static void Escape(StringBuilder sb, string s)
		{
			sb.Append('"');
			if (s != null)
			{
				foreach (char c in s)
				{
					switch (c)
					{
					case '"':
						sb.Append("\\\"");
						break;
					case '\\':
						sb.Append("\\\\");
						break;
					case '\n':
						sb.Append("\\n");
						break;
					case '\r':
						sb.Append("\\r");
						break;
					case '\t':
						sb.Append("\\t");
						break;
					default:
						if (c < ' ') sb.Append("\\u").Append(((int)c).ToString("x4"));
						else sb.Append(c);
						break;
					}
				}
			}
			sb.Append('"');
		}

		/// <summary>Reads an array of flat string-valued objects: [ { "k": "v", ... }, ... ]</summary>
		public static List<Dictionary<string, string>> ReadObjectArray(string text)
		{
			var result = new List<Dictionary<string, string>>();
			int i = 0;
			SkipWs(text, ref i);
			Expect(text, ref i, '[');
			SkipWs(text, ref i);
			if (Peek(text, i) == ']') return result;
			while (true)
			{
				SkipWs(text, ref i);
				result.Add(ReadObject(text, ref i));
				SkipWs(text, ref i);
				char c = Peek(text, i);
				if (c == ',')
				{
					i++;
					continue;
				}
				Expect(text, ref i, ']');
				break;
			}
			return result;
		}

		private static Dictionary<string, string> ReadObject(string text, ref int i)
		{
			var obj = new Dictionary<string, string>();
			Expect(text, ref i, '{');
			SkipWs(text, ref i);
			if (Peek(text, i) == '}')
			{
				i++;
				return obj;
			}
			while (true)
			{
				SkipWs(text, ref i);
				string key = ReadString(text, ref i);
				SkipWs(text, ref i);
				Expect(text, ref i, ':');
				SkipWs(text, ref i);
				obj[key] = Peek(text, i) == '"' ? ReadString(text, ref i) : ReadBareValue(text, ref i);
				SkipWs(text, ref i);
				char c = Peek(text, i);
				if (c == ',')
				{
					i++;
					continue;
				}
				Expect(text, ref i, '}');
				break;
			}
			return obj;
		}

		private static string ReadBareValue(string text, ref int i)
		{
			int start = i;
			while (i < text.Length && text[i] != ',' && text[i] != '}' && !char.IsWhiteSpace(text[i])) i++;
			string raw = text.Substring(start, i - start);
			return raw == "null" ? null : raw;
		}

		private static string ReadString(string text, ref int i)
		{
			Expect(text, ref i, '"');
			var sb = new StringBuilder();
			while (i < text.Length)
			{
				char c = text[i++];
				if (c == '"') return sb.ToString();
				if (c != '\\')
				{
					sb.Append(c);
					continue;
				}
				char e = text[i++];
				switch (e)
				{
				case 'n':
					sb.Append('\n');
					break;
				case 'r':
					sb.Append('\r');
					break;
				case 't':
					sb.Append('\t');
					break;
				case 'b':
					sb.Append('\b');
					break;
				case 'f':
					sb.Append('\f');
					break;
				case 'u':
					sb.Append((char)int.Parse(text.Substring(i, 4), NumberStyles.HexNumber, CultureInfo.InvariantCulture));
					i += 4;
					break;
				default:
					sb.Append(e);
					break;
				}
			}
			throw new FormatException("Unterminated string in JSON.");
		}

		private static char Peek(string text, int i)
		{
			return i < text.Length ? text[i] : '\0';
		}

		private static void SkipWs(string text, ref int i)
		{
			while (i < text.Length && char.IsWhiteSpace(text[i])) i++;
		}

		private static void Expect(string text, ref int i, char c)
		{
			if (i >= text.Length || text[i] != c)
				throw new FormatException("Expected '" + c + "' at offset " + i + " in JSON.");
			i++;
		}
	}
}
