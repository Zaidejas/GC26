using GC26.Tetris.Logic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace GC26.Tetris
{
    /// <summary>
    /// "Are you sure?" before throwing away a game that is still going: restarting (R or the pause menu) and leaving
    /// for the main menu (Backspace or the pause menu). The game waits paused while the question is up; "no" goes
    /// back to where the player was. After game over nothing is lost, so nothing is asked.
    /// </summary>
    public sealed partial class TetrisGame
    {
        enum GameQuestion { None, Restart, Menu, Lobby }

        GameQuestion gameQuestion;
        bool questionFromPlay;
        int questionIndex = 1;
        readonly float[] questionGlow = new float[2];

        static float QuestionTopY { get { return PauseCenterY - 0.2f; } }

        void AskInGame(GameQuestion question)
        {
            if (game.IsFinished)
            {
                Answer(question);
                return;
            }
            Debug.Log("[BlockDrop] Asked: " + question);
            questionFromPlay = game.State == GameState.Playing;
            if (questionFromPlay)
                game.TogglePause();
            gameQuestion = question;
            questionIndex = 1;
            questionGlow[0] = 0f;
            questionGlow[1] = 1f;
            pauseInputUsed = true;
            gameAudio.Play("hold", 0.6f);
        }

        void Answer(GameQuestion question)
        {
            Debug.Log("[BlockDrop] Confirmed: " + question);
            if (question == GameQuestion.Restart)
            {
                StartNewGame();
                gameAudio.Play("hold");
            }
            else if (question == GameQuestion.Lobby)
            {
                LeaveToLobby();
            }
            else
            {
                BackToMenu();
            }
        }

        void UpdateGameQuestion()
        {
            Glow(questionGlow, questionIndex);
            if (Pressed(Key.Escape) || Pressed(Key.Backspace))
            {
                CancelQuestion();
                return;
            }
            if (!HandleButtons(ref questionIndex, 2, QuestionTopY, 2f, 10f, 1.5f))
                return;
            GameQuestion question = gameQuestion;
            gameQuestion = GameQuestion.None;
            if (questionIndex == 0)
                Answer(question);
            else
                CancelQuestion();
        }

        void CancelQuestion()
        {
            Debug.Log("[BlockDrop] Kept playing");
            gameQuestion = GameQuestion.None;
            // Straight back into the game if that is where the question came from; otherwise the pause menu stays.
            if (questionFromPlay && game.State == GameState.Paused)
                game.TogglePause();
            gameAudio.Play("hold", 0.6f);
        }

        void DrawGameQuestion(float unit)
        {
            if (gameQuestion == GameQuestion.None)
                return;
            float cy = PauseCenterY;
            FillWorld(0f, cy, 200f, 200f, new Color(0.03f, 0.02f, 0.06f, 0.75f));
            Color accent = view.AccentColor;
            RoundedWorld(0f, cy + 0.2f, 13.4f, 8.4f, new Color(0.09f, 0.075f, 0.14f, 1f), 0.6f, 0f, unit);
            RoundedWorld(0f, cy + 0.2f, 13.4f, 8.4f, new Color(accent.r, accent.g, accent.b, 0.4f), 0.6f, 0.05f, unit);

            bool restart = gameQuestion == GameQuestion.Restart;
            Label(T("Вы уверены?", "Are you sure?"), 0f, cy + 3.2f, unit, 0.85f, TextAnchor.MiddleCenter, accent);
            bool lobby = gameQuestion == GameQuestion.Lobby;
            Label(restart ? T("Начать заново? Текущая партия пропадёт.", "Restart? This game will be lost.")
                          : lobby ? T("Выйти в Lobby GC26? Текущая партия пропадёт.", "Leave for the GC26 Lobby? This game will be lost.")
                          : T("Выйти в меню? Текущая партия пропадёт.", "Leave for the menu? This game will be lost."),
                0f, cy + 2.05f, unit, 0.44f, TextAnchor.MiddleCenter, Bright);
            string yes = restart ? T("Да, заново", "Yes, restart") : lobby ? T("Да, в Lobby", "Yes, to Lobby") : T("Да, в меню", "Yes, to the menu");
            DrawButton(yes, null, QuestionTopY, 10f, 1.5f, questionGlow[0], 5, unit);
            DrawButton(T("Нет, продолжить", "No, keep playing"), null, QuestionTopY - 2f, 10f, 1.5f, questionGlow[1], 3, unit);
        }
    }
}
