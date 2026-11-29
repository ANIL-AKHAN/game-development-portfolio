using UnityEngine;
using UnityEngine.UI;

namespace MetroDrift
{
    public partial class MetroProductSession
    {
        float ghostLayoutWidth=-1,ghostLayoutHeight=-1,ghostLayoutScale=-1;
        void ApplyGhostLayout()
        {
            if(!GhostScreen||!GhostScreen.activeInHierarchy||!GhostViewport||!GhostContent||!GhostBackButton)return;
            if(!FlowMenuMeasure(GhostScreen,out float width,out float height,out float scale))return;
            if(Mathf.Abs(width-ghostLayoutWidth)<.1f&&Mathf.Abs(height-ghostLayoutHeight)<.1f&&Mathf.Abs(scale-ghostLayoutScale)<.0001f)return;
            ghostLayoutWidth=width;ghostLayoutHeight=height;ghostLayoutScale=scale;
            var title=GhostScreen.transform.Find("Ghost title");
            Move(title,.08f,1-57/height,.92f,1-8/height);
            if(title){var text=title.GetComponent<Text>();text.text="REKOR İZİ";text.fontSize=Mathf.CeilToInt(22/scale);}
            Move(GhostStatus.transform,.08f,1-106/height,.92f,1-63/height);GhostStatus.fontSize=Mathf.CeilToInt(11/scale);
            Move(GhostViewport,.08f,65/height,.92f,1-112/height);
            Move(GhostBackButton.transform,.08f,8/height,.92f,57/height);
            GhostBackButton.GetComponentInChildren<Text>(true).fontSize=Mathf.CeilToInt(12/scale);
            GhostContent.sizeDelta=new Vector2(0,GhostRaceButtons.Length*57/scale);
            for(int index=0;index<GhostRaceButtons.Length;index++)
            {
                var button=GhostRaceButtons[index];var row=(RectTransform)button.transform;
                row.offsetMin=new Vector2(2/scale,-(index*57+49)/scale);
                row.offsetMax=new Vector2(-2/scale,-index*57/scale);
                button.GetComponentInChildren<Text>(true).fontSize=Mathf.CeilToInt(12/scale);
            }
        }
    }
}
