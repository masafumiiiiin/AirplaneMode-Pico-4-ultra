using System;
using System.IO;
using UnityEngine;

namespace AirplaneMode.RoomSetup
{
    [Serializable] public sealed class RoomSetupProgress
    {
        public int schemaVersion = 1;
        public int source;
        public Vector3 deskCenter, floorCenter;
        public Vector2 deskSize, floorSize;
        public string confirmedUtc;
    }

    public static class RoomSetupProgressStore
    {
        public static string PathName => Path.Combine(Application.persistentDataPath,
            "airplane-mode", "room-setup-v1.json");

        public static bool Matches(RoomSurfaceProvider surface, string path = null)
        {
            if (surface == null || !surface.TrackingValid || !surface.FloorTrackingValid) return false;
            try
            {
                string file = path ?? PathName;
                if (!File.Exists(file)) return false;
                var data = JsonUtility.FromJson<RoomSetupProgress>(File.ReadAllText(file));
                return data != null && data.schemaVersion == 1 && data.source == (int)surface.Source &&
                    Vector3.Distance(data.deskCenter, surface.Center) <= .25f &&
                    Vector3.Distance(data.floorCenter, surface.FloorCenter) <= .25f &&
                    Vector2.Distance(data.deskSize, surface.Size) <= .25f &&
                    Vector2.Distance(data.floorSize, surface.FloorSize) <= .35f;
            }
            catch { return false; }
        }

        public static bool Save(RoomSurfaceProvider surface, string path = null)
        {
            if (surface == null || !surface.TrackingValid || !surface.FloorTrackingValid) return false;
            try
            {
                string file = path ?? PathName;
                Directory.CreateDirectory(Path.GetDirectoryName(file));
                var data = new RoomSetupProgress {
                    source = (int)surface.Source, deskCenter = surface.Center, floorCenter = surface.FloorCenter,
                    deskSize = surface.Size, floorSize = surface.FloorSize,
                    confirmedUtc = DateTime.UtcNow.ToString("o")
                };
                string temp = file + ".tmp";
                File.WriteAllText(temp, JsonUtility.ToJson(data, true));
                if (File.Exists(file))
                {
                    try { File.Replace(temp, file, file + ".bak"); }
                    catch (PlatformNotSupportedException)
                    {
                        File.Copy(file, file + ".bak", true);
                        File.Delete(file);
                        File.Move(temp, file);
                    }
                }
                else File.Move(temp, file);
                return true;
            }
            catch (Exception ex) { Debug.LogError("Room confirmation save failed: " + ex.Message); return false; }
        }
    }
}
