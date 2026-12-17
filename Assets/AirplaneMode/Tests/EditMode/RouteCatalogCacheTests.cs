using System;
using System.IO;
using NUnit.Framework;
using UnityEngine;
namespace AirplaneMode.FlightSelection.Tests
{
 public sealed class RouteCatalogCacheTests
 {
  [Test] public void RejectedCatalogNeverOverwritesPreviousCache()
  {
   string dir=Path.Combine(Application.temporaryCachePath,"route-cache-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(dir);string path=Path.Combine(dir,"routes.json");
   try{
    string fixture=File.ReadAllText(Path.Combine(Application.dataPath,"AirplaneMode/Data/FlightSelection/Fixtures/demo-routes.json"));
    File.WriteAllText(path,"preserve-existing-bytes");
    Assert.Throws<InvalidOperationException>(()=>RouteCatalogCache.Save(path,fixture,DateTime.UtcNow));
    Assert.AreEqual("preserve-existing-bytes",File.ReadAllText(path));
   }finally{Directory.Delete(dir,true);}
  }
  [Test] public void ValidatedCacheRoundTripsWithoutDemoAndPreservesBackup()
  {
   string dir=Path.Combine(Application.temporaryCachePath,"route-cache-"+Guid.NewGuid().ToString("N"));string path=Path.Combine(dir,"routes.json");
   try{
    // Schema-only test; these invented records are never a production source.
    var data=RouteCatalogValidation.Parse(File.ReadAllText(Path.Combine(Application.dataPath,"AirplaneMode/Data/FlightSelection/Fixtures/demo-routes.json")));
    data.demoData=false;foreach(var route in data.routes)route.durationType="scheduledBlock";
    string json=JsonUtility.ToJson(data);RouteCatalogCache.Save(path,json,DateTime.UtcNow);
    Assert.IsFalse(RouteCatalogCache.Load(path,DateTime.UtcNow).IsDemo);
    RouteCatalogCache.Save(path,json,DateTime.UtcNow);Assert.AreEqual(json,File.ReadAllText(path+".bak"));
   }finally{if(Directory.Exists(dir))Directory.Delete(dir,true);}
  }
 }
}
