using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

namespace GC26.Spinv
{
    // Номер версии в меню: пять быстрых нажатий включают / выключают режим отладки.
    // Во включённом режиме версия жёлтая и с припиской DEBUG
    public class SpinvDebugToggle : MonoBehaviour, IPointerClickHandler
    {
        public TMP_Text label;
        public int tapsNeeded = 5;
        [Tooltip("Сколько секунд на все нажатия")]
        public float tapWindow = 2f;
        public Color debugColor = new Color(1f, 0.85f, 0.2f);

        Color normalColor;
        int taps;
        float firstTapTime;

        void Awake()
        {
            normalColor = label.color;
        }

        void OnEnable()
        {
            taps = 0;
            Refresh();
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            float now = Time.unscaledTime;
            if (taps == 0 || now - firstTapTime > tapWindow)
            {
                taps = 0;
                firstTapTime = now;
            }
            if (++taps < tapsNeeded) return;

            taps = 0;
            SpinvDebug.Enabled = !SpinvDebug.Enabled;
            if (!SpinvDebug.Enabled) SpinvDebug.ResetCheats();
            SpinvUiSound.Click();
            Refresh();
        }

        void Refresh()
        {
            bool on = SpinvDebug.Enabled;
            label.text = on ? SpinvVersion.Label + " DEBUG" : SpinvVersion.Label;
            label.color = on ? debugColor : normalColor;
        }
    }
}
