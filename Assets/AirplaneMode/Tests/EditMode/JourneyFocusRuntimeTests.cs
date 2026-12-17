using System;
using System.IO;
using NUnit.Framework;
using UnityEngine;
namespace AirplaneMode.FlightSelection.Tests
{
    public sealed class JourneyFocusRuntimeTests
    {
        string folder;JourneyStoreV2 store;JourneyFocusRuntime runtime;
        [SetUp]public void Setup(){folder=Path.Combine(Application.temporaryCachePath,"focus-runtime-"+Guid.NewGuid().ToString("N"));store=new JourneyStoreV2(Path.Combine(folder,"v2.json"),Path.Combine(folder,"v1.json"));Assert.IsTrue(store.Load());runtime=new JourneyFocusRuntime(store);}
        [TearDown]public void Cleanup(){if(Directory.Exists(folder))Directory.Delete(folder,true);}
        static RouteRecord Route()=>new RouteRecord{routeId="source",originAirportId="A",destinationAirportId="B",referenceDurationMinutes=65,sourceName="Test fixture only"};
        [TestCase(JourneyMode.FocusFlight,15)]
        [TestCase(JourneyMode.FocusFlight,90)]
        [TestCase(JourneyMode.DestinationJourney,15)]
        [TestCase(JourneyMode.DestinationJourney,90)]
        public void NewJourneyArrivesExactlyOnceAtFocusEnd(JourneyMode mode,int minutes)
        {
            var s=runtime.Begin(Route(),minutes,mode,null);
            Assert.AreEqual(minutes*60d,s.simulationTargetSeconds);
            Assert.IsTrue(runtime.Advance(s.journeyId,minutes*60d,true,out var progress));
            Assert.IsTrue(progress.ArrivalEvent);
            Assert.IsTrue(progress.SessionComplete);
            Assert.AreEqual("B",store.Data.lastArrivalAirportId);
            Assert.AreEqual(65,store.Data.journeys[0].referenceDurationMinutes);
            Assert.IsTrue(runtime.Advance(s.journeyId,10,true,out progress));
            Assert.IsFalse(progress.ArrivalEvent);
            Assert.AreEqual(minutes*60d,progress.AccumulatedFocusSeconds);
        }

        [Test] public void InterruptedJourneyKeepsItsOriginalFocusAndArrivalBudget()
        {
            var s=runtime.Begin(Route(),60,JourneyMode.FocusFlight,null);
            Assert.IsTrue(runtime.Advance(s.journeyId,300,true,out _));
            Assert.IsTrue(runtime.Pause(s.journeyId));
            Assert.IsTrue(store.Load());
            Assert.IsTrue(runtime.Resume(s.journeyId,25));
            Assert.AreEqual(60,store.Data.journeys[0].sessionFocusMinutes);
            Assert.AreEqual(300,store.Data.journeys[0].sessionFocusSeconds);
            Assert.IsTrue(runtime.Advance(s.journeyId,3300,true,out var progress));
            Assert.IsTrue(progress.ArrivalEvent);
            Assert.IsTrue(progress.SessionComplete);
        }
        [Test]public void PausedOrInactiveTimeDoesNotAdvanceAndOtherJourneysRemain(){var a=runtime.Begin(Route(),15,JourneyMode.DestinationJourney,null);var b=runtime.Begin(Route(),90,JourneyMode.DestinationJourney,null);runtime.Pause(a.journeyId);runtime.Advance(a.journeyId,999,true,out var p);Assert.AreEqual(0,p.AccumulatedFocusSeconds);runtime.Advance(b.journeyId,999,false,out p);Assert.AreEqual(0,p.AccumulatedFocusSeconds);Assert.AreEqual(2,store.Data.journeys.Count);}
    }
}
