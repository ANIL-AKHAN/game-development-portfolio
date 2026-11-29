using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace G03.Modern
{
    // Identity ink is evaluated by the jersey's own material, never by a floating
    // renderer. UV3 stores a reference point on the neutral skinned surface.
    internal sealed class ModernJerseyPrint : IDisposable
    {
        private const int GlyphCount=10,FontSize=192;
        private const string OwnedCharacters="DENİZ EFE0123456789";
        private readonly Transform root;
        private readonly List<Material> materials=new List<Material>();
        private readonly List<Mesh> ownedMeshes=new List<Mesh>();
        private readonly Vector4[] glyphRect=new Vector4[GlyphCount],glyphUV=new Vector4[GlyphCount],glyphBasis=new Vector4[GlyphCount];
        private readonly Font font;
        private readonly string playerName;
        private int number,club;
        private bool subscribed,updating,ready,atlasDirty=true;
        private int lastTouchFrame=-1;
        private string numberText;
        private Texture lastAtlas;
        private float centerX,numberY=1.27f,nameY=1.425f,frontY=1.30f,badgeY=1.425f,height=.22f;
        private Color shirtColor=Color.white;
        internal SkinnedMeshRenderer Surface {get;private set;}
        internal Mesh OriginalMesh {get;private set;}
        internal bool IsSurfaceBound => Surface&&Surface.sharedMesh&&Surface.sharedMesh.HasVertexAttribute(VertexAttribute.TexCoord2)&&materials.Count>0;
        internal int MeshCount=>ownedMeshes.Count;
        internal ModernJerseyPrint(Transform root,SkinnedMeshRenderer[] renderers,string displayName,int shirtNumber)
        {
            this.root=root;playerName=displayName;number=Mathf.Clamp(shirtNumber,1,99);numberText=number.ToString();
            font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            font.RequestCharactersInTexture(OwnedCharacters,FontSize,FontStyle.Bold);
            var shader=Shader.Find("G03/JerseyIdentity");if(!shader)throw new InvalidOperationException("G03 surface jersey identity shader is missing.");
            try
            {
            foreach(var renderer in renderers)
            {
                bool jersey=false;foreach(var material in renderer.sharedMaterials)if(IsJersey(material)){jersey=true;break;}
                if(!jersey)continue;
                if(!renderer.sharedMesh.isReadable)throw new InvalidOperationException("G03 footballer mesh must be readable to add identity UV3 without changing its geometry. Run the footballer importer.");
                var source=renderer.sharedMesh;
                var baked=new Mesh{name="G03 temporary neutral jersey projection"};
                try
                {
                    renderer.BakeMesh(baked);
                    Vector3[] vertices=baked.vertices,normals=baked.normals;
                    if(vertices.Length!=source.vertexCount)throw new InvalidOperationException("G03 neutral skin projection changed vertex count.");
                    var reference=new List<Vector4>(vertices.Length);
                    Matrix4x4 toRoot=root.worldToLocalMatrix*renderer.localToWorldMatrix;
                    Matrix4x4 normalMatrix=toRoot.inverse.transpose;
                    foreach(var vertex in vertices)reference.Add(Vector4.zero);
                    for(int i=0;i<vertices.Length;i++)
                    {
                        Vector3 p=toRoot.MultiplyPoint3x4(vertices[i]);Vector3 normal=normalMatrix.MultiplyVector(normals[i]).normalized;
                        reference[i]=new Vector4(p.x,p.y,p.z,normal.z);
                    }
                    if(!Surface)
                    {
                        Surface=renderer;OriginalMesh=source;
                        centerX=root.InverseTransformPoint(renderer.rootBone?renderer.rootBone.position:renderer.bounds.center).x;
                        // The central jersey triangles define placement in the actual
                        // normalized actor, rather than guessed offsets on a spine.
                        float low=float.PositiveInfinity,high=float.NegativeInfinity;
                        for(int sub=0;sub<source.subMeshCount;sub++)
                        {
                            if(sub>=renderer.sharedMaterials.Length||!IsJersey(renderer.sharedMaterials[sub]))continue;
                            foreach(int index in source.GetTriangles(sub))
                            {
                                Vector4 p=reference[index];
                                if(Mathf.Abs(p.x-centerX)>.16f||Mathf.Abs(p.w)<.3f)continue;
                                low=Mathf.Min(low,p.y);high=Mathf.Max(high,p.y);
                            }
                        }
                        if(!float.IsInfinity(low)&&high-low>.20f)
                        {
                            float span=high-low;numberY=Mathf.Lerp(low,high,.53f);nameY=Mathf.Lerp(low,high,.88f);frontY=Mathf.Lerp(low,high,.57f);badgeY=Mathf.Lerp(low,high,.86f);height=Mathf.Clamp(span*.42f,.18f,.25f);
                        }
                    }
                    // Instantiate copies positions, normals, topology, bone weights and
                    // bindposes byte-for-byte; SetUVs touches only the unused UV3 channel.
                    var projected=UnityEngine.Object.Instantiate(source);projected.name=source.name+" G03 identity UV3";
                    projected.SetUVs(2,reference);ownedMeshes.Add(projected);renderer.sharedMesh=projected;
                }
                finally{Release(baked);}
                foreach(var material in renderer.sharedMaterials)
                {
                    if(!IsJersey(material))continue;
                    UseIdentityShader(material,shader);materials.Add(material);
                    material.SetColor("_PrintColor",new Color(.90f,.95f,.86f));
                    material.SetFloat("_ClubVisible",string.IsNullOrEmpty(playerName)?0:1);
                    material.SetVector("_PrintCenter",new Vector4(centerX,badgeY-1.425f,0,0));
                }
            }
            ready=true;SetActive(true);
            }
            catch{Dispose();throw;}
        }
        private static bool IsJersey(Material material)
        {if(!material)return false;string name=material.name.ToLowerInvariant();return name.Contains("jersey")||name.Contains("shirt");}
        internal void SetActive(bool active)
        {
            if(active==subscribed)return;subscribed=active;
            if(active){Font.textureRebuilt+=AtlasChanged;if(ready)Refresh();}else Font.textureRebuilt-=AtlasChanged;
        }
        internal void SetNumber(int value)
        {value=Mathf.Clamp(value,1,99);if(value==number)return;number=value;numberText=number.ToString();atlasDirty=true;Refresh();}
        internal void SetClub(int value){club=Mathf.Clamp(value,0,1);UpdateClubTint();}
        internal void SetKit(Color shirt){shirtColor=shirt;UpdateClubTint();}
        private void UpdateClubTint()
        {
            Color tint=club==1?new Color(.79f,.74f,.52f):new Color(.07f,.25f,.17f);
            if(shirtColor.grayscale<.32f)tint=club==1?new Color(.88f,.83f,.61f):new Color(.84f,.92f,.79f);
            foreach(var material in materials)if(material)material.SetColor("_ClubTint",tint);
        }
        private static void UseIdentityShader(Material material,Shader shader)
        {
            // Runtime shader switches must preserve the actual PBR football kit;
            // matching property names alone do not guarantee retained values.
            Texture fabric=material.GetTexture("_MainTex"),normal=material.GetTexture("_BumpMap"),surface=material.GetTexture("_MetallicGlossMap");
            Vector2 fabricScale=material.GetTextureScale("_MainTex"),fabricOffset=material.GetTextureOffset("_MainTex"),normalScale=material.GetTextureScale("_BumpMap"),normalOffset=material.GetTextureOffset("_BumpMap"),surfaceScale=material.GetTextureScale("_MetallicGlossMap"),surfaceOffset=material.GetTextureOffset("_MetallicGlossMap");
            Color tint=material.GetColor("_Color");float bump=material.GetFloat("_BumpScale"),metallic=material.GetFloat("_Metallic"),gloss=material.GetFloat("_Glossiness");
            bool hasNormal=material.IsKeywordEnabled("_NORMALMAP"),hasSurface=material.IsKeywordEnabled("_METALLICGLOSSMAP");
            material.shader=shader;
            material.SetTexture("_MainTex",fabric);material.SetTextureScale("_MainTex",fabricScale);material.SetTextureOffset("_MainTex",fabricOffset);
            material.SetTexture("_BumpMap",normal);material.SetTextureScale("_BumpMap",normalScale);material.SetTextureOffset("_BumpMap",normalOffset);
            material.SetTexture("_MetallicGlossMap",surface);material.SetTextureScale("_MetallicGlossMap",surfaceScale);material.SetTextureOffset("_MetallicGlossMap",surfaceOffset);
            material.SetColor("_Color",tint);material.SetFloat("_BumpScale",bump);material.SetFloat("_Metallic",metallic);material.SetFloat("_Glossiness",gloss);
            if(hasNormal)material.EnableKeyword("_NORMALMAP");else material.DisableKeyword("_NORMALMAP");
            if(hasSurface)material.EnableKeyword("_METALLICGLOSSMAP");else material.DisableKeyword("_METALLICGLOSSMAP");
        }
        private void AtlasChanged(Font changed)
        {
            if(changed!=font)return;atlasDirty=true;
            if(!updating)Refresh();
        }
        internal void TouchFrame()
        {
            if(!ready||!subscribed||lastTouchFrame==Time.frameCount)return;
            EnsureCharacters(false);
        }
        private void Refresh(){EnsureCharacters(true);}
        private void EnsureCharacters(bool forceUpload)
        {
            if(!ready)return;
            if(updating){atlasDirty=true;return;}
            updating=true;
            try
            {
                // Unity retains only characters used recently when rebuilding a
                // dynamic atlas. Keep this cached repertoire live for every active
                // pose/replay frame, and re-request it before reading any UVs.
                font.RequestCharactersInTexture(OwnedCharacters,FontSize,FontStyle.Bold);
                lastTouchFrame=Time.frameCount;
                Texture currentAtlas=font.material.mainTexture;
                if(!forceUpload&&!atlasDirty&&currentAtlas==lastAtlas)return;
                Array.Clear(glyphRect,0,GlyphCount);Array.Clear(glyphUV,0,GlyphCount);Array.Clear(glyphBasis,0,GlyphCount);
                atlasDirty=false;
                WriteText(numberText,0,2,centerX,numberY,height,-1);
                if(!string.IsNullOrEmpty(playerName)){WriteText(playerName,2,5,centerX,nameY,Mathf.Clamp(height*.23f,.045f,.058f),-1);WriteText(numberText,7,2,centerX,frontY,Mathf.Clamp(height*.55f,.105f,.135f),1);}
                foreach(var material in materials)
                {
                    if(!material)continue;material.SetTexture("_GlyphAtlas",currentAtlas);material.SetVectorArray("_GlyphRect",glyphRect);material.SetVectorArray("_GlyphUV",glyphUV);material.SetVectorArray("_GlyphBasis",glyphBasis);
                }
                lastAtlas=currentAtlas;
            }
            finally{updating=false;}
        }
        private void WriteText(string text,int first,int limit,float x,float y,float desiredHeight,float side)
        {
            float width=0,minY=float.PositiveInfinity,maxY=float.NegativeInfinity;
            var characters=new CharacterInfo[Mathf.Min(text.Length,limit)];
            for(int i=0;i<characters.Length;i++)
            {
                CharacterInfo info;if(!font.GetCharacterInfo(text[i],out info,FontSize,FontStyle.Bold)){atlasDirty=true;continue;}
                characters[i]=info;width+=info.advance;minY=Mathf.Min(minY,info.minY);maxY=Mathf.Max(maxY,info.maxY);
            }
            if(maxY<=minY)return;float scale=desiredHeight/(maxY-minY),pen=-width*.5f;
            for(int i=0;i<characters.Length;i++)
            {
                CharacterInfo info=characters[i];int slot=first+i;
                glyphRect[slot]=new Vector4(x+(pen+info.minX)*scale,y+(info.minY-(minY+maxY)*.5f)*scale,(info.maxX-info.minX)*scale,(info.maxY-info.minY)*scale);
                Vector2 origin=info.uvBottomLeft,right=info.uvBottomRight-origin,up=info.uvTopLeft-origin;
                glyphUV[slot]=new Vector4(origin.x,origin.y,side,1);glyphBasis[slot]=new Vector4(right.x,right.y,up.x,up.y);pen+=info.advance;
            }
        }
        public void Dispose()
        {
            SetActive(false);ready=false;foreach(var mesh in ownedMeshes)if(mesh)Release(mesh);ownedMeshes.Clear();materials.Clear();Surface=null;OriginalMesh=null;
        }
        private static void Release(UnityEngine.Object value){if(!value)return;if(Application.isPlaying)UnityEngine.Object.Destroy(value);else UnityEngine.Object.DestroyImmediate(value);}
    }
}



