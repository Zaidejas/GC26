using GC26.Core;
using UnityEngine;

namespace GC26.Towerdefence
{
    public enum ScreenChoice
    {
        /// <summary>Follow how the phone is held.</summary>
        Auto,
        Portrait,
        Landscape,
    }

    /// <summary>
    /// The player's settings, saved in PlayerPrefs under MicrogameSave.Key (rule 4) so they survive restarts.
    /// Only reads and writes PlayerPrefs: no state is kept here.
    /// </summary>
    public static class TowerdefenceSettings
    {
        static string Key(string name) => MicrogameSave.Key(TowerdefenceGame.Id, "setting_" + name);

        public static ScreenChoice Screen
        {
            get => (ScreenChoice)PlayerPrefs.GetInt(Key("screen"), (int)ScreenChoice.Auto);
            set => Save("screen", (int)value);
        }

        /// <summary>Light camera shake when an enemy reaches the castle.</summary>
        public static bool CameraShake
        {
            get => PlayerPrefs.GetInt(Key("shake"), 1) == 1;
            set => Save("shake", value ? 1 : 0);
        }

        /// <summary>"+5" over killed enemies and "-1" over the castle.</summary>
        public static bool FloatingNumbers
        {
            get => PlayerPrefs.GetInt(Key("numbers"), 1) == 1;
            set => Save("numbers", value ? 1 : 0);
        }

        public static bool Sound
        {
            get => PlayerPrefs.GetInt(Key("sound"), 1) == 1;
            set => Save("sound", value ? 1 : 0);
        }

        public static bool Music
        {
            get => PlayerPrefs.GetInt(Key("music"), 1) == 1;
            set => Save("music", value ? 1 : 0);
        }

        static void Save(string name, int value)
        {
            PlayerPrefs.SetInt(Key(name), value);
            PlayerPrefs.Save();
        }
    }
}
