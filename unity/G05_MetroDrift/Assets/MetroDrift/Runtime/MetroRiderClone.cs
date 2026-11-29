using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace MetroDrift
{
    // Deliberately copies ONLY transforms and mesh renderers. Never Instantiate a live
    // rider: AudioSource/MonoBehaviour Awake/OnEnable would run before removal.
    public static class MetroRiderClone
    {
        public static Transform BuildClone(Transform source,Transform parent,out Dictionary<Transform,Transform> mapping,int layer=30)
        {
            if(!source)throw new ArgumentNullException(nameof(source));
            if(layer<0||layer>31)throw new ArgumentOutOfRangeException(nameof(layer));
            mapping=new Dictionary<Transform,Transform>();
            var result=CloneTree(source,parent,mapping,layer);
            foreach(var pair in mapping)CopyGeometry(pair.Key,pair.Value,mapping);
            return result;
        }
        static Transform CloneTree(Transform source,Transform parent,Dictionary<Transform,Transform> map,int layer)
        {
            var go=new GameObject(source.name){layer=layer};var clone=go.transform;
            clone.SetParent(parent,false);clone.localPosition=source.localPosition;clone.localRotation=source.localRotation;clone.localScale=source.localScale;
            map.Add(source,clone);
            for(int i=0;i<source.childCount;i++)CloneTree(source.GetChild(i),clone,map,layer);
            go.SetActive(source.gameObject.activeSelf);return clone;
        }
        static void CopyGeometry(Transform source,Transform target,Dictionary<Transform,Transform> map)
        {
            var filter=source.GetComponent<MeshFilter>();
            if(filter)target.gameObject.AddComponent<MeshFilter>().sharedMesh=filter.sharedMesh;
            var mesh=source.GetComponent<MeshRenderer>();
            if(mesh)
            {
                var clone=target.gameObject.AddComponent<MeshRenderer>();CopyRenderer(mesh,clone);
            }
            var skin=source.GetComponent<SkinnedMeshRenderer>();
            if(skin)
            {
                var clone=target.gameObject.AddComponent<SkinnedMeshRenderer>();clone.sharedMesh=skin.sharedMesh;clone.quality=skin.quality;
                clone.localBounds=skin.localBounds;clone.updateWhenOffscreen=true;
                var mapped=new Transform[skin.bones.Length];
                for(int i=0;i<mapped.Length;i++)if(skin.bones[i])map.TryGetValue(skin.bones[i],out mapped[i]);
                clone.bones=mapped;if(skin.rootBone&&map.TryGetValue(skin.rootBone,out var root))clone.rootBone=root;
                if(skin.sharedMesh)for(int i=0;i<skin.sharedMesh.blendShapeCount;i++)clone.SetBlendShapeWeight(i,skin.GetBlendShapeWeight(i));
                CopyRenderer(skin,clone);
            }
        }
        static void CopyRenderer(Renderer source,Renderer target)
        {
            target.sharedMaterials=source.sharedMaterials;target.enabled=source.enabled;
            target.shadowCastingMode=ShadowCastingMode.Off;target.receiveShadows=false;
            target.lightProbeUsage=LightProbeUsage.Off;target.reflectionProbeUsage=ReflectionProbeUsage.Off;
            // Wardrobe tint may live in property blocks rather than material instances.
            var properties=new MaterialPropertyBlock();source.GetPropertyBlock(properties);target.SetPropertyBlock(properties);
            for(int i=0;i<source.sharedMaterials.Length;i++){source.GetPropertyBlock(properties,i);target.SetPropertyBlock(properties,i);}
        }
    }
}
