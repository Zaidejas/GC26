using System;
using GC26.Core;
using UnityEngine;

namespace GC26.Subwaysurfers
{
    // Связь с меню GC26. Мир игры живёт в дочернем объекте RunSession; музыка общая для всех сессий.
    public class SubwaysurfersGame : MonoBehaviour, IMicrogame
    {
        public const string Id = "gc26_subwaysurfers";
        public const string Version = "0.5.0";

        Action<int> exit;
        Music music;
        RunSession session;

        public void Begin(Action<int> exit)
        {
            this.exit = exit;
            music = gameObject.AddComponent<Music>();
            Restart(StartMode.Menu);
        }

        void Start()
        {
            // Сцена открыта сама по себе, без меню GC26
            if (session == null && !MicrogameRunner.IsRunning)
                Begin(score => Debug.Log($"[{Id}] exit, score = {score}"));
        }

        // Вместо перезагрузки сцены: в общем проекте сценами управляет меню
        public void Restart(StartMode mode)
        {
            if (session != null)
            {
                session.gameObject.SetActive(false);   // Destroy сработает только в конце кадра
                Destroy(session.gameObject);
            }
            var go = new GameObject("Session");
            go.transform.SetParent(transform, false);
            session = go.AddComponent<RunSession>();
            session.Init(this, music, mode);
        }

        public void ExitToMenu(int score)
        {
            Action<int> callback = exit;
            exit = null;
            callback?.Invoke(score);
        }
    }
}
