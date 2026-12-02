using System.IO;
using GC26.Core.Menu;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace GC26.Core.Editor
{
    /// <summary>
    /// GC26 → Create Menu Scene: (re)creates Assets/Core/Scenes/GC26_Menu.unity with one object
    /// that holds <see cref="MicrogameRunner"/> and <see cref="MicrogameMenu"/>, then runs Sync,
    /// which puts the menu first in Build Settings.
    /// </summary>
    public static class MicrogameMenuSetup
    {
        public const string ScenePath = "Assets/Core/Scenes/GC26_Menu.unity";

        [MenuItem("GC26/Create Menu Scene")]
        public static void CreateMenuScene()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var shell = new GameObject("GC26 Shell");
            shell.AddComponent<MicrogameRunner>();
            shell.AddComponent<MicrogameMenu>();

            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            EditorSceneManager.SaveScene(scene, ScenePath);
            MicrogameSync.Sync();
            Debug.Log($"[GC26] menu scene saved: {ScenePath}");
        }
    }
}
