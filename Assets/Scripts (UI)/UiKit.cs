using UnityEngine;
using UnityEngine.UI;

namespace Whisperbough.Hud
{
    /// <summary>
    /// Shared colours and one helper. The UI itself is now built by hand in the Unity editor;
    /// these colours are only used where the scripts recolour text at runtime.
    /// </summary>
    public static class UiKit
    {
        public static readonly Color Ink = new Color(0.24f, 0.19f, 0.22f, 1f);      // #3D3038
        public static readonly Color InkSoft = new Color(0.42f, 0.36f, 0.40f, 1f);  // #6B5C66
        public static readonly Color Warn = new Color(0.78f, 0.32f, 0.26f, 1f);     // #C75242

        /// <summary>Fills a bar by moving the fill image's right anchor (fill must be anchored stretch, offsets 0).</summary>
        public static void SetFill(Image fill, float amount)
        {
            if (fill == null)
            {
                return;
            }

            fill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(amount), 1f);
        }
    }
}
