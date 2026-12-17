using System;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEngine;
namespace AirplaneMode.PassportV4
{
 public enum PassportDeparturePolicy { LastArrivalCity, HomeAirport }
 [Serializable] public sealed class PassportProfileData
 {
  public int schemaVersion=1;
  public string profileId,displayName="Traveler",avatarId="default",createdAtUtc,membershipDateSource;
  public string homeAirportId="",legacyHomeCityId="";
  public PassportDeparturePolicy departurePolicy=PassportDeparturePolicy.LastArrivalCity;
  public PassportProfileData Copy()=>JsonUtility.FromJson<PassportProfileData>(JsonUtility.ToJson(this));
 }
 [Serializable] public sealed class PassportNavigationData
 {
  public int schemaVersion=1;
  public string safePage="P01";
  public string selectedJourneyId,selectedTicketId;
  public string[] sources=Array.Empty<string>();
 }
 // Dedicated local JSON transactions. Never rewrites the flight archive or route catalogue.
 public sealed class PassportJsonFile<T> where T:class
 {
  public readonly string PathName;
  readonly Func<T,bool> validate;
  public string Error {get;private set;}
  public string RecoverySource {get;private set;}
  public bool HasAnyFile=>File.Exists(PathName)||File.Exists(PathName+".bak")||File.Exists(PathName+".tmp");
  public PassportJsonFile(string path,Func<T,bool> valid){PathName=path;validate=valid;}
  bool Read(string path,out T data){data=null;try{string json=File.ReadAllText(path);if(!json.TrimStart().StartsWith("{")||!json.Contains("\"schemaVersion\""))throw new InvalidDataException("Missing schema");data=JsonUtility.FromJson<T>(json);if(data==null||!validate(data))throw new InvalidDataException("Invalid schema or values");return true;}catch(Exception ex){Error=ex.GetType().Name;return false;}}
  public bool Load(out T data){RecoverySource=null;Error=null;data=null;foreach(string suffix in new[]{"",".bak",".tmp"})if(File.Exists(PathName+suffix)&&Read(PathName+suffix,out data)){RecoverySource=suffix.Length==0?null:suffix;Error=null;return true;}return false;}
  public bool Save(T data)
  {
   if(data==null||!validate(data)){Error="Invalid data";return false;}
   try{
    Directory.CreateDirectory(System.IO.Path.GetDirectoryName(System.IO.Path.GetFullPath(PathName)));
    bool validPrimary=!File.Exists(PathName)||Read(PathName,out _);
    if(!validPrimary)File.Copy(PathName,PathName+".corrupt-"+DateTime.UtcNow.ToString("yyyyMMddHHmmssfff"),false);
    string temp=PathName+".tmp";File.WriteAllText(temp,JsonUtility.ToJson(data,true));
    if(File.Exists(PathName)){try{File.Replace(temp,PathName,validPrimary?PathName+".bak":null);}catch(PlatformNotSupportedException){if(validPrimary)File.Copy(PathName,PathName+".bak",true);File.Copy(temp,PathName,true);File.Delete(temp);}}
    else File.Move(temp,PathName);
    Error=null;RecoverySource=null;return true;
   }catch(Exception ex){Error=ex.GetType().Name;return false;}
  }
 }
 public sealed class PassportProfileStore
 {
  public const string ProfileFile="passport-profile-v4.json",NavigationFile="passport-navigation-v4.json";
  public PassportProfileData Data {get;private set;}
  public readonly PassportJsonFile<PassportProfileData> File;
  public string Error=>File.Error;
  public PassportProfileStore(string directory){File=new PassportJsonFile<PassportProfileData>(System.IO.Path.Combine(directory,ProfileFile),Valid);}
  public static bool ValidName(string input)=>!string.IsNullOrWhiteSpace(input)&&!input.Any(char.IsControl)&&new StringInfo(input.Trim().Normalize()).LengthInTextElements<=24;
  public static bool Valid(PassportProfileData p)=>p.schemaVersion==1&&!string.IsNullOrWhiteSpace(p.profileId)&&ValidName(p.displayName)&&!string.IsNullOrWhiteSpace(p.avatarId)&&
   DateTimeOffset.TryParse(p.createdAtUtc,CultureInfo.InvariantCulture,DateTimeStyles.None,out _)&&!string.IsNullOrEmpty(p.membershipDateSource)&&Enum.IsDefined(typeof(PassportDeparturePolicy),p.departurePolicy);
  public bool LoadOrCreate(DateTime utcNow,string legacyHomeCityId,bool legacyUser,PassportAirportDirectory directory)
  {
   if(File.Load(out var existing)){Data=existing;return true;}
   if(File.HasAnyFile)return false; // A broken archive is not a new user.
   var data=new PassportProfileData{profileId=Guid.NewGuid().ToString("N"),createdAtUtc=utcNow.ToUniversalTime().ToString("O"),membershipDateSource=legacyUser?"v4-migration-first-use":"v4-first-use",legacyHomeCityId=legacyHomeCityId??""};
   var candidates=directory?.AirportsOfCity(legacyHomeCityId).ToArray();if(candidates?.Length==1)data.homeAirportId=candidates[0].airportId;
   if(!File.Save(data))return false;Data=data;return true;
  }
  public bool Commit(PassportProfileData draft){var value=draft.Copy();value.displayName=value.displayName.Trim().Normalize();if(!File.Save(value))return false;Data=value;return true;}
 }
}


