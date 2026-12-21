using UnityEngine;

namespace GC26.Flpdrgn
{
    // Шипы внизу экрана: полосы из ассетов художника стоят встык и едут влево вместе с миром.
    // Уехавшая за левый край полоса переставляется в конец — получается бесконечный пол из шипов.
    // У каждой полосы хитбокс по контуру шипов: коснулся — проигрыш (это делает DragonController).
    // Тот же скрипт двигает и пиксельную панораму фона — там скорость меньше (параллакс) и коллайдеров нет.
    public class SpikeFloor : MonoBehaviour
    {
        [SerializeField] Transform[] tiles;    // полосы слева направо
        [SerializeField] float tileWidth = 8f; // ширина одной полосы в единицах
        [SerializeField] float speed = 2.5f;   // как у препятствий, чтобы шипы не «плыли» относительно камней

        void Update()
        {
            if (FlpdrgnGame.Instance.State != GameState.Playing) return;

            float step = speed * DashAbility.SpeedMultiplier * Time.deltaTime;
            float total = tileWidth * tiles.Length;
            foreach (Transform tile in tiles)
            {
                Vector3 position = tile.position;
                position.x -= step;
                // Полоса целиком ушла влево за экран — переносим её в хвост цепочки.
                if (position.x < -tileWidth * 1.5f) position.x += total;
                tile.position = position;
            }
        }
    }
}
