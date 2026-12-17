using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace AirplaneMode.FlightSelection.Tests
{
    public sealed class FlightSelectionStage01Tests
    {
        RouteCatalogData catalog;
        string directory;

        [SetUp] public void SetUp()
        {
            string path = Path.Combine(Application.dataPath,
                "AirplaneMode/Data/FlightSelection/Fixtures/demo-routes.json");
            catalog = RouteCatalogValidation.Parse(File.ReadAllText(path));
            directory = Path.Combine(Application.temporaryCachePath, "flight-selection-stage01-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
        }

        [TearDown] public void TearDown()
        {
            if (Directory.Exists(directory)) Directory.Delete(directory, true);
        }

        [Test] public void FixtureIsExplicitlyDemoAndHasValidProvenance()
        {
            Assert.IsTrue(catalog.demoData);
            Assert.IsEmpty(RouteCatalogValidation.Validate(catalog, DateTime.UtcNow, true));
            Assert.IsNotEmpty(RouteCatalogValidation.Validate(catalog, DateTime.UtcNow, false));
            Assert.Throws<InvalidOperationException>(() => new RouteRepository(
                JsonUtility.ToJson(catalog), false, DateTime.UtcNow));
        }

        [Test] public void RepositoryRejectsExpiredRoutes()
        {
            catalog.routes[0].validToUtc = "2020-01-01T00:00:00Z";
            Assert.Throws<InvalidOperationException>(() => new RouteRepository(
                JsonUtility.ToJson(catalog), true, DateTime.UtcNow));
        }

        [Test] public void EqualDurationsNeedNoAdaptation()
        {
            Assert.IsFalse(JourneyProgressMath.Create(60, 60).Adapted);
            Assert.IsTrue(JourneyProgressMath.Create(67, 60).Adapted);
        }

        [Test] public void MatcherKeepsReferenceDurationAndDeduplicatesDestinationCity()
        {
            var matches = FlightMatcher.Recommend(catalog, "SIN_CITY", 60);
            Assert.AreEqual(1, matches.Count);
            Assert.AreEqual("DEMO-SIN-KUL-65", matches[0].routeId);
            Assert.AreEqual(65, matches[0].referenceDurationMinutes);
        }

        [Test] public void MatcherNeverFallsBackOutsideFifteenMinutes()
        {
            var matches = FlightMatcher.Recommend(catalog, "SIN_CITY", 90);
            Assert.AreEqual(2, matches.Count);
            Assert.AreEqual(80, matches[0].referenceDurationMinutes);
            Assert.AreEqual(105, matches[1].referenceDurationMinutes);
            Assert.AreEqual(matches.Count, matches.Select(x => x.destinationAirportId).Distinct().Count());
        }
        [Test] public void RecommendationWindowIncludesBothBoundariesAndRejectsSixteenMinutes()
        {
            Assert.IsTrue(FlightMatcher.Recommend(catalog,"SIN_CITY",50).Any(r=>r.referenceDurationMinutes==65));
            Assert.IsFalse(FlightMatcher.Recommend(catalog,"SIN_CITY",49).Any(r=>r.referenceDurationMinutes==65));
            Assert.IsTrue(FlightMatcher.Recommend(catalog,"SIN_CITY",95).Any(r=>r.referenceDurationMinutes==80));
            Assert.IsFalse(FlightMatcher.Recommend(catalog,"SIN_CITY",96).Any(r=>r.referenceDurationMinutes==80));
            Assert.IsEmpty(FlightMatcher.Recommend(catalog,"SIN_CITY",25));
        }

        [Test] public void MatcherHasNoRecommendationWhenOriginHasNoRoutes()
        {
            Assert.IsEmpty(FlightMatcher.Recommend(catalog, "PAR_CITY", 60));
        }

        [Test] public void D65T60AdaptsToFullFocusTimeButPreservesD()
        {
            var plan = JourneyProgressMath.Create(65, 60);
            Assert.IsTrue(plan.Adapted);
            Assert.AreEqual(65, plan.ReferenceDurationMinutes);
            Assert.AreEqual(3600, plan.SimulationTargetSeconds);
            var progress = JourneyProgressMath.Advance(plan, 0, 0, 3600, false);
            Assert.AreEqual(1, progress.Progress);
            Assert.IsTrue(progress.ArrivalEvent);
            Assert.IsTrue(progress.SessionComplete);
        }

        [TestCase(15)]
        [TestCase(90)]
        public void ShorterAndLongerFocusBothArriveAtSessionEnd(int minutes)
        {
            var plan = JourneyProgressMath.Create(65, minutes);
            var before = JourneyProgressMath.Advance(plan, 0, 0, minutes * 60d - 1, false);
            Assert.IsFalse(before.Arrived);
            Assert.IsFalse(before.SessionComplete);
            var arrival = JourneyProgressMath.Advance(plan, before.AccumulatedFocusSeconds,
                before.SessionFocusSeconds, 1, false);
            Assert.IsTrue(arrival.ArrivalEvent);
            Assert.IsTrue(arrival.SessionComplete);
            Assert.AreEqual(1, arrival.Progress);
        }

        [Test] public void ResumeKeepsLockedTargetAndOnlyCountsActiveSeconds()
        {
            var plan = JourneyProgressMath.Create(65, 20,
                lockedTargetSeconds: 3600);
            var paused = JourneyProgressMath.Advance(plan, 1200, 0, 0, false);
            Assert.AreEqual(1200, paused.AccumulatedFocusSeconds);
            var resumed = JourneyProgressMath.Advance(plan, 1200, 0, 600, false);
            Assert.AreEqual(0.5, resumed.Progress, 0.00001);
        }

        [Test] public void MigrationPreservesV1AndAllowsSeveralUnfinishedJourneys()
        {
            string legacy = Path.Combine(directory, "flight-archive-v1.json");
            string original = "{\"schemaVersion\":1,\"hasActive\":true,\"active\":{\"recordId\":\"old-1\",\"routeId\":\"SIN-NRT\",\"focusMinutes\":25,\"elapsedSeconds\":300}}";
            File.WriteAllText(legacy, original);
            string v2 = Path.Combine(directory, "journeys-v2.json");
            var store = new JourneyStoreV2(v2, legacy);
            Assert.IsTrue(store.Load(), store.LastError);
            Assert.AreEqual(original, File.ReadAllText(legacy));
            Assert.AreEqual(original, File.ReadAllText(legacy + ".pre-v2-backup"));
            Assert.AreEqual(1, store.Data.journeys.Count);
            Assert.IsTrue(store.Data.journeys[0].needsRouteResolution);
            Assert.AreEqual(0, store.Data.journeys[0].simulationTargetSeconds);
            Assert.IsTrue(store.Upsert(new JourneySnapshot {
                journeyId = "new-2", status = "paused", route = catalog.routes[0],
                referenceDurationMinutes = 65, simulationTargetSeconds = 3900
            }), store.LastError);
            var reloaded = new JourneyStoreV2(v2, legacy);
            Assert.IsTrue(reloaded.Load(), reloaded.LastError);
            Assert.AreEqual(2, reloaded.Data.journeys.Count);
            Assert.AreEqual("old-1", reloaded.Data.journeys[0].journeyId);
        }

        [Test] public void CorruptV2DoesNotGetOverwritten()
        {
            string v2 = Path.Combine(directory, "journeys-v2.json");
            File.WriteAllText(v2, "invalid");
            var store = new JourneyStoreV2(v2, Path.Combine(directory, "missing-v1.json"));
            Assert.IsFalse(store.Load());
            Assert.AreEqual("invalid", File.ReadAllText(v2));
        }

        [Test] public void LastArrivalOnlyUpdatesOnPersistedArrival()
        {
            var store = new JourneyStoreV2(Path.Combine(directory, "journeys-v2.json"),
                Path.Combine(directory, "missing-v1.json"));
            Assert.IsTrue(store.Load());
            Assert.IsTrue(store.Upsert(new JourneySnapshot {
                journeyId = "j1", status = "paused", simulationTargetSeconds = 3900,
                accumulatedFocusSeconds = 1200
            }));
            Assert.IsFalse(store.CommitArrival("j1", "KUL"));
            Assert.IsNull(store.Data.lastArrivalAirportId);
            store.Data.journeys[0].accumulatedFocusSeconds = 3900;
            Assert.IsTrue(store.CommitArrival("j1", "KUL"));
            Assert.AreEqual("KUL", new JourneyStoreV2(Path.Combine(directory, "journeys-v2.json"),
                "missing").LoadAndGetArrivalForTest());
        }
    }

    internal static class JourneyStoreTestExtensions
    {
        public static string LoadAndGetArrivalForTest(this JourneyStoreV2 store)
        { Assert.IsTrue(store.Load(), store.LastError); return store.Data.lastArrivalAirportId; }
    }
}
