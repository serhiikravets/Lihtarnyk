using UnityEditor;
using UnityEngine;

/// <summary>Однакові налаштування імпорту для всіх спрайтів гри.</summary>
public class SpriteImport : AssetPostprocessor
{
    private void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith("Assets/Sprites/")) return;
        string file = System.IO.Path.GetFileNameWithoutExtension(assetPath);
        var importer = (TextureImporter)assetImporter;
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.maxTextureSize = 2048;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.mipmapEnabled = !file.StartsWith("ui_") && file != "menu_bg";
        importer.spritePixelsPerUnit =
            file.StartsWith("road_") || file.StartsWith("roof_") ? 190 :   // 192 пікселі на клітинку, трохи внапуск
            file == "zone" ? 375 :                                          // радіус зони = 1 клітинка
            file.StartsWith("ui_") ? 200 :
            file == "can" ? 120 : 145;
        if (file.StartsWith("ui_") && file != "ui_knob")
        {
            float border = file == "ui_bar" ? 30 : file == "ui_fill" ? 20 : 42;
            importer.spriteBorder = Vector4.one * border;
        }
        var settings = new TextureImporterSettings();
        importer.ReadTextureSettings(settings);
        settings.spriteMeshType = SpriteMeshType.FullRect;
        importer.SetTextureSettings(settings);
    }
}
