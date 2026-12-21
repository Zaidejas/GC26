using UnityEditor;
using UnityEngine;

namespace GC26.Towerdefence.Editor
{
    /// <summary>
    /// Import rules for every texture under our Art folder, so pixel art stays sharp and within the exam limits:
    /// Sprite, point filtering (no blur), no compression, no mipmaps, max 1024x1024, full-rect mesh
    /// (needed for tiled road and grass). One map tile = 64 px by default; art inside a folder named
    /// "16px" or "32px" uses 16 or 32 px per tile, so small pixel art is shown big and sharp.
    /// Pictures in "Maps" (whole levels, for How to play) are shown smaller than they are: smooth, with mipmaps.
    /// </summary>
    public class TowerdefenceArtImport : AssetPostprocessor
    {
        const string ArtRoot = "Assets/Microgames/gc26_towerdefence/Art/";
        public const int PixelsPerUnit = 64;

        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(ArtRoot)) return;
            var importer = (TextureImporter)assetImporter;

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = PixelsPerUnitFor(assetPath);
            bool picture = assetPath.Contains("/Maps/");
            importer.filterMode = picture ? FilterMode.Trilinear : FilterMode.Point;
            importer.mipmapEnabled = picture;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.maxTextureSize = 1024;
            importer.alphaIsTransparency = true;
            importer.wrapMode = TextureWrapMode.Clamp;

            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            settings.spriteAlignment = (int)SpriteAlignment.Center;
            importer.SetTextureSettings(settings);
        }

        const string AudioRoot = "Assets/Microgames/gc26_towerdefence/Audio/";

        /// <summary>Music is small in the build and read while it plays; short sounds are ready at once.</summary>
        void OnPreprocessAudio()
        {
            if (!assetPath.StartsWith(AudioRoot)) return;
            var importer = (AudioImporter)assetImporter;
            bool music = assetPath.Contains("/Music/");
            var settings = importer.defaultSampleSettings;
            settings.loadType = music ? AudioClipLoadType.Streaming : AudioClipLoadType.DecompressOnLoad;
            settings.compressionFormat = music ? AudioCompressionFormat.Vorbis : AudioCompressionFormat.ADPCM;
            settings.quality = 0.5f;
            settings.preloadAudioData = !music;
            importer.defaultSampleSettings = settings;
            importer.loadInBackground = music;
        }

        /// <summary>Pixels per map tile from the folder name: ".../16px/..." = 16, ".../32px/..." = 32, else 64.</summary>
        public static int PixelsPerUnitFor(string path)
        {
            if (path.Contains("/16px/")) return 16;
            if (path.Contains("/32px/")) return 32;
            return PixelsPerUnit;
        }
    }
}
