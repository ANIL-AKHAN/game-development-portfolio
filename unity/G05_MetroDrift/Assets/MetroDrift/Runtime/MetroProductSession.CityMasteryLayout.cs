using System;
using UnityEngine;
using UnityEngine.UI;

namespace MetroDrift
{
    public partial class MetroProductSession
    {
        public ScrollRect CityMasteryScroll;
        public RectTransform CityMasteryViewport,CityMasteryContent;
        readonly Vector3[] cityMasteryCorners=new Vector3[4];
        RectTransform[] cityMasteryRows=Array.Empty<RectTransform>();
        float cityMasteryRasterWidth=-1,cityMasteryRasterHeight=-1,cityMasteryRasterScale=-1;
        bool cityMasteryCompact,cityMasteryScrolling;

        void BuildCityMasteryLayout()
        {
            if(cityMasteryRows.Length!=CityContractLabels.Length)
            {
                cityMasteryRows=new RectTransform[CityContractLabels.Length];
                for(int i=0;i<cityMasteryRows.Length;i++)cityMasteryRows[i]=(RectTransform)CityContractLabels[i].transform.parent;
            }
            if(!CityMasteryViewport)
            {
                var image=Panel("Mastery compact viewport",CityMasteryScreen.transform,.08f,.14f,.92f,.71f,
                    new Color(0,0,0,.001f));
                CityMasteryViewport=image.rectTransform;
                CityMasteryViewport.gameObject.AddComponent<RectMask2D>();
                CityMasteryContent=Rect("Mastery compact content",CityMasteryViewport,0,1,1,1);
                CityMasteryContent.pivot=new Vector2(.5f,1);
                CityMasteryScroll=CityMasteryViewport.gameObject.AddComponent<ScrollRect>();
                CityMasteryScroll.viewport=CityMasteryViewport;CityMasteryScroll.content=CityMasteryContent;
                CityMasteryScroll.horizontal=false;CityMasteryScroll.vertical=true;
                CityMasteryScroll.movementType=ScrollRect.MovementType.Clamped;
                CityMasteryScroll.inertia=false;CityMasteryScroll.scrollSensitivity=30;
                CityMasteryViewport.gameObject.SetActive(false);
            }
            // Initialize may rerun after other UI builders restore their own anchors.
            cityMasteryRasterHeight=-1;
        }

