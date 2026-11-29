using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.UI;
namespace LexiconNoir
{
    public sealed partial class RoomApplication:MonoBehaviour
    {
        public RoomGesture gesture; public RectTransform safeArea,footer,modalPanel,menuPanel;
        public GameObject modal,menu; public Transform list,actions,menuList;
        public Text heading,context,goal,status,inventoryLabel;
        public Button inventoryButton,resetViewButton,zoomInButton,zoomOutButton,lampButton,chairButton,menuButton,closeDialogButton;
        public RoomProp[] props; public EvidenceState State{get;private set;}
        public string SavePath=>saveFile;
        public void RefreshLayout()=>Update();
        public Sprite roundedPanel;public static Sprite Rounded;
        [NonSerialized]public bool useDossier;
        public Func<string,bool> InspectOverride;
        public Action<string> NoticeRaised;
        public Action<string> PropActivated;
        float statusUntil; string saveFile;
        public static readonly Color Ink=new Color32(255,244,219,255),Surface=new Color32(23,50,67,255),Accent=new Color32(246,189,96,255);
        static Font font; public static Font Font=>font?font:font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        void Awake(){var footerLayout=footer.GetComponent<HorizontalLayoutGroup>();footerLayout.childControlWidth=true;footerLayout.childControlHeight=true;foreach(var button in new[]{lampButton,chairButton,menuButton,inventoryButton}){var label=button.GetComponentInChildren<Text>().rectTransform;label.anchorMin=Vector2.zero;label.anchorMax=Vector2.one;label.offsetMin=new Vector2(5,0);label.offsetMax=new Vector2(-5,0);}Rounded=roundedPanel;string dir=Environment.GetEnvironmentVariable("LEXICON_QA_SAVE_DIR");saveFile=Path.Combine(string.IsNullOrEmpty(dir)?Application.persistentDataPath:dir,"lexicon-room-v1.json");string raw=null;try{if(File.Exists(saveFile))raw=File.ReadAllText(saveFile);}catch(Exception e){Debug.LogWarning("Delil kaydı okunamadı: "+e.Message);}State=EvidenceState.Restore(raw);inventoryButton.onClick.AddListener(OpenInventory);resetViewButton.onClick.AddListener(gesture.ResetView);zoomInButton.onClick.AddListener(()=>gesture.SetZoom(gesture.zoom+.2f));zoomOutButton.onClick.AddListener(()=>gesture.SetZoom(gesture.zoom-.2f));lampButton.onClick.AddListener(()=>Activate("lamp"));chairButton.onClick.AddListener(()=>Activate("chair"));menuButton.onClick.AddListener(OpenMenu);closeDialogButton.onClick.AddListener(CloseDialog);modal.SetActive(false);menu.SetActive(false);RefreshEvidence();Notice("Odayı sürükle · Delilleri kendin ara");}
        void Update(){var a=Screen.safeArea;safeArea.anchorMin=new Vector2(a.x/Screen.width,a.y/Screen.height);safeArea.anchorMax=new Vector2(a.xMax/Screen.width,a.yMax/Screen.height);safeArea.offsetMin=safeArea.offsetMax=Vector2.zero;float w=safeArea.rect.width,h=safeArea.rect.height;footer.anchorMin=footer.anchorMax=Vector2.zero;footer.pivot=Vector2.zero;footer.sizeDelta=new Vector2(Mathf.Min(490,w-24),48);footer.anchoredPosition=new Vector2(12,12);modalPanel.sizeDelta=new Vector2(Mathf.Min(420,w-24),Mathf.Min(560,h-24));menuPanel.sizeDelta=new Vector2(Mathf.Min(330,w-24),Mathf.Min(540,h-100));status.gameObject.SetActive(!useDossier&&Time.unscaledTime<statusUntil);if(Input.GetKeyDown(KeyCode.Escape)){if(DialogOpen)CloseDialog();else menu.SetActive(false);}}
        public RoomProp Find(string id)=>Array.Find(props,p=>p.id==id);
        public void Activate(string id){var p=Find(id);if(!p)return;if(p.ActivationOverride==null)gesture.Focus((RectTransform)p.transform);p.Activate();}
        public void Notice(string text){NoticeRaised?.Invoke(text);status.text=text;statusUntil=Time.unscaledTime+2.3f;status.gameObject.SetActive(true);}
        void Clear(Transform target){foreach(Transform child in target){child.gameObject.SetActive(false);Destroy(child.gameObject);}}
        public static Text Label(Transform parent,string text,int size=16){var go=new GameObject("Text",typeof(RectTransform),typeof(Text),typeof(LayoutElement));go.transform.SetParent(parent,false);var t=go.GetComponent<Text>();t.text=text;t.font=Font;t.fontSize=size;t.color=Ink;t.raycastTarget=false;t.horizontalOverflow=HorizontalWrapMode.Wrap;t.verticalOverflow=VerticalWrapMode.Overflow;go.GetComponent<LayoutElement>().minHeight=40;return t;}
        public static Button Action(Transform parent,string text,UnityEngine.Events.UnityAction callback,bool primary=false){var go=new GameObject(text,typeof(RectTransform),typeof(Image),typeof(Button),typeof(LayoutElement));go.transform.SetParent(parent,false);go.GetComponent<LayoutElement>().preferredHeight=48;go.GetComponent<LayoutElement>().minHeight=48;var image=go.GetComponent<Image>();image.sprite=Rounded;image.type=Image.Type.Sliced;image.color=primary?Accent:Surface;var b=go.GetComponent<Button>();b.targetGraphic=image;b.onClick.AddListener(callback);var t=Label(go.transform,text,15);var rt=t.rectTransform;rt.anchorMin=Vector2.zero;rt.anchorMax=Vector2.one;rt.offsetMin=new Vector2(8,0);rt.offsetMax=new Vector2(-8,0);t.alignment=TextAnchor.MiddleCenter;t.color=primary?Surface:Ink;return b;}
        void OpenMenu(){menu.SetActive(!menu.activeSelf);if(!menu.activeSelf)return;Clear(menuList);Action(menuList,"Kapat",()=>menu.SetActive(false));foreach(var prop in props){if(prop.kind==MotionKind.Evidence)continue;var captured=prop;Action(menuList,prop.label,()=>{menu.SetActive(false);if(captured.ActivationOverride==null)gesture.Focus((RectTransform)captured.transform);captured.Activate();});}}
    }
}
