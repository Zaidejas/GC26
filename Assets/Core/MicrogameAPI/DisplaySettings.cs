using System;
using System.Collections.Generic;
using UnityEngine;

namespace GC26.Core
{
    /// <summary>
    /// How each game opens on the EhuOS desktop, chosen by the organizer in GC26 → EhuOS Games and kept in
    /// Assets/Core/Resources/ehuos_display.json (so the games' own folders stay untouched).
    /// Order of priority: organizer's choice, then "display" in the game's microgame.json, then "window".
    /// </summary>
    [Serializable]
    public class DisplaySettings
    {
        public const string ResourcePath = "ehuos_display";
        public const string Window = "window", Landscape = "landscape", Fullscreen = "fullscreen";

        [Serializable]
        public class Item
        {
            public string id;
            public string display;
        }

        public List<Item> items = new List<Item>();

        public static DisplaySettings Load()
        {
            var asset = Resources.Load<TextAsset>(ResourcePath);
            return asset ? JsonUtility.FromJson<DisplaySettings>(asset.text) ?? new DisplaySettings() : new DisplaySettings();
        }

        /// <summary>The organizer's choice for a game, or null ("auto").</summary>
        public string Get(string id) => items.Find(i => i.id == id)?.display;

        public void Set(string id, string display)
        {
            items.RemoveAll(i => i.id == id);
            if (!string.IsNullOrEmpty(display)) items.Add(new Item { id = id, display = display });
            items.Sort((a, b) => string.CompareOrdinal(a.id, b.id));
        }

        /// <summary>Final mode of a game: organizer's choice, the passport's, or "window".</summary>
        public string Resolve(MicrogameManifest game)
        {
            var mode = Get(game.id);
            if (string.IsNullOrEmpty(mode)) mode = game.display;
            mode = string.IsNullOrEmpty(mode) ? Window : mode.Trim().ToLowerInvariant();
            return mode == Landscape || mode == Fullscreen ? mode : Window;
        }
    }
}
