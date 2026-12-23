using UnityEngine;

namespace GC26.Subwaysurfers
{
    // Кубики-примитивы для блочных персонажей. Коллайдеры убираем:
    // столкновения считаются вручную по Bounds, физика не нужна.
    public static class Shapes
    {
        // Материал лежит в Resources, иначе шейдер вырезается из билда и всё рисуется розовым
        static Material baseMaterial;
        static Material BaseMaterial => baseMaterial != null ? baseMaterial : baseMaterial = Resources.Load<Material>(SubwaysurfersGame.Id + "/BaseMaterial");

        public static GameObject Create(PrimitiveType type, Transform parent, Vector3 localPos, Vector3 scale, Color color, string name = null)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            Object.Destroy(go.GetComponent<Collider>());
            go.GetComponent<Renderer>().sharedMaterial = BaseMaterial;
            if (name != null) go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            Paint(go, color);
            return go;
        }

        public static void Paint(GameObject go, Color color) =>
            go.GetComponent<Renderer>().material.color = color;
    }
}
