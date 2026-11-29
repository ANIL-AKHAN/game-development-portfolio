// Independent P6 route acceptance. Root alone owns Unity execution.
#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using Object=UnityEngine.Object;
namespace MetroDrift.Editor
{
 public static class MetroCityRouteRules
 {
  [Serializable] sealed class Result
  {
   public string utc,error,environment="Unity Edit execution required; no rendering/device claim";
   public bool success; public int legacyValues,variantPairs,witnesses,steps,upperRoutes,railAlternatives,sideCollisions;
   public string[] checks;
  }
  static readonly List<string> checks=new List<string>();
  static void Need(bool b,string m){if(!b)throw new InvalidOperationException(m);}
  static string DraftPath=>Path.GetFullPath(Path.Combine(Application.dataPath,"../../..","planlama/g05_sehir_20261127/drafts/P6-QA"));
  public static void Run()
  {
   checks.Clear(); var r=new Result{utc=DateTime.UtcNow.ToString("O")}; MetroRoute route=null;
   try
   {
    var source=AssetDatabase.LoadAssetAtPath<MetroRoute>(MetroProjectSetup.Root+"Settings/StationRoute.asset");
    Need(source,"Exact saved StationRoute required");route=Object.Instantiate(source);
    route.firstSpeed=route.secondSpeed=18;route.accelerationAt=0;
    Legacy(r);LegacyGeometry(route);Bags();Variants(route,r);
    foreach(int hz in new[]{30,60,120})
    {
     for(int seed=0;seed<1000;seed++)Witness(route,seed,hz,r);
     for(int pattern=10;pattern<16;pattern++)for(int variant=0;variant<2;variant++)Upper(route,pattern,variant,hz,r);
    }
    DailyPreservation(route);r.success=true;
   }
   catch(Exception e){r.error=e.ToString();Debug.LogException(e);}
   finally
   {
    if(route)Object.DestroyImmediate(route);r.checks=checks.ToArray();
    string path=Path.GetFullPath(Path.Combine(Application.dataPath,"../QA"));Directory.CreateDirectory(path);
    File.WriteAllText(Path.Combine(path,"p6-route-rule-results.json"),JsonUtility.ToJson(r,true));
    if(Application.isBatchMode)EditorApplication.Exit(r.success?0:1);
   }
  }
  static void Legacy(Result r)
  {
   var lines=File.ReadAllLines(Path.Combine(DraftPath,"rev1-seeds-0-99-chunks-0-39.csv"));
   Need(lines.Length==100,"Frozen P0 fixture must contain100 seeds");
   for(int seed=0;seed<100;seed++)
   {
    var row=lines[seed].Split(',');Need(row.Length==40,"Frozen fixture row size");
    for(int chunk=0;chunk<40;chunk++)
    {
     int old=int.Parse(row[chunk],CultureInfo.InvariantCulture);
     Need(MetroChunkCatalog.PatternAt(seed,chunk)==old && MetroChunkCatalog.PatternAt(seed,chunk,1)==old,
      "Legacy P0 numerical sequence changed seed="+seed+" chunk="+chunk);r.legacyValues++;
    }
   }
   checks.Add("4000 explicit rev1 and legacy overload values equal frozen P0 archive fixture");
  }
  static void LegacyGeometry(MetroRoute current)
  {
   var old=ScriptableObject.CreateInstance<MetroRoute>();
   try
   {
    JsonUtility.FromJsonOverwrite(File.ReadAllText(Path.Combine(DraftPath,"p0-station-route.json")),old);
    for(int seed=0;seed<100;seed++)for(int chunk=0;chunk<40;chunk++)
    {
     int pattern=P0Frozen.MetroChunkCatalog.PatternAt(seed,chunk);
     var expected=P0Frozen.MetroChunkCatalog.Create(old,pattern,chunk);
     var actual=MetroChunkCatalog.Create(current,pattern,chunk,1,seed);
     Need(Physical(expected,false)==Physical(actual,false)&&expected.Length==actual.Length,
      "Archived P0 full item geometry differs seed="+seed+" chunk="+chunk+" pattern="+pattern);
     for(int i=0;i<actual.Length;i++)Need(expected[i].instanceId==actual[i].instanceId&&
      expected[i].templateIndex==actual[i].templateIndex&&expected[i].power==actual[i].power,
      "Archived P0 stable identity/template/power differs");
    }
    checks.Add("4000 rev1 item arrays match frozen P0 catalog/dynamic/branch and frozen saved route geometry");
   }
   finally{Object.DestroyImmediate(old);}
  }
  static void Bags()
  {
   foreach(int seed in new[]{0,1,-1,int.MinValue,int.MaxValue,20261127})
   for(long bag=0;bag<40;bag++)
   {
    var seen=new HashSet<int>();
    for(int j=0;j<16;j++)
    {
     long chunk=bag*16+j;int a=MetroChunkCatalog.PatternAt(seed,chunk,2);
     Need(a>=0&&a<16&&seen.Add(a),"Rev2 bag missing/duplicate item");
     Need(a==MetroChunkCatalog.PatternAt(seed,chunk,2),"Rev2 nondeterminism");
     if(chunk>0)Need(a!=MetroChunkCatalog.PatternAt(seed,chunk-1,2),"Rev2 seam repetition");
    }
   }
   checks.Add("Rev2 sixteen-pattern deterministic complete bags, including negative/extreme seeds and seams");
  }
  static string Physical(RouteItem[] items,bool unmirror)
  {
   return string.Join("|",items.Select(i=>string.Join(",",(int)i.kind,unmirror?-i.lane:i.lane,
    i.z.ToString("R",CultureInfo.InvariantCulture),i.y.ToString("R",CultureInfo.InvariantCulture),
    i.height.ToString("R",CultureInfo.InvariantCulture),i.length.ToString("R",CultureInfo.InvariantCulture),
    i.ramp.ToString("R",CultureInfo.InvariantCulture))).OrderBy(x=>x,StringComparer.Ordinal));
  }
  static void Variants(MetroRoute route,Result r)
  {
   string source=JsonUtility.ToJson(route);
   for(int p=10;p<16;p++)
   {
    var a=MetroCityChunks.Create(route,p,0,0);var b=MetroCityChunks.Create(route,p,0,1);
    Need(Physical(a,false)!=Physical(b,true),"Variant is merely mirrored, physical coordinates unchanged pattern="+p);
    foreach(var items in new[]{a,b})
    {
     MetroRouteFairness.Validate(route,items,18,30);
     Need(items.Length<=96&&items.Select(i=>i.instanceId).Distinct().Count()==items.Length,"Identity/item budget");
     Need(items.All(i=>i.instanceId!=0&&!i.hit&&!i.collected&&!i.passed),"Fresh item state");
     Need(items.All(i=>i.z>=24&&i.z+i.length<=96),"Quiet boundaries");
     for(float z=0;z<=120;z+=.25f)
      Need(!items.Any(i=>i.lane==0&&i.kind!=ItemKind.Coin&&z>=i.z&&z<=i.z+i.length),"Declared lower lane blocked");
    }
    r.variantPairs++;
   }
   Need(source==JsonUtility.ToJson(route),"City creation mutated authored source");
   checks.Add("Six physical variant pairs differ even after mirror normalization; actual fairness guard and source immutability");
  }
  internal static MetroRunDefinition Definition(int seed,float end,int revision,RouteItem[] items=null)
  {
   return new MetroRunDefinition("p6-witness-"+seed,"P6 acceptance",items==null?MetroMode.Endless:MetroMode.Career,
    -1,0,end,0,items??Array.Empty<RouteItem>(),Array.Empty<float>(),seed,
    firstPowerDistance:end+240,powerInterval:240,speedCap:18,routeRevision:revision);
  }
  internal static void Drive(MetroRun run)
  {
   long chunk=(long)Math.Floor(run.Distance/120);float local=run.Distance-chunk*120;
   var a=MetroChunkCatalog.Descriptor(MetroChunkCatalog.PatternAt(run.Definition.Seed,chunk,run.Definition.RouteRevision));
   var b=MetroChunkCatalog.Descriptor(MetroChunkCatalog.PatternAt(run.Definition.Seed,chunk+1,run.Definition.RouteRevision));
   int target=local<a.TurnAt?a.EntryLane:local<96?a.ExitLane:b.EntryLane;
   if(Mathf.Abs(run.X-run.Target)<=.001f&&run.Target!=target)Need(run.Move(Math.Sign(target-run.Target)),"Real lane command rejected");
  }
  static void Witness(MetroRoute route,int seed,int hz,Result r)
  {
   // Start at zero. Never teleport to seam, change X, clear hazards or grant shield.
   float end=(seed%32+2)*120;
   var run=new MetroRun(route,Definition(seed,end,2)){Phase=RunPhase.Running};
   for(int n=0;n<hz*(Mathf.CeilToInt(end/18)+2)&&run.Phase==RunPhase.Running;n++)
   {Drive(run);run.Step(1f/hz);r.steps++;Need(run.Items.Count<=96,"Actual active item budget");}
   Need(run.Won&&run.EndReason==MetroEndReason.Completed&&run.ShieldBlocks==0,
    "No real rev2 witness seed="+seed+" hz="+hz+" distance="+run.Distance+" reason="+run.Reason);
   r.witnesses++;
  }
  static void Upper(MetroRoute route,int pattern,int variant,int hz,Result r)
  {
   var items=MetroCityChunks.Create(route,pattern,0,variant);
   var platform=items.FirstOrDefault(i=>i.kind==ItemKind.Platform);
   if(platform==null)
   {
    Need(pattern==13&&items.Any(i=>i.kind==ItemKind.GrindRail),"Unexpected missing upper platform");
    var rail=items.First(i=>i.kind==ItemKind.GrindRail);
    var railRun=new MetroRun(route,Definition(0,110,2,items)){Phase=RunPhase.Running};
    bool jumped=false,caught=false,exited=false,landed=false;
    for(int n=0;n<hz*8&&railRun.Phase==RunPhase.Running;n++)
    {
     if(railRun.Target!=rail.lane&&Mathf.Abs(railRun.X-railRun.Target)<=.001f)
      Need(railRun.Move(Math.Sign(rail.lane-railRun.Target)),"Rail lane approach rejected");
     if(!jumped&&railRun.Distance>=rail.z-4.8f){Need(railRun.Jump(),"Actual rail approach jump rejected");jumped=true;}
     bool was=railRun.Grinding;railRun.Step(1f/hz);r.steps++;
     if(railRun.Grinding&&Mathf.Abs(railRun.Y-rail.height)<.02f)caught=true;
     if(caught&&was&&!railRun.Grinding&&railRun.Distance>=rail.z+rail.length)exited=true;
     if(exited&&railRun.Grounded&&!railRun.Grinding&&railRun.Y<.01f){landed=true;break;}
    }
    Need(jumped&&caught&&exited&&landed&&railRun.ShieldBlocks==0,"Pattern13 actual rail catch/exit/landing failed variant="+variant+" hz="+hz);
    r.railAlternatives++;return;
   }
   var run=new MetroRun(route,Definition(0,110,2,items)){Phase=RunPhase.Running};
   bool top=false,drop=false,land=false;
   for(int n=0;n<hz*8&&run.Phase==RunPhase.Running;n++)
   {
    if(run.Target!=platform.lane&&Mathf.Abs(run.X-run.Target)<=.001f)
     Need(run.Move(Math.Sign(platform.lane-run.Target)),"Ramp approach lane rejected");
    run.Step(1f/hz);r.steps++;
    if(run.Grounded&&Mathf.Abs(run.Y-1.05f)<.01f&&run.Distance>platform.z+platform.ramp)top=true;
    if(top&&run.Distance>platform.z+platform.length&&!run.Grounded&&run.Y>.1f)drop=true;
    if(drop&&run.Grounded&&run.Y<.01f){land=true;break;}
   }
   Need(top&&drop&&land&&run.ShieldBlocks==0,"Real ramp/drop/landing failed pattern="+pattern+" variant="+variant+" hz="+hz+" reason="+run.Reason);
   r.upperRoutes++;
   var side=new MetroRun(route,Definition(0,110,2,items)){Phase=RunPhase.Running};bool moved=false;
   for(int n=0;n<hz*8&&side.Phase==RunPhase.Running;n++)
   {
    if(!moved&&side.Distance>=platform.z+platform.ramp+3)moved=side.Move(platform.lane);
    side.Step(1f/hz);
   }
   Need(moved&&side.EndReason==MetroEndReason.Collision&&side.ShieldBlocks==0,"Actual lateral platform wall entry must collide");r.sideCollisions++;
  }
  static void DailyPreservation(MetroRoute route)
  {
   const int day=20261127;
   // Explicit old serialized model fixture, not an earned result or live profile.
   var p=MetroProfileV2.FromJson("{}",null);
   p.DailyRevision=1;p.DailyDay=day;p.DailyAttempts=2;p.DailyBestScore=123;p.DailyBestDistance=450;
   p.IssuedSequence=7;p.SettledSequence=6;p.ActiveRunId="p0-recovered-daily";
   p.DailyReservedTicket=7;p.DailyReservedDay=day;p.DailyReservedRunId=p.ActiveRunId;
   p.DailyReservedDefinition="daily-r1-20261127";
   // Exact archived revision1 seed, independent from new Revision2 Seed().
   unchecked{uint v=(uint)day^0x9e3779b9u;v^=v>>16;v*=0x85ebca6bu;v^=v>>13;v*=0xc2b2ae35u;v^=v>>16;p.DailyReservedSeed=(int)(v&0x7fffffff);}
   int oldSeed=p.DailyReservedSeed;
   Need(MetroDailyRoute.Seed(day,1)==oldSeed&&MetroDailyRoute.Id(day,1)==p.DailyReservedDefinition,"Explicit legacy daily identity overload changed");
   var oldItems=new List<RouteItem>();
   for(int chunk=0;chunk<12;chunk++)oldItems.AddRange(P0Frozen.MetroChunkCatalog.Create(route,P0Frozen.MetroChunkCatalog.PatternAt(oldSeed,chunk),chunk));
   var oldDefinition=new MetroRunDefinition(p.DailyReservedDefinition,"Recovered old daily",MetroMode.Daily,-1,0,1440,0,
    oldItems.OrderBy(i=>i.z).ToArray(),Array.Empty<float>(),oldSeed,speedCap:18,routeRevision:1);
   var oldRun=new MetroRun(route,oldDefinition){Phase=RunPhase.Running};
   p.ActiveRunId=p.DailyReservedRunId=oldRun.Id;
   string oldJson=p.ToJson();var q=MetroProfileV2.FromJson(oldJson,null);
   Need(q.DailyAttempts==2&&q.DailyAttemptsLeft(day)==1&&q.DailyBestScore==123&&q.DailyBestDistance==450,
    "Upgrade refreshed same-day attempts or erased prior best");
   Need(q.DailyReservedTicket==7&&q.DailyReservedDefinition==p.DailyReservedDefinition&&q.DailyReservedSeed==oldSeed&&
    q.ActiveRunId==p.ActiveRunId&&q.IssuedSequence==7&&q.SettledSequence==6&&q.DailyReservedRevision==0,
    "Old revision reservation erased/replaced/written on load");
   Need(q.DailyBestScoreFor(day,1)==123&&q.DailyBestDistanceFor(day,1)==450&&q.DailyBestScoreFor(day,2)==0,
    "Legacy best leaked into current revision leaderboard");
   while(oldRun.Distance<12){Drive(oldRun);oldRun.Step(1f/120);}oldRun.Abort();var oldSummary=oldRun.CreateSummary();
   Need(q.ValidDailySettlement(oldSummary,7)&&q.Settle(oldSummary,7).Applied&&!q.Settle(oldSummary,7).Applied,
    "Recovered real revision1 result cannot settle once with its original ticket");
   Need(q.DailyAttempts==2&&q.DailyBestScore==123&&q.DailyBestDistance==450,"Recovered old settlement altered prior best/attempt count");
   var current=MetroDailyRoute.Create(route,day);var currentRun=new MetroRun(route,current){Phase=RunPhase.Running};
   long ticket=q.ReserveDaily(current,currentRun.Id,day);
   Need(q.DailyAttempts==3&&q.DailyAttemptsLeft(day)==0&&q.DailyReservedRevision==2&&q.DailyBestScore==123&&q.DailyBestDistance==450,
    "Current revision refunded old attempts or reset old best");
   while(currentRun.Distance<18){Drive(currentRun);currentRun.Step(1f/120);}currentRun.Abort();var summary=currentRun.CreateSummary();
   Need(q.Settle(summary,ticket).Applied&&q.DailyBestScoreFor(day,2)==summary.Score&&
    q.DailyBestDistanceFor(day,2)==summary.Distance&&q.DailyBestScoreFor(day,1)==123,
    "Actual current summary did not isolate current best from legacy best");
   var next=MetroDailyRoute.Create(route,20261128);
   Need(next.RouteRevision==2&&next.Id=="daily-r2-20261128"&&q.DailyAttemptsLeft(20261128)==3,"New day revision/attempt contract");
   checks.Add("Old same-day rev1 reservation, best, issued/settled and consumed attempts survive upgrade; new day uses explicit rev2");
  }
 }
}
#endif
