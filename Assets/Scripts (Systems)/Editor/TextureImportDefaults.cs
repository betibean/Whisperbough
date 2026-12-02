using UnityEditor;
using UnityEngine;

namespace Whisperbough.EditorTools
{
    /// <summary>
    /// New PNGs dropped into Resources/Art/ import as crisp pixel-art sprites (Point filter, 32 PPU, no compression).
    /// Plant sprites get a bottom-centre pivot. Only applies on FIRST import: tweak the import settings freely afterwards.
    /// </summary>
    public class TextureImportDefaults : AssetPostprocessor
    {
        private void OnPreprocessTexture()
        {
            if (!assetPath.Replace('\\', '/').Contains("/Resources/Art/"))
            {
                return;
            }
            if (!assetImporter.importSettingsMissing)
            {
                return;
            }

            TextureImporter importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 32f;
            importer.filterMode = FilterMode.Point;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.textureCompression = TextureImporterCompression.Uncompressed;

            // Plant sprites sit on the ground, so their pivot is at the bottom.
            TextureImporterSettings settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);

            bool isPlantSprite = System.IO.Path.GetFileName(assetPath).StartsWith("plant_");
            settings.spriteAlignment = (int)(isPlantSprite ? SpriteAlignment.BottomCenter : SpriteAlignment.Center);
            importer.SetTextureSettings(settings);
        }
    }
}
