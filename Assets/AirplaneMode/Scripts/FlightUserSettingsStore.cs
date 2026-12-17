using System;
using System.IO;
using UnityEngine;

namespace AirplaneMode.CheckIn
{
    public enum BoardingFlowMode { FullCheckIn, QuickStudy }

    [Serializable]
    public sealed class FlightUserSettingsData
    {
        public int schemaVersion = 1;
        public BoardingFlowMode flowMode = BoardingFlowMode.FullCheckIn;
        public bool hasServicePreset;
        public int meal, drink, rest;
    }

    public static class FlightUserSettingsStore
    {
        public static string PathOnDevice => System.IO.Path.Combine(Application.persistentDataPath,
            "airplane-mode", "user-settings-v1.json");

        public static FlightUserSettingsData Load(string path = null)
        {
            path ??= PathOnDevice;
            foreach (var candidate in new[] { path, path + ".bak" })
            {
                try
                {
                    if (!File.Exists(candidate)) continue;
                    var data = JsonUtility.FromJson<FlightUserSettingsData>(File.ReadAllText(candidate));
                    if (data != null && data.schemaVersion == 1) return data;
                }
                catch (Exception e) { Debug.LogWarning("User settings read failed: " + e.Message); }
            }
            return new FlightUserSettingsData();
        }

        public static bool Save(FlightUserSettingsData data, string path = null)
        {
            if (data == null) return false;
            path ??= PathOnDevice;
            try
            {
                Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path));
                var temporary = path + ".tmp";
                File.WriteAllText(temporary, JsonUtility.ToJson(data, true));
                if (File.Exists(path))
                {
                    try { File.Replace(temporary, path, path + ".bak"); }
                    catch (Exception e) when (e is IOException || e is PlatformNotSupportedException)
                    {
                        File.Copy(path, path + ".bak", true);
                        File.Copy(temporary, path, true);
                        File.Delete(temporary);
                    }
                }
                else File.Move(temporary, path);
                return true;
            }
            catch (Exception e) { Debug.LogError("User settings save failed: " + e.Message); return false; }
        }
    }
}
