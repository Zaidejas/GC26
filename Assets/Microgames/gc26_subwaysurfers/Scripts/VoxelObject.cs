using UnityEngine;

namespace GC26.Subwaysurfers
{
    // Объект сцены с воксельным мешем и общим материалом.
    public static class VoxelObject
    {
        public static GameObject Create(string name, Mesh mesh, Transform parent)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = VoxelBuilder.Material;
            return go;
        }

        public static void SetMesh(GameObject go, Mesh mesh) =>
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
    }
}
