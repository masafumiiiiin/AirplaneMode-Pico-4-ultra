using System;
using System.IO;
using UnityEngine;
namespace AirplaneMode.PassportV4 {
 [Serializable] public sealed class PassportSettingsData {
  public int schemaVersion=1; public string language="en"; public bool ambience=true,spatialReminders=true,endSound=true,reduceMotion=false; public float ambienceVolume=.045f,uiScale=1; public int windowSide=0,meal=0,defaultDrink=0;
 }
 public sealed class PassportSettingsStore {
  public const string FileName="passport-settings-v4.json"; public readonly PassportJsonFile<PassportSettingsData> File; public PassportSettingsData Data{get;private set;}
  public PassportSettingsStore(string directory){File=new PassportJsonFile<PassportSettingsData>(Path.Combine(directory,FileName),Valid);}
  public static bool Valid(PassportSettingsData d)=>d.schemaVersion==1&&(d.language=="en"||d.language=="zh")&&!float.IsNaN(d.ambienceVolume)&&d.ambienceVolume>=0&&d.ambienceVolume<=.25f&&!float.IsNaN(d.uiScale)&&d.uiScale>=.75f&&d.uiScale<=1.25f&&d.windowSide>=0&&d.windowSide<=1&&d.defaultDrink>=0&&d.defaultDrink<=(int)AirplaneMode.CheckIn.DrinkChoice.Off;
  public bool Load(){if(File.Load(out var value)){Data=value;return true;}if(File.HasAnyFile)return false;Data=new PassportSettingsData();return true;}
  public bool Save(PassportSettingsData value){if(!File.Save(value))return false;Data=JsonUtility.FromJson<PassportSettingsData>(JsonUtility.ToJson(value));return true;}
 }
}
