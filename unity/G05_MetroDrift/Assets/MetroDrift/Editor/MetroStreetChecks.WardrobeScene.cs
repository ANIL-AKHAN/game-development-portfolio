using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using Object=UnityEngine.Object;

namespace MetroDrift.Editor
{
    public static partial class MetroStreetChecks
    {
        static string ClothName(Material material)=>material.name.Replace("NEON rider ","").Replace(" (Instance)","");
        static Color[] SkinProperties(SkinnedMeshRenderer skin)
        {
            var colors=new List<Color>();var block=new MaterialPropertyBlock();
            for(int i=0;i<skin.sharedMaterials.Length;i++)
            {
                string name=ClothName(skin.sharedMaterials[i]);
                if(name!="Skin_Warm"&&name!="Hair_Chestnut")continue;
                skin.GetPropertyBlock(block,i);
                foreach(string key in new[]{"_Color","_EmissionColor","_RimCyan","_RimMagenta"})colors.Add(block.GetColor(key));
            }
            return colors.ToArray();
        }
        static int PreviewPixels(MetroWardrobePreview preview)
        {
            preview.RenderNow();var previous=RenderTexture.active;var image=new Texture2D(preview.Texture.width,preview.Texture.height,TextureFormat.RGB24,false);
            try
            {
                RenderTexture.active=preview.Texture;image.ReadPixels(new Rect(0,0,image.width,image.height),0,0);image.Apply();
                var pixels=image.GetPixels32();var background=pixels[0];int colored=0;
                for(int i=0;i<pixels.Length;i+=4)
                    if(Math.Abs(pixels[i].r-background.r)+Math.Abs(pixels[i].g-background.g)+Math.Abs(pixels[i].b-background.b)>25)colored++;
                return colored;
            }
            finally{RenderTexture.active=previous;Object.DestroyImmediate(image);}
        }
        public static IEnumerable<string> WardrobeScene(MetroGame game,Action<string> capture)
        {
            var checks=new List<string>();var product=game.Product;var view=game.presentation;
            string directory=Path.Combine(Path.GetTempPath(),"MetroDrift-Wardrobe-Scene-QA-"+Guid.NewGuid().ToString("N"));
            try
            {
                product.UseTestStore(directory,"{\"wallet\":5000,\"best\":11}");product.OpenHome();product.HomeGarageButton.onClick.Invoke();product.GarageWardrobeButton.onClick.Invoke();
                var preview=product.WardrobePreview;var cosmetics=view.GetComponent<MetroRiderCosmetics>();var skin=MetroGhostController.FindSkin(view);
                Require(product.WardrobeScreen.activeInHierarchy&&preview&&preview.Visible&&preview.Texture&&product.WardrobeImage.texture==preview.Texture&&
                    preview.Body&&preview.Board&&preview.Rider&&preview.Body!=view.body&&preview.Board!=view.board&&skin&&skin.bones.Length==13&&cosmetics,
                    "Actual garage wardrobe callback did not show isolated actual-mesh thirteen-bone preview");
                Require(preview.Body.GetComponentsInChildren<SkinnedMeshRenderer>(true).Any(renderer=>renderer.bones.Length==13)&&PreviewPixels(preview)>300,
                    "Wardrobe render texture contains no visible actual character/board");
                capture("s6-wardrobe-cap.png");
                var original=cosmetics.OriginalMeshFor(skin);var sourceMaterials=skin.sharedMaterials.Select(material=>material.GetInstanceID()).ToArray();
                var skinColors=SkinProperties(skin);Require(skinColors.Length>=4,"Approved skin/hair slots were not found for wardrobe isolation acceptance");
                string before=product.Profile.ToJson();Mesh mainMesh=skin.sharedMesh;
                for(int i=0;i<MetroWardrobeCatalog.Count;i++)
                {
                    var item=MetroWardrobeCatalog.At(i);product.SelectWardrobeSlot(item.Slot);product.PreviewWardrobe(item.Id);
                    Require(PreviewPixels(preview)>300&&product.Profile.ToJson()==before&&skin.sharedMesh==mainMesh&&
                        skin.sharedMaterials.Select(material=>material.GetInstanceID()).SequenceEqual(sourceMaterials)&&SkinProperties(skin).SequenceEqual(skinColors),
                        "Unowned preview changed main rider/profile/material state or rendered empty: "+item.Id);
                }
                product.SelectWardrobeSlot(MetroWardrobeSlot.Head);product.WardrobePreviewButtons[1].onClick.Invoke();capture("s6-wardrobe-helmet.png");
                checks.Add("Actual garage wardrobe shows real isolated13-bone meshes; all eleven owned/unowned previews render without changing profile, main mesh, skin properties or source materials");

                int wallet=product.Profile.Wallet;product.WardrobeEquipButtons[1].onClick.Invoke();
                Require(product.Profile.Wallet==wallet-350&&product.Profile.EquippedHead=="head-helmet"&&cosmetics.HelmetVisible,
                    "Actual helmet purchase/equip callback did not atomically charge and change main rider");
                product.WardrobeEquipButtons[1].onClick.Invoke();Require(product.Profile.Wallet==wallet-350,"Repeated helmet callback charged duplicate currency");
                var hidden=skin.sharedMesh;
                Require(hidden!=original&&hidden.vertexCount==original.vertexCount&&hidden.vertices.SequenceEqual(original.vertices)&&
                    hidden.boneWeights.SequenceEqual(original.boneWeights)&&hidden.bindposes.SequenceEqual(original.bindposes),"Helmet replaced source rig/vertices/weights/bindposes");
                for(int slot=0;slot<original.subMeshCount;slot++)
                    Require(ClothName(skin.sharedMaterials[slot])=="Cap_Sand"?hidden.GetTriangles(slot).Length==0:hidden.GetTriangles(slot).SequenceEqual(original.GetTriangles(slot)),
                        "Helmet hide changed non-cap topology or retained cap triangles");
                Require(SkinProperties(skin).SequenceEqual(skinColors)&&skin.sharedMaterials.Select(material=>material.GetInstanceID()).SequenceEqual(sourceMaterials),
                    "Helmet purchase changed approved skin/hair or source materials");
                var head=skin.bones.Single(bone=>bone.name=="Head");var helmet=head.Find("Wardrobe Pulse helmet");
                Require(helmet&&helmet.GetComponent<MeshFilter>()&&helmet.GetComponent<MeshRenderer>()&&helmet.GetComponentsInChildren<Collider>(true).Length==0,
                    "Actual helmet is not a rigid mesh directly attached to existing Head");
                var headBounds=cosmetics.MeasuredHeadBounds;var helmetBounds=helmet.GetComponent<MeshFilter>().sharedMesh.bounds;
                float worldSize=helmet.GetComponent<MeshRenderer>().bounds.size.magnitude;
                Require(headBounds.size.sqrMagnitude>0&&helmetBounds.max.y>headBounds.max.y&&helmetBounds.min.x<headBounds.min.x&&helmetBounds.max.x>headBounds.max.x&&
                    worldSize>.1f&&worldSize<1,"GPU-reference fitted helmet is missing head clearance or has non-human world scale: "+worldSize);
                Quaternion rest=head.localRotation;head.localRotation*=Quaternion.Euler(0,20,0);
                Require(Vector3.Distance(helmet.position,head.position)<.001f&&Quaternion.Angle(helmet.rotation,head.rotation)<.001f,"Helmet failed to follow actual Head pose");head.localRotation=rest;
                checks.Add("Actual one-price helmet transaction preserves skin/rig and every non-cap triangle; GPU-measured real helmet fits human scale and follows existing Head without collision geometry");

                var meshes=new HashSet<int>();int helmetMesh=helmet.GetComponent<MeshFilter>().sharedMesh.GetInstanceID();
                var helmetMaterials=helmet.GetComponent<Renderer>().sharedMaterials.Select(material=>material.GetInstanceID()).ToArray();
                for(int i=0;i<100;i++)
                {
                    cosmetics.Apply(view,"jacket-original","shoes-coral",i%2==0?"head-cap":"head-helmet","neon-original");
                    meshes.Add(skin.sharedMesh.GetInstanceID());
                    Require(helmet.GetComponent<MeshFilter>().sharedMesh.GetInstanceID()==helmetMesh&&helmet.GetComponent<Renderer>().sharedMaterials.Select(material=>material.GetInstanceID()).SequenceEqual(helmetMaterials),
                        "Cap/helmet switches grew owned mesh/material instances");
                }
                Require(meshes.Count==2,"Cap/helmet switching failed bounded two-mesh cache");
                cosmetics.Apply(view,"jacket-original","shoes-coral","head-cap","neon-original");Require(skin.sharedMesh==original&&!cosmetics.HelmetVisible,"Cap restore did not return exact original mesh");
                cosmetics.Apply(view,product.Profile);
                checks.Add("One hundred cap/helmet changes reuse two skin meshes, one helmet mesh and fixed material IDs; returning to cap restores exact original source");

                product.SelectWardrobeSlot(MetroWardrobeSlot.Jacket);product.WardrobePreviewButtons[1].onClick.Invoke();capture("s6-wardrobe-carbon.png");
                var store=new MetroProfileStore(directory);string blocked=store.PrimaryPath+".tmp";
                Directory.CreateDirectory(blocked);string snapshot=product.Profile.ToJson();
                Require(!product.BuyOrEquipWardrobe("jacket-carbon")&&product.Profile.ToJson()==snapshot&&product.Profile.EquippedJacket=="jacket-original",
                    "Real wardrobe save failure did not roll back ownership, wallet and equipped slot");
                Require(Path.GetDirectoryName(Path.GetFullPath(blocked))==Path.GetFullPath(directory),"Unexpected isolated wardrobe failure fixture path");Directory.Delete(blocked);
                Require(product.BuyOrEquipWardrobe("jacket-carbon"),"Wardrobe retry failed after isolated write obstruction removed");
                Require(product.BuyOrEquipWardrobe("shoes-ivory")&&product.BuyOrEquipWardrobe("neon-gold"),"Actual alternate shoe/neon transactions failed");
                product.SelectWardrobeSlot(MetroWardrobeSlot.Neon);product.PreviewWardrobe("neon-gold");capture("s6-wardrobe-neon.png");
                var restored=new MetroProfileStore(directory).Load();
                Require(restored.EquippedHead=="head-helmet"&&restored.EquippedJacket=="jacket-carbon"&&restored.EquippedShoes=="shoes-ivory"&&restored.EquippedNeon=="neon-gold"&&
                    restored.Wallet==5000-350-250-180-300,"Actual wardrobe retry/equipment did not survive disk reload with exact charges");
                checks.Add("Real obstructed file write rolls back purchase/equipment; retry succeeds and all four selected slots persist with exact one-time prices");

                product.WardrobeBackButton.onClick.Invoke();Require(product.GarageScreen.activeInHierarchy&&!preview.Visible,"Wardrobe back did not hide isolated render stage");
                game.StartProductRun(MetroProductCatalog.Career(game.route,0));view.Sync(game.Run);game.SyncGhostAfterPresentation();
                var controller=game.GetComponent<MetroGhostController>();var ghost=controller.LiveView;
                Require(ghost&&ghost.Bones.Length==13&&ghost.GetComponentsInChildren<Renderer>(true).Length==2&&ghost.Skin.sharedMesh.isReadable,
                    "Helmet ghost lost thirteen-bone/two-renderer/readable geometry contract");
                int expectedIndices=view.body.GetComponentsInChildren<SkinnedMeshRenderer>(true).Where(renderer=>MetroGhostController.VisibleSourceRenderer(renderer,view.body)).Sum(renderer=>renderer.sharedMesh.triangles.Length)+
                    view.body.GetComponentsInChildren<MeshFilter>(true).Where(filter=>MetroGhostController.VisibleSourceRenderer(filter.GetComponent<Renderer>(),view.body)).Sum(filter=>filter.sharedMesh.triangles.Length);
                Require(ghost.Skin.sharedMesh.triangles.Length==expectedIndices,"Actual ghost omitted helmet or restored hidden cap triangles");
                game.EndProductRun();
                if(Application.isBatchMode)Require(AudioListener.volume==0,"Wardrobe scene broke batch silence");
                checks.Add("Actual equipped helmet enters readable two-renderer ghost mesh with exact visible topology; stage hides on back and batch output stays silent");
            }
            finally{product.RestoreDefaultStore();game.StartRun();}
            return checks;
        }
    }
}
