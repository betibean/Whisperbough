using UnityEngine;

namespace Whisperbough.Core
{
    /// <summary>Soft generated sprites (shadows, rain, panels) so no extra art files are needed for effects.</summary>
    public static class ProceduralSprites
    {
        private static Sprite softEllipseSprite;
        private static Sprite softDotSprite;
        private static Sprite streakSprite;
        private static Sprite roundedSprite;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            softEllipseSprite = null;
            softDotSprite = null;
            streakSprite = null;
            roundedSprite = null;
        }

        private static Texture2D CreateTexture(int width, int height)
        {
            return new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave
            };
        }

        /// <summary>White ellipse that fades to transparent at the edge. 1 world unit wide, 0.5 tall.</summary>
        public static Sprite SoftEllipse()
        {
            if (softEllipseSprite != null)
            {
                return softEllipseSprite;
            }

            Texture2D texture = CreateTexture(64, 32);
            for (int y = 0; y < 32; y++)
            {
                for (int x = 0; x < 64; x++)
                {
                    // Pixel position from -1 to 1 across the texture.
                    float normalizedX = (x + 0.5f) / 64f * 2f - 1f;
                    float normalizedY = (y + 0.5f) / 32f * 2f - 1f;

                    float alpha = Mathf.Clamp01(1f - Mathf.Sqrt(normalizedX * normalizedX + normalizedY * normalizedY));
                    alpha = alpha * alpha * (3f - 2f * alpha);
                    texture.SetPixel(x, y, new Color(1, 1, 1, alpha));
                }
            }
            texture.Apply();

            softEllipseSprite = Sprite.Create(texture, new Rect(0, 0, 64, 32), new Vector2(0.5f, 0.5f), 64f);
            return softEllipseSprite;
        }

        /// <summary>Soft round dot. 1 world unit wide.</summary>
        public static Sprite SoftDot()
        {
            if (softDotSprite != null)
            {
                return softDotSprite;
            }

            Texture2D texture = CreateTexture(32, 32);
            for (int y = 0; y < 32; y++)
            {
                for (int x = 0; x < 32; x++)
                {
                    float normalizedX = (x + 0.5f) / 32f * 2f - 1f;
                    float normalizedY = (y + 0.5f) / 32f * 2f - 1f;

                    float alpha = Mathf.Clamp01(1f - Mathf.Sqrt(normalizedX * normalizedX + normalizedY * normalizedY));
                    texture.SetPixel(x, y, new Color(1, 1, 1, alpha));
                }
            }
            texture.Apply();

            softDotSprite = Sprite.Create(texture, new Rect(0, 0, 32, 32), new Vector2(0.5f, 0.5f), 32f);
            return softDotSprite;
        }

        /// <summary>Thin vertical streak (raindrop / wind dash). 0.04 x 0.32 world units.</summary>
        public static Sprite Streak()
        {
            if (streakSprite != null)
            {
                return streakSprite;
            }

            Texture2D texture = CreateTexture(4, 32);
            for (int y = 0; y < 32; y++)
            {
                for (int x = 0; x < 4; x++)
                {
                    float fadeAcross = 1f - Mathf.Abs((x + 0.5f) / 4f * 2f - 1f);
                    float fadeAlong = Mathf.Sin((y + 0.5f) / 32f * Mathf.PI);
                    texture.SetPixel(x, y, new Color(1, 1, 1, fadeAcross * fadeAlong));
                }
            }
            texture.Apply();

            streakSprite = Sprite.Create(texture, new Rect(0, 0, 4, 32), new Vector2(0.5f, 0.5f), 100f);
            return streakSprite;
        }

        /// <summary>9-sliced rounded rectangle for UI panels and buttons (white, tint it with Image.color).</summary>
        public static Sprite Rounded()
        {
            if (roundedSprite != null)
            {
                return roundedSprite;
            }

            const int size = 64;
            const float cornerRadius = 22f;

            Texture2D texture = CreateTexture(size, size);
            float halfSize = size * 0.5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float distanceX = Mathf.Abs(x + 0.5f - halfSize) - (halfSize - cornerRadius);
                    float distanceY = Mathf.Abs(y + 0.5f - halfSize) - (halfSize - cornerRadius);

                    Vector2 outsideDistance = new Vector2(Mathf.Max(distanceX, 0f), Mathf.Max(distanceY, 0f));
                    float distanceToEdge = outsideDistance.magnitude + Mathf.Min(Mathf.Max(distanceX, distanceY), 0f) - cornerRadius;

                    texture.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(0.5f - distanceToEdge)));
                }
            }
            texture.Apply();

            roundedSprite = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0,
                SpriteMeshType.FullRect, new Vector4(24, 24, 24, 24));
            return roundedSprite;
        }
    }
}
