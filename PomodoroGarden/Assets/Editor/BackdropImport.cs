using UnityEditor;

namespace PomodoroGarden.Editor
{
    /// <summary>Imports the painted scenes (made by tools/make_backdrops.py) as full-size single sprites.</summary>
    public class BackdropImport : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith("Assets/Resources/Backdrops/")) return;
            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = false;
            importer.maxTextureSize = 4096;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
        }
    }
}
