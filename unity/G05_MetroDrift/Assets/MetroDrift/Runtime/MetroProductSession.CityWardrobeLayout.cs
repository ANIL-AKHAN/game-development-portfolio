// The original three preview/equip pairs form three stable columns per page.
using UnityEngine;
using UnityEngine.UI;
namespace MetroDrift
{
    public partial class MetroProductSession
    {
        public Button WardrobePagePrevious,WardrobePageNext;
        public Text WardrobePageLabel;
        int wardrobePage;
        float cityWardrobeHeight=-1,cityWardrobeWidth=-1,cityWardrobeScale=-1;
        public ScrollRect CityWardrobeScroll;
        public RectTransform CityWardrobeViewport,CityWardrobeContent;
        public void BuildCityWardrobePagingUI()
        {
            if(!WardrobeScreen)return;
            for(int i=0;i<3;i++)
            {
                float x=.08f+i*.29f;
                Move(WardrobePreviewButtons[i].transform,x,.285f,x+.26f,.36f);
                Move(WardrobeEquipButtons[i].transform,x,.205f,x+.26f,.275f);
                WardrobePreviewButtons[i].GetComponentInChildren<Text>().fontSize=11;
                WardrobeEquipButtons[i].GetComponentInChildren<Text>().fontSize=10;
            }
            if(!WardrobePagePrevious)
            {
                WardrobePagePrevious=Action(WardrobeScreen.transform,"Previous wardrobe page","← ÖNCEKİ",.08f,.12f,.35f,.19f,false);
                WardrobePageNext=Action(WardrobeScreen.transform,"Next wardrobe page","SONRAKİ →",.65f,.12f,.92f,.19f,false);
                WardrobePagePrevious.GetComponentInChildren<Text>().fontSize=11;
                WardrobePageNext.GetComponentInChildren<Text>().fontSize=11;
                WardrobePageLabel=Label(WardrobeScreen.transform,"Wardrobe page number","",12,.36f,.12f,.64f,.19f,Color.white);
            }
            Wire(WardrobePagePrevious,()=>ChangeCityWardrobePage(-1));Wire(WardrobePageNext,()=>ChangeCityWardrobePage(1));
            if(!CityWardrobeViewport)
            {
                var panel=Panel("Wardrobe compact viewport",WardrobeScreen.transform,.08f,.02f,.92f,.60f,new Color(0,0,0,.001f));
                CityWardrobeViewport=panel.rectTransform;CityWardrobeViewport.gameObject.AddComponent<RectMask2D>();
                CityWardrobeContent=Rect("Wardrobe compact content",CityWardrobeViewport,0,1,1,1);CityWardrobeContent.pivot=new Vector2(.5f,1);
                CityWardrobeScroll=panel.gameObject.AddComponent<ScrollRect>();CityWardrobeScroll.viewport=CityWardrobeViewport;CityWardrobeScroll.content=CityWardrobeContent;
                CityWardrobeScroll.horizontal=false;CityWardrobeScroll.vertical=true;CityWardrobeScroll.inertia=false;
                CityWardrobeScroll.movementType=ScrollRect.MovementType.Clamped;CityWardrobeViewport.gameObject.SetActive(false);
            }
            cityWardrobeHeight=-1;
        }
        bool ApplyCityWardrobeLayout()
        {
            if(!CityMenuMeasure(WardrobeScreen,out float width,out float height,out float scale))return false;
            if(Mathf.Abs(height-cityWardrobeHeight)<.1f&&Mathf.Abs(width-cityWardrobeWidth)<.1f&&Mathf.Abs(scale-cityWardrobeScale)<.0001f)return false;
            cityWardrobeHeight=height;cityWardrobeWidth=width;cityWardrobeScale=scale;
            bool scroll=height<400;float controlHeight=269;
            float previous=CityWardrobeViewport.gameObject.activeSelf?CityWardrobeScroll.verticalNormalizedPosition:1;
            CityWardrobeViewport.gameObject.SetActive(scroll);CityWardrobeScroll.enabled=scroll;
            if(scroll)
            {
                Move(CityWardrobeViewport,0,10/height,1,.60f);
                CityWardrobeContent.sizeDelta=new Vector2(0,controlHeight/scale);
            }
            Transform parent=scroll?CityWardrobeContent:WardrobeScreen.transform;
            float container=scroll?controlHeight:height,offset=scroll?0:10;
            int textSize=Mathf.Max(12,Mathf.CeilToInt(12/scale));
            CityWardrobeControl(WardrobeBackButton,parent,.08f,.92f,offset,container,textSize);
            CityWardrobeControl(WardrobePagePrevious,parent,.08f,.35f,offset+55,container,textSize);
            CityWardrobeControl(WardrobePageNext,parent,.65f,.92f,offset+55,container,textSize);
            WardrobePageLabel.transform.SetParent(parent,false);Move(WardrobePageLabel.transform,.36f,(offset+55)/container,.64f,(offset+104)/container);WardrobePageLabel.fontSize=textSize;
            for(int i=0;i<3;i++)
            {
                float x=.08f+i*.29f;
                CityWardrobeControl(WardrobeEquipButtons[i],parent,x,x+.26f,offset+110,container,textSize);
                CityWardrobeControl(WardrobePreviewButtons[i],parent,x,x+.26f,offset+165,container,textSize);
            }
            for(int i=0;i<4;i++)CityWardrobeControl(WardrobeTabs[i],parent,.08f+i*.215f,.275f+i*.215f,offset+220,container,textSize);
            float previewBottom=scroll?height*.60f+6:285;
            var title=WardrobeScreen.transform.Find("Wardrobe title");var frame=WardrobeScreen.transform.Find("Actual 3D rider preview");
            Move(title,.08f,(height-38)/height,.92f,(height-8)/height);
            if(title)title.GetComponent<Text>().fontSize=Mathf.Max(24,Mathf.CeilToInt(18/scale));
            Move(WardrobeWallet.transform,.08f,(height-62)/height,.92f,(height-40)/height);WardrobeWallet.fontSize=textSize;
            Move(frame,.08f,previewBottom/height,.92f,(height-68)/height);
            if(scroll){CityWardrobeScroll.StopMovement();CityWardrobeScroll.verticalNormalizedPosition=previous;}
            return true;
        }
        static void CityWardrobeControl(Button button,Transform parent,float x,float right,float bottom,float height,int fontSize)
        {
            button.transform.SetParent(parent,false);Move(button.transform,x,bottom/height,right,(bottom+49)/height);
            button.GetComponentInChildren<Text>().fontSize=fontSize;
        }
        int CityWardrobePageCount()
        {
            int count=0;for(int i=0;i<MetroWardrobeCatalog.Count;i++)if(MetroWardrobeCatalog.At(i).Slot==wardrobeSlot)count++;
            return Mathf.Max(1,(count+2)/3);
        }
        void ChangeCityWardrobePage(int direction)
        {
            if(page!=ProductPage.Wardrobe)return;
            int next=Mathf.Clamp(wardrobePage+direction,0,CityWardrobePageCount()-1);if(next==wardrobePage)return;
            wardrobePage=next;previewWardrobeId=null;wardrobeDirty=true;MenuSound();Render();
        }
        // Resolve only the visible page into the fixed three-element button arrays.
        string CityWardrobeVisibleId(int visualIndex)
        {
            int index=0,wanted=wardrobePage*3+visualIndex;
            for(int i=0;i<MetroWardrobeCatalog.Count;i++)
            {var item=MetroWardrobeCatalog.At(i);if(item.Slot==wardrobeSlot){if(index==wanted)return item.Id;index++;}}
            return null;
        }
        void RenderCityWardrobePagingUI()
        {
            int pages=CityWardrobePageCount();wardrobePage=Mathf.Clamp(wardrobePage,0,pages-1);
            if(WardrobePagePrevious)WardrobePagePrevious.interactable=wardrobePage>0;
            if(WardrobePageNext)WardrobePageNext.interactable=wardrobePage+1<pages;
            if(WardrobePageLabel)WardrobePageLabel.text=(wardrobePage+1)+" / "+pages;
        }
    }
}
