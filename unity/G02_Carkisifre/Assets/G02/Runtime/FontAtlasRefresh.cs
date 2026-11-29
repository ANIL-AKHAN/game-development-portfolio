using UnityEngine;
using UnityEngine.UI;

namespace G02
{
    // Nunito's two static weights can trigger atlas changes while a Canvas is rebuilding.
    public sealed class FontAtlasRefresh : MonoBehaviour
    {
        private Font regular, bold;
        private bool pending = true;

        public void Configure(Font regularFont, Font boldFont)
        {
            regular = regularFont;
            bold = boldFont;
            pending = true;
        }

        private void OnEnable()
        {
            Font.textureRebuilt += OnTextureRebuilt;
            pending = true;
        }

        private void OnDisable()
        {
            Font.textureRebuilt -= OnTextureRebuilt;
        }

        private void OnTextureRebuilt(Font changed)
        {
            if (changed == regular || changed == bold) pending = true;
        }

        private void LateUpdate()
        {
            if (!pending) return;
            pending = false;
            var labels = GetComponentsInChildren<Text>();
            // Populate both weights before invalidating any cached UV coordinates.
            foreach (var label in labels)
            {
                if (label.font != regular && label.font != bold) continue;
                if (label.font != null && label.font.dynamic)
                    label.font.RequestCharactersInTexture(label.text, label.fontSize, label.fontStyle);
            }
            foreach (var label in labels)
            {
                if (label.font != regular && label.font != bold) continue;
                label.cachedTextGenerator.Invalidate();
                label.SetVerticesDirty();
            }
            Canvas.ForceUpdateCanvases();
        }
    }
}
