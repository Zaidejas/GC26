using System;
using System.Collections.Generic;
using UnityEngine;

namespace GC26.Subwaysurfers
{
    // Объекты не уничтожаются, а прячутся и переиспользуются,
    // чтобы во время забега не было фризов от сборщика мусора.
    public class ObjectPool
    {
        readonly Dictionary<string, Stack<GameObject>> free = new Dictionary<string, Stack<GameObject>>();
        readonly Transform root;

        public ObjectPool(Transform root)
        {
            this.root = root;
        }

        public GameObject Get(string key, Func<GameObject> create)
        {
            GameObject go = free.TryGetValue(key, out Stack<GameObject> stack) && stack.Count > 0 ? stack.Pop() : create();
            go.SetActive(true);
            return go;
        }

        public void Release(string key, GameObject go)
        {
            go.SetActive(false);
            go.transform.SetParent(root, false);
            if (!free.TryGetValue(key, out Stack<GameObject> stack))
            {
                stack = new Stack<GameObject>();
                free[key] = stack;
            }
            stack.Push(go);
        }
    }
}
