using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace GC26.Subwaysurfers
{
    // Собирает много кубиков в один меш с цветами в вершинах. Так получается воксельная графика,
    // которая рисуется одним вызовом, а не сотнями отдельных объектов.
    public class VoxelBuilder
    {
        static Material material;

        // Материал лежит в Resources, иначе шейдер GC26/Subwaysurfers/VoxelLit вырезается из билда
        public static Material Material => material != null ? material : material = Resources.Load<Material>(SubwaysurfersGame.Id + "/VoxelMaterial");

        static readonly Vector3[] FaceNormals =
        {
            Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back,
        };

        // 4 угла каждой грани единичного куба (0..1), в порядке, который Unity считает лицевым
        static readonly Vector3[][] FaceCorners = BuildFaceCorners();

        readonly List<Vector3> vertices = new List<Vector3>();
        readonly List<Vector3> normals = new List<Vector3>();
        readonly List<Color32> colors = new List<Color32>();
        readonly List<int> triangles = new List<int>();
        readonly System.Random random;

        // Насколько случайно светлее/темнее каждый кубик — от этого вокселей видно по отдельности
        public float Jitter = 0.06f;

        public VoxelBuilder(int seed = 1)
        {
            random = new System.Random(seed);
        }

        public void Clear()
        {
            vertices.Clear();
            normals.Clear();
            colors.Clear();
            triangles.Clear();
        }

        public void Centered(Vector3 center, Vector3 size, Color color) => Box(center - size / 2f, size, color);

        public void Box(Vector3 min, Vector3 size, Color color)
        {
            float k = 1f + ((float)random.NextDouble() - 0.5f) * 2f * Jitter;
            Color32 c = new Color(Mathf.Clamp01(color.r * k), Mathf.Clamp01(color.g * k), Mathf.Clamp01(color.b * k), 1f);

            for (int f = 0; f < 6; f++)
            {
                int start = vertices.Count;
                foreach (Vector3 corner in FaceCorners[f])
                {
                    vertices.Add(min + Vector3.Scale(corner, size));
                    normals.Add(FaceNormals[f]);
                    colors.Add(c);
                }
                triangles.Add(start);
                triangles.Add(start + 1);
                triangles.Add(start + 2);
                triangles.Add(start);
                triangles.Add(start + 2);
                triangles.Add(start + 3);
            }
        }

        public Mesh ToMesh(Mesh mesh = null)
        {
            if (mesh == null) mesh = new Mesh { indexFormat = IndexFormat.UInt32 };
            mesh.Clear();
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetColors(colors);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        // Порядок углов подбираем по нормали: треугольник лицевой, если векторное произведение его рёбер смотрит наружу
        static Vector3[][] BuildFaceCorners()
        {
            var result = new Vector3[6][];
            for (int f = 0; f < 6; f++)
            {
                Vector3 n = FaceNormals[f];
                int axis = n.x != 0f ? 0 : n.y != 0f ? 1 : 2;
                int u = (axis + 1) % 3, v = (axis + 2) % 3;
                float side = n[axis] > 0f ? 1f : 0f;

                var quad = new Vector3[4];
                float[,] uv = { { 0, 0 }, { 0, 1 }, { 1, 1 }, { 1, 0 } };
                for (int i = 0; i < 4; i++)
                {
                    Vector3 p = Vector3.zero;
                    p[axis] = side;
                    p[u] = uv[i, 0];
                    p[v] = uv[i, 1];
                    quad[i] = p;
                }
                if (Vector3.Dot(Vector3.Cross(quad[1] - quad[0], quad[2] - quad[0]), n) < 0f)
                    System.Array.Reverse(quad);
                result[f] = quad;
            }
            return result;
        }
    }
}
