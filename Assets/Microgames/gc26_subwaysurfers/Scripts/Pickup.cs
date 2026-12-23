using UnityEngine;

namespace GC26.Subwaysurfers
{
    public enum PickupKind { Credit, Magnet, Energy }

    // Кредит ECTS, «Конспект» (магнит для кредитов) или «Энергетик» (кредиты ×2, бег быстрее).
    public class Pickup : MonoBehaviour
    {
        public PickupKind Kind;
        public bool Collected;

        public void ResetState(PickupKind kind)
        {
            Kind = kind;
            Collected = false;
        }

        void Update()
        {
            // Бонусы крутятся медленнее, чтобы реже вставать к камере тонким ребром
            transform.Rotate(0f, (Kind == PickupKind.Credit ? 180f : 90f) * Time.deltaTime, 0f, Space.World);
        }
    }
}
