using System;
using UnityEngine;
using UnityEngine.Rendering;
namespace MetroDrift
{
    // Read-only route guidance: a fixed pool, no colliders or input ownership.
    [DisallowMultipleComponent]
    public sealed class MetroTransferCueView:MonoBehaviour
    {
        public const int Slots=4,LinesPerSlot=3;
        readonly LineRenderer[] lines=new LineRenderer[Slots*LinesPerSlot];
        readonly long[] pairIds=new long[Slots];
        Transform root;Material material;
        public int CreatedRendererCount=>root?lines.Length:0;
        public int VisiblePairs{get;private set;}
        public Transform CueRoot=>root;
        public long PairAt(int index)=>index>=0&&index<VisiblePairs?pairIds[index]:0;
        void Awake(){EnsureCreated();}
        void EnsureCreated()
        {
            if(root)return;
            var shader=Resources.Load<Shader>("MetroPowerField");
            if(!shader)throw new InvalidOperationException("Transfer cues require MetroPowerField");
            material=new Material(shader){name="Runtime linked transfer cues",hideFlags=HideFlags.DontSave};
            root=new GameObject("Linked transfer cue pool").transform;root.SetParent(transform,false);
            for(int i=0;i<lines.Length;i++)
            {
                var line=new GameObject("Transfer cue "+i).AddComponent<LineRenderer>();line.transform.SetParent(root,false);
                line.sharedMaterial=material;line.useWorldSpace=true;line.positionCount=i%3==1?9:3;
                line.alignment=LineAlignment.View;line.numCornerVertices=1;line.numCapVertices=1;
                line.shadowCastingMode=ShadowCastingMode.Off;line.receiveShadows=false;
                line.lightProbeUsage=LightProbeUsage.Off;line.reflectionProbeUsage=ReflectionProbeUsage.Off;
                line.enabled=false;lines[i]=line;
            }
        }
        public void Hide()
        {
            VisiblePairs=0;Array.Clear(pairIds,0,pairIds.Length);
            if(root)for(int i=0;i<lines.Length;i++)lines[i].enabled=false;
        }
        public void Sync(MetroRun run,MetroPresentation view)
        {
            EnsureCreated();Hide();
            if(!isActiveAndEnabled||run==null||!view||run.Definition.RouteRevision<3||
                run.Phase==RunPhase.Ready||run.Phase==RunPhase.Result)return;
            foreach(var wall in run.Items)
            {
                if(wall.kind!=ItemKind.WallRide||wall.transferPairId<=0||wall.transferLaunchEnd<run.Distance-4||
                    wall.transferLaunchStart>run.Distance+125||!MetroTransferChunks.TryFindTarget(run.Items,wall,out var rail))continue;
                if(VisiblePairs>=Slots)throw new InvalidOperationException("Transfer cue pair budget exceeded");
                int index=VisiblePairs++*3;pairIds[index/3]=wall.transferPairId;
                float side=wall.lane;
                var from=new Vector3(wall.lane*view.laneWidth,wall.height*view.heightScale+.14f,
                    ((wall.transferLaunchStart+wall.transferLaunchEnd)*.5f-run.Distance)*view.distanceScale);
                var to=new Vector3(rail.lane*view.laneWidth,rail.height*view.heightScale+.16f,from.z+11*view.distanceScale);
                var color=run.TransferPairId==wall.transferPairId?new Color(1,.72f,.16f,.85f):new Color(.08f,.88f,1,.65f);
                var launch=lines[index];Configure(launch,color,.055f);
                launch.SetPosition(0,new Vector3(from.x,from.y,(wall.transferLaunchStart-run.Distance)*view.distanceScale));
                launch.SetPosition(1,from);launch.SetPosition(2,new Vector3(from.x,from.y,(wall.transferLaunchEnd-run.Distance)*view.distanceScale));
                var flight=lines[index+1];Configure(flight,new Color(color.r,color.g,color.b,.40f),.035f);
                for(int j=0;j<9;j++){float t=j/8f;flight.SetPosition(j,Vector3.Lerp(from,to,t)+Vector3.up*(Mathf.Sin(t*Mathf.PI)*1.45f));}
                var arrow=lines[index+2];Configure(arrow,color,.07f);
                arrow.SetPosition(0,to+new Vector3(side*.38f,0,-.35f));arrow.SetPosition(1,to);
                arrow.SetPosition(2,to+new Vector3(-side*.38f,0,-.35f));
            }
        }
        static void Configure(LineRenderer line,Color tint,float width)
        {line.startColor=line.endColor=tint;line.widthMultiplier=width;line.enabled=true;}
        void OnDisable(){Hide();}
        void OnDestroy(){if(root)Destroy(root.gameObject);if(material)Destroy(material);}
    }
}
