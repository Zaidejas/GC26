using UnityEngine;

namespace GC26.Spinv
{
    // Кнопка Lobby (RULES.md, правило 9): сохраняет забег и возвращает в общее меню GC26.
    // Стоит в нашем меню, в паузе и на экранах конца игры
    [RequireComponent(typeof(PressableButton))]
    public class LobbyButton : MonoBehaviour
    {
        void Awake()
        {
            // Отдельный APK / EXE: общего меню нет, мёртвую кнопку не показываем
            if (!SpinvMicrogame.HasLobby)
            {
                gameObject.SetActive(false);
                return;
            }
            GetComponent<PressableButton>().onPress.AddListener(Exit);
        }

        void Exit()
        {
            var game = SpinvGameManager.Instance;
            if (game != null) game.ExitToLobby();
            else FindAnyObjectByType<SpinvMicrogame>().ExitToMenu(0); // из меню: партии нет
        }
    }
}
