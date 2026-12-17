using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
namespace AirplaneMode.PassportV4
{
 public enum PassportPage { P01,P02,P03,P04,L01,L02,L03,L04,L05,T01,T02,T03,T04,T05,S01,S02,S03,S04,S05,S06 }
 // Source-aware in-memory navigation; durable profile/navigation storage belongs to Phase2.
 [Serializable]public sealed class PassportNavigationStack
 {
  public PassportPage current=PassportPage.P01,safe=PassportPage.P01;
  readonly Stack<PassportPage> sources=new();
  public int Depth=>sources.Count;
  internal PassportPage TicketFilterPage
  {
   get
   {
    if(current==PassportPage.T02)return PassportPage.T02;
    if(current<PassportPage.T03||current>PassportPage.T05)return PassportPage.T01;
    foreach(var source in sources)
    {
     if(source==PassportPage.T02)return PassportPage.T02;
     if(source<PassportPage.T03||source>PassportPage.T05)break;
    }
    return PassportPage.T01;
   }
  }
  public static bool Secondary(PassportPage p)=>p==PassportPage.P02||p==PassportPage.P03||p==PassportPage.P04||p>=PassportPage.L02&&p<=PassportPage.L05||p==PassportPage.S05||p==PassportPage.S06;
  public static PassportPage Safe(PassportPage p)=>p==PassportPage.P02?PassportPage.P01:p==PassportPage.P04?PassportPage.P03:p>=PassportPage.T03&&p<=PassportPage.T05?PassportPage.T01:p==PassportPage.S05||p==PassportPage.S06?PassportPage.S04:p==PassportPage.L05?PassportPage.L01:p;
  public void Restore(string page,string[] sourcePages){sources.Clear();if(!Enum.TryParse(page,out PassportPage p)||!Enum.IsDefined(typeof(PassportPage),p))p=PassportPage.P01;current=Safe(p);safe=current;foreach(var value in (sourcePages??Array.Empty<string>()).Reverse())if(Enum.TryParse(value,out PassportPage source)&&Enum.IsDefined(typeof(PassportPage),source))sources.Push(Safe(source));SanitizeSources();}
  public PassportNavigationData SnapshotSafe(){var copy=new PassportNavigationStack{current=current,safe=safe};foreach(var p in sources.Reverse())copy.sources.Push(p);copy.Close();return new PassportNavigationData{safePage=copy.current.ToString(),sources=copy.sources.Take(24).Select(p=>p.ToString()).ToArray()};}
  public void Go(PassportPage next){if(next==current)return;sources.Push(current);current=next;safe=Safe(next);}
  public void Tab(PassportPage next){sources.Clear();current=next;safe=Safe(next);}
  public void Back(){if(sources.Count>0)current=sources.Pop();else current=current==PassportPage.P04?PassportPage.P03:current==PassportPage.P02||current==PassportPage.P03?PassportPage.P01:current>=PassportPage.S01?PassportPage.S04:PassportPage.L01;safe=Safe(current);}
  void SanitizeSources(){var safeSources=new List<PassportPage>();PassportPage previous=current;foreach(var source in sources){var value=Safe(source);if(value==previous)continue;safeSources.Add(value);previous=value;}sources.Clear();foreach(var value in safeSources.AsEnumerable().Reverse())sources.Push(value); }
  public void Close(){safe=Safe(current);if(safe!=current){while(sources.Count>0&&sources.Peek()!=safe)sources.Pop();if(sources.Count>0)sources.Pop();}current=safe;SanitizeSources();}
 }
}



