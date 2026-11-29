using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace LexiconNoir.V01
{
    public sealed partial class DossierShell
    {
        readonly HashSet<string> found = new HashSet<string>();
        public IReadOnlyCollection<string> Found => found;

        public bool InspectSlot(string slot){int index=Array.IndexOf(Slots,slot);if(index<0)return false;InspectEvidence(index);return true;}
        public void InspectEvidence(int index)
        {
            if (index < 0 || index >= Case.evidence.Length || FrontEndOpen || !LinkedAllowsEvidenceRead(index)) return;
            if (TryInspectDepthEvidence(index)) return;
            var evidence = Case.evidence[index];
            Dialog(evidence.title);
            var imageRoot = new GameObject("Evidence preview", typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(LayoutElement));
            imageRoot.transform.SetParent(modalBody, false);
            imageRoot.GetComponent<LayoutElement>().preferredHeight = 142;
            var preview = imageRoot.GetComponent<UnityEngine.UI.Image>();
            preview.sprite = GetEvidenceArt(index);
            preview.preserveAspect = true;
            preview.raycastTarget = false;
            string detail = GetEvidenceUvDetail(index);
            bool showUvDetail = ForensicMode && Page == DossierPage.CrimeScene && !string.IsNullOrWhiteSpace(detail);
            if (!showUvDetail || !string.Equals(evidence.observation, detail, StringComparison.Ordinal))
                Paragraph(modalBody, evidence.observation);

            if (showUvDetail)
            {
                dialogHeight = 490;
                Paragraph(modalBody, "Mor ışıkta görülen ayrıntı", true);
                Paragraph(modalBody, detail);
            }

            AppendDepthEvidenceDetails(modalBody,evidence);
            if (found.Contains(evidence.id))
            {
                Paragraph(modalBody, LastSaveSucceeded ? "✓ Dosyaya kaydedildi" : "Bu oturumda bulundu; diske kaydedilemedi.");
                AppendReadout(modalBody, evidence);
                AppendReasoningPinAction(modalBody, evidence.id, false);
                AppendIdentificationEvidenceAction(modalBody, evidence.id);
            }
            else Action(index == 2 ? "Kaydı dosyaya ekle" : "Delili dosyaya ekle", () => Collect(index), true);
            Action("Odaya dön", CloseModal);
        }

        public void Collect(int index)
        {
            if(!LinkedPrimaryAreaActive)return;
            if (!CanCollectDepthEvidence(index)) return;
            if (index < 0 || index >= Case.evidence.Length || !found.Add(Case.evidence[index].id)) return;
            bool saved = Save();
            Refresh();
            InspectEvidence(index);
            Notify(saved ? "Delil dosyaya eklendi." : "Delil bu oturumda bulundu; diske kaydedilemedi.");
        }
        void RenderDrawer(){drawer.gameObject.SetActive(Page==DossierPage.CrimeScene&&expanded);drawerLabel.text="Deliller ("+found.Count+"/"+Case.evidence.Length+")  "+(expanded?"⌄":"⌃");Clear(drawerContent);AppendReasoningEntrance(drawerContent,false);if(found.Count==0)Paragraph(drawerContent,"Henüz delil kaydetmedin. Odayı inceleyerek kendin ara.");foreach(var e in Case.evidence.Where(e=>found.Contains(e.id))){int i=Array.IndexOf(Case.evidence,e);RoomApplication.Action(drawerContent,e.title,()=>InspectEvidence(i));}AppendForensicDrawer();}
    }
}