        bool ApplyCityMasteryLayout()
        {
            var screen=(RectTransform)CityMasteryScreen.transform;
            var canvas=CityMasteryScreen.GetComponentInParent<Canvas>();
            Camera camera=canvas&&canvas.renderMode!=RenderMode.ScreenSpaceOverlay?canvas.worldCamera:null;
            screen.GetWorldCorners(cityMasteryCorners);
            Vector2 min=RectTransformUtility.WorldToScreenPoint(camera,cityMasteryCorners[0]),max=min;
            for(int i=1;i<cityMasteryCorners.Length;i++)
            {
                var point=RectTransformUtility.WorldToScreenPoint(camera,cityMasteryCorners[i]);
                min=Vector2.Min(min,point);max=Vector2.Max(max,point);
            }
            float height=max.y-min.y,width=max.x-min.x;
            if(height<=0||width<=0||screen.rect.height<=0)return false;
            // Measured render units, not Android dp/iOS pt and not Screen.height.
            float scale=height/screen.rect.height;
            if(Mathf.Abs(height-cityMasteryRasterHeight)<.1f&&Mathf.Abs(width-cityMasteryRasterWidth)<.1f&&
                Mathf.Abs(scale-cityMasteryRasterScale)<.0001f)return false;
            cityMasteryRasterHeight=height;cityMasteryRasterWidth=width;cityMasteryRasterScale=scale;
            cityMasteryCompact=height<680||width<350;
            bool scroll=height<511;
            float previousScroll=cityMasteryScrolling?CityMasteryScroll.verticalNormalizedPosition:1;
            cityMasteryScrolling=scroll;

            var title=CityMasteryScreen.transform.Find("Mastery title");
            bool minimalHeader=scroll&&height<280;
            if(title)title.gameObject.SetActive(!minimalHeader);
            CityRankLabel.gameObject.SetActive(!minimalHeader);
            int textSize=Mathf.Max(12,Mathf.CeilToInt(12/scale));
            int footerSize=Mathf.Max(13,Mathf.CeilToInt(13/scale));
            if(title)title.GetComponent<Text>().fontSize=Mathf.Max(29,Mathf.CeilToInt(18/scale));
            CityRankLabel.fontSize=Mathf.Max(13,textSize);
            Move(title,.08f,.905f,.92f,.975f);Move(CityRankLabel.transform,.08f,.835f,.92f,.895f);
            for(int i=0;i<CityBranchButtons.Length;i++)
            {
                float x=.08f+i*.29f;
                Move(CityBranchButtons[i].transform,x,.730f,x+.26f,.826f);
                CityBranchButtons[i].GetComponentInChildren<Text>().fontSize=textSize;
            }
            Move(CityMasteryBackButton.transform,.08f,.025f,.48f,.119f);
            if(CityPinButton)Move(CityPinButton.transform,.52f,.025f,.92f,.119f);
            CityMasteryBackButton.GetComponentInChildren<Text>().fontSize=footerSize;
            if(CityPinButton)CityPinButton.GetComponentInChildren<Text>().fontSize=footerSize;

            if(scroll)
            {
                // Fixed header/actions stay outside the clipped, draggable list.
                // Every claim remains reachable at full64-render-unit height.
                float branchTop;
                if(minimalHeader)branchTop=height-8;
                else
                {
                    float titleHeight=Mathf.Max(26,title?title.GetComponent<Text>().fontSize*scale*1.2f:26);
                    float titleTop=height-10,titleBottom=titleTop-titleHeight;
                    Move(title,.08f,titleBottom/height,.92f,titleTop/height);
                    float rankTop=titleBottom-6,rankBottom=rankTop-22;
                    Move(CityRankLabel.transform,.08f,rankBottom/height,.92f,rankTop/height);
                    branchTop=rankBottom-8;
                }
                float branchBottom=branchTop-49;
                for(int i=0;i<CityBranchButtons.Length;i++)
                {float x=.08f+i*.29f;Move(CityBranchButtons[i].transform,x,branchBottom/height,x+.26f,branchTop/height);}
                float footerBottom=10,footerTop=59;
                Move(CityMasteryBackButton.transform,.08f,footerBottom/height,.48f,footerTop/height);
                if(CityPinButton)Move(CityPinButton.transform,.52f,footerBottom/height,.92f,footerTop/height);
                Move(CityMasteryViewport,.08f,(footerTop+12)/height,.92f,(branchBottom-12)/height);
                const float rowPixels=64,gapPixels=6;
                float rowHeight=rowPixels/scale,gap=gapPixels/scale;
                CityMasteryContent.sizeDelta=new Vector2(0,cityMasteryRows.Length*rowHeight+(cityMasteryRows.Length-1)*gap);
                for(int i=0;i<cityMasteryRows.Length;i++)
                {
                    var row=cityMasteryRows[i];row.SetParent(CityMasteryContent,false);
                    row.anchorMin=new Vector2(0,1);row.anchorMax=new Vector2(1,1);row.pivot=new Vector2(.5f,1);
                    float top=-i*(rowHeight+gap);row.offsetMin=new Vector2(0,top-rowHeight);row.offsetMax=new Vector2(0,top);
                }
            }
            else for(int i=0;i<cityMasteryRows.Length;i++)
            {
                var row=cityMasteryRows[i];row.SetParent(screen,false);
                float top=.710f-i*.096f;Move(row,.08f,top-.094f,.92f,top);
            }
            CityMasteryViewport.gameObject.SetActive(scroll);CityMasteryScroll.enabled=scroll;
            if(scroll){CityMasteryScroll.StopMovement();CityMasteryScroll.verticalNormalizedPosition=previousScroll;}
            for(int i=0;i<CityContractLabels.Length;i++)
            {
                Move(CityContractLabels[i].transform,.025f,.025f,.69f,.975f);
                CityContractLabels[i].fontSize=textSize;
                Move(CityClaimButtons[i].transform,.72f,0,.98f,1);
                CityClaimButtons[i].GetComponentInChildren<Text>().fontSize=textSize;
            }
            return true;
        }
    }
}
