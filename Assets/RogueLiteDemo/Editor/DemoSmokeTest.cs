using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace RogueLiteDemo
{
    /// <summary>
    /// Development-only smoke test. Opens the generated scene, enters Play mode,
    /// pokes the combat API through reflection, grabs a frame and exits with a
    /// non-zero code if any error or exception was logged.
    /// </summary>
    public static class DemoSmokeTest
    {
        private const string OutputDirectory = @"C:\Users\stanl\AppData\Local\Temp\opencode";

        private static int errorCount;
        private static string firstError;
        private static double startTime;
        private static int step;
        private static bool finished;
        [MenuItem("RogueLite/Demo/Run Smoke Test")]
        public static void RunFromMenu()
        {
            Start();
        }

        public static void RunBatch()
        {
            Start();
        }

        private static void Start()
        {
            errorCount = 0;
            firstError = null;
            step = 0;
            finished = false;

            Application.logMessageReceived += OnLog;
            EditorSceneManager.OpenScene(DemoSceneBuilder.ScenePath);

            startTime = EditorApplication.timeSinceStartup;
            EditorApplication.update += Tick;
            EditorApplication.EnterPlaymode();
        }

        private static void Tick()
        {
            if (finished || !EditorApplication.isPlaying)
                return;

            double elapsed = EditorApplication.timeSinceStartup - startTime;

            if (step == 0 && elapsed > 1.8)
            {
                step = 1;
                DriveCombat();
            }
            else if (step == 1 && elapsed > 2.8)
            {
                step = 2;
                CaptureWorld();
            }
            else if (step == 2 && elapsed > 3.2)
            {
                step = 3;
                KillEnemy();
            }
            else if (step == 3 && elapsed > 4.2)
            {
                step = 4;
                ScreenCapture.CaptureScreenshot(Path.Combine(OutputDirectory, "roguelite-screen.png"));
            }
            else if (step == 4 && elapsed > 4.8)
            {
                step = 5;
                KillPlayer();
            }
            else if (step == 5 && elapsed > 5.4)
            {
                step = 6;
                if (GameManager.Instance != null)
                    GameManager.Instance.RestartRun();
            }
            else if (step == 6 && elapsed > 6.3)
            {
                Finish();
            }
        }

        private static void DriveCombat()
        {
            PlayerController player = UnityEngine.Object.FindFirstObjectByType<PlayerController>();
            EnemyController enemy = UnityEngine.Object.FindFirstObjectByType<EnemyController>();
            if (player == null)
            {
                Record("PlayerController was not created");
                return;
            }

            if (enemy != null)
            {
                Vector3 front = player.transform.position + player.transform.forward * 2.1f;
                enemy.transform.position = new Vector3(front.x, 0f, front.z);
            }

            Invoke(player, "BeginDash", new Vector2(1f, 0f));
            Invoke(player, "BeginAttack", 0);
            Invoke(player, "PerformAttackHit");
            Invoke(player, "BeginAttack", 2);
            Invoke(player, "PerformAttackHit");
            Invoke(player, "FirePower");
            player.Heal(6f);

            if (enemy != null)
                enemy.TakeDamage(12f, enemy.transform.position + Vector3.up, Vector3.forward, 2f, 0.1f, false);
        }

        private static void KillEnemy()
        {
            EnemyController enemy = UnityEngine.Object.FindFirstObjectByType<EnemyController>();
            if (enemy == null)
                return;

            enemy.TakeDamage(999f, enemy.transform.position + Vector3.up,
                Vector3.forward, 4f, 0.2f, true);
        }

        private static void KillPlayer()
        {
            PlayerController player = UnityEngine.Object.FindFirstObjectByType<PlayerController>();
            if (player == null)
            {
                Record("PlayerController disappeared");
                return;
            }

            player.TakeDamage(999f, player.transform.position + Vector3.forward * 2f);
        }

        private static void CaptureWorld()
        {
            Camera camera = Camera.main;
            if (camera == null)
            {
                Record("Camera.main was not created");
                return;
            }

            Directory.CreateDirectory(OutputDirectory);
            const int width = 1280;
            const int height = 720;
            RenderTexture target = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
            RenderTexture previous = RenderTexture.active;
            camera.targetTexture = target;
            camera.Render();

            RenderTexture.active = target;
            Texture2D texture = new Texture2D(width, height, TextureFormat.RGB24, false);
            texture.ReadPixels(new Rect(0f, 0f, width, height), 0, 0);
            texture.Apply();
            File.WriteAllBytes(Path.Combine(OutputDirectory, "roguelite-world.png"), texture.EncodeToPNG());

            RenderTexture.active = previous;
            camera.targetTexture = null;
            UnityEngine.Object.DestroyImmediate(texture);
            UnityEngine.Object.DestroyImmediate(target);
        }

        private static void Invoke(object target, string method, params object[] args)
        {
            try
            {
                MethodInfo info = target.GetType().GetMethod(method,
                    BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                if (info == null)
                {
                    Record($"Missing method {method}");
                    return;
                }

                info.Invoke(target, args);
            }
            catch (Exception exception)
            {
                Record($"Invoke {method} failed: {exception}");
            }
        }

        private static void Finish()
        {
            finished = true;
            EditorApplication.update -= Tick;
            EditorApplication.isPlaying = false;

            EditorApplication.delayCall += () =>
            {
                Application.logMessageReceived -= OnLog;
                if (errorCount > 0)
                    Debug.LogError($"[RogueLiteDemo] Smoke test failed with {errorCount} error(s). First: {firstError}");
                else
                    Debug.Log("[RogueLiteDemo] Smoke test passed.");

                if (Application.isBatchMode)
                    EditorApplication.Exit(errorCount > 0 ? 1 : 0);
            };
        }

        private static void OnLog(string condition, string stackTrace, LogType type)
        {
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
            {
                errorCount++;
                if (firstError == null)
                    firstError = condition + "\n" + stackTrace;
            }
        }

        private static void Record(string message)
        {
            errorCount++;
            if (firstError == null)
                firstError = message;
        }
    }
}
