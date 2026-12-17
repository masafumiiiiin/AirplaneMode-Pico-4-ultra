using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
namespace AirplaneMode.FlightSelection.Tests
{
 public sealed class OfflineReferenceLibraryTests
 {
  static RouteCatalogData Samples()
  {
   var d=RouteCatalogValidation.Parse(File.ReadAllText(Path.Combine(Application.dataPath,"AirplaneMode/Data/FlightSelection/Fixtures/demo-routes.json")));
   d.demoData=false;var original=d.routes[0];
   d.routes=new[]{60,65,65,70}.Select((duration,i)=>{var r=JsonUtility.FromJson<RouteRecord>(JsonUtility.ToJson(original));r.routeId="test-"+i;r.referenceDurationMinutes=duration;r.durationType="scheduledBlock";r.departureUtc="2020-01-0"+(i+1)+"T00:00:00Z";r.retrievedAtUtc="2020-01-01T00:00:00Z";r.validToUtc="2020-01-02T00:00:00Z";return r;}).ToArray();return d;
  }
  [Test]public void ModeIsObservedAndDuplicateInstancesDoNotInflateCounts()
  {
   var d=Samples();d.routes=d.routes.Concat(new[]{d.routes[1]}).ToArray();var lib=OfflineReferenceLibrary.Build(d);var r=lib.routes.Single();
   Assert.AreEqual(65,r.referenceDurationMinutes);Assert.AreEqual(4,r.sampleCount);Assert.AreEqual(60,r.observedMinimumMinutes);Assert.AreEqual(70,r.observedMaximumMinutes);
   Assert.IsTrue(lib.statisticalReference);Assert.IsNull(r.validToUtc);Assert.AreEqual("scheduledBlock",r.durationType);
  }
  [Test]public void MergeRetainsHistoricalObservationsWithoutNetworkTtlAndIsIdempotent()
  {
   string folder=Path.Combine(Application.temporaryCachePath,"reference-test-"+Guid.NewGuid().ToString("N"));
   try{var d=Samples();var a=OfflineReferenceLibrary.MergeAndBuild(folder,d,"query");var b=OfflineReferenceLibrary.MergeAndBuild(folder,d,"query");
    Assert.AreEqual(a.routes.Single().sampleCount,b.routes.Single().sampleCount);Assert.AreEqual(4,b.routes.Single().sampleCount);
    Assert.AreEqual(1,OfflineReferenceLibrary.LoadObservations(Path.Combine(folder,OfflineReferenceLibrary.ObservationsFile)).completedQueries.Length);
    Assert.DoesNotThrow(()=>RouteCatalogCache.Load(Path.Combine(folder,OfflineReferenceLibrary.LibraryFile),DateTime.UtcNow));
   }finally{if(Directory.Exists(folder))Directory.Delete(folder,true);}
  }
  [Test]public void RefusesDemoOrRepeatedAggregation()
  {
   var d=Samples();d.demoData=true;Assert.Throws<InvalidOperationException>(()=>OfflineReferenceLibrary.Build(d));
   d.demoData=false;d.statisticalReference=true;Assert.Throws<InvalidOperationException>(()=>OfflineReferenceLibrary.Build(d));
  }
  [Test]public void CorruptObservationStoreCannotBeSilentlyOverwritten()
  {
   string folder=Path.Combine(Application.temporaryCachePath,"reference-test-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(folder);
   string p=Path.Combine(folder,OfflineReferenceLibrary.ObservationsFile);File.WriteAllText(p,"broken bytes");
   try{Assert.Throws<InvalidDataException>(()=>OfflineReferenceLibrary.MergeAndBuild(folder,Samples()));Assert.AreEqual("broken bytes",File.ReadAllText(p));}
   finally{Directory.Delete(folder,true);}
  }
 }
}
