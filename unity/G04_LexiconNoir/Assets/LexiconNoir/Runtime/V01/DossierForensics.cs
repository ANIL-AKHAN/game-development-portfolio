using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace LexiconNoir.V01
{
    public sealed partial class DossierShell
    {
        public bool ForensicMode{get;private set;}
        public Button ForensicButton{get;private set;}
        public IReadOnlyList<ForensicTrace> ForensicTraces=>forensicTraces;
        public IReadOnlyCollection<string> FoundForensicIds=>forensicFound;
        public IReadOnlyList<ForensicObservation> ForensicObservations=>forensicData.Where(x=>forensicFound.Contains(x.id)).ToArray();
        readonly List<ForensicTrace> forensicTraces=new List<ForensicTrace>();
        readonly List<ForensicObservation> forensicData=new List<ForensicObservation>();
        readonly HashSet<string> forensicFound=new HashSet<string>();
        RectTransform forensicTint;string forensicCase;Sprite fingerArt,stepArt;
        RectTransform ForensicWorld=>linkedPrimaryWorld?linkedPrimaryWorld:app.gesture.world;
        void InitializeForensics()
        {
            if(!ForensicButton){ForensicButton=Button(shell,"ForensicToggle","Mor ışık",160,44);ForensicButton.transform.SetSiblingIndex(modal.GetSiblingIndex());ForensicButton.onClick.AddListener(()=>SetForensicMode(!ForensicMode));}
            RefreshForensicCase();LayoutForensics();
        }
        void RefreshForensicCase()
        {
            if(Case==null||!app||!app.gesture||!app.gesture.world)return;
            var world=ForensicWorld;if(forensicCase==Case.id&&forensicTint&&forensicTint.parent==world)return;
            foreach(var trace in forensicTraces)if(trace){trace.gameObject.SetActive(false);Destroy(trace.gameObject);}forensicTraces.Clear();forensicData.Clear();if(forensicTint){forensicTint.gameObject.SetActive(false);Destroy(forensicTint.gameObject);}
            forensicCase=Case.id;ForensicMode=false;
            forensicTint=Rect(world,"Forensic purple light");Stretch(forensicTint);var tint=forensicTint.gameObject.AddComponent<Image>();tint.color=new Color(.19f,.035f,.38f,.38f);tint.raycastTarget=false;
            Vector2 finger,feet;
            switch(CurrentRoomId)
            {
                case "notary":finger=new Vector2(470,435);feet=new Vector2(1100,625);break;
                case "theatre":finger=new Vector2(1010,370);feet=new Vector2(1160,638);break;
                case "cinema":finger=new Vector2(325,495);feet=new Vector2(1390,575);break;
                default:
                    var target=GetEvidenceTarget(0);var local=target?world.InverseTransformPoint(target.TransformPoint(target.rect.center)):Vector3.zero;
                    finger=new Vector2(local.x+55,-local.y+20);feet=new Vector2(world.rect.width*.88f,world.rect.height*.86f);break;
            }
            finger = AvailableTracePosition(finger, new Vector2(55, 62), null);
            feet = AvailableTracePosition(feet, new Vector2(105, 110), finger);
            AddForensicTrace(0,true,finger);AddForensicTrace(1,false,feet);UpdateForensicVisibility();
        }

        Vector2 AvailableTracePosition(Vector2 preferred, Vector2 size, Vector2? existingFinger)
        {
            var world = ForensicWorld.rect;
            // Keep both optional traces accessible without covering a normal clue target.
            foreach (var offset in ForensicTraceOffsets)
            {
                var candidate = preferred + offset;
                var traceRect = new Rect(candidate - size * .6f, size * 1.2f);
                if (traceRect.xMin < 0 || traceRect.yMin < 0 || traceRect.xMax > world.width || traceRect.yMax > world.height)
                    continue;
                if (existingFinger.HasValue && traceRect.Overlaps(new Rect(existingFinger.Value - new Vector2(33, 38), new Vector2(66, 76))))
                    continue;
                bool overlapsClue = false;
                foreach (var target in sceneTargets)
                {
                    var center = new Vector2(target.anchoredPosition.x, -target.anchoredPosition.y);
                    if (!traceRect.Overlaps(new Rect(center - target.rect.size * .5f, target.rect.size))) continue;
                    overlapsClue = true;
                    break;
                }
                if (!overlapsClue) return candidate;
            }
            return preferred;
        }

        static readonly Vector2[] ForensicTraceOffsets =
        {
            Vector2.zero, new Vector2(90, 0), new Vector2(-90, 0), new Vector2(0, -96), new Vector2(0, 96),
            new Vector2(165, 0), new Vector2(-165, 0), new Vector2(125, -85), new Vector2(-125, -85),
            new Vector2(0, -160), new Vector2(-210, 0), new Vector2(210, 0)
        };
        void AddForensicTrace(int index,bool finger,Vector2 position)
        {
            int e=finger?0:Mathf.Min(2,Case.evidence.Length-1);
            forensicData.Add(new ForensicObservation{id=Case.id+(finger?"-UV-P":"-UV-A"),title=finger?"Kısmi parmak izi":"Ayak izi dizisi",description=finger?"Çalışma yüzeyinde kısmi bir temas izi bulundu. Tek başına kimliği kanıtlamaz; yakındaki nesne ve ifadelerle birlikte değerlendir.":"Geçiş zemininde bir ayakkabının bıraktığı izler belirginleşti. İz yönünü olay kayıtlarıyla karşılaştır; tek başına suçluyu göstermez.",location=Case.location+(finger?" · çalışma yüzeyi":" · geçiş zemini"),relatedEvidenceId=Case.evidence[e].id,art=TraceArt(finger)});
            var r=Rect(ForensicWorld,finger?"Forensic fingerprint":"Forensic footsteps",finger?55:105,finger?62:110);r.anchorMin=r.anchorMax=new Vector2(0,1);r.pivot=new Vector2(.5f,.5f);r.anchoredPosition=new Vector2(position.x,-position.y);r.localRotation=Quaternion.Euler(0,0,finger?-16:-27);
            var graphic=r.gameObject.AddComponent<ForensicTraceGraphic>();graphic.fingerprint=finger;graphic.color=new Color(.86f,.78f,1,.98f);graphic.raycastTarget=true;
            var trace=r.gameObject.AddComponent<ForensicTrace>();trace.owner=this;trace.index=index;trace.fingerprint=finger;forensicTraces.Add(trace);
        }
        Sprite TraceArt(bool finger)
        {
            if(finger&&fingerArt)return fingerArt;if(!finger&&stepArt)return stepArt;
            var tex=Resources.Load<Texture2D>("Forensics/TraceSheet");if(!tex)return null;
            var sprite=Sprite.Create(tex,new Rect(finger?0:tex.width/2,0,tex.width/2,tex.height),new Vector2(.5f,.5f),100);
            if(finger)fingerArt=sprite;else stepArt=sprite;return sprite;
        }
        void UpdateForensics(){if(ForensicMode&&(!LinkedPrimaryAreaActive||FrontEndOpen||Page!=DossierPage.CrimeScene))ForensicMode=false;UpdateForensicVisibility();}
        void UpdateForensicVisibility()
        {
            bool visible=LinkedPrimaryAreaActive&&ForensicMode&&!FrontEndOpen&&Page==DossierPage.CrimeScene;if(forensicTint)forensicTint.gameObject.SetActive(visible);
            foreach(var trace in forensicTraces)if(trace)trace.gameObject.SetActive(visible);
            if (evidenceUvMark) evidenceUvMark.gameObject.SetActive(visible);
            if(ForensicButton){ForensicButton.gameObject.SetActive(LinkedPrimaryAreaActive&&Page==DossierPage.CrimeScene&&!FrontEndOpen);ForensicButton.interactable=!ModalOpen;ForensicButton.GetComponentInChildren<Text>().text=ForensicMode?"Mor ışık · AÇIK":"Mor ışık";ForensicButton.image.color=ForensicMode?new Color32(109,66,170,255):RoomApplication.Surface;}
        }
        void LayoutForensics(){if(!ForensicButton||!shell)return;var r=(RectTransform)ForensicButton.transform;r.anchorMin=r.anchorMax=new Vector2(0,0);r.pivot=Vector2.zero;r.anchoredPosition=new Vector2(12,126);r.sizeDelta=new Vector2(Mathf.Min(160,shell.rect.width-140),44);}
        void OnForensicPageChanged(){if(Page!=DossierPage.CrimeScene)ForensicMode=false;UpdateForensicVisibility();}
        public void SetForensicMode(bool active){if(!LinkedPrimaryAreaActive||FrontEndOpen||Page!=DossierPage.CrimeScene||ModalOpen)return;ForensicMode=active;UpdateForensicVisibility();}
        public void InspectForensicTrace(int index)
        {
            if(!LinkedPrimaryAreaActive||!ForensicMode||FrontEndOpen||index<0||index>=forensicData.Count)return;var data=forensicData[index];Dialog(data.title);
            var preview=Rect(modalBody,"Forensic trace preview");preview.gameObject.AddComponent<LayoutElement>().preferredHeight=120;
            if(data.art){var image=preview.gameObject.AddComponent<Image>();image.sprite=data.art;image.preserveAspect=true;image.raycastTarget=false;}
            else{var graphic=preview.gameObject.AddComponent<ForensicTraceGraphic>();graphic.fingerprint=index==0;graphic.color=new Color(.8f,.65f,1);graphic.raycastTarget=false;}
            Paragraph(modalBody,data.location);Paragraph(modalBody,data.description);
            if(!forensicFound.Contains(data.id))Action("İzi dosyaya ekle",()=>CollectForensicTrace(index),true);else Paragraph(modalBody,LastSaveSucceeded?"✓ Kriminal gözlem dosyada kayıtlı":"Bu oturumda bulundu; diske kaydedilemedi.");
            int evidence=index==0?0:Mathf.Min(2,Case.evidence.Length-1);Action("Yakındaki nesneyi incele",()=>{CloseModal();InspectEvidence(evidence);});Action("Odaya dön",CloseModal);
        }
        public void CollectForensicTrace(int index){if(!LinkedPrimaryAreaActive||!ForensicMode||FrontEndOpen||index<0||index>=forensicData.Count)return;if(!forensicFound.Add(forensicData[index].id))return;bool saved=Save();RenderDrawer();InspectForensicTrace(index);Notify(saved?"Kriminal gözlem dosyaya eklendi.":"İz bu oturumda bulundu; diske kaydedilemedi.");}
        public void RestoreForensicObservations(string[] ids)
        {
            forensicFound.Clear();if(ids==null)return;foreach(var id in ids){if(id!=Case.id+"-UV-P"&&id!=Case.id+"-UV-A"||!forensicFound.Add(id))throw new FormatException("Geçersiz kriminal gözlem kaydı.");}
        }
        public void ClearForensicObservations(){forensicFound.Clear();ForensicMode=false;}
        void AppendForensicDrawer(){if(!LinkedPrimaryAreaActive||forensicFound.Count==0)return;Paragraph(drawerContent,"Kriminal gözlemler",true);for(int i=0;i<forensicData.Count;i++){int index=i;var data=forensicData[i];if(forensicFound.Contains(data.id))RoomApplication.Action(drawerContent,data.title,()=>{ForensicMode=true;UpdateForensicVisibility();InspectForensicTrace(index);});}}
        void DisposeForensics(){if(fingerArt)Destroy(fingerArt);if(stepArt)Destroy(stepArt);}
    }
}
