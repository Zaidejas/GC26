using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace GC26.Towerdefence
{
    /// <summary>
    /// The game's text font. Every script that makes a text calls Apply on it. The font asset is made
    /// once at runtime from TowerdefenceGame.TextFont (a .ttf in our folder), so the shared TextMesh Pro
    /// settings stay untouched. Missing letters fall back to the TextMesh Pro default font.
    /// </summary>
    public static class TowerdefenceFont
    {
        static TMP_FontAsset _asset;
        static bool _looked;

        public static TMP_FontAsset Asset
        {
            get
            {
                if (_looked) return _asset;
                _looked = true;
                var game = Object.FindAnyObjectByType<TowerdefenceGame>();
                if (game == null || game.TextFont == null) return null;
                // The usual distance-field asset: a bitmap one would be sharper but has no outline, and the HUD and
                // the floating numbers need one.
                _asset = TMP_FontAsset.CreateFontAsset(game.TextFont);
                if (_asset == null)
                {
                    Debug.LogWarning($"[{TowerdefenceGame.Id}] could not make a font asset from {game.TextFont.name}");
                    return null;
                }
                _asset.name = game.TextFont.name;
                var face = _asset.faceInfo;
                face.scale = game.TextFontScale;
                _asset.faceInfo = face;
                if (TMP_Settings.defaultFontAsset != null)
                    _asset.fallbackFontAssetTable = new List<TMP_FontAsset> { TMP_Settings.defaultFontAsset };
                return _asset;
            }
        }

        /// <summary>Puts the game font on a text (does nothing when no font is set).</summary>
        public static void Apply(TMP_Text text)
        {
            var asset = Asset;
            if (text != null && asset != null) text.font = asset;
        }

        // Domain reload may be off in the editor: forget the asset of the last Play session.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            _asset = null;
            _looked = false;
        }
    }
}
