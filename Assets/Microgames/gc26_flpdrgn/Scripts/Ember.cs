using UnityEngine;

namespace GC26.Flpdrgn
{
    // Огонёк (пока маленький квадратик): летит влево вместе с миром.
    // Дракон касается его — огонёк исчезает, шкала рывка заполняется на одно деление.
    public class Ember : MonoBehaviour
    {
        [SerializeField] float speed = 2.5f;     // как у препятствий, чтобы огоньки не «плыли» относительно башен
        [SerializeField] float destroyX = -5f;
        [SerializeField] float pulseAmount = 0.15f; // огонёк слегка пульсирует, чтобы его было заметно

        Vector3 baseScale;

        void Awake()
        {
            baseScale = transform.localScale;
        }

        void Update()
        {
            if (FlpdrgnGame.Instance.State != GameState.Playing) return;

            transform.position += Vector3.left * speed * DashAbility.SpeedMultiplier * Time.deltaTime;
            transform.localScale = baseScale * (1f + Mathf.Sin(Time.time * 8f) * pulseAmount);

            if (transform.position.x < destroyX)
                Destroy(gameObject);
        }

        // У огонька хитбокс-«триггер»: сквозь него можно пролететь, Unity только сообщает о касании.
        void OnTriggerEnter2D(Collider2D other)
        {
            if (other.GetComponent<DragonController>() == null) return;
            if (DashAbility.Instance != null) DashAbility.Instance.AddEmber();
            Destroy(gameObject);
        }
    }
}
