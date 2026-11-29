using UnityEngine;
using UnityEngine.UI;

namespace MetroDrift
{
    public partial class MetroProductSession
    {
        readonly Vector3[] cityMenuCorners=new Vector3[4];
        float cityMissionLayoutHeight=-1,cityMissionLayoutWidth=-1,cityMissionLayoutScale=-1;

        // Screen-space measurement also works for a camera canvas and a test render target.
        bool CityMenuMeasure(GameObject view,out float width,out float height,out float scale)
        {
            var rect=(RectTransform)view.transform;var canvas=view.GetComponentInParent<Canvas>();
            Camera camera=canvas&&canvas.renderMode!=RenderMode.ScreenSpaceOverlay?canvas.worldCamera:null;
            rect.GetWorldCorners(cityMenuCorners);
            Vector2 min=RectTransformUtility.WorldToScreenPoint(camera,cityMenuCorners[0]),max=min;
            for(int i=1;i<4;i++){var point=RectTransformUtility.WorldToScreenPoint(camera,cityMenuCorners[i]);min=Vector2.Min(min,point);max=Vector2.Max(max,point);}
            width=max.x-min.x;height=max.y-min.y;scale=rect.rect.height>0?height/rect.rect.height:0;
            return width>0&&height>0&&scale>0;
        }

        void ApplyCityMissionLayout()
        {
            if(!MissionScreen||!MissionScreen.activeInHierarchy||MissionPinButtons.Length!=3)return;
            if(!CityMenuMeasure(MissionScreen,out float width,out float height,out float scale))return;
            if(Mathf.Abs(height-cityMissionLayoutHeight)<.1f&&Mathf.Abs(width-cityMissionLayoutWidth)<.1f&&Mathf.Abs(scale-cityMissionLayoutScale)<.0001f)return;
            cityMissionLayoutHeight=height;cityMissionLayoutWidth=width;cityMissionLayoutScale=scale;
            int size=Mathf.Max(13,Mathf.CeilToInt(12/scale));
            // Existing cards retain their generous height; two separated full-height hits
            // leave the middle column exclusively for the task name and progress.
            for(int i=0;i<3;i++)
            {
                Move(MissionPinButtons[i].transform,.015f,.02f,.205f,.98f);
                Move(MissionTitles[i].transform,.225f,.46f,.685f,.98f);
                Move(MissionProgressLabels[i].transform,.225f,.02f,.685f,.46f);
                Move(MissionClaimButtons[i].transform,.71f,.02f,.985f,.98f);
                MissionTitles[i].fontSize=size;MissionProgressLabels[i].fontSize=size;
                MissionPinButtons[i].GetComponentInChildren<Text>().fontSize=size;
                MissionClaimButtons[i].GetComponentInChildren<Text>().fontSize=size;
            }
            float bottom=10/height,top=59/height;
            Move(MissionBackButton.transform,.08f,bottom,.48f,top);
            Move(MissionMasteryButton.transform,.52f,bottom,.92f,top);
            MissionBackButton.GetComponentInChildren<Text>().fontSize=size;
            MissionMasteryButton.GetComponentInChildren<Text>().fontSize=size;
        }
    }
}
