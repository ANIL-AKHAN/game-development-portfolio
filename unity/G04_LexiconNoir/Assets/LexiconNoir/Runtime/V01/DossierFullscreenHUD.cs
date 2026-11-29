using UnityEngine;
using UnityEngine.UI;

namespace LexiconNoir.V01
{
    public sealed partial class DossierShell
    {
        // Approved A: only the background is translucent; labels stay fully opaque.
        const float FloatingHudOpacity = .55f;

        void ApplyFullscreenHud()
        {
            if (header)
            {
                var image = header.GetComponent<Image>();
                if (image) { SetHudOpacity(image); image.raycastTarget = false; }
                PrepareHudLabel(title);
                PrepareHudLabel(attempts);
            }
            if (tabBar)
            {
                var strip = tabBar.GetComponent<Image>();
                if (strip) { strip.color = Color.clear; strip.raycastTarget = false; }
            }
            StyleHudButton(crimeTab);
            StyleHudButton(interrogationTab);
            StyleHudButton(fileTab);
            StyleHudButton(drawerButton);
            StyleHudButton(ForensicButton);
            StyleHudButton(GameMenuButton);
            StyleHudButton(app.zoomInButton);
            StyleHudButton(app.zoomOutButton);
        }

        static void SetHudOpacity(Image image)
        {
            var color = image.color;
            color.a = FloatingHudOpacity;
            if (image.color != color) image.color = color;
        }

        static void StyleHudButton(Button button)
        {
            if (!button || !button.image) return;
            SetHudOpacity(button.image);
            PrepareHudLabel(button.GetComponentInChildren<Text>());
        }

        static void PrepareHudLabel(Text label)
        {
            if (!label) return;
            if (label.color.a != 1) { var color = label.color; color.a = 1; label.color = color; }
            // Selected navigation remains gold, with the same opaque ivory labels
            // as the approved preview; a fine outline helps over busy room detail.
            if (label.GetComponentInParent<Button>() && label.color != RoomApplication.Ink)
                label.color = RoomApplication.Ink;
            if (label.TryGetComponent<Outline>(out _)) return;
            var outline = label.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0.06f, .12f, .16f, .8f);
            outline.effectDistance = new Vector2(.6f, -.6f);
            outline.useGraphicAlpha = true;
        }
    }
}
