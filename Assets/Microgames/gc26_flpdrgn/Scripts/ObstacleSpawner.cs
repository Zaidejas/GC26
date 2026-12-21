using UnityEngine;
using UnityEngine.SceneManagement;

namespace GC26.Flpdrgn
{
    // «Фабрика» препятствий: раз в interval секунд создаёт новое справа за экраном.
    // Посередине между препятствиями иногда появляется огонёк.
    // Всё созданное кладёт в сцену игры, а на новом забеге убирает.
    public class ObstacleSpawner : MonoBehaviour
    {
        [SerializeField] GameObject obstaclePrefab;
        [SerializeField] GameObject emberPrefab;
        [SerializeField] float interval = 1.6f; // секунд между препятствиями
        [SerializeField] float minY = -1.5f;    // самый низкий центр прохода (ниже — шипы и шкала зарядов)
        [SerializeField] float maxY = 2.5f;     // самый высокий центр прохода
        [SerializeField, Range(0f, 1f)] float emberChance = 0.8f; // шанс огонька между двумя препятствиями

        float timer;
        bool emberRolled; // уже решили, будет ли огонёк в этом промежутке?
        readonly Obstacle.RockStats rockStats = new Obstacle.RockStats(); // какие камни уже выпадали

        void Start() => FlpdrgnGame.Instance.RunReset += ResetRun;

        void OnDestroy()
        {
            if (FlpdrgnGame.Instance != null) FlpdrgnGame.Instance.RunReset -= ResetRun;
        }

        // Новый забег: убираем препятствия и огоньки прошлого, первое препятствие — сразу после старта.
        void ResetRun()
        {
            timer = 0f;
            emberRolled = false;
            foreach (Obstacle obstacle in FindObjectsByType<Obstacle>()) Destroy(obstacle.gameObject);
            foreach (Ember ember in FindObjectsByType<Ember>()) Destroy(ember.gameObject);
        }

        void Update()
        {
            if (FlpdrgnGame.Instance.State != GameState.Playing) return;

            // Во время рывка мир едет быстрее — и препятствия появляются чаще, чтобы расстояние между ними не менялось.
            timer -= Time.deltaTime * DashAbility.SpeedMultiplier;

            // Половина интервала прошла — время для огонька между башнями.
            float gapTime = interval * FlpdrgnGame.Instance.Tuning.interval; // на Hard препятствия чаще
            if (!emberRolled && timer > 0f && timer <= gapTime / 2f) // timer > 0: не в один кадр с препятствием
            {
                emberRolled = true;
                if (emberPrefab != null && Random.value < emberChance)
                    Spawn(emberPrefab, Random.Range(minY, maxY));
            }

            if (timer > 0f) return;

            timer = gapTime;
            emberRolled = false;
            float gapY = Random.Range(minY, maxY); // проход на случайной высоте
            Spawn(obstaclePrefab, gapY).GetComponent<Obstacle>().Stats = rockStats;
        }

        GameObject Spawn(GameObject prefab, float y)
        {
            GameObject spawned = Instantiate(prefab, new Vector3(transform.position.x, y, 0f), Quaternion.identity);
            SceneManager.MoveGameObjectToScene(spawned, gameObject.scene); // выгружается вместе с игрой
            return spawned;
        }
    }
}
