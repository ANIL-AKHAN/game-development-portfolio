#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.UI;
namespace MetroDrift
{
    public sealed partial class MetroCitySmoke
    {
        // DELIBERATE MODEL FIXTURE: not a simulated/played skill and never reported as one.
        static MetroRunSummary ModelSummary(string id)=>new MetroRunSummary{RunId=id,Mode=MetroMode.Endless,DefinitionId="p8-model-only",
            EndReason=MetroEndReason.Completed,Won=true,Distance=2000,HazardClears=50,CleanManuals=10,GrindDistance=500,PulseBest=10,
            CleanWallRideLandings=10,CleanGrindLandings=10,CleanCity180s=10,CleanBoardslides=10,RoofDistance=200};
        static MetroProfileV2 ModelContracts(int claimedRounds,bool ready=false)
        {
            var model=MetroProfileV2.FromJson(null,"{\"wallet\":5000,\"best\":11}");
            for(int round=0;round<claimedRounds+(ready?1:0);round++)
            {
                var summary=ModelSummary("model-fixture-round-"+round);Require(model.Settle(summary,model.BeginRun(summary.RunId)).Applied,"MODEL fixture settlement failed");
                if(round<claimedRounds)foreach(MetroCityBranch branch in Enum.GetValues(typeof(MetroCityBranch)))Require(model.ClaimCityContract(MetroMasteryContracts.At(branch,round).Id),"MODEL fixture claim failed");
            }
            return model;
        }
        static int Ink(RenderTexture texture)
        {
            var previous=RenderTexture.active;var image=new Texture2D(texture.width,texture.height,TextureFormat.RGB24,false);
            try{RenderTexture.active=texture;image.ReadPixels(new Rect(0,0,texture.width,texture.height),0,0);image.Apply();var colors=image.GetPixels32();var bg=colors[0];int n=0;
                for(int i=0;i<colors.Length;i+=4)if(Math.Abs(colors[i].r-bg.r)+Math.Abs(colors[i].g-bg.g)+Math.Abs(colors[i].b-bg.b)>25)n++;return n;}
            finally{RenderTexture.active=previous;Destroy(image);}
        }
        void Mastery()
        {
            R(MetroMasteryContracts.Count==18&&MetroCityRewards.Count==6&&MetroWardrobeCatalog.Count==17,"Catalog fixture:18 mastery contracts,6 unlock-only rewards and17 wardrobe entries");
            var all=ModelContracts(6);
            R(all.CityClaims==18&&all.CityRank==3&&Enumerable.Range(0,6).All(i=>all.OwnedWardrobe.Contains(MetroCityRewards.At(i).Id)),
                "MODEL fixture only: eighteen sequential claims derive rank3 and unlock all six cosmetics");
            string directory=Store("P5-native-catalog");var product=game.Product;product.HomeGarageButton.onClick.Invoke();product.GarageWardrobeButton.onClick.Invoke();
            var visited=new System.Collections.Generic.HashSet<string>();string profile=product.Profile.ToJson(),files=Files(directory);
            foreach(MetroWardrobeSlot slot in Enum.GetValues(typeof(MetroWardrobeSlot)))
            {
                product.WardrobeTabs[(int)slot].onClick.Invoke();int pages=0;
                do
                {
                    var ids=(string[])typeof(MetroProductSession).GetField("visibleWardrobeIds",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(product);
                    Require(ids.Length==3,"Wardrobe native page changed fixed3row budget");
                    for(int row=0;row<3;row++)
                    {
                        if(ids[row]==null){Require(!product.WardrobePreviewButtons[row].gameObject.activeSelf&&!product.WardrobeEquipButtons[row].gameObject.activeSelf,"Blank native page retained stale callback");continue;}
                        string id=ids[row];visited.Add(id);product.WardrobePreviewButtons[row].onClick.Invoke();product.WardrobePreview.RenderNow();
                        Require(Ink(product.WardrobePreview.Texture)>300&&product.Profile.ToJson()==profile&&Files(directory)==files,"Actual native preview empty or mutated profile/files: "+id);
                        if(MetroCityRewards.UnlockOnly(id))
                        {
                            Require(!product.WardrobeEquipButtons[row].interactable&&product.WardrobeEquipButtons[row].GetComponentInChildren<Text>().text.Contains("USTALIKTA AÇ"),"Locked native reward exposed purchase");
                            product.WardrobeEquipButtons[row].onClick.Invoke();Require(product.Profile.ToJson()==profile,"Disabled/stale native reward callback bought unearned cosmetic");
                        }
                    }
                    if(!product.WardrobePageNext.interactable)break;product.WardrobePageNext.onClick.Invoke();Require(++pages<3,"Native page loop failed to terminate");
                }while(true);
            }
            U(visited.Count==17,"Actual native tab/page callbacks render17 different real meshes/material variants; six unearned products stay unpurchasable with unchanged profile/fileSHA");Capture("wardrobe17-page");

            End();var ready=ModelContracts(2,true);directory=Path.Combine(rootDirectory,"P5-model-prepared-claim-ui");var store=new MetroProfileStore(directory);store.Save(ready);
            product.UseTestStore(directory);product.OpenHome();product.HomeMissionsButton.onClick.Invoke();product.MissionMasteryButton.onClick.Invoke();product.CityBranchButtons[0].onClick.Invoke();
            U(product.CityMasteryScreen.activeInHierarchy&&product.CityClaimButtons[2].interactable,"Actual native claim UI reads explicitly MODEL-PREPARED third contract eligibility");
            string blocked=store.PrimaryPath+".tmp",before=product.Profile.ToJson(),beforeFiles=Files(directory);Directory.CreateDirectory(blocked);
            product.CityClaimButtons[2].onClick.Invoke();
            U(product.Profile.ToJson()==before&&Files(directory)==beforeFiles&&product.CityClaimButtons[2].interactable,"MODEL-PREPARED claim UI real write failure rolls back complete profile/ownership and preserves retry");
            Require(Path.GetDirectoryName(Path.GetFullPath(blocked))==Path.GetFullPath(directory),"Unexpected isolated failure fixture path");Directory.Delete(blocked);
            product.CityClaimButtons[2].onClick.Invoke();string once=product.Profile.ToJson();product.CityClaimButtons[2].onClick.Invoke();
            U(product.Profile.CityState("city-flow-03").Claimed&&product.Profile.OwnedWardrobe.Contains("jacket-city-flow")&&product.Profile.ToJson()==once&&new MetroProfileStore(directory).Load().ToJson()==once,
                "MODEL-PREPARED UI claim persists one cosmetic; duplicate callback and disk reload cannot duplicate it");Capture("mastery-model-prepared-claim");
            product.CityPinButton.onClick.Invoke();game.StartProductRun(new MetroRunDefinition(MetroProductCatalog.LevelId(0),"Native live context",MetroMode.Career,0,0,140,0,Array.Empty<RouteItem>(),Array.Empty<float>()));To(8);
            U(product.CareerObjectiveLabel.gameObject.activeInHierarchy&&product.LiveMissionLabels.All(label=>!label.gameObject.activeSelf)&&!product.ExpansionFeedback.gameObject.activeSelf,
                "Actual running native context has one target/action row without simultaneous legacy mission/Pulse text");Capture("single-context-hud");End();completed.Add("mastery");
        }
    }
}
#endif
