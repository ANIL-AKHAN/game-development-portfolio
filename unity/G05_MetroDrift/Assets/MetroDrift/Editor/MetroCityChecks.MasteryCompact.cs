using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object=UnityEngine.Object;

namespace MetroDrift.Editor
{
    public static partial class MetroCityChecks
    {
        static partial class MasteryRasterRunner
        {
            const string CompactKey="MetroDrift.QA.MasteryCompact";
            static bool IsCompact=>SessionState.GetBool(CompactKey,false);
            static Vector2 oldSafeMin,oldSafeMax,oldSafeOffsetMin,oldSafeOffsetMax;
            static float oldMatch;static CanvasScaler scaler;
            static Rect referenceSafe;
            static string referenceKey,reachKey;
            static readonly Dictionary<string,HashSet<int>> reached=new Dictionary<string,HashSet<int>>();
            static void SaveCompactState()
            {
                oldSafeMin=game.safeArea.anchorMin;oldSafeMax=game.safeArea.anchorMax;oldSafeOffsetMin=game.safeArea.offsetMin;oldSafeOffsetMax=game.safeArea.offsetMax;
                scaler=game.safeArea.GetComponentInParent<CanvasScaler>();oldMatch=scaler.matchWidthOrHeight;
            }
            static void RestoreCompactState()
            {
                game.safeArea.anchorMin=oldSafeMin;game.safeArea.anchorMax=oldSafeMax;game.safeArea.offsetMin=oldSafeOffsetMin;game.safeArea.offsetMax=oldSafeOffsetMax;
                scaler.matchWidthOrHeight=oldMatch;
            }
            static void Reference(int width,int height,int top,int bottom)
            {
                if(target.width!=width||target.height!=height)
                {
                    camera.targetTexture=null;target.Release();Object.DestroyImmediate(target);Object.DestroyImmediate(image);
                    target=new RenderTexture(width,height,24);target.Create();image=new Texture2D(width,height,TextureFormat.RGB24,false);camera.targetTexture=target;
                }
                camera.aspect=width/(float)height;scaler.matchWidthOrHeight=width/(float)height>.52f?1:0;
                game.safeArea.anchorMin=new Vector2(0,bottom/(float)height);game.safeArea.anchorMax=new Vector2(1,1-top/(float)height);
                game.safeArea.offsetMin=game.safeArea.offsetMax=Vector2.zero;
                referenceSafe=new Rect(0,bottom,width,height-top-bottom);referenceKey=width+"x"+height+"-safe"+(height-top-bottom);reachKey="";
                Canvas.ForceUpdateCanvases();
            }
            static void BuildCompactCases()
            {
                foreach(var frame in new[]{(width:320,height:568,top:24,bottom:24),(width:390,height:844,top:24,bottom:30),(width:320,height:568,top:44,bottom:44)})
                {
                    var selectedFrame=frame;
                    for(int branch=0;branch<3;branch++)
                    foreach(float position in selectedFrame.height-selectedFrame.top-selectedFrame.bottom<511?new[]{1f,.5f,0f}:new[]{1f})
                    {
                        int selectedBranch=branch;float scrollPosition=position;
                        cases.Add(()=>
                        {
                            Reference(selectedFrame.width,selectedFrame.height,selectedFrame.top,selectedFrame.bottom);
                            MasteryStore(game,MasteryFixture(2),"CompactMastery");OpenMasteryFromHome(game.Product);game.Product.CityBranchButtons[selectedBranch].onClick.Invoke();
                            Canvas.ForceUpdateCanvases();
                            if(referenceSafe.height<511)
                            {
                                var scroll=game.Product.CityMasteryScroll;
                                Require(scroll&&scroll.gameObject.activeInHierarchy&&scroll.vertical&&scroll.content&&scroll.viewport,
                                    "P5 safe height below511 has no reachable scrolling fallback: "+referenceKey);
                                scroll.verticalNormalizedPosition=scrollPosition;Canvas.ForceUpdateCanvases();
                            }
                            reachKey=referenceKey+"-branch"+selectedBranch;if(!reached.ContainsKey(reachKey))reached.Add(reachKey,new HashSet<int>());
                            labels=Array.Empty<Text>();name="p5-compact-"+referenceKey+"-branch"+selectedBranch+"-scroll"+Mathf.RoundToInt(scrollPosition*100)+".png";
                        });
                    }
                    cases.Add(()=>
                    {
                        Reference(selectedFrame.width,selectedFrame.height,selectedFrame.top,selectedFrame.bottom);MasteryStore(game,MasteryFixture(2),"CompactPins");
                        game.Product.HomeMissionsButton.onClick.Invoke();labels=Array.Empty<Text>();name="p5-compact-"+referenceKey+"-mission-pins.png";
                    });
                    foreach(MetroWardrobeSlot slot in Enum.GetValues(typeof(MetroWardrobeSlot)))
                    {
                        var selectedSlot=slot;int count=Enumerable.Range(0,17).Count(i=>MetroWardrobeCatalog.At(i).Slot==slot);
                        for(int page=0;page<(count+2)/3;page++)
                        {
                            int selectedPage=page;cases.Add(()=>
                            {
                                Reference(selectedFrame.width,selectedFrame.height,selectedFrame.top,selectedFrame.bottom);MasteryStore(game,MasteryFixture(0,false),"CompactWardrobe");
                                game.Product.HomeGarageButton.onClick.Invoke();game.Product.GarageWardrobeButton.onClick.Invoke();game.Product.SelectWardrobeSlot(selectedSlot);
                                for(int n=0;n<selectedPage;n++)game.Product.WardrobePageNext.onClick.Invoke();
                                labels=Array.Empty<Text>();name="p5-compact-"+referenceKey+"-wardrobe-"+selectedSlot+"-page"+selectedPage+".png";
                            });
                        }
                    }
                }
            }
            static Rect Project(RectTransform rect)
            {
                var corners=new Vector3[4];rect.GetWorldCorners(corners);var p=corners.Select(camera.WorldToViewportPoint).ToArray();
                return Rect.MinMaxRect(p.Min(v=>v.x)*target.width,p.Min(v=>v.y)*target.height,p.Max(v=>v.x)*target.width,p.Max(v=>v.y)*target.height);
            }
            static Rect Intersect(Rect a,Rect b)
            {float x=Mathf.Max(a.xMin,b.xMin),y=Mathf.Max(a.yMin,b.yMin);return Rect.MinMaxRect(x,y,Mathf.Max(x,Mathf.Min(a.xMax,b.xMax)),Mathf.Max(y,Mathf.Min(a.yMax,b.yMax)));}
            static Rect Clip(Transform item)
            {
                Rect clip=referenceSafe;
                foreach(var mask in item.GetComponentsInParent<RectMask2D>(true))if(mask.enabled&&mask.gameObject.activeInHierarchy)clip=Intersect(clip,Project(mask.rectTransform));
                return clip;
            }
            static bool Inside(Rect full,Rect clip,float tolerance=.5f)
            {return full.xMin>=clip.xMin-tolerance&&full.xMax<=clip.xMax+tolerance&&full.yMin>=clip.yMin-tolerance&&full.yMax<=clip.yMax+tolerance;}
            static Button[] CompactButtons()
            {
                var p=game.Product;
                if(p.CityMasteryScreen.activeInHierarchy)return p.CityBranchButtons.Concat(p.CityClaimButtons).Concat(new[]{p.CityMasteryBackButton,p.CityPinButton}).ToArray();
                if(p.MissionScreen.activeInHierarchy)return p.MissionPinButtons.Concat(new[]{p.MissionMasteryButton,p.MissionBackButton}).ToArray();
                if(p.WardrobeScreen.activeInHierarchy)return p.WardrobeTabs.Concat(p.WardrobePreviewButtons).Concat(p.WardrobeEquipButtons).Concat(new[]{p.WardrobePagePrevious,p.WardrobePageNext,p.WardrobeBackButton}).ToArray();
                throw new InvalidOperationException("P5 compact expected a new mastery/mission-pin/wardrobe screen");
            }
            static void CompactGeometry()
            {
                var actualSafe=Project(game.safeArea);
                Require(Mathf.Abs(actualSafe.xMin-referenceSafe.xMin)<.6f&&Mathf.Abs(actualSafe.yMin-referenceSafe.yMin)<.6f&&
                    Mathf.Abs(actualSafe.width-referenceSafe.width)<.6f&&Mathf.Abs(actualSafe.height-referenceSafe.height)<.6f,
                    "P5 compact explicit safe-area fixture was overwritten/misprojected: expected="+referenceSafe+" actual="+actualSafe);
                var visible=new List<KeyValuePair<Button,Rect>>();
                foreach(var button in CompactButtons().Distinct())
                {
                    if(!button||!button.gameObject.activeInHierarchy||!button.enabled)continue;
                    var full=Project((RectTransform)button.transform);var clip=Clip(button.transform);var shown=Intersect(full,clip);
                    if(shown.width<.5f||shown.height<.5f)continue;
                    if(button.IsInteractable())
                    {
                        Require(full.width>=47.99f&&full.height>=47.99f,
                            "P5 new interactive target below48x48 reference units: "+button.name+" actual="+full+" "+referenceKey);
                        if(!Inside(full,clip))
                        {
                            Require(button.GetComponentsInParent<ScrollRect>(true).Any(scroll=>scroll.enabled&&scroll.vertical&&scroll.gameObject.activeInHierarchy),
                                "P5 non-scrollable target is clipped outside explicit safe area: "+button.name+" rect="+full+" clip="+clip);
                        }
                        else visible.Add(new KeyValuePair<Button,Rect>(button,full));
                    }
                }
                for(int a=0;a<visible.Count;a++)for(int b=a+1;b<visible.Count;b++)
                {
                    var overlap=Intersect(visible[a].Value,visible[b].Value);
                    Require(overlap.width*overlap.height<1,
                        "P5 new interactive hit targets overlap: "+visible[a].Key.name+" / "+visible[b].Key.name+" area="+overlap+" "+referenceKey);
                }
                if(game.Product.CityMasteryScreen.activeInHierarchy)
                {
                    for(int row=0;row<6;row++)
                    {
                        var label=game.Product.CityContractLabels[row];var card=(RectTransform)label.transform.parent;
                        if(Inside(Project(card),Clip(card)))reached[reachKey].Add(row);
                    }
                }
                checks.Add("P5 projected48x48 interactive targets/no overlap/safe area passed "+referenceKey+" page="+game.Product.CurrentPage+
                    " actualSafe="+actualSafe+" canvasScale="+canvas.scaleFactor+" match="+scaler.matchWidthOrHeight+"; reference units, not Android dp");
            }
            static Text[] CompactLabels()
            {
                var result=CompactButtons().Where(button=>button&&button.gameObject.activeInHierarchy&&Inside(Project((RectTransform)button.transform),Clip(button.transform)))
                    .Select(button=>button.GetComponentInChildren<Text>()).Where(label=>label&&label.gameObject.activeInHierarchy).ToList();
                if(game.Product.CityMasteryScreen.activeInHierarchy)
                    result.AddRange(game.Product.CityContractLabels.Where(label=>Inside(Project(label.rectTransform),Clip(label.transform))));
                if(game.Product.WardrobeScreen.activeInHierarchy)result.Add(game.Product.WardrobePageLabel);
                Require(result.Count>0,"P5 compact screen has no fully visible text/control");return result.Distinct().ToArray();
            }
            static void FinishCompactReachability()
            {
                foreach(var entry in reached)Require(entry.Value.Count==6,
                    "P5 compact/fallback did not expose all six complete mastery rows through real scroll positions: "+entry.Key+" rows="+string.Join(",",entry.Value));
                checks.Add("P5 all six mastery rows remain fully reachable across compact/tall safe areas and below511 scrolling fallback");
            }
        }
    }
}
