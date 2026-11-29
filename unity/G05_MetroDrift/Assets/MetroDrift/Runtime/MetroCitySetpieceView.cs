// Bounded, cached decorations for versioned city route chunks.
using System;
using UnityEngine;
namespace MetroDrift
{
    [DisallowMultipleComponent]
    public sealed class MetroCitySetpieceView:MonoBehaviour
    {
        public GameObject[] Templates=new GameObject[3];
        public const int Slots=3, Types=3, MaximumRoots=Slots*Types;
        // Prefab meshes are authored in the existing1.4/1.6/1.872 scene units.
        const float AuthoredDistanceScale=1.4f, AuthoredHeightScale=1.6f, AuthoredLaneWidth=1.872f;
        readonly Transform[] roots=new Transform[MaximumRoots];
        readonly bool[] wanted=new bool[MaximumRoots];
        readonly long[] absoluteChunks=new long[Slots];
        // Fixed3slot catalog cache: PatternAt's shuffle allocations occur only
        // when a new absolute chunk enters a slot, never every rendered frame.
        readonly long[] cachedChunks=new long[Slots];
        readonly int[] cachedPatterns=new int[Slots],cachedTypes=new int[Slots],cachedVariants=new int[Slots];
        string cachedRunId="";
        int cachedSeed,cachedRevision;
        bool cacheIdentityReady;
        bool initialized;
        public int CreatedRoots {get;private set;}
        public int ActiveRoots {get;private set;}
        public long CatalogLookups {get;private set;}
        public int CacheCapacity=>Slots;
        public Transform Root(int slot,int type)
        {if((uint)slot>=Slots||(uint)type>=Types)throw new ArgumentOutOfRangeException();return roots[slot*Types+type];}
        public long AbsoluteChunk(int slot)
        {if((uint)slot>=Slots)throw new ArgumentOutOfRangeException(nameof(slot));return absoluteChunks[slot];}
        public int CachedPattern(int slot)
        {if((uint)slot>=Slots)throw new ArgumentOutOfRangeException(nameof(slot));return cacheIdentityReady?cachedPatterns[slot]:-1;}
        public int CachedVariant(int slot)
        {if((uint)slot>=Slots)throw new ArgumentOutOfRangeException(nameof(slot));return cacheIdentityReady?cachedVariants[slot]:-1;}
        void Awake(){EnsurePool();}
        bool EnsurePool()
        {
            if(initialized)return true;
            if(Templates==null||Templates.Length!=Types)return false;
            foreach(var template in Templates)if(!template)return false;
            for(int slot=0;slot<Slots;slot++)
            {
                absoluteChunks[slot]=long.MinValue;
                for(int type=0;type<Types;type++)
                {
                    var root=Instantiate(Templates[type],transform).transform;
                    root.name="City setpiece slot "+slot+" type "+type;
                    root.gameObject.SetActive(false);roots[slot*Types+type]=root;CreatedRoots++;
                }
            }
            initialized=true;return true;
        }
        public void Sync(MetroRun run,MetroPresentation view)
        {
            // Public callers can still invoke a disabled component; MonoBehaviour
            // disabling does not automatically block this explicit Sync method.
            if(!isActiveAndEnabled){HideAll();return;}
            if(!view||run==null||run.Definition.RouteRevision<MetroCityChunks.Revision||
                (run.Mode!=MetroMode.Endless&&run.Mode!=MetroMode.Daily)||
                run.Phase==RunPhase.Ready||run.Phase==RunPhase.Result||view.distanceScale<=0)
            {HideAll();return;}
            if(!EnsurePool())return;
            EnsureCacheIdentity(run);
            Array.Clear(wanted,0,wanted.Length);
            for(int slot=0;slot<Slots;slot++)absoluteChunks[slot]=long.MinValue;
            long first=(long)Math.Floor(Math.Max(0,run.Distance-MetroRouteStream.Behind)/MetroChunkCatalog.Length);
            long last=(long)Math.Floor((run.Distance+125)/MetroChunkCatalog.Length);
            if(last-first>=Slots)throw new InvalidOperationException("City decoration window exceeds3chunk slots");
            for(long chunk=first;chunk<=last;chunk++)
            {
                if(run.Mode==MetroMode.Daily&&chunk>=MetroDailyRoute.Chunks)continue;
                int slot=(int)(chunk%Slots),type=CachedTypeForChunk(chunk,slot);if(type<0)continue;
                int index=slot*Types+type;var root=roots[index];
                wanted[index]=true;absoluteChunks[slot]=chunk;
                root.position=new Vector3(0,0,(chunk*MetroChunkCatalog.Length-run.Distance)*view.distanceScale);
                root.rotation=Quaternion.identity;
                root.localScale=new Vector3(view.laneWidth/AuthoredLaneWidth,view.heightScale/AuthoredHeightScale,
                    view.distanceScale/AuthoredDistanceScale);
            }
            ActiveRoots=0;
            for(int i=0;i<roots.Length;i++)
            {
                if(!roots[i])continue;
                if(roots[i].gameObject.activeSelf!=wanted[i])roots[i].gameObject.SetActive(wanted[i]);
                if(wanted[i])ActiveRoots++;
            }
        }
        void EnsureCacheIdentity(MetroRun run)
        {
            if(cacheIdentityReady&&cachedRunId==run.Id&&cachedSeed==run.Definition.Seed&&
                cachedRevision==run.Definition.RouteRevision)return;
            cachedRunId=run.Id;cachedSeed=run.Definition.Seed;cachedRevision=run.Definition.RouteRevision;
            for(int slot=0;slot<Slots;slot++)
            {cachedChunks[slot]=long.MinValue;cachedPatterns[slot]=cachedTypes[slot]=cachedVariants[slot]=-1;}
            cacheIdentityReady=true;
        }
        int CachedTypeForChunk(long chunk,int slot)
        {
            if(cachedChunks[slot]==chunk)return cachedTypes[slot];
            int pattern=MetroChunkCatalog.PatternAt(cachedSeed,chunk,cachedRevision);
            int variant=MetroCityChunks.VariantAt(cachedSeed,chunk);
            int type=MetroCityChunks.SetpieceForPattern(pattern);
            cachedChunks[slot]=chunk;cachedPatterns[slot]=pattern;cachedVariants[slot]=variant;cachedTypes[slot]=type;
            CatalogLookups++;return type;
        }
        void HideAll()
        {
            ActiveRoots=0;
            for(int i=0;i<roots.Length;i++)if(roots[i]&&roots[i].gameObject.activeSelf)roots[i].gameObject.SetActive(false);
            for(int slot=0;slot<Slots;slot++)absoluteChunks[slot]=long.MinValue;
        }
        void OnDisable(){HideAll();}
        void OnDestroy()
        {
            foreach(var root in roots)if(root)
            {if(Application.isPlaying)Destroy(root.gameObject);else DestroyImmediate(root.gameObject);}
            initialized=cacheIdentityReady=false;
        }
    }
}
