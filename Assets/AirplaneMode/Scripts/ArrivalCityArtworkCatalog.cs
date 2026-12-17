using System;
using System.Linq;
using AirplaneMode.PassportV4;
using UnityEngine;

namespace AirplaneMode.Archive
{
    [Serializable]
    public sealed class ArrivalCityArtwork
    {
        public string city;
        public string[] airportCodes = Array.Empty<string>();
        public Texture2D normal;
        public Texture2D alpha;
        public bool Complete => normal != null && alpha != null;
    }

    public sealed class ArrivalCityArtworkCatalog : ScriptableObject
    {
        public const string ResourceName = "ArrivalCityArtwork";
        public ArrivalCityArtwork[] cities = Array.Empty<ArrivalCityArtwork>();

        public static ArrivalCityArtworkCatalog Load() => Resources.Load<ArrivalCityArtworkCatalog>(ResourceName);

        public static string CityKey(string name)
        {
            if (string.IsNullOrWhiteSpace(name)) return "";
            return new string(PassportAirportDirectory.Fold(name).Where(char.IsLetterOrDigit).ToArray());
        }

        public static bool IsAirportCode(string value) =>
            value != null && value.Length == 3 && value.All(c => c >= 'A' && c <= 'Z');

        public ArrivalCityArtwork Find(string destinationCity, string airportCode = null)
        {
            if (!string.IsNullOrWhiteSpace(airportCode))
            {
                string code = airportCode.Trim().ToUpperInvariant();
                return Array.Find(cities, entry => Array.Exists(entry.airportCodes,
                    id => string.Equals(id, code, StringComparison.OrdinalIgnoreCase)));
            }

            string key = CityKey(destinationCity);
            if (key.Length == 0) return null;
            ArrivalCityArtwork match = null;
            foreach (var entry in cities)
            {
                if (CityKey(entry.city) != key) continue;
                if (match != null) return null;
                match = entry;
            }
            return match;
        }
    }
}
