using System.Collections.Generic;
using UnityEngine;

namespace GC26.Flpdrgn
{
    // Режим отладки (Settings → DEBUG MODE): обводит хитбоксы линиями поверх спрайтов.
    // Дракон — зелёным, скалы и кромки — жёлтым. Линии живут в сцене игры и выгружаются вместе с ней.
    public class FlpdrgnHitboxes : MonoBehaviour
    {
        static readonly Color DragonColor = new Color(0.3f, 1f, 0.4f);
        static readonly Color WorldColor = new Color(1f, 0.85f, 0.2f);
        const float LineWidth = 0.035f;

        readonly List<LineRenderer> lines = new List<LineRenderer>();
        readonly List<Vector2> path = new List<Vector2>();
        readonly List<Vector3> points = new List<Vector3>();
        Material material;
        int used;

        void LateUpdate()
        {
            used = 0;
            if (FlpdrgnGame.Instance != null && FlpdrgnGame.Instance.DebugMode)
                foreach (Collider2D c in FindObjectsByType<Collider2D>())
                    if (c.enabled && c.gameObject.scene == gameObject.scene) Outline(c);
            for (int i = used; i < lines.Count; i++) lines[i].enabled = false;
        }

        void Outline(Collider2D c)
        {
            Color color = c.GetComponentInParent<DragonController>() != null ? DragonColor : WorldColor;
            Transform t = c.transform;
            switch (c)
            {
                case PolygonCollider2D polygon:
                    for (int p = 0; p < polygon.pathCount; p++)
                    {
                        polygon.GetPath(p, path);
                        points.Clear();
                        foreach (Vector2 v in path) points.Add(t.TransformPoint(v + polygon.offset));
                        Draw(color);
                    }
                    break;
                case BoxCollider2D box:
                    Vector2 h = box.size / 2f;
                    points.Clear();
                    foreach (Vector2 corner in new[] { new Vector2(-h.x, -h.y), new Vector2(-h.x, h.y), new Vector2(h.x, h.y), new Vector2(h.x, -h.y) })
                        points.Add(t.TransformPoint(corner + box.offset));
                    Draw(color);
                    break;
                case CircleCollider2D circle:
                    points.Clear();
                    for (int i = 0; i < 20; i++)
                    {
                        float a = i / 20f * Mathf.PI * 2f;
                        points.Add(t.TransformPoint(circle.offset + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * circle.radius));
                    }
                    Draw(color);
                    break;
            }
        }

        void Draw(Color color)
        {
            if (used == lines.Count)
            {
                var go = new GameObject("Hitbox");
                go.transform.SetParent(transform, false);
                var line = go.AddComponent<LineRenderer>();
                if (material == null) material = new Material(Shader.Find("Sprites/Default"));
                line.sharedMaterial = material;
                line.loop = true;
                line.useWorldSpace = true;
                line.widthMultiplier = LineWidth;
                line.sortingOrder = 50; // поверх всего мира
                lines.Add(line);
            }
            LineRenderer l = lines[used++];
            l.enabled = true;
            l.startColor = l.endColor = color;
            l.positionCount = points.Count;
            l.SetPositions(points.ToArray());
        }

        void OnDestroy()
        {
            if (material != null) Destroy(material);
        }
    }
}
