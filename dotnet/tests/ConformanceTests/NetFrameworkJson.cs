// ionepal Nepali Date — free to use; modified copies may not be published (see LICENSE).
// .NET Framework has no System.Text.Json. This file gives the conformance test the small part of that API it
// uses (JsonDocument.Parse, RootElement, GetProperty, TryGetProperty, EnumerateArray, EnumerateObject,
// GetString, GetInt32, GetInt64, ValueKind), so the same Program.cs runs on .NET Framework 4.x with no packages.
#if NETFRAMEWORK
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace System.Text.Json
{
    public enum JsonValueKind { Undefined, Object, Array, String, Number, True, False, Null }

    public readonly struct JsonProperty
    {
        internal JsonProperty(string name, JsonElement value) { Name = name; Value = value; }
        public string Name { get; }
        public JsonElement Value { get; }
    }

    public readonly struct JsonElement
    {
        private readonly object? _v; // Dictionary (ordered list), List, string, decimal-as-string number, bool, null
        private readonly JsonValueKind _kind;
        private readonly string? _raw;
        internal JsonElement(JsonValueKind kind, object? v, string? raw = null) { _kind = kind; _v = v; _raw = raw; }
        internal JsonElement WithRaw(string raw) => new JsonElement(_kind, _v, raw);
        /// <summary>The JSON text of this value.</summary>
        public string GetRawText() => _raw ?? "";
        public JsonValueKind ValueKind => _kind;

        public JsonElement GetProperty(string name)
        {
            if (TryGetProperty(name, out var e)) return e;
            throw new KeyNotFoundException(name);
        }
        public bool TryGetProperty(string name, out JsonElement value)
        {
            if (_kind != JsonValueKind.Object) throw new InvalidOperationException("Not an object");
            foreach (var p in (List<JsonProperty>)_v!) if (p.Name == name) { value = p.Value; return true; }
            value = default;
            return false;
        }
        public IEnumerable<JsonElement> EnumerateArray()
        {
            if (_kind != JsonValueKind.Array) throw new InvalidOperationException("Not an array");
            return (List<JsonElement>)_v!;
        }
        public IEnumerable<JsonProperty> EnumerateObject()
        {
            if (_kind != JsonValueKind.Object) throw new InvalidOperationException("Not an object");
            return (List<JsonProperty>)_v!;
        }
        public string? GetString()
        {
            if (_kind == JsonValueKind.Null) return null;
            if (_kind != JsonValueKind.String) throw new InvalidOperationException("Not a string");
            return (string)_v!;
        }
        public long GetInt64()
        {
            if (_kind != JsonValueKind.Number) throw new InvalidOperationException("Not a number");
            return long.Parse((string)_v!, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture);
        }
        public int GetInt32() => checked((int)GetInt64());
    }

    public sealed class JsonDocument : IDisposable
    {
        private JsonDocument(JsonElement root) { RootElement = root; }
        public JsonElement RootElement { get; }
        public void Dispose() { }

        public static JsonDocument Parse(string json)
        {
            int i = 0;
            var root = ReadValue(json, ref i);
            SkipWs(json, ref i);
            if (i != json.Length) throw new FormatException("Extra text after JSON at " + i);
            return new JsonDocument(root);
        }

        private static void SkipWs(string s, ref int i) { while (i < s.Length && (s[i] == ' ' || s[i] == '\t' || s[i] == '\n' || s[i] == '\r')) i++; }

        private static JsonElement ReadValue(string s, ref int i)
        {
            SkipWs(s, ref i);
            int from = i;
            var e = ReadBare(s, ref i);
            return e.WithRaw(s.Substring(from, i - from));
        }

        private static JsonElement ReadBare(string s, ref int i)
        {
            if (i >= s.Length) throw new FormatException("Unexpected end of JSON");
            char c = s[i];
            if (c == '{')
            {
                i++;
                var props = new List<JsonProperty>();
                SkipWs(s, ref i);
                if (s[i] == '}') { i++; return new JsonElement(JsonValueKind.Object, props); }
                while (true)
                {
                    SkipWs(s, ref i);
                    string name = ReadString(s, ref i);
                    SkipWs(s, ref i);
                    if (s[i++] != ':') throw new FormatException("Expected : at " + (i - 1));
                    props.Add(new JsonProperty(name, ReadValue(s, ref i)));
                    SkipWs(s, ref i);
                    char d = s[i++];
                    if (d == '}') return new JsonElement(JsonValueKind.Object, props);
                    if (d != ',') throw new FormatException("Expected , or } at " + (i - 1));
                }
            }
            if (c == '[')
            {
                i++;
                var items = new List<JsonElement>();
                SkipWs(s, ref i);
                if (s[i] == ']') { i++; return new JsonElement(JsonValueKind.Array, items); }
                while (true)
                {
                    items.Add(ReadValue(s, ref i));
                    SkipWs(s, ref i);
                    char d = s[i++];
                    if (d == ']') return new JsonElement(JsonValueKind.Array, items);
                    if (d != ',') throw new FormatException("Expected , or ] at " + (i - 1));
                }
            }
            if (c == '"') return new JsonElement(JsonValueKind.String, ReadString(s, ref i));
            if (Match(s, ref i, "true")) return new JsonElement(JsonValueKind.True, true);
            if (Match(s, ref i, "false")) return new JsonElement(JsonValueKind.False, false);
            if (Match(s, ref i, "null")) return new JsonElement(JsonValueKind.Null, null);
            int start = i;
            if (s[i] == '-') i++;
            while (i < s.Length && (char.IsDigit(s[i]) || s[i] == '.' || s[i] == 'e' || s[i] == 'E' || s[i] == '+' || s[i] == '-')) i++;
            if (i == start) throw new FormatException("Unexpected character at " + i);
            return new JsonElement(JsonValueKind.Number, s.Substring(start, i - start));
        }

        private static bool Match(string s, ref int i, string word)
        {
            if (string.CompareOrdinal(s, i, word, 0, word.Length) != 0) return false;
            i += word.Length;
            return true;
        }

        private static string ReadString(string s, ref int i)
        {
            if (s[i++] != '"') throw new FormatException("Expected string at " + (i - 1));
            var sb = new StringBuilder();
            while (true)
            {
                char c = s[i++];
                if (c == '"') return sb.ToString();
                if (c != '\\') { sb.Append(c); continue; }
                char e = s[i++];
                switch (e)
                {
                    case '"': sb.Append('"'); break;
                    case '\\': sb.Append('\\'); break;
                    case '/': sb.Append('/'); break;
                    case 'b': sb.Append('\b'); break;
                    case 'f': sb.Append('\f'); break;
                    case 'n': sb.Append('\n'); break;
                    case 'r': sb.Append('\r'); break;
                    case 't': sb.Append('\t'); break;
                    case 'u': sb.Append((char)int.Parse(s.Substring(i, 4), NumberStyles.HexNumber, CultureInfo.InvariantCulture)); i += 4; break;
                    default: throw new FormatException("Bad escape at " + (i - 1));
                }
            }
        }
    }
}
#endif
