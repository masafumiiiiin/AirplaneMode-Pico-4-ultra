using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using AirplaneMode.FlightSelection;
namespace AirplaneMode.PassportV4
{
 public sealed class PassportAirportDirectory
 {
  public const int AllRegions = 6;
  public static readonly string[] Regions={"Asia","Europe","North America","South America","Oceania","Africa","All"};
  static readonly HashSet<string> SouthAmerica=new("AR BO BR CL CO EC FK GF GY PE PY SR UY VE GS".Split(' '));
  public readonly RouteCatalogData Catalog;
  readonly Dictionary<string,CityRecord> cities;
  readonly Dictionary<string,AirportRecord> airports;
  readonly Dictionary<string,string> search=new();
  readonly Dictionary<string,string> countryNames=new();
  static readonly Dictionary<string,string> CityAliases=new(){["Tokyo"]="东京 東京",["Singapore"]="新加坡",["Paris"]="巴黎",["London"]="伦敦 倫敦",["Shanghai"]="上海",["Beijing"]="北京",["Hong Kong"]="香港",["New York"]="纽约 紐約",["Osaka"]="大阪",["Seoul"]="首尔 首爾",["Sydney"]="悉尼 雪梨",["Bangkok"]="曼谷",["Dubai"]="迪拜 杜拜",["Taipei"]="台北 臺北"};
  static readonly Dictionary<string,string> AirportAliases=new(){["NRT"]="Tokyo 东京 東京 成田 Narita",["HND"]="Tokyo 东京 東京 羽田 Haneda",["EWR"]="New York 纽约 紐約 Newark",["LGW"]="London 伦敦 倫敦 Gatwick",["LHR"]="London 伦敦 倫敦 Heathrow"};
  public PassportAirportDirectory(RouteCatalogData data){Catalog=data??throw new ArgumentNullException(nameof(data));cities=(data.cities??Array.Empty<CityRecord>()).GroupBy(c=>c.cityId).ToDictionary(g=>g.Key,g=>g.First());airports=(data.airports??Array.Empty<AirportRecord>()).GroupBy(a=>a.airportId).ToDictionary(g=>g.Key,g=>g.First());
   foreach(var a in airports.Values){var c=City(a);string country=Country(c?.countryCode);string native="";try{native=new RegionInfo(c.countryCode).NativeName;}catch{}CityAliases.TryGetValue(c?.name??"",out string alias);AirportAliases.TryGetValue(a.airportId,out string airportAlias);search[a.airportId]=Fold(string.Join(" ",a.airportId,a.name,c?.name,c?.countryCode,country,native,alias,airportAlias,c?.searchAliases==null?"":string.Join(" ",c.searchAliases)));}}
  public AirportRecord Airport(string id)=>!string.IsNullOrEmpty(id)&&airports.TryGetValue(id,out var a)?a:null;
  public CityRecord City(AirportRecord a)=>a!=null&&cities.TryGetValue(a.cityId,out var c)?c:null;
  public IEnumerable<AirportRecord> AirportsOfCity(string id)=>airports.Values.Where(a=>a.cityId==id&&!string.IsNullOrEmpty(id));
  public string Region(AirportRecord a){var c=City(a);return c?.continentId=="Americas"?(SouthAmerica.Contains(c.countryCode)?"South America":"North America"):c?.continentId??"";}
  public string Country(string code){if(string.IsNullOrEmpty(code))return "Unknown country";if(countryNames.TryGetValue(code,out var name))return name;name=AirplaneMode.Flights.FlightSelectionPanelController.CountryName(code);return countryNames[code]=name;}
  public IEnumerable<AirportRecord> Query(string region,string query,bool global)
  {string key=Fold(query??"");IEnumerable<AirportRecord> candidates=airports.TryGetValue(key,out var exact)?new[]{exact}:airports.Values;return candidates.Where(a=>City(a)!=null&&(global||Region(a)==region)&&(key.Length==0||search[a.airportId].Contains(key))).OrderBy(a=>Country(City(a).countryCode),StringComparer.OrdinalIgnoreCase).ThenBy(a=>City(a).name,StringComparer.OrdinalIgnoreCase).ThenBy(a=>a.airportId,StringComparer.Ordinal);}
  public string Describe(string id){var a=Airport(id);return a==null?"Choose home airport":a.airportId+" · "+City(a)?.name;}
  public static string Fold(string s){var b=new StringBuilder();foreach(char c in s.Normalize(NormalizationForm.FormD))if(CharUnicodeInfo.GetUnicodeCategory(c)!=UnicodeCategory.NonSpacingMark)b.Append(char.ToUpperInvariant(c));return b.ToString().Normalize();}
 }
}


