using UnityEditor;

namespace GC26.Lines.EditorTools
{
    /// <summary>
    /// Imports the art exported from the prototype as sprites: the mushrooms (Resources/gc26_lines/Mushrooms,
    /// transparent, sharp), the forest backgrounds (Resources/gc26_lines/Backgrounds, each cut into a top and a bottom half of 1024×1024: the exam allows no texture over 1024) and the app
    /// icon and splash logo (Art/AppIcon, 1024×1024, not in Resources: only the build needs them). All inside
    /// the game folder, Assets/Microgames/gc26_lines.
    /// </summary>
    sealed class ArtImportSettings : AssetPostprocessor
    {
        public const string Folder = "Assets/Microgames/gc26_lines/";
        public const string MushroomFolder = Folder + "Resources/gc26_lines/Mushrooms/";
        // L14–L17: the ice cube, the puffball (and its spark) and the tutorial hand, exported from the prototype like the mushrooms.
        public const string SpecialsFolder = Folder + "Resources/gc26_lines/Specials/";
        public const string BackgroundFolder = Folder + "Resources/gc26_lines/Backgrounds/";
        public const string AppIconFolder = Folder + "Art/AppIcon/";

        void OnPreprocessTexture()
        {
            if (assetPath.StartsWith(AppIconFolder))
            {
                // The app icon, its two Android layers and the splash logo (task 32): exact pixels, no compression.
                var icon = (TextureImporter)assetImporter;
                icon.textureType = TextureImporterType.Sprite; // the splash logo must be a sprite; icons accept it too
                icon.spriteImportMode = SpriteImportMode.Single;
                icon.alphaIsTransparency = true;
                icon.mipmapEnabled = false;
                icon.maxTextureSize = 1024;
                icon.textureCompression = TextureImporterCompression.Uncompressed;
                CompressForWindows(icon);
                return;
            }
            bool mushroom = assetPath.StartsWith(MushroomFolder) || assetPath.StartsWith(SpecialsFolder), background = assetPath.StartsWith(BackgroundFolder);
            if (!mushroom && !background) return;
            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = mushroom;
            importer.mipmapEnabled = mushroom; // pieces are drawn small (preview dots), so they stay smooth
            importer.filterMode = UnityEngine.FilterMode.Bilinear;
            importer.maxTextureSize = 1024; // exam: no texture in the game over 1024×1024
            if (background) importer.wrapMode = UnityEngine.TextureWrapMode.Clamp; // no colour bleeds in where the halves meet
            importer.textureCompression = mushroom ? TextureImporterCompression.Uncompressed : TextureImporterCompression.CompressedHQ;
            CompressForWindows(importer);
        }

        /// <summary>
        /// Windows only: BC7, a high-quality compression PC graphics cards read directly, so the EXE stays under the
        /// exam's 100 MB (uncompressed pictures made it 132 MB). Phones keep their own settings.
        /// </summary>
        static void CompressForWindows(TextureImporter importer)
        {
            importer.SetPlatformTextureSettings(new TextureImporterPlatformSettings
            {
                name = "Standalone",
                overridden = true,
                maxTextureSize = 1024,
                format = TextureImporterFormat.BC7,
                textureCompression = TextureImporterCompression.CompressedHQ,
            });
        }
    }
}
