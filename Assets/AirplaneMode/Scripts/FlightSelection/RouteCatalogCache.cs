using System;
using System.IO;

namespace AirplaneMode.FlightSelection
{
    // Validation is structural/provenance validation, not a claim that a publisher licensed the data.
    public static class RouteCatalogCache
    {
        public static RouteRepository Load(string path,DateTime nowUtc)=>new RouteRepository(File.ReadAllText(path),false,nowUtc);
        public static void Save(string path,string json,DateTime nowUtc)
        {
            _=new RouteRepository(json,false,nowUtc); // Reject demo, invalid, mixed or expired data before touching the cache.
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path)));
            string temp=path+".tmp";File.WriteAllText(temp,json);
            if(File.Exists(path))File.Replace(temp,path,path+".bak");else File.Move(temp,path);
        }
    }
}
