using UnityEngine;

namespace GC26.Subwaysurfers
{
    // Язык интерфейса: по умолчанию английский, в меню можно переключить на русский.
    public static class L
    {
        const string Key = "lang_ru";

        public static bool Ru { get; private set; } = PlayerPrefs.GetInt(Progress.PrefsKey(Key), 0) == 1;

        public static string T(string en, string ru) => Ru ? ru : en;

        public static void Toggle()
        {
            Ru = !Ru;
            PlayerPrefs.SetInt(Progress.PrefsKey(Key), Ru ? 1 : 0);
            PlayerPrefs.Save();
        }
    }

    // Текст на двух языках для статических таблиц (скины, локации, шаги обучения):
    // язык выбирается в момент показа, а не при создании таблицы
    public readonly struct Txt
    {
        public readonly string En, Ru;

        public Txt(string en, string ru)
        {
            En = en;
            Ru = ru;
        }

        public override string ToString() => L.T(En, Ru);

        public static implicit operator string(Txt t) => t.ToString();
    }
}
