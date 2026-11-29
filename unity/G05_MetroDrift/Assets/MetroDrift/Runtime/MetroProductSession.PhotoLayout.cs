using UnityEngine;
using UnityEngine.UI;
namespace MetroDrift
{
    public partial class MetroProductSession
    {
        float photoLayoutWidth=-1,photoLayoutHeight=-1,photoLayoutScale=-1;
        void ApplyPhotoLayout()
        {
            var screen=page==ProductPage.PhotoAlbum?PhotoAlbumScreen:PhotoScreen;
            if(!FlowMenuMeasure(screen,out float width,out float height,out float scale))return;
            if(Mathf.Abs(width-photoLayoutWidth)<.1f&&Mathf.Abs(height-photoLayoutHeight)<.1f&&Mathf.Abs(scale-photoLayoutScale)<.0001f)return;
            photoLayoutWidth=width;photoLayoutHeight=height;photoLayoutScale=scale;
            bool wide=width>height*1.25f;
            float bottom=8/height,top=57/height,secondBottom=65/height,secondTop=114/height;
            Move(PhotoBackButton.transform,.08f,1-top,.30f,1-bottom);Move(PhotoHudButton.transform,.70f,1-top,.92f,1-bottom);
            Move(PhotoScreen.transform.Find("Photo title"),.32f,1-top,.68f,1-bottom);
            Move(PhotoAlbumButton.transform,.08f,bottom,wide?.36f:.48f,top);
            Move(PhotoSaveButton.transform,wide?.40f:.52f,bottom,wide?.68f:.92f,top);
            var controls=new[]{PhotoYawLeft,PhotoYawRight,PhotoResetButton,PhotoZoomOut,PhotoZoomIn};
            if(wide)
            {
                Move(PhotoControlPanel,.72f,0,.98f,1-65/height);
                Move(PhotoDragViewport,.04f,94/height,.70f,1-65/height);
                float first=height-65,second=first-57,third=second-57;
                Move(PhotoYawLeft.transform,.74f,(first-49)/height,.845f,first/height);
                Move(PhotoYawRight.transform,.86f,(first-49)/height,.965f,first/height);
                Move(PhotoResetButton.transform,.74f,(second-49)/height,.965f,second/height);
                Move(PhotoZoomOut.transform,.74f,(third-49)/height,.845f,third/height);
                Move(PhotoZoomIn.transform,.86f,(third-49)/height,.965f,third/height);
                Move(PhotoStatusLabel.transform,.08f,62/height,.70f,86/height);
            }
            else
            {
                Move(PhotoControlPanel,0,0,1,153/height);
                Move(PhotoDragViewport,.04f,153/height,.96f,1-65/height);
                for(int i=0;i<controls.Length;i++){float x=.08f+i*.17f;Move(controls[i].transform,x,secondBottom,x+.16f,secondTop);}
                Move(PhotoStatusLabel.transform,.08f,122/height,.92f,146/height);
            }
            Move(PhotoAlbumBackButton.transform,.08f,bottom,.92f,top);
            Move(PhotoPreviousButton.transform,.08f,secondBottom,.34f,secondTop);
            Move(PhotoDeleteButton.transform,.37f,secondBottom,.63f,secondTop);
            Move(PhotoNextButton.transform,.66f,secondBottom,.92f,secondTop);
            Move(PhotoAlbumFrame,.08f,126/height,.92f,1-90/height);
            Move(PhotoAlbumScreen.transform.Find("Local album title"),.08f,1-57/height,.92f,1-8/height);
            Move(PhotoAlbumCountLabel.transform,.08f,1-82/height,.92f,1-58/height);
            Move(PhotoAlbumMessage.transform,.12f,.44f,.88f,.66f);
            if(wide)
            {
                Move(PhotoAlbumFrame,.04f,.08f,.60f,.97f);
                Move(PhotoAlbumScreen.transform.Find("Local album title"),.64f,1-57/height,.97f,1-8/height);
                Move(PhotoAlbumCountLabel.transform,.65f,1-82/height,.96f,1-58/height);
                Move(PhotoAlbumBackButton.transform,.65f,bottom,.96f,top);
                Move(PhotoPreviousButton.transform,.65f,secondBottom,.79f,secondTop);
                Move(PhotoNextButton.transform,.82f,secondBottom,.96f,secondTop);
                Move(PhotoDeleteButton.transform,.65f,122/height,.96f,171/height);
                Move(PhotoAlbumMessage.transform,.06f,.34f,.58f,.68f);
            }
            float modalBottom=Mathf.Max(65,height*.28f);
            Move(PhotoDeleteConfirmation.transform,.08f,modalBottom/height,.92f,(modalBottom+150)/height);
            Move(PhotoDeleteCancelButton.transform,.04f,12/150f,.48f,61/150f);
            Move(PhotoDeleteConfirmButton.transform,.52f,12/150f,.96f,61/150f);
            foreach(var button in new[]{PhotoBackButton,PhotoHudButton,PhotoSaveButton,PhotoAlbumButton,PhotoYawLeft,PhotoYawRight,PhotoResetButton,
                PhotoZoomOut,PhotoZoomIn,PhotoPreviousButton,PhotoDeleteButton,PhotoNextButton,PhotoAlbumBackButton,PhotoDeleteCancelButton,PhotoDeleteConfirmButton})
                button.GetComponentInChildren<Text>(true).fontSize=Mathf.CeilToInt(12/scale);
            PhotoStatusLabel.fontSize=Mathf.CeilToInt(11/scale);PhotoAlbumCountLabel.fontSize=Mathf.CeilToInt(12/scale);PhotoAlbumMessage.fontSize=Mathf.CeilToInt(13/scale);
            PhotoScreen.transform.Find("Photo title").GetComponent<Text>().fontSize=Mathf.CeilToInt(14/scale);
            PhotoAlbumScreen.transform.Find("Local album title").GetComponent<Text>().fontSize=Mathf.CeilToInt(23/scale);
            PhotoDeleteConfirmation.transform.Find("Deletion confirmation question").GetComponent<Text>().fontSize=Mathf.CeilToInt(13/scale);
        }
    }
}
