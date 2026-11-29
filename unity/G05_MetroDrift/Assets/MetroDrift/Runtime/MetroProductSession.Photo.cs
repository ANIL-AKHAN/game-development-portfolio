using System;
using System.IO;
using UnityEngine;
using UnityEngine.UI;
namespace MetroDrift
{
    public partial class MetroProductSession
    {
        public MetroPhotoMode PhotoMode{get;private set;}
        public GameObject PhotoScreen,PhotoAlbumScreen,PhotoDeleteConfirmation;
        public Button PhotoEntryButton,PhotoSaveButton,PhotoBackButton,PhotoHudButton,PhotoAlbumButton;
        public Button PhotoYawLeft,PhotoYawRight,PhotoResetButton,PhotoZoomOut,PhotoZoomIn;
        public Button PhotoPreviousButton,PhotoNextButton,PhotoDeleteButton,PhotoDeleteConfirmButton,PhotoDeleteCancelButton,PhotoAlbumBackButton;
        public RawImage PhotoAlbumImage;public Text PhotoStatusLabel,PhotoAlbumCountLabel,PhotoAlbumMessage;
        public RectTransform PhotoDragViewport,PhotoControlPanel,PhotoAlbumFrame;
        PhotoEntry[] photoEntries=Array.Empty<PhotoEntry>();int photoAlbumIndex;
        Texture2D photoAlbumTexture;
        string pendingPhotoDelete,pendingPhotoDeleteDirectory;
        string photoStatus="";
        bool photoWasLegacy,photoRootCaptured,photoProfileStatusVisible;
        ProductPage photoReturnPage;
        Color photoRootColor;
        float lastPhotoUiSaveAt=-100;
        public int AlbumIndex=>photoAlbumIndex;
        public PhotoEntry[] PhotoEntries=>photoEntries;
        public int PhotoAlbumTextureCount=>photoAlbumTexture?1:0;
        public string PendingPhotoDeleteName=>pendingPhotoDelete;
        public void BuildPhotoUI(MetroGame target)
        {
            game=target;font=target.titleText.font;
            PhotoMode=game.GetComponent<MetroPhotoMode>();if(!PhotoMode)PhotoMode=game.gameObject.AddComponent<MetroPhotoMode>();PhotoMode.Initialize(game);
            if(PhotoScreen)return;
            PhotoEntryButton=Action(game.safeArea,"Paused photo entry","FOTOĞRAF",.62f,.055f,.92f,.115f,false);
            PhotoEntryButton.gameObject.SetActive(false);
            PhotoScreen=Screen("Photo mode controls");PhotoAlbumScreen=Screen("Local photo album");
            var drag=Panel("Photo orbit gesture surface",PhotoScreen.transform,.04f,.3f,.96f,.9f,new Color(0,0,0,.001f));
            PhotoDragViewport=drag.rectTransform;drag.gameObject.AddComponent<MetroPhotoDrag>().Mode=PhotoMode;
            PhotoControlPanel=Panel("Photo mode control surface",PhotoScreen.transform,0,0,1,.3f,Hex("100b20",.92f)).rectTransform;
            PhotoControlPanel.GetComponent<Image>().raycastTarget=false;
            Label(PhotoScreen.transform,"Photo title","FOTOĞRAF",22,.32f,.91f,.68f,.98f,Color.white,true);
            PhotoBackButton=Action(PhotoScreen.transform,"Photo back to pause","← GERİ",.08f,.91f,.30f,.98f,false);
            PhotoHudButton=Action(PhotoScreen.transform,"Photo HUD toggle","PNG HUD\nAÇ",.70f,.91f,.92f,.98f,false);
            PhotoYawLeft=Action(PhotoScreen.transform,"Photo camera left","←",.08f,.15f,.24f,.22f,false);
            PhotoYawRight=Action(PhotoScreen.transform,"Photo camera right","→",.25f,.15f,.41f,.22f,false);
            PhotoResetButton=Action(PhotoScreen.transform,"Photo reset camera","SIFIR",.42f,.15f,.58f,.22f,false);
            PhotoZoomOut=Action(PhotoScreen.transform,"Photo zoom out","−",.59f,.15f,.75f,.22f,false);
            PhotoZoomIn=Action(PhotoScreen.transform,"Photo zoom in","+",.76f,.15f,.92f,.22f,false);
            PhotoAlbumButton=Action(PhotoScreen.transform,"Open local photo album","ALBÜM",.08f,.025f,.48f,.105f,false);
            PhotoSaveButton=Action(PhotoScreen.transform,"Capture actual paused photo","PNG KAYDET",.52f,.025f,.92f,.105f,true);
            PhotoStatusLabel=Label(PhotoScreen.transform,"Photo save result","",12,.08f,.235f,.92f,.28f,Hex("66dfef"),true);
            Label(PhotoAlbumScreen.transform,"Local album title","OYUN ALBÜMÜ",28,.08f,.90f,.92f,.97f,Color.white,true,TextAnchor.MiddleLeft);
            PhotoAlbumCountLabel=Label(PhotoAlbumScreen.transform,"Local album count","",13,.08f,.835f,.92f,.89f,Hex("66dfef"),true);
            PhotoAlbumFrame=Rect("Album bounded image frame",PhotoAlbumScreen.transform,.08f,.27f,.92f,.82f);
            PhotoAlbumFrame.gameObject.AddComponent<RectMask2D>();
            var raw=Rect("Actual saved photo",PhotoAlbumFrame,0,0,1,1);PhotoAlbumImage=raw.gameObject.AddComponent<RawImage>();PhotoAlbumImage.raycastTarget=false;
            var fit=raw.gameObject.AddComponent<AspectRatioFitter>();fit.aspectMode=AspectRatioFitter.AspectMode.FitInParent;fit.aspectRatio=MetroPhotoMode.CaptureWidth/(float)MetroPhotoMode.CaptureHeight;
            PhotoAlbumMessage=Label(PhotoAlbumScreen.transform,"Album empty or invalid photo","",14,.10f,.43f,.90f,.64f,Hex("d8cde6"),true);
            PhotoPreviousButton=Action(PhotoAlbumScreen.transform,"Previous saved photo","←",.08f,.17f,.34f,.24f,false);
            PhotoDeleteButton=Action(PhotoAlbumScreen.transform,"Request selected photo deletion","SİL",.37f,.17f,.63f,.24f,false);
            PhotoNextButton=Action(PhotoAlbumScreen.transform,"Next saved photo","→",.66f,.17f,.92f,.24f,false);
            PhotoAlbumBackButton=Action(PhotoAlbumScreen.transform,"Album photo camera","← FOTOĞRAF",.08f,.025f,.92f,.105f,false);
            PhotoDeleteConfirmation=Panel("Confirm selected photo deletion",PhotoAlbumScreen.transform,.08f,.22f,.92f,.50f,Hex("24162f",.99f)).gameObject;
            Label(PhotoDeleteConfirmation.transform,"Deletion confirmation question","SEÇİLİ FOTOĞRAF SİLİNSİN Mİ?",14,.04f,.52f,.96f,.95f,Color.white,true);
            PhotoDeleteCancelButton=Action(PhotoDeleteConfirmation.transform,"Cancel photo deletion","VAZGEÇ",.04f,.08f,.48f,.43f,false);
            PhotoDeleteConfirmButton=Action(PhotoDeleteConfirmation.transform,"Confirm photo deletion","SİL",.52f,.08f,.96f,.43f,true);
            PhotoDeleteConfirmation.SetActive(false);PhotoScreen.SetActive(false);PhotoAlbumScreen.SetActive(false);
            Wire(PhotoEntryButton,()=>OpenPhotoMode());Wire(PhotoBackButton,()=>ClosePhotoMode());Wire(PhotoHudButton,TogglePhotoHud);
            Wire(PhotoYawLeft,()=>OrbitPhoto(-15,0));Wire(PhotoYawRight,()=>OrbitPhoto(15,0));Wire(PhotoResetButton,ResetPhotoCamera);
            Wire(PhotoZoomOut,()=>SetPhotoDistance(PhotoMode.Distance+.5f));Wire(PhotoZoomIn,()=>SetPhotoDistance(PhotoMode.Distance-.5f));
            Wire(PhotoAlbumButton,()=>OpenPhotoAlbum());Wire(PhotoSaveButton,()=>{if(Time.unscaledTime-lastPhotoUiSaveAt>=.25f){lastPhotoUiSaveAt=Time.unscaledTime;SavePhoto();}});Wire(PhotoAlbumBackButton,()=>ClosePhotoAlbum());
            Wire(PhotoPreviousButton,()=>PreviousPhoto());Wire(PhotoNextButton,()=>NextPhoto());Wire(PhotoDeleteButton,()=>RequestDeletePhoto());
            Wire(PhotoDeleteConfirmButton,()=>ConfirmDeletePhoto());Wire(PhotoDeleteCancelButton,CancelDeletePhoto);
        }
        public bool OpenPhotoMode()
        {
            if(!PhotoMode||page!=ProductPage.Hidden||!PhotoMode.Enter())return false;
            photoWasLegacy=legacy;photoReturnPage=page;legacy=false;page=ProductPage.Photo;
            var image=ProductRoot.GetComponent<Image>();photoRootColor=image.color;photoRootCaptured=true;
            photoProfileStatusVisible=StatusLabel&&StatusLabel.gameObject.activeSelf;
            photoStatus="";dirty=true;Render();ApplyPhotoPresentationUI();return true;
        }
        public bool ClosePhotoMode()
        {
            if(!PhotoMode||!PhotoMode.IsOpen)return false;
            PhotoMode.Close();InvalidatePhotoUI();return true;
        }
        public void InvalidatePhotoUI()
        {
            bool ownPage=page==ProductPage.Photo||page==ProductPage.PhotoAlbum;
            if(ownPage){page=photoReturnPage;legacy=photoWasLegacy;}
            if(photoRootCaptured&&ProductRoot){ProductRoot.GetComponent<Image>().color=photoRootColor;photoRootCaptured=false;}
            if(ownPage&&StatusLabel)StatusLabel.gameObject.SetActive(photoProfileStatusVisible);
            if(PhotoScreen)PhotoScreen.SetActive(false);if(PhotoAlbumScreen)PhotoAlbumScreen.SetActive(false);
            pendingPhotoDelete=null;pendingPhotoDeleteDirectory=null;ReleaseAlbumTexture();
            if(game&&game.isActiveAndEnabled&&game.gameObject.activeInHierarchy)game.SendMessage("UpdateUI",SendMessageOptions.RequireReceiver);
        }
        public void OrbitPhoto(float yawDelta,float pitchDelta){if(PhotoMode)PhotoMode.Orbit(yawDelta,pitchDelta);}
        public void SetPhotoDistance(float distance){if(PhotoMode)PhotoMode.SetDistance(distance);}
        public void TogglePhotoHud(){if(PhotoMode)PhotoMode.ToggleHud();RenderPhotoUI();ApplyPhotoPresentationUI();}
        public void ResetPhotoCamera(){if(PhotoMode)PhotoMode.ResetCamera();}
        public bool SavePhoto()
        {
            if(!PhotoMode||!PhotoMode.OwnsCurrentRun||page!=ProductPage.Photo||PhotoMode.Busy)return false;
            try
            {
                if(PhotoMode.Store.IsFull){photoStatus="ALBÜM DOLU · FOTOĞRAF SİL";RenderPhotoUI();return false;}
                PhotoMode.CaptureAndSave();photoStatus="OYUN ALBÜMÜNE KAYDEDİLDİ";RenderPhotoUI();return true;
            }
            catch(Exception error)when(error is IOException||error is UnauthorizedAccessException)
            {photoStatus="KAYDEDİLEMEDİ · TEKRAR DENE";RenderPhotoUI();return false;}
        }
        public bool OpenPhotoAlbum()
        {
            if(!PhotoMode||!PhotoMode.OwnsCurrentRun||page!=ProductPage.Photo)return false;
            pendingPhotoDelete=null;pendingPhotoDeleteDirectory=null;photoAlbumIndex=0;RefreshPhotoAlbum();
            page=ProductPage.PhotoAlbum;dirty=true;Render();ApplyPhotoPresentationUI();return true;
        }
        public bool ClosePhotoAlbum()
        {
            if(page!=ProductPage.PhotoAlbum||!PhotoMode||!PhotoMode.OwnsCurrentRun)return false;
            pendingPhotoDelete=null;pendingPhotoDeleteDirectory=null;ReleaseAlbumTexture();page=ProductPage.Photo;Render();ApplyPhotoPresentationUI();return true;
        }
        void RefreshPhotoAlbum()
        {
            try{photoEntries=PhotoMode.Store.List();}catch(Exception e)when(e is IOException||e is UnauthorizedAccessException){photoEntries=Array.Empty<PhotoEntry>();}
            photoAlbumIndex=Mathf.Clamp(photoAlbumIndex,0,Mathf.Max(0,photoEntries.Length-1));LoadSelectedPhoto();
        }
        void LoadSelectedPhoto()
        {
            ReleaseAlbumTexture();
            if(photoEntries.Length>0)photoAlbumTexture=PhotoMode.Store.TryLoad(photoEntries[photoAlbumIndex]);
            if(PhotoAlbumImage)
            {
                PhotoAlbumImage.texture=photoAlbumTexture;
                if(photoAlbumTexture)PhotoAlbumImage.GetComponent<AspectRatioFitter>().aspectRatio=photoAlbumTexture.width/(float)photoAlbumTexture.height;
            }
        }
        void ReleaseAlbumTexture()
        {
            if(PhotoAlbumImage)PhotoAlbumImage.texture=null;
            if(photoAlbumTexture){Destroy(photoAlbumTexture);photoAlbumTexture=null;}
        }
        public bool PreviousPhoto()=>ChangePhoto(-1);
        public bool NextPhoto()=>ChangePhoto(1);
        bool ChangePhoto(int delta)
        {
            if(page!=ProductPage.PhotoAlbum||pendingPhotoDelete!=null||photoEntries.Length==0)return false;
            int next=Mathf.Clamp(photoAlbumIndex+delta,0,photoEntries.Length-1);if(next==photoAlbumIndex)return false;
            photoAlbumIndex=next;LoadSelectedPhoto();RenderPhotoUI();return true;
        }
        public bool RequestDeletePhoto()
        {
            if(page!=ProductPage.PhotoAlbum||photoEntries.Length==0||pendingPhotoDelete!=null)return false;
            pendingPhotoDelete=photoEntries[photoAlbumIndex].Name;pendingPhotoDeleteDirectory=PhotoMode.Store.DirectoryPath;RenderPhotoUI();return true;
        }
        public void CancelDeletePhoto(){pendingPhotoDelete=null;pendingPhotoDeleteDirectory=null;RenderPhotoUI();}
        public bool ConfirmDeletePhoto()
        {
            if(page!=ProductPage.PhotoAlbum||pendingPhotoDelete==null||photoEntries.Length==0||
               photoEntries[photoAlbumIndex].Name!=pendingPhotoDelete||PhotoMode.Store.DirectoryPath!=pendingPhotoDeleteDirectory)return false;
            bool removed=false;
            try{removed=PhotoMode.Store.Delete(pendingPhotoDelete);}catch(Exception e)when(e is IOException||e is UnauthorizedAccessException){photoStatus="SİLİNEMEDİ · TEKRAR DENE";}
            pendingPhotoDelete=null;pendingPhotoDeleteDirectory=null;if(removed){RefreshPhotoAlbum();photoStatus="FOTOĞRAF SİLİNDİ";}RenderPhotoUI();return removed;
        }
        void RenderPhotoUI()
        {
            if(!PhotoScreen||!PhotoMode)return;
            bool active=PhotoMode.IsOpen;
            bool pausedEntry=!active&&game&&game.Run!=null&&game.Run.Phase==RunPhase.Paused&&page==ProductPage.Hidden;
            PhotoEntryButton.gameObject.SetActive(pausedEntry);
            if(pausedEntry&&FlowMenuMeasure(game.safeArea.gameObject,out _,out float entryHeight,out float entryScale))
            {
                Move(PhotoEntryButton.transform,.62f,8/entryHeight,.92f,57/entryHeight);
                if(PauseHomeButton)Move(PauseHomeButton.transform,.08f,8/entryHeight,.58f,57/entryHeight);
                PhotoEntryButton.GetComponentInChildren<Text>().fontSize=Mathf.CeilToInt(12/entryScale);
            }
            else if(PauseHomeButton)Move(PauseHomeButton.transform,.08f,.055f,.92f,.115f);
            PhotoScreen.SetActive(active&&page==ProductPage.Photo);PhotoAlbumScreen.SetActive(active&&page==ProductPage.PhotoAlbum);
            if(!active)return;
            if(StatusLabel)StatusLabel.gameObject.SetActive(false);
            // The follow camera is temporarily reset earlier in Game.Update. Layout
            // is measured after the photo camera and its camera-canvas agree in LateUpdate.
            PhotoHudButton.GetComponentInChildren<Text>().text=PhotoMode.HudVisible?"PNG HUD\nKAPA":"PNG HUD\nAÇ";
            PhotoStatusLabel.text=photoStatus;PhotoSaveButton.interactable=!PhotoMode.Busy;
            PhotoDeleteConfirmation.SetActive(page==ProductPage.PhotoAlbum&&pendingPhotoDelete!=null);
            bool selectable=pendingPhotoDelete==null;
            PhotoPreviousButton.interactable=selectable&&photoAlbumIndex>0;
            PhotoNextButton.interactable=selectable&&photoAlbumIndex+1<photoEntries.Length;
            PhotoDeleteButton.interactable=selectable&&photoEntries.Length>0;PhotoAlbumBackButton.interactable=selectable;
            PhotoAlbumCountLabel.text=photoEntries.Length==0?"0 / 24":(photoAlbumIndex+1)+" / "+photoEntries.Length;
            PhotoAlbumMessage.text=photoEntries.Length==0?"HENÜZ FOTOĞRAF YOK":!photoAlbumTexture?"GEÇERSİZ FOTOĞRAF\nSİLEBİLİRSİN":"";
        }
        public void ApplyPhotoPresentationUI(bool capture=false)
        {
            if(!PhotoMode||!PhotoMode.OwnsCurrentRun)return;
            bool album=page==ProductPage.PhotoAlbum;
            if(ProductRoot)ProductRoot.GetComponent<Image>().color=album?photoRootColor:Color.clear;
            if(StatusLabel)StatusLabel.gameObject.SetActive(false);
            // HUD is an explicit PNG export option. Camera controls retain their
            // own clear toolbar instead of competing with the gameplay header.
            SetGameplayHud(capture&&PhotoMode.HudVisible&&!album);if(game.menu)game.menu.SetActive(false);
            if(PauseHomeButton)PauseHomeButton.gameObject.SetActive(false);
        }
        public void RefreshPhotoLayout()
        {
            if(PhotoMode&&PhotoMode.OwnsCurrentRun)ApplyPhotoLayout();
        }
    }
}
