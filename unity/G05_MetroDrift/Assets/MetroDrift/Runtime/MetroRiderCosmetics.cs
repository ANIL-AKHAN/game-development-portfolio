// OFF-ASSETS S6 DRAFT. Main rider and isolated preview each own one component instance.
using System;
using System.Collections.Generic;
using UnityEngine;
namespace MetroDrift
{
    public sealed class MetroRiderCosmetics:MonoBehaviour {
        sealed class SkinBinding { public SkinnedMeshRenderer Skin;public Mesh Original,WithoutCap;public MaterialPropertyBlock[] OriginalBlocks; }
        readonly List<SkinBinding> bindings=new List<SkinBinding>();
        MaterialPropertyBlock block;
        Transform currentTransform;Transform head,helmet;Mesh helmetMesh;Material shellMaterial,edgeMaterial;
        public bool HelmetVisible=>helmet&&helmet.gameObject.activeSelf;
        public Bounds MeasuredHeadBounds {get;private set;}
        public int RigBoneCount {get;private set;}
        public void Apply(MetroPresentation view,MetroProfileV2 profile) {
            if(profile==null)return;
            Apply(view,profile.EquippedJacket,profile.EquippedShoes,profile.EquippedHead,profile.EquippedNeon);
        }
        public void Apply(MetroPresentation view,string jacketId,string shoesId,string headId,string neonId) {
            if(view)Apply(view.body,jacketId,shoesId,headId,neonId);
        }
        public void Apply(Transform body,MetroProfileV2 profile) {
            if(profile!=null)Apply(body,profile.EquippedJacket,profile.EquippedShoes,profile.EquippedHead,profile.EquippedNeon);
        }
        public void Apply(Transform body,string jacketId,string shoesId,string headId,string neonId) {
            if(!body)return;if(block==null)block=new MaterialPropertyBlock();EnsureBindings(body);
            var jacket=MetroWardrobeCatalog.Resolve(jacketId,MetroWardrobeSlot.Jacket);
            var shoes=MetroWardrobeCatalog.Resolve(shoesId,MetroWardrobeSlot.Shoes);
            var gear=MetroWardrobeCatalog.Resolve(headId,MetroWardrobeSlot.Head);
            var neon=MetroWardrobeCatalog.Resolve(neonId,MetroWardrobeSlot.Neon);
            foreach(var binding in bindings) {
                var renderer=binding.Skin;var materials=renderer.sharedMaterials;
                for(int slot=0;slot<materials.Length;slot++) {
                    var source=materials[slot];if(!source)continue;string name=Canonical(source.name);
                    bool cloth=name.StartsWith("Jacket_",StringComparison.Ordinal),shoe=name=="Shoes_Coral"||name=="Sole_Cream";
                    bool accent=name=="Accent_Cyan"||name=="Stitch_Thread",cap=name=="Cap_Sand";
                    // Skin, hair, cargo, board and every unrelated submesh receive no property writes.
                    if(!cloth&&!shoe&&!accent&&!cap)continue;
                    block.Clear();renderer.GetPropertyBlock(block,slot);
                    Color tint=source.HasProperty("_Color")?source.GetColor("_Color"):Color.white;
                    if(cloth&&jacket.Id!="jacket-original")tint=name=="Jacket_Cream"?jacket.Primary:jacket.Secondary;
                    if(shoe&&shoes.Id!="shoes-coral")tint=name=="Sole_Cream"?shoes.Secondary:shoes.Primary;
                    if(accent)tint=name=="Accent_Cyan"?neon.Primary:Color.Lerp(neon.Primary,Color.white,.25f);
                    block.SetColor("_Color",tint);
                    block.SetColor("_RimCyan",neon.Primary);block.SetColor("_RimMagenta",neon.Secondary);
                    block.SetColor("_WardrobeNeonA",neon.Primary);block.SetColor("_WardrobeNeonB",neon.Secondary);
                    block.SetFloat("_WardrobePatternTint",neon.Id=="neon-original"?0:1);
                    if(accent)block.SetColor("_EmissionColor",tint*(name=="Accent_Cyan"?1.5f:.20f));
                    renderer.SetPropertyBlock(block,slot);
                }
            }
            bool wearHelmet=MetroCityRewards.UsesHelmet(gear.Id);
            if(wearHelmet&&!helmet)BuildHelmet();
            foreach(var binding in bindings) {
                if(wearHelmet&&HasCap(binding.Skin)) {
                    if(!binding.WithoutCap)binding.WithoutCap=CreateWithoutCap(binding);
                    binding.Skin.sharedMesh=binding.WithoutCap;
                } else binding.Skin.sharedMesh=binding.Original;
            }
            if(helmet) {
                helmet.gameObject.SetActive(wearHelmet);
                var renderer=helmet.GetComponent<MeshRenderer>();
                for(int slot=0;slot<2;slot++) {
                    block.Clear();renderer.GetPropertyBlock(block,slot);
                    block.SetColor("_Color",slot==0?gear.Primary:neon.Primary);
                    block.SetColor("_EmissionColor",slot==0?Color.black:neon.Primary*1.4f);
                    block.SetColor("_RimCyan",neon.Primary);block.SetColor("_RimMagenta",neon.Secondary);
                    renderer.SetPropertyBlock(block,slot);
                }
            }
        }
        static string Canonical(string name)=>name.Replace(" (Instance)","").Replace("NEON rider ","");
        void EnsureBindings(Transform body) {
            if(currentTransform==body&&bindings.Count>0)return;
            Release();currentTransform=body;
            foreach(var renderer in body.GetComponentsInChildren<SkinnedMeshRenderer>(true)) {
                if(renderer.bones.Length!=13)continue;
                var originalBlocks=new MaterialPropertyBlock[renderer.sharedMaterials.Length];
                for(int slot=0;slot<originalBlocks.Length;slot++){originalBlocks[slot]=new MaterialPropertyBlock();renderer.GetPropertyBlock(originalBlocks[slot],slot);}
                bindings.Add(new SkinBinding{Skin=renderer,Original=renderer.sharedMesh,OriginalBlocks=originalBlocks});RigBoneCount=renderer.bones.Length;
                foreach(var bone in renderer.bones)if(bone&&bone.name=="Head")head=bone;
            }
            if(bindings.Count==0||!head)throw new InvalidOperationException("Wardrobe requires the existing 13-bone rider Head");
        }
        // Preview cloning can happen while the main rider wears a cap-stripped mesh.
        // Return the canonical original, not the temporary wardrobe mesh.
        public Mesh OriginalMeshFor(SkinnedMeshRenderer sourceSkin) {
            if(!sourceSkin)return null;
            foreach(var binding in bindings)if(binding.Skin==sourceSkin)return binding.Original;
            return sourceSkin.sharedMesh;
        }
        static bool HasCap(SkinnedMeshRenderer skin) {
            foreach(var material in skin.sharedMaterials)if(material&&Canonical(material.name)=="Cap_Sand")return true;return false;
        }
        static Mesh CreateWithoutCap(SkinBinding binding) {
            if(!binding.Original||!binding.Original.isReadable)throw new InvalidOperationException("Wardrobe source mesh must remain Read/Write enabled");
            var copy=Instantiate(binding.Original);copy.name=binding.Original.name+" wardrobe cap hidden";
            var materials=binding.Skin.sharedMaterials;
            for(int slot=0;slot<Math.Min(copy.subMeshCount,materials.Length);slot++)
                if(materials[slot]&&Canonical(materials[slot].name)=="Cap_Sand")copy.SetTriangles(Array.Empty<int>(),slot,false);
            // Vertices, weights, bindposes and all non-cap triangle indices remain identical.
            return copy;
        }
        Bounds MeasureHead() {
            bool first=true;var bounds=new Bounds();
            foreach(var binding in bindings) {
                var skin=binding.Skin;var mesh=binding.Original;
                if(!mesh||!mesh.isReadable)throw new InvalidOperationException("Head measurement requires readable source mesh");
                var vertices=mesh.vertices;var weights=mesh.boneWeights;var bindposes=mesh.bindposes;
                int headIndex=Array.IndexOf(skin.bones,head);if(headIndex<0)continue;
                var allowed=new bool[vertices.Length];var materials=skin.sharedMaterials;
                for(int slot=0;slot<Math.Min(mesh.subMeshCount,materials.Length);slot++) {
                    if(!materials[slot])continue;string name=Canonical(materials[slot].name);
                    if(name!="Skin_Warm"&&name!="Hair_Chestnut")continue;
                    foreach(int vertex in mesh.GetTriangles(slot))allowed[vertex]=true;
                }
                var matrices=new Matrix4x4[skin.bones.Length];
                for(int i=0;i<matrices.Length;i++)matrices[i]=head.worldToLocalMatrix*skin.bones[i].localToWorldMatrix*bindposes[i];
                for(int i=0;i<vertices.Length;i++) {
                    if(!allowed[i])continue;var w=weights[i];
                    float influence=(w.boneIndex0==headIndex?w.weight0:0)+(w.boneIndex1==headIndex?w.weight1:0)+
                        (w.boneIndex2==headIndex?w.weight2:0)+(w.boneIndex3==headIndex?w.weight3:0);
                    if(influence<.5f)continue;
                    Vector3 p=matrices[w.boneIndex0].MultiplyPoint3x4(vertices[i])*w.weight0+
                        matrices[w.boneIndex1].MultiplyPoint3x4(vertices[i])*w.weight1+
                        matrices[w.boneIndex2].MultiplyPoint3x4(vertices[i])*w.weight2+
                        matrices[w.boneIndex3].MultiplyPoint3x4(vertices[i])*w.weight3;
                    if(first){bounds=new Bounds(p,Vector3.zero);first=false;}else bounds.Encapsulate(p);
                }
            }
            if(first||bounds.size.x<=0||bounds.size.y<=0||bounds.size.z<=0)throw new InvalidOperationException("No GPU-reference head bounds");
            return bounds;
        }
        void BuildHelmet() {
            MeasuredHeadBounds=MeasureHead();var b=MeasuredHeadBounds;
            const int rings=12,segments=24;var vertices=new List<Vector3>();var uv=new List<Vector2>();
            var shell=new List<int>();var edge=new List<int>();
            Vector3 center=new Vector3(b.center.x,b.min.y+b.size.y*.59f,b.center.z);
            Vector3 radius=new Vector3(b.extents.x*1.12f,b.size.y*.52f,b.extents.z*1.13f);
            Vector3 faceForward=Vector3.ProjectOnPlane(head.InverseTransformDirection(currentTransform.parent.forward),Vector3.up).normalized;
            for(int ring=0;ring<=rings;ring++)for(int segment=0;segment<=segments;segment++) {
                float angle=segment/(float)segments*Mathf.PI*2;
                float front=Mathf.Max(0,Vector3.Dot(new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle)),faceForward));
                // A raised brow opening leaves eyes/nose clear; sides and nape retain coverage.
                float theta=ring/(float)rings*Mathf.Lerp(1.62f,.92f,front);
                vertices.Add(center+new Vector3(Mathf.Cos(angle)*Mathf.Sin(theta)*radius.x,Mathf.Cos(theta)*radius.y,Mathf.Sin(angle)*Mathf.Sin(theta)*radius.z));
                uv.Add(new Vector2(segment/(float)segments,ring/(float)rings));
            }
            for(int ring=0;ring<rings;ring++)for(int segment=0;segment<segments;segment++) {
                int a=ring*(segments+1)+segment,c=a+segments+1;var triangles=ring>=rings-1?edge:shell;
                triangles.Add(a);triangles.Add(a+1);triangles.Add(c);triangles.Add(a+1);triangles.Add(c+1);triangles.Add(c);
            }
            helmetMesh=new Mesh{name="GPU-fitted Pulse helmet"};helmetMesh.SetVertices(vertices);helmetMesh.SetUVs(0,uv);
            helmetMesh.subMeshCount=2;helmetMesh.SetTriangles(shell,0);helmetMesh.SetTriangles(edge,1);helmetMesh.RecalculateNormals();helmetMesh.RecalculateBounds();
            var shader=Shader.Find("MetroDrift/Neon Rider");if(!shader)throw new InvalidOperationException("Existing Neon Rider shader not found");
            shellMaterial=new Material(shader){name="Wardrobe helmet shell"};edgeMaterial=new Material(shader){name="Wardrobe helmet light rim"};
            foreach(var material in new[]{shellMaterial,edgeMaterial}) {
                material.SetFloat("_Metallic",.25f);material.SetFloat("_Glossiness",.35f);material.SetFloat("_RimStrength",.3f);
                material.SetFloat("_PatternStrength",0);material.SetFloat("_RimPower",3.6f);
            }
            var go=new GameObject("Wardrobe Pulse helmet",typeof(MeshFilter),typeof(MeshRenderer)){layer=head.gameObject.layer};helmet=go.transform;
            helmet.SetParent(head,false);helmet.localPosition=Vector3.zero;helmet.localRotation=Quaternion.identity;helmet.localScale=Vector3.one;
            go.GetComponent<MeshFilter>().sharedMesh=helmetMesh;go.GetComponent<MeshRenderer>().sharedMaterials=new[]{shellMaterial,edgeMaterial};
            // No colliders, Rigidbody, new bones or source material mutations.
        }
        void Release() {
            foreach(var binding in bindings) {
                if(binding.Skin&&binding.Skin.sharedMesh==binding.WithoutCap)binding.Skin.sharedMesh=binding.Original;
                if(binding.Skin)for(int slot=0;slot<binding.OriginalBlocks.Length;slot++)binding.Skin.SetPropertyBlock(binding.OriginalBlocks[slot],slot);
                ReleaseObject(binding.WithoutCap);
            }
            bindings.Clear();if(helmet)ReleaseObject(helmet.gameObject);ReleaseObject(helmetMesh);ReleaseObject(shellMaterial);ReleaseObject(edgeMaterial);
            helmet=null;head=null;helmetMesh=null;shellMaterial=edgeMaterial=null;currentTransform=null;RigBoneCount=0;
        }
        static void ReleaseObject(UnityEngine.Object value) {if(!value)return;if(Application.isPlaying)Destroy(value);else DestroyImmediate(value);}
        void OnDestroy()=>Release();
    }
}
