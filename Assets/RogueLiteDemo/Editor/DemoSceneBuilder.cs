using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace RogueLiteDemo
{
    /// <summary>
    /// Generates the tiny demo scene. The scene only contains a bootstrap object;
    /// all gameplay, art and UI are created procedurally when Play is pressed.
    /// </summary>
    public static class DemoSceneBuilder
    {
        public const string ScenePath = "Assets/Scenes/RogueLiteDemo.unity";

        [MenuItem("RogueLite/Demo/Create Demo Scene")]
        public static void CreateDemoScene()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            Build(false);
        }

        [MenuItem("RogueLite/Demo/Open Demo Scene")]
        public static void OpenDemoScene()
        {
            if (File.Exists(ScenePath))
            {
                if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                    EditorSceneManager.OpenScene(ScenePath);
                return;
            }

            CreateDemoScene();
        }

        // Entry point for Unity batchmode:
        // -executeMethod RogueLiteDemo.DemoSceneBuilder.CreateDemoSceneBatch
        public static void CreateDemoSceneBatch()
        {
            Build(true);
        }

        private static void Build(bool batch)
        {
            Directory.CreateDirectory("Assets/Scenes");

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            GameObject bootstrapGo = new GameObject("DemoBootstrap");
            bootstrapGo.AddComponent<DemoBootstrap>();

            EditorSceneManager.SaveScene(scene, ScenePath);
            AddSceneToBuildSettings(ScenePath);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            if (!batch)
            {
                Selection.activeGameObject = bootstrapGo;
                EditorGUIUtility.PingObject(bootstrapGo);
            }

            Debug.Log($"[RogueLiteDemo] Demo scene generated at {ScenePath}");
        }

        private static void AddSceneToBuildSettings(string path)
        {
            EditorBuildSettingsScene[] existing = EditorBuildSettings.scenes;
            for (int i = 0; i < existing.Length; i++)
            {
                if (existing[i].path == path)
                {
                    existing[i].enabled = true;
                    EditorBuildSettings.scenes = existing;
                    return;
                }
            }

            EditorBuildSettingsScene[] scenes = new EditorBuildSettingsScene[existing.Length + 1];
            scenes[0] = new EditorBuildSettingsScene(path, true);
            for (int i = 0; i < existing.Length; i++)
                scenes[i + 1] = existing[i];
            EditorBuildSettings.scenes = scenes;
        }
    }
}
