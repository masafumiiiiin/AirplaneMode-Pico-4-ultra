using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;
namespace AirplaneMode.FlightSelection
{
 [Serializable]public sealed class OagDownloadState {public string queryUrl,nextUrl,updatedAtUtc;public OagPage[] pages;public bool complete;}
 public static class OagDownloadCheckpoint
 {
  public static string FilePath(string directory,string queryUrl)
  {
   using(var sha=SHA256.Create()){string hash=BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(queryUrl))).Replace("-","").Substring(0,24);return Path.Combine(directory,"oag-download-"+hash+".json");}
  }
  public static OagDownloadState Load(string path,string queryUrl,DateTime nowUtc)
  {
   if(!File.Exists(path))return null;
   try{
    var state=JsonUtility.FromJson<OagDownloadState>(File.ReadAllText(path));
    if(state==null||state.queryUrl!=queryUrl||state.pages==null||state.pages.Length==0||state.pages.Length>200||!DateTime.TryParse(state.updatedAtUtc,out var stamp)||nowUtc-stamp.ToUniversalTime()>TimeSpan.FromHours(2))return null;
    if(!state.complete)OagResponseMapper.ValidatePageUri(state.nextUrl,new Uri(queryUrl));
    foreach(var page in state.pages)if(page?.data==null)return null;
    return state;
   }catch(Exception){return null;}
  }
  public static void Save(string path,OagDownloadState state)
  {
   Directory.CreateDirectory(Path.GetDirectoryName(path));string temp=path+".tmp";File.WriteAllText(temp,JsonUtility.ToJson(state));
   if(File.Exists(path))File.Replace(temp,path,path+".bak");else File.Move(temp,path);
  }
  public static void Clear(string path){foreach(var suffix in new[]{"",".bak",".tmp"})if(File.Exists(path+suffix))File.Delete(path+suffix);}
 }
}
