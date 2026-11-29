using System;
using System.Collections.Generic;
using UnityEngine;
using Object=UnityEngine.Object;
namespace MetroDrift
{
    public sealed class MetroRouteViewPool
    {
        sealed class Binding
        {
            public Transform root,marker,cue;public MetroDynamicView dynamicView;public MetroBranchView branchView; public MeshRenderer[] roofs;public int template,seen;public bool collected;
            public float collectedAt;public Vector3 from;
        }
        readonly MetroPresentation view;
        readonly Dictionary<long,Binding> live=new Dictionary<long,Binding>();
        readonly Dictionary<int,Stack<Binding>> free=new Dictionary<int,Stack<Binding>>();
        readonly List<long> removed=new List<long>();
        readonly Transform root;
        readonly MetroExpansionViews expansion;
        int tick;bool showing;int warmedRevision;
        public int ActiveCount=>live.Count;
        public int CreatedCount {get;private set;}
        public int PeakActiveCount {get;private set;}
        public MetroRouteViewPool(MetroPresentation view)
        {
            this.view=view;expansion=view.GetComponent<MetroExpansionViews>();root=new GameObject("Pooled route views").transform;root.SetParent(view.transform,false);
        }
        Binding Take(int template)
        {
            if(template>=view.courseObjects.Length)throw new InvalidOperationException("Unknown route template "+template);
            if(free.TryGetValue(template,out var stack)&&stack.Count>0)return stack.Pop();
            return Create(template);
        }
        Binding Create(int template)
        {
            var source=template==MetroBranchCatalog.PlatformTemplateKey?expansion.BranchPlatformTemplate:template>=0?view.courseObjects[template]:expansion?expansion.Template((ItemKind)(-template-1)):null;
            if(!source)throw new InvalidOperationException("Missing expansion template "+template);
            var item=Object.Instantiate(source.gameObject,root).transform;
            item.name="Pooled "+source.name;
            var roofs=new List<MeshRenderer>();foreach(var r in item.GetComponentsInChildren<MeshRenderer>(true))if(r.name.StartsWith("Tunnel roof panel"))roofs.Add(r);
            CreatedCount++;return new Binding{root=item,dynamicView=item.GetComponent<MetroDynamicView>(),branchView=item.GetComponent<MetroBranchView>(),template=template,marker=item.Find("Low opening entrance marker")??item.Find("Rail entry marker"),cue=item.Find("Route action cue"),roofs=roofs.ToArray()};
        }
        void PrewarmEndless(MetroRoute route,int revision)
        {
            if(warmedRevision>=revision)return;
            var maximum=new Dictionary<int,int>();
            for(int pattern=0;pattern<MetroChunkCatalog.CountForRevision(revision);pattern++)
            for(int variant=0;variant<(pattern>=MetroChunkCatalog.LegacyCount&&pattern<MetroChunkCatalog.Count?2:1);variant++)
            {
                var counts=new Dictionary<int,int>();
                foreach(var item in MetroChunkCatalog.CreateVariant(route,pattern,0,revision,variant))
                    counts[MetroExpansionViews.Key(item)]=counts.TryGetValue(MetroExpansionViews.Key(item),out int count)?count+1:1;
                foreach(var pair in counts)
                    maximum[pair.Key]=maximum.TryGetValue(pair.Key,out int previous)?Math.Max(previous,pair.Value):pair.Value;
            }
            // The 170 m window, including authored tails, overlaps at most three
            // 120 m chunks. Reserve each template's worst case before play begins.
            foreach(var pair in maximum)
            {
                if(!free.TryGetValue(pair.Key,out var stack))free[pair.Key]=stack=new Stack<Binding>();
                while(stack.Count<pair.Value*3)Release(Create(pair.Key));
            }
            warmedRevision=revision;
        }
        void Release(Binding item)
        {
            item.root.gameObject.SetActive(false);item.collected=false;item.collectedAt=-10;
            if(!free.TryGetValue(item.template,out var stack))free[item.template]=stack=new Stack<Binding>();stack.Push(item);
        }
        public void Hide()
        {
            if(!showing)return;
            foreach(var binding in live.Values)Release(binding);live.Clear();showing=false;
            foreach(var original in view.courseObjects)original.gameObject.SetActive(true);
        }
        public void Sync(MetroRun run)
        {
            if(run.Mode==MetroMode.Endless||run.Mode==MetroMode.Daily)PrewarmEndless(run.Route,run.Definition.RouteRevision);
            if(!showing){foreach(var original in view.courseObjects)original.gameObject.SetActive(false);showing=true;}
            tick++;
            foreach(var item in run.Items)
            {
                if(!live.TryGetValue(item.instanceId,out var binding))
                {
                    binding=Take(MetroExpansionViews.Key(item));binding.collected=false;binding.collectedAt=-10;live.Add(item.instanceId,binding);
                }
                binding.seen=tick;
                var transform=binding.root;
                Vector3 point=new Vector3(item.lane*view.laneWidth,MetroPresentation.ItemHeight(item,view.heightScale),(item.z-run.Distance)*view.distanceScale);
                if(item.collected&&!binding.collected){binding.collected=true;binding.collectedAt=run.Time;binding.from=transform.position;}
                bool flight=item.kind==ItemKind.Coin&&item.collected&&run.Time-binding.collectedAt<.25f;
                bool permanent=item.kind==ItemKind.Tunnel||item.kind==ItemKind.Overhead||item.kind==ItemKind.LuggageCart;
                transform.gameObject.SetActive((!item.collected||flight||permanent)&&item.z+item.length-run.Distance> -5&&item.z-run.Distance<125);
                transform.position=point;transform.localScale=Vector3.one;transform.localRotation=Quaternion.identity;
                if(item.kind==ItemKind.GrindRail)transform.localScale=new Vector3(1,item.height/MetroExpansionViews.RailHeight,item.length/MetroExpansionViews.RailLength);
                if(item.kind==ItemKind.WallRide){transform.localScale=new Vector3(item.lane<0?-1:1,1,item.length/16f);}
                if(binding.dynamicView)binding.dynamicView.Sync(run,item,view);if(binding.branchView)binding.branchView.Sync(run,item);
                if(flight){float p=Mathf.Clamp01((run.Time-binding.collectedAt)/.25f);transform.position=Vector3.Lerp(binding.from,view.rider.position+Vector3.up*.85f,p*p)+Vector3.up*(Mathf.Sin(p*Mathf.PI)*.25f);transform.localScale=Vector3.one*Mathf.Lerp(1,.12f,p);}
                if(item.kind==ItemKind.Coin)transform.localRotation=Quaternion.Euler(0,run.Distance*4,0);
                if(binding.marker)binding.marker.gameObject.SetActive(transform.position.z>=-.55f);
                if(binding.cue)binding.cue.gameObject.SetActive(transform.position.z>=-.55f);
                foreach(var roof in binding.roofs)
                {
                    bool under=Mathf.Abs(run.X-item.lane)<=.52f&&run.Distance>=item.z-.22f&&run.Distance<=item.z+item.length+1.8f&&run.Y<item.y;
                    var line=view.rider.position+Vector3.up*1.02f-view.followCamera.transform.position;
                    bool blocks=roof.bounds.IntersectRay(new Ray(view.followCamera.transform.position,line.normalized),out float d)&&d<line.magnitude;
                    roof.enabled=!under&&!blocks;
                }
            }
            removed.Clear();foreach(var pair in live)if(pair.Value.seen!=tick)removed.Add(pair.Key);
            foreach(long id in removed){Release(live[id]);live.Remove(id);}
            PeakActiveCount=Mathf.Max(PeakActiveCount,live.Count);
        }
    }
}
