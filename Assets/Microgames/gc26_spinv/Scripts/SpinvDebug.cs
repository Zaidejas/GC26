using UnityEngine;

namespace GC26.Spinv
{
    // Режим отладки. Включается пятью быстрыми нажатиями на номер версии в меню и хранится в сохранениях.
    // Когда включён, в игре под часами есть кнопка DBG - дебаг-меню (SpinvDebugMenu)
    public static class SpinvDebug
    {
        const string EnabledKey = SpinvMicrogame.Id + "_DebugMode";

        public static bool Enabled
        {
            get => PlayerPrefs.GetInt(EnabledKey, 0) == 1;
            set { PlayerPrefs.SetInt(EnabledKey, value ? 1 : 0); PlayerPrefs.Save(); }
        }

        // Остальное - только до перезапуска приложения.
        // Неуязвимость: попадания по кораблю не отнимают жизни
        public static bool God;
        // Счётчик кадров в углу экрана
        public static bool ShowFps;
        // Скорость игры (Time.timeScale вне паузы)
        public static float Speed = 1f;

        // Выключение режима отладки снимает и все его эффекты
        public static void ResetCheats()
        {
            God = false;
            ShowFps = false;
            Speed = 1f;
        }
    }
}
