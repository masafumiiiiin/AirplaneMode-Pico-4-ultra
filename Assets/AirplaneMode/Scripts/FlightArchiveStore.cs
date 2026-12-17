using System;
using System.Collections.Generic;
using System.IO;
using AirplaneMode.CheckIn;
using AirplaneMode.Flights;
using UnityEngine;

namespace AirplaneMode.Archive
{
    [Serializable]
    public sealed class FlightRecord
    {
        public string recordId, routeId, destinationCode, destinationCity, completedUtc;
        public int focusMinutes, distanceKm;
        public bool stamped, collected, pasted;
    }

    [Serializable]
    public sealed class FlightSessionSnapshot
    {
        public string recordId, routeId, nickname, state, updatedUtc;
        public int focusMinutes, seatRegion, seatSide, meal, drink, rest, mood;
        public float elapsedSeconds;
        public bool completed;
    }

    [Serializable]
    public sealed class FlightArchiveData
    {
        public int schemaVersion = 1;
        public bool hasActive;
        public FlightSessionSnapshot active;
        public List<FlightRecord> records = new List<FlightRecord>();
    }

    public sealed class FlightArchiveStore
    {
        readonly string path;
        public FlightArchiveData Data { get; private set; } = new FlightArchiveData();
        public string LastError { get; private set; }
        public FlightArchiveStore(string path) { this.path = path; }

        public bool Load()
        {
            foreach (string candidate in new[] { path, path + ".bak", path + ".tmp" })
            {
                if (!File.Exists(candidate)) continue;
                try
                {
                    var loaded = JsonUtility.FromJson<FlightArchiveData>(File.ReadAllText(candidate));
                    if (loaded == null || loaded.schemaVersion != 1 || loaded.records == null)
                        throw new InvalidDataException("Archive schema or record list invalid");
                    Data = loaded;
                    LastError = null;
                    return true;
                }
                catch (Exception e) { LastError = e.Message; }
            }
            Data = new FlightArchiveData();
            return false;
        }

        public bool Save()
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                string temporary = path + ".tmp";
                File.WriteAllText(temporary, JsonUtility.ToJson(Data, true));
                if (File.Exists(path))
                {
                    try { File.Replace(temporary, path, path + ".bak"); }
                    catch (Exception e) when (e is PlatformNotSupportedException || e is IOException)
                    {
                        File.Copy(path, path + ".bak", true);
                        File.Copy(temporary, path, true);
                        File.Delete(temporary);
                    }
                }
                else File.Move(temporary, path);
                LastError = null;
                return true;
            }
            catch (Exception e) { LastError = e.Message; Debug.LogError("Flight archive save failed: " + e.Message); return false; }
        }

        public FlightRecord Find(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            for (int i = 0; i < Data.records.Count; i++)
            {
                var record = Data.records[i];
                if (record != null && record.recordId == id) return record;
            }
            return null;
        }

        public bool CommitCompleted(string id, FlightSessionManager session, out FlightRecord record,bool preservePending=false,int verifiedFocusMinutes=0)
        {
            record = Find(id);
            if (record != null) return true;
            if (session == null || session.search == null || !session.HasRoute || string.IsNullOrEmpty(id)) return false;
            var parts = session.RouteId.Split('-');
            if (parts.Length != 2) return false;
            var from = session.search.Airport(parts[0]);
            var to = session.search.Airport(parts[1]);
            if (from == null || to == null) return false;
            record = new FlightRecord {
                recordId = id, routeId = session.RouteId, destinationCode = to.iata,
                destinationCity = to.city, focusMinutes = verifiedFocusMinutes>0?verifiedFocusMinutes:session.FocusMinutes,
                distanceKm = DistanceKm(from, to), completedUtc = DateTime.UtcNow.ToString("o")
            };
            Data.records.Add(record);
            if(!preservePending){Data.active = null;Data.hasActive = false;}
            if (Save()) return true;
            Data.records.Remove(record);
            record = null;
            return false;
        }

        public int TotalDistanceKm
        {
            get { int total = 0; foreach (var record in Data.records) if (record != null) total += record.distanceKm; return total; }
        }

        public int UniqueCityCount
        {
            get
            {
                var cities = new HashSet<string>();
                foreach (var record in Data.records)
                    if (record != null && !string.IsNullOrEmpty(record.destinationCode)) cities.Add(record.destinationCode);
                return cities.Count;
            }
        }

        public static int DistanceKm(AirportSample a, AirportSample b)
        {
            double rad = Math.PI / 180d;
            double dLat = (b.latitude - a.latitude) * rad;
            double dLon = (b.longitude - a.longitude) * rad;
            double h = Math.Pow(Math.Sin(dLat / 2), 2) + Math.Cos(a.latitude * rad) *
                Math.Cos(b.latitude * rad) * Math.Pow(Math.Sin(dLon / 2), 2);
            return (int)Math.Round(12742d * Math.Asin(Math.Min(1d, Math.Sqrt(h))));
        }
    }
}
