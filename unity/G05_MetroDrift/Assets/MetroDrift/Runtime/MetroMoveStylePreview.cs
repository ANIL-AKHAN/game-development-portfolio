using System;
using System.Collections.Generic;
using UnityEngine;
namespace MetroDrift
{
    // Separate actual-mesh wardrobe stage; only its cloned transforms are posed.
    public sealed class MetroMoveStylePreview:MonoBehaviour
    {
        struct Pose{public Vector3 position;public Quaternion rotation;}
        sealed class Leg{public Transform thigh,shin,foot;public float upper,lower;public Vector3 target,pole;public Quaternion rotation;}
        readonly Dictionary<Transform,Pose> rest=new Dictionary<Transform,Pose>();
        readonly Dictionary<string,Transform> bones=new Dictionary<string,Transform>();
        readonly List<Leg> legs=new List<Leg>();
        MetroWardrobePreview preview;MetroPresentation source;MetroProfileV2 profile;GameObject owner;
        string selected="auto";bool captured;float age;
        public RenderTexture Texture=>preview?preview.Texture:null;
        public bool Visible=>preview&&preview.Visible;
        public Transform Board=>preview?preview.Board:null;
        public Transform Rider=>preview?preview.Rider:null;
        public int DisplayedVariant{get;private set;}
        public float MaxFootError{get;private set;}
        public void Initialize(MetroPresentation view)
        {
            if(!view||!view.rider||!view.body||!view.board)throw new ArgumentException("Style preview requires the approved rider");
            if(source){if(source!=view)throw new InvalidOperationException("Style preview source cannot change");return;}source=view;
            owner=new GameObject("Movement style private preview owner");owner.transform.SetParent(transform,false);
            preview=owner.AddComponent<MetroWardrobePreview>();preview.Initialize(view);
        }
        public void Show(MetroProfileV2 value,string id)
        {
            if(!source||value==null)return;profile=value;
            id=MetroMoveStyleCatalog.Sanitize(id);
            if(selected!=id){selected=id;age=0;}
            preview.Show(value);
            if(!captured){preview.Rider.parent.position=new Vector3(3000,0,0);CaptureRest();}
            Tick(0);preview.Show(value); // Frame the banked actual rig, not its upright snapshot.
        }
        void CaptureRest()
        {
            foreach(var t in preview.Rider.GetComponentsInChildren<Transform>(true))
            {
                // Wardrobe creation may have queued a copied helmet subtree for
                // end-of-frame destruction. Decorative helmets follow Head;
                // neither that subtree nor its replacement belongs to rig rest.
                bool helmet=false;
                for(var parent=t;parent&&parent!=preview.Rider;parent=parent.parent)
                    if(parent.name=="Wardrobe Pulse helmet"){helmet=true;break;}
                if(helmet)continue;
                rest[t]=new Pose{position=t.localPosition,rotation=t.localRotation};
                if(!bones.ContainsKey(t.name))bones[t.name]=t;
            }
            foreach(string side in new[]{"L","R"})
            {
                Transform thigh=null,shin=null,foot=null;
                foreach(var t in rest.Keys){if(t.name=="Thigh"+side)thigh=t;if(t.name=="Shin"+side)shin=t;if(t.name=="Foot"+side)foot=t;}
                if(!thigh||!shin||!foot)throw new InvalidOperationException("Style preview leg missing");
                Vector3 hip=thigh.position,knee=shin.position,ankle=foot.position;
                legs.Add(new Leg{thigh=thigh,shin=shin,foot=foot,upper=Vector3.Distance(hip,knee),lower=Vector3.Distance(knee,ankle),
                    target=preview.Board.InverseTransformPoint(ankle),pole=preview.Rider.InverseTransformDirection((knee-(hip+ankle)*.5f).normalized),
                    rotation=Quaternion.Inverse(preview.Board.rotation)*foot.rotation});
            }
            captured=true;
        }
        void Update(){if(Visible)Tick(Time.unscaledDeltaTime);}
        public void Tick(float dt)
        {
            if(!Visible||!captured)return;age+=Mathf.Max(0,dt);
            foreach(var pair in rest)if(pair.Key){pair.Key.localPosition=pair.Value.position;pair.Key.localRotation=pair.Value.rotation;}
            float travel=Mathf.Repeat(age*4,18),envelope=Mathf.SmoothStep(0,1,Mathf.Clamp01(travel/1.3f))*Mathf.SmoothStep(0,1,Mathf.Clamp01((18-travel)/1.8f))*(.88f+.12f*Mathf.Sin(travel*.65f));
            if(profile!=null&&profile.ReducedMotion)envelope*=.30f;
            int automatic=(int)(age/4.5f)%3;DisplayedVariant=MetroMoveStyleCatalog.Variant(selected,automatic);
            preview.Rider.localRotation=Quaternion.Euler(0,0,65);
            Vector3 anchor=DisplayedVariant==1?source.WallStyleNoseSupportLocal:source.RearSupportLocal;
            Vector3 before=preview.Board.TransformPoint(anchor);
            Vector3 euler=MetroMoveStyleCatalog.Euler(DisplayedVariant,travel,envelope,1);
            preview.Board.localRotation*=Quaternion.Euler(euler);
            preview.Board.position+=before-preview.Board.TransformPoint(anchor);
            preview.Body.localPosition+=Vector3.down*.025f;
            float press=DisplayedVariant==0?-1:DisplayedVariant==1?1:0;
            if(bones.TryGetValue("Spine",out var spine))spine.localRotation*=Quaternion.Euler(press*5*envelope,-euler.y*.35f,-4*envelope-10);
            if(bones.TryGetValue("Head",out var head))head.localRotation*=Quaternion.Euler(-press*2*envelope,4*envelope,2*envelope);
            if(bones.TryGetValue("UpperArmL",out var left))left.localRotation*=Quaternion.Euler((4-press*5)*envelope,0,-7*envelope);
            if(bones.TryGetValue("UpperArmR",out var right))right.localRotation*=Quaternion.Euler((4+press*5)*envelope,0,7*envelope);
            MaxFootError=0;
            foreach(var leg in legs)
            {
                Vector3 hip=leg.thigh.position,target=preview.Board.TransformPoint(leg.target),dir=target-hip;
                float d=Mathf.Clamp(dir.magnitude,Mathf.Abs(leg.upper-leg.lower)+.001f,leg.upper+leg.lower-.001f);dir.Normalize();
                Vector3 pole=preview.Rider.TransformDirection(leg.pole);pole=(pole-dir*Vector3.Dot(pole,dir)).normalized;
                float along=(leg.upper*leg.upper+d*d-leg.lower*leg.lower)/(2*d),height=Mathf.Sqrt(Mathf.Max(0,leg.upper*leg.upper-along*along));
                Vector3 knee=hip+dir*along+pole*height;
                leg.thigh.rotation=Quaternion.FromToRotation(leg.shin.position-hip,knee-hip)*leg.thigh.rotation;
                leg.shin.rotation=Quaternion.FromToRotation(leg.foot.position-leg.shin.position,target-leg.shin.position)*leg.shin.rotation;
                leg.foot.rotation=preview.Board.rotation*leg.rotation;MaxFootError=Mathf.Max(MaxFootError,Vector3.Distance(leg.foot.position,target));
            }
            preview.RenderNow();
        }
        public void Hide(){if(preview)preview.Hide();}
        void OnDisable(){Hide();}
        void OnDestroy(){if(owner){if(Application.isPlaying)Destroy(owner);else DestroyImmediate(owner);}}
    }
}
