using System;
using System.Collections.Generic;
using UnityEngine;

namespace MetroDrift
{
    // Source definitions stay immutable. Only the bounded active copies carry live flags.
    public sealed class MetroRouteStream
    {
        public const float Behind = 10, Ahead = 160;
        readonly MetroRunDefinition definition;
        readonly MetroRoute source;
        int nextItem, pendingCursor;
        long nextChunk, cachedChunk = -1;
        RouteItem[] pending;
        int cachedPattern = -1;
        float previousDistance = -1;
        public long GeneratedChunkCount { get; private set; }
        public int LastChunkPattern { get; private set; } = -1;
        public int PeakActiveItems { get; private set; }
        public MetroRouteStream(MetroRunDefinition definition, MetroRoute source = null)
        { this.definition=definition;this.source=source; }
        public int PatternForDistance(float distance)
        {
            if(definition.Mode!=MetroMode.Endless&&definition.Mode!=MetroMode.Daily)return -1;
            long chunk=(long)Math.Floor(Math.Max(0,distance)/MetroChunkCatalog.Length);
            if(cachedChunk!=chunk){cachedChunk=chunk;cachedPattern=MetroChunkCatalog.PatternAt(definition.Seed,chunk,definition.RouteRevision);}
            return cachedPattern;
        }
        public bool Refresh(float distance,List<RouteItem> active)
        {
            bool changed=false;
            if(distance<previousDistance)
            {
                active.Clear();nextItem=0;nextChunk=0;pending=null;pendingCursor=0;cachedChunk=-1;
                GeneratedChunkCount=0;LastChunkPattern=-1;changed=true;
            }
            previousDistance=distance;
            for(int i=active.Count-1;i>=0;i--)
                if(active[i].z+active[i].length<distance-Behind){active.RemoveAt(i);changed=true;}
            if(definition.Mode==MetroMode.Endless)changed|=RefreshEndless(distance,active);
            else
            {
                while(nextItem<definition.Items.Length&&definition.Items[nextItem].z<=distance+Ahead)
                {
                    var original=definition.Items[nextItem++];
                    if(original.z+original.length<distance-Behind)continue;
                    var item=original.Copy();item.collected=item.passed=item.hit=false;
                    active.Add(item);changed=true;
                }
            }
            PeakActiveItems=Math.Max(PeakActiveItems,active.Count);
            if((definition.Mode==MetroMode.Endless||definition.Mode==MetroMode.Daily)&&active.Count>MetroChunkCatalog.MaxActiveItems)
                throw new InvalidOperationException("Endless active item budget exceeded.");
            return changed;
        }
        bool RefreshEndless(float distance,List<RouteItem> active)
        {
            if(source==null)throw new InvalidOperationException("Endless source route is missing.");
            bool changed=false;
            long minimum=(long)Math.Floor(Math.Max(0,distance-Behind)/MetroChunkCatalog.Length);
            // Debug/replay seeks need not allocate every skipped chunk to preserve the seed.
            if(nextChunk+2<minimum){nextChunk=minimum;pending=null;pendingCursor=0;}
            while(true)
            {
                if(pending==null||pendingCursor>=pending.Length)
                {
                    LastChunkPattern=MetroChunkCatalog.PatternAt(definition.Seed,nextChunk,definition.RouteRevision);
                    pending=MetroChunkCatalog.Create(source,LastChunkPattern,nextChunk++,definition.RouteRevision,definition.Seed);
                    pendingCursor=0;GeneratedChunkCount++;
                }
                if(pendingCursor>=pending.Length)throw new InvalidOperationException("An endless chunk contains no content.");
                var item=pending[pendingCursor];
                if(item.z>distance+Ahead)break;
                pendingCursor++;
                if(item.z+item.length<distance-Behind)continue;
                active.Add(item);changed=true;
            }
            return changed;
        }
    }
}
