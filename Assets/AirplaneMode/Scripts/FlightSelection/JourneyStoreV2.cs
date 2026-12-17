using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace AirplaneMode.FlightSelection
{
    [Serializable] public sealed class CabinSettingsSnapshot
    {
        public int seatRegion, seatSide, meal, drink, rest, mood;
        public string nickname;
    }

    [Serializable] public sealed class JourneySnapshot
    {
        public string journeyId, status, updatedAtUtc;
        public RouteRecord route;
        public string legacyRouteId;
        public bool needsRouteResolution;
        public int referenceDurationMinutes;
        public double simulationTargetSeconds, accumulatedFocusSeconds;
        public int sessionFocusMinutes;
        public double sessionFocusSeconds;
        public bool synchronizeArrivalWithFocus;
        public bool freeFocusSession;
        public double nextFractionalBreakReminderSeconds;
        public bool breakRemindersDisabled;
        public JourneyMode mode;
        public CabinSettingsSnapshot cabinSettings = new CabinSettingsSnapshot();
    }

    [Serializable] public sealed class JourneyStoreData
    {
        public int schemaVersion = 2;
        public List<JourneySnapshot> journeys = new List<JourneySnapshot>();
        public string lastArrivalAirportId, homeAirportId, updatedAtUtc;
        public int lastFocusDurationMinutes;
    }

    // Minimal mirror of v1 JSON. The v1 file remains the passport/record authority until Stage 4.
    [Serializable] internal sealed class LegacyArchive
    {
        public int schemaVersion;
        public bool hasActive;
        public LegacyActive active;
        public LegacyRecord[] records;
    }
    [Serializable] internal sealed class LegacyRecord { public string recordId; }
    [Serializable] internal sealed class LegacyActive
    {
        public string recordId, routeId, updatedUtc, nickname;
        public bool completed;
        public int focusMinutes, seatRegion, seatSide, meal, drink, rest, mood;
        public float elapsedSeconds;
    }

    public sealed class JourneyStoreV2
    {
        readonly string path, legacyPath;
        public JourneyStoreData Data { get; private set; } = new JourneyStoreData();
        public string LastError { get; private set; }

        public JourneyStoreV2(string path, string legacyPath)
        { this.path = path; this.legacyPath = legacyPath; }

        public bool Load()
        {
            foreach (string candidate in new[] { path, path + ".bak", path + ".tmp" })
            {
                if (!File.Exists(candidate)) continue;
                try
                {
                    var data = ReadSnapshot(candidate);
                    Data = data;
                    LastError = null;
                    return true;
                }
                catch (Exception ex) { LastError = ex.Message; }
            }
            if (File.Exists(path) || File.Exists(path + ".bak") || File.Exists(path + ".tmp"))
                return false; // Corrupt v2: never replace it with a blank archive.
            Data = new JourneyStoreData();
            if (!File.Exists(legacyPath)) { LastError = null; return true; }
            return ImportLegacyPending();
        }

        public bool ImportLegacyPending()
        {
            if (!File.Exists(legacyPath)) return true;
            try
            {
                var legacy = JsonUtility.FromJson<LegacyArchive>(File.ReadAllText(legacyPath));
                if (legacy == null || legacy.schemaVersion != 1)
                    throw new InvalidDataException("Legacy archive invalid; migration stopped");
                if (!legacy.hasActive) return true;
                var active = legacy.active;
                if (active == null) throw new InvalidDataException("Legacy active snapshot missing");
                if (active.completed || string.IsNullOrEmpty(active.recordId) ||
                    legacy.records?.Any(r => r?.recordId == active.recordId) == true ||
                    Data.journeys.Any(j => j?.journeyId == active.recordId)) return true;

                string backup = legacyPath + ".pre-v2-backup";
                if (!File.Exists(backup)) File.Copy(legacyPath, backup);
                var pending = new JourneySnapshot
                {
                    journeyId = active.recordId, status = "paused", updatedAtUtc = active.updatedUtc,
                    legacyRouteId = active.routeId, needsRouteResolution = true,
                    sessionFocusMinutes = active.focusMinutes, mode = JourneyMode.FocusFlight,
                    accumulatedFocusSeconds = float.IsFinite(active.elapsedSeconds) ? Math.Max(0, active.elapsedSeconds) : 0,
                    cabinSettings = new CabinSettingsSnapshot
                    {
                        seatRegion = active.seatRegion, seatSide = active.seatSide, meal = active.meal,
                        drink = active.drink, rest = active.rest, mood = active.mood, nickname = active.nickname
                    }
                };
                int previous = Data.lastFocusDurationMinutes;
                if (previous <= 0) Data.lastFocusDurationMinutes = active.focusMinutes;
                if (Upsert(pending)) return true;
                Data.lastFocusDurationMinutes = previous;
                return false;
            }
            catch (Exception ex) { LastError = ex.Message; return false; }
        }

        public bool ResolveLegacyRoutes(RouteCatalogData catalog)
        {
            if (catalog?.routes == null || catalog.demoData) return true;
            foreach (var pending in Data.journeys.ToArray())
            {
                if (pending == null || pending.status != "paused" || !pending.needsRouteResolution ||
                    string.IsNullOrEmpty(pending.legacyRouteId) || pending.sessionFocusMinutes < 5 ||
                    pending.sessionFocusMinutes > 720) continue;

                var route = catalog.routes.FirstOrDefault(r => r.routeId == pending.legacyRouteId);
                if (route == null)
                {
                    var matches = catalog.routes.Where(r => r.originAirportId + "-" + r.destinationAirportId ==
                        pending.legacyRouteId).Take(2).ToArray();
                    if (matches.Length != 1) continue;
                    route = matches[0];
                }
                if (route.referenceDurationMinutes <= 0) continue;
                var resolved = JsonUtility.FromJson<JourneySnapshot>(JsonUtility.ToJson(pending));
                resolved.route = JsonUtility.FromJson<RouteRecord>(JsonUtility.ToJson(route));
                resolved.referenceDurationMinutes = route.referenceDurationMinutes;
                // The old session ended at its saved focus duration, independent of the route reference.
                resolved.simulationTargetSeconds = Math.Max(pending.sessionFocusMinutes * 60d, pending.accumulatedFocusSeconds);
                resolved.needsRouteResolution = false;
                if (!Upsert(resolved)) return false;
            }
            return true;
        }

        static JourneyStoreData ReadSnapshot(string file)
        {
            var data = JsonUtility.FromJson<JourneyStoreData>(File.ReadAllText(file));
            if (data == null || data.schemaVersion != 2 || data.journeys == null)
                throw new InvalidDataException("Invalid v2 journey file");
            return data;
        }

        string BackupPathForCurrentSnapshot()
        {
            try { ReadSnapshot(path); }
            catch (ArgumentException) { return null; }
            catch (InvalidDataException) { return null; }
            return path + ".bak";
        }

        public bool Save()
        {
            try
            {
                if (Data == null || Data.schemaVersion != 2 || Data.journeys == null)
                    throw new InvalidDataException("Invalid v2 journey state");
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                Data.updatedAtUtc = DateTime.UtcNow.ToString("o");
                string temporary = path + ".tmp";
                File.WriteAllText(temporary, JsonUtility.ToJson(Data, true));
                if (File.Exists(path))
                {
                    string backup = BackupPathForCurrentSnapshot();
                    try { File.Replace(temporary, path, backup); }
                    catch (PlatformNotSupportedException)
                    {
                        if (backup != null) File.Copy(path, backup, true);
                        File.Delete(path);
                        File.Move(temporary, path);
                    }
                }
                else File.Move(temporary, path);
                LastError = null;
                return true;
            }
            catch (Exception ex) { LastError = ex.Message; return false; }
        }

        public bool Upsert(JourneySnapshot snapshot)
        {
            if (snapshot == null || string.IsNullOrEmpty(snapshot.journeyId)) return false;
            int index = Data.journeys.FindIndex(j => j != null && j.journeyId == snapshot.journeyId);
            JourneySnapshot previous = index >= 0 ? Data.journeys[index] : null;
            if (index >= 0) Data.journeys[index] = snapshot;
            else Data.journeys.Add(snapshot);
            if (Save()) return true;
            if (index >= 0) Data.journeys[index] = previous;
            else Data.journeys.Remove(snapshot);
            return false;
        }

        public bool CommitArrival(string journeyId, string destinationAirportId)
        {
            int index = Data.journeys.FindIndex(j => j != null && j.journeyId == journeyId);
            if (index < 0 || string.IsNullOrEmpty(destinationAirportId)) return false;
            var journey = Data.journeys[index];
            if (journey.status == "arrived") return true;
            if (journey.route != null && journey.route.destinationAirportId != destinationAirportId) return false;
            if (journey.simulationTargetSeconds <= 0 ||
                journey.accumulatedFocusSeconds < journey.simulationTargetSeconds) return false;
            string oldStatus = journey.status, oldArrival = Data.lastArrivalAirportId;
            journey.status = "arrived";
            Data.lastArrivalAirportId = destinationAirportId;
            if (Save()) return true;
            journey.status = oldStatus;
            Data.lastArrivalAirportId = oldArrival;
            return false;
        }
    }
}
