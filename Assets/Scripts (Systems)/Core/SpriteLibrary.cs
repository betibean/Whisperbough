using System.Collections.Generic;
using UnityEngine;

namespace Whisperbough.Core
{
    /// <summary>
    /// Loads placeholder/real art from Resources/Art/&lt;path&gt;. Falls back to a magenta checker
    /// (and logs a warning) when a file is missing, so you always notice a missing icon.
    /// </summary>
    public static class SpriteLibrary
    {
        private const string Root = "Art/";
        private const float PixelsPerUnit = 32f;

        private static readonly Dictionary<string, Sprite> cachedSprites = new Dictionary<string, Sprite>();
        private static readonly Dictionary<string, Texture2D> cachedTextures = new Dictionary<string, Texture2D>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            cachedSprites.Clear();
            cachedTextures.Clear();
        }

        public static Sprite GetSprite(string path)
        {
            if (cachedSprites.TryGetValue(path, out Sprite cachedSprite) && cachedSprite != null)
            {
                return cachedSprite;
            }

            // The sprite is always built here so its size and pivot never depend on the PNG's import settings.
            // It uses 32 pixels per world unit, and plant sprites are anchored at their bottom-centre.
            Texture2D texture = GetTexture(path);
            bool pivotAtBottom = path.Contains("plant_");
            Vector2 pivot = pivotAtBottom ? new Vector2(0.5f, 0f) : new Vector2(0.5f, 0.5f);

            Sprite sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), pivot, PixelsPerUnit);
            cachedSprites[path] = sprite;
            return sprite;
        }

        public static Texture2D GetTexture(string path)
        {
            if (cachedTextures.TryGetValue(path, out Texture2D cachedTexture) && cachedTexture != null)
            {
                return cachedTexture;
            }

            Texture2D texture = Resources.Load<Texture2D>(Root + path);
            if (texture == null)
            {
                Debug.LogWarning("[Whisperbough] Missing art: Resources/" + Root + path + ".png");
                texture = MakeMissingTexture();
            }

            texture.filterMode = FilterMode.Point; // keeps pixel art crisp even if the import settings say otherwise
            cachedTextures[path] = texture;
            return texture;
        }

        private static Texture2D MakeMissingTexture()
        {
            Texture2D texture = new Texture2D(16, 16, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };

            for (int y = 0; y < 16; y++)
            {
                for (int x = 0; x < 16; x++)
                {
                    bool isMagentaSquare = ((x / 4 + y / 4) % 2 == 0);
                    texture.SetPixel(x, y, isMagentaSquare ? Color.magenta : Color.black);
                }
            }

            texture.Apply();
            return texture;
        }
    }
}
