using UnityEngine;

namespace GC26.Subwaysurfers
{
    public enum ObstacleKind { Low, High, Full, Platform, Bus }

    // Низкое — перепрыгнуть, верхнее — подкат, полное — сменить полосу.
    // Платформа — длинный верхний ярус: сбоку и спереди как стена, сверху по ней бегут.
    // Автобус — стена, которая едет навстречу.
    public class Obstacle : MonoBehaviour
    {
        public ObstacleKind Kind;
        public bool Knocked;
        public float MoveDelta;   // на сколько препятствие сдвинулось по z за этот кадр (у автобуса < 0)
        public Vector3 FixedSize; // для составных моделей (студент): хитбокс от ног вверх, а не по мешу

        Renderer rend;

        public Bounds Box => FixedSize != Vector3.zero
            ? new Bounds(transform.position + Vector3.up * (FixedSize.y / 2f), FixedSize)
            : rend.bounds;

        void Awake()
        {
            rend = GetComponent<Renderer>();
        }

        public void ResetState(ObstacleKind kind)
        {
            Kind = kind;
            Knocked = false;
            MoveDelta = 0f;
        }

        // Задели вскользь: препятствие стоит на месте, но повторно не засчитывается
        public void MarkGrazed()
        {
            Knocked = true;
        }

        // Сбитое препятствие падает и больше не мешает
        public void Knock()
        {
            Knocked = true;
            transform.rotation = Quaternion.Euler(75f, Random.Range(-20f, 20f), 0f);
            transform.position += new Vector3(0f, -transform.localScale.y * 0.3f, 1.2f);
        }
    }
}
