using UnityEngine;
using UnityEngine.UI;
namespace LexiconNoir
{
    // Transparent parts of a prop never steal a neighbouring object's click.
    public sealed class ArtHitFilter:MonoBehaviour,ICanvasRaycastFilter
    {
        public bool IsRaycastLocationValid(Vector2 screenPoint,Camera eventCamera){var image=GetComponent<Image>();if(image==null||image.sprite==null)return true;Vector2 p;var rt=(RectTransform)transform;if(!RectTransformUtility.ScreenPointToLocalPointInRectangle(rt,screenPoint,eventCamera,out p))return false;var r=rt.rect;float u=(p.x-r.x)/r.width,v=(p.y-r.y)/r.height;if(u<0||u>1||v<0||v>1)return false;var texture=image.sprite.texture;var tr=image.sprite.textureRect;return texture.GetPixelBilinear((tr.x+u*tr.width)/texture.width,(tr.y+v*tr.height)/texture.height).a>.18f;}
    }
}
