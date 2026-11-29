using System;
using System.IO;
using UnityEngine;
using UnityEngine.UI;

namespace LexiconNoir
{
    public sealed partial class RoomApplication
    {
        public string CurrentEvidence{get;private set;} public bool DialogOpen=>modal.activeSelf;
        bool inventorySource,resetConfirm;
        readonly string[] titles={"Masadaki not","Yırtık kumaş","Ayakkabı izi"};
        readonly string[] descriptions={"Masanın üzerinde el yazılı bir not var. Metni henüz çözümlenmedi.","Açık renkli, kırmızı kenarlı bir kumaş parçası. Bir kenarı yırtılmış görünüyor.","Ahşap zeminde çamurlu bir ayakkabı izi var. Taban desenini yerinde inceleyip kaydedebilirsin."};

        void Begin(string title,string category){menu.SetActive(false);modal.SetActive(true);heading.text=title;context.text=category;Clear(list);Clear(actions);resetConfirm=false;}
        public void Inspect(string id){if(InspectOverride!=null&&InspectOverride(id))return;Inspect(id,false);}
        void Inspect(string id,bool fromInventory){int i=Array.IndexOf(EvidenceState.Valid,id);if(i<0)return;CurrentEvidence=id;inventorySource=fromInventory;Begin(titles[i],i==2?"İNCELEME KAYDI":"İNCELEME");var art=Find(id).GetComponentInChildren<Image>(true).sprite;var go=new GameObject("Evidence preview",typeof(RectTransform),typeof(Image),typeof(LayoutElement));go.transform.SetParent(list,false);go.GetComponent<LayoutElement>().preferredHeight=120;var image=go.GetComponent<Image>();image.sprite=art;image.preserveAspect=true;image.raycastTarget=false;Label(list,descriptions[i]);if(State.Has(id))Label(list,"✓ Envantere kaydedildi").color=Accent;else Action(actions,i==2?"İzi kaydet":i==1?"Kumaşı al":"Notu al",()=>CollectCurrent(),true);Action(actions,fromInventory?"Envantere dön":"Odaya dön",()=>{if(fromInventory)OpenInventory();else CloseDialog();});}
        public bool CollectCurrent(){if(!State.Collect(CurrentEvidence))return false;bool saved=Save();RefreshEvidence();Inspect(CurrentEvidence,inventorySource);Notice(saved?(State.Found.Count==3?"Üç delil kaydedildi":heading.text+" envantere eklendi") :"Delil bu oturumda kaydedildi; diske yazılamadı.");return true;}
        public void OpenInventory(){CurrentEvidence=null;Begin("Envanter · "+State.Found.Count+"/3","DELİL ÇANTASI");if(State.Found.Count==0)Label(list,"Henüz delil kaydetmedin. Odayı gez ve bulduklarını incele.");foreach(var id in State.Found){string captured=id;int i=Array.IndexOf(EvidenceState.Valid,id);Action(list,titles[i],()=>Inspect(captured,true));}Action(actions,"Odaya dön",CloseDialog,true);if(State.Found.Count>0)Action(actions,"Araştırmayı yeniden başlat",()=>{if(resetConfirm)return;resetConfirm=true;Label(list,"Bu oda demosundaki ilerleme sıfırlanacak.");Action(actions,"Evet, yeniden başlat",ResetInvestigation);});}
        public void ResetInvestigation(){State.Reset();Save();RefreshEvidence();OpenInventory();Notice("Araştırma yeniden başladı.");}
        public void CloseDialog(){modal.SetActive(false);CurrentEvidence=null;}
        public void RefreshEvidence(){foreach(var id in EvidenceState.Valid){var p=Find(id);if(p){bool visible=id=="clueFootprint"||!State.Has(id);p.gameObject.SetActive(visible);if(visible)foreach(var graphic in p.GetComponentsInChildren<Graphic>()){graphic.canvasRenderer.SetAlpha(1);graphic.SetAllDirty();}}}inventoryLabel.text="Envanter "+State.Found.Count+"/3";goal.text=State.Found.Count==3?"Üç delil kaydedildi":"Olay yerini incele";}
        bool Save(){try{Directory.CreateDirectory(Path.GetDirectoryName(saveFile));File.WriteAllText(saveFile+".tmp",State.Serialize());File.Copy(saveFile+".tmp",saveFile,true);File.Delete(saveFile+".tmp");return true;}catch(Exception e){Debug.LogWarning("Delil kaydı yazılamadı: "+e.Message);return false;}}
    }
}
