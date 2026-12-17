
using System;
using System.Collections.Generic;
using System.IO;
using System.Globalization;
using System.Text;
using UnityEngine;

namespace AirplaneMode.PassportV4
{
    internal static class UiTranslationTable
    {
        const string Resource = "Localization/UiTranslations";
        static Dictionary<(string Scope, string Key), Entry> entries;
        static Dictionary<string, Entry> legacySceneKeys;

        readonly struct Entry
        {
            internal readonly string English, Chinese;
            internal Entry(string english, string chinese) { English = english; Chinese = chinese; }
        }

        internal static string Text(string scope, string key, bool chinese) =>
            TryGet(scope, key, chinese, out var value) ? value : key;

        internal static string Format(string key, bool chinese, string fallback, params object[] args)
        {
            string pattern = TryGet("Template", key, chinese, out var translated) ? translated : fallback;
            try { return string.Format(CultureInfo.InvariantCulture, pattern, args); }
            catch (FormatException) { return string.Format(CultureInfo.InvariantCulture, fallback, args); }
        }

        internal static bool TryGet(string scope, string key, bool chinese, out string value)
        {
            value = null;
            if (string.IsNullOrEmpty(key)) return false;
            EnsureLoaded();
            if (!entries.TryGetValue((scope, key), out var entry) &&
                !(scope == "Scene" && legacySceneKeys.TryGetValue(key, out entry))) return false;
            value = chinese && !string.IsNullOrEmpty(entry.Chinese) ? entry.Chinese : entry.English;
            return true;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() { entries = null; legacySceneKeys = null; }

        static void EnsureLoaded()
        {
            if (entries != null) return;
            var asset = Resources.Load<TextAsset>(Resource);
            Load(asset != null ? asset.text : null);
        }

        static void Load(string csv)
        {
            entries = new();
            legacySceneKeys = new(StringComparer.Ordinal);
            if (string.IsNullOrEmpty(csv))
            {
                Debug.LogWarning("UI translations CSV is missing. Source labels will be shown.");
                return;
            }

            using var rows = ReadRows(csv.TrimStart('\uFEFF')).GetEnumerator();
            if (!rows.MoveNext() || string.Join(",", rows.Current) != "scope,key,en,zh,legacy_zh")
            {
                Debug.LogWarning("UI translations CSV has an invalid header.");
                return;
            }

            while (rows.MoveNext())
            {
                var row = rows.Current;
                if (row.Length == 1 && row[0].Length == 0) continue;
                if (row.Length != 5 || row[0].Length == 0 || row[1].Length == 0)
                {
                    Debug.LogWarning("Skipped a malformed UI translation row.");
                    continue;
                }

                var entry = new Entry(row[2].Length == 0 ? row[1] : row[2], row[3]);
                entries.TryAdd((row[0], row[1]), entry);
                if (row[0] == "Scene" && row[4].Length > 0)
                    legacySceneKeys.TryAdd(row[4], entry);
            }
        }

        static IEnumerable<string[]> ReadRows(string csv)
        {
            using var reader = new StringReader(csv);
            var row = new List<string>(5);
            var field = new StringBuilder();
            bool quoted = false;

            for (int next; (next = reader.Read()) >= 0;)
            {
                char c = (char)next;
                if (c == '"')
                {
                    if (quoted && reader.Peek() == '"')
                    {
                        reader.Read();
                        field.Append('"');
                    }
                    else quoted = !quoted;
                }
                else if (!quoted && (c == ',' || c == '\r' || c == '\n'))
                {
                    row.Add(field.ToString());
                    field.Clear();
                    if (c == ',') continue;
                    if (c == '\r' && reader.Peek() == '\n') reader.Read();
                    yield return row.ToArray();
                    row.Clear();
                }
                else field.Append(c);
            }

            if (field.Length > 0 || row.Count > 0)
            {
                row.Add(field.ToString());
                yield return row.ToArray();
            }
        }
    }
}

