using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace RogueLiteDemo
{
    /// <summary>
    /// Editor-only project tools. Every action is safe to run repeatedly and
    /// avoids deleting user-authored assets. They are grouped under the
    /// "Sobreviviendo a la Carrera" menu requested by the design brief.
    /// </summary>
    public static class ProjectTools
    {
        private const string Root = "Assets/RogueLiteDemo";
        private const string PrefabsRoot = Root + "/Prefabs";
        private const string EnemyPrefabs = PrefabsRoot + "/Enemies";
        private const string BossPrefabs = PrefabsRoot + "/Bosses";
        private const string EnemyDefinitions = Root + "/Definitions/Enemies";
        private const string DifficultyAsset = Root + "/Resources/DifficultySettings.asset";
        private const string TestRoomsPrefab = PrefabsRoot + "/TestRooms.prefab";

        // ------------------------------------------------------------- setup

        [MenuItem("Sobreviviendo a la Carrera/Setup Project", false, 0)]
        public static void SetupProject()
        {
            EnsureFolders();

            PlayerSettings.companyName = "UTESA";
            PlayerSettings.productName = "Sobreviviendo a la Carrera";

            if (!File.Exists(DemoSceneBuilder.ScenePath))
            {
                DemoSceneBuilder.CreateDemoScene();
                Debug.Log("[ProjectTools] Escena de demostración creada.");
            }
            else
            {
                EnsureSceneInBuildSettings(DemoSceneBuilder.ScenePath);
                Debug.Log("[ProjectTools] La escena de demostración ya existe; no se ha modificado.");
            }

            if (!File.Exists(DifficultyAsset))
            {
                DifficultySettings settings = ScriptableObject.CreateInstance<DifficultySettings>();
                AssetDatabase.CreateAsset(settings, DifficultyAsset);
                Debug.Log("[ProjectTools] Recurso DifficultySettings creado con valores por defecto.");
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("[ProjectTools] Setup Project completado: carpetas, escena, ajustes y dificultad listos.");
        }

        // ------------------------------------------------------------- test rooms

        [MenuItem("Sobreviviendo a la Carrera/Generate Test Rooms", false, 20)]
        public static void GenerateTestRooms()
        {
            EnsureFolders();

            GameObject root = new GameObject("TestRooms");

            Vector3[] centers =
            {
                Vector3.zero,
                new Vector3(-16f, 0f, 11f),
                new Vector3(16f, 0f, -11f)
            };

            for (int i = 0; i < centers.Length; i++)
            {
                GameObject room = new GameObject($"Room_{i + 1:00}");
                room.transform.SetParent(root.transform, false);
                room.transform.position = centers[i];

                GameObject ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                ring.name = "RadiusMarker";
                ring.transform.SetParent(room.transform, false);
                ring.transform.localScale = new Vector3(25f, 0.02f, 25f);
                Object.DestroyImmediate(ring.GetComponent<Collider>());

                GameObject spawn = new GameObject("SpawnPoint");
                spawn.transform.SetParent(room.transform, false);
                spawn.transform.localPosition = new Vector3(0f, 0f, -2.5f);
            }

            GameObject boss = new GameObject("BossArena");
            boss.transform.SetParent(root.transform, false);
            GameObject bossRing = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            bossRing.name = "RadiusMarker";
            bossRing.transform.SetParent(boss.transform, false);
            bossRing.transform.localScale = new Vector3(32f, 0.02f, 32f);
            Object.DestroyImmediate(bossRing.GetComponent<Collider>());

            GameObject bossSpawn = new GameObject("BossSpawn");
            bossSpawn.transform.SetParent(boss.transform, false);
            bossSpawn.transform.localPosition = new Vector3(0f, 0f, 7.5f);

            // The generated prefab is our own artifact, so replacing it is safe.
            if (File.Exists(TestRoomsPrefab))
                AssetDatabase.DeleteAsset(TestRoomsPrefab);

            PrefabUtility.SaveAsPrefabAsset(root, TestRoomsPrefab);
            Object.DestroyImmediate(root);
            AssetDatabase.SaveAssets();

            Selection.activeObject = AssetDatabase.LoadAssetAtPath<GameObject>(TestRoomsPrefab);
            EditorGUIUtility.PingObject(Selection.activeObject);
            Debug.Log($"[ProjectTools] Salas de prueba generadas en {TestRoomsPrefab}.");
        }

        // ------------------------------------------------------------- sprites

        [MenuItem("Sobreviviendo a la Carrera/Configure Sprites", false, 40)]
        public static void OpenSpriteWindow()
        {
            SpriteImportWindow.ShowWindow();
        }

        // ------------------------------------------------------------- prefabs

        [MenuItem("Sobreviviendo a la Carrera/Create Enemy Prefabs", false, 60)]
        public static void CreateEnemyPrefabs()
        {
            EnsureFolders();

            EnemyDefinition[] definitions = EnemyDefinition.Defaults;
            int created = 0;

            for (int i = 0; i < definitions.Length; i++)
            {
                EnemyDefinition definition = definitions[i];
                string assetPath = $"{EnemyDefinitions}/{definition.archetype}.asset";
                if (!File.Exists(assetPath))
                {
                    EnemyDefinition asset = ScriptableObject.CreateInstance<EnemyDefinition>();
                    CopyEnemy(definition, asset);
                    AssetDatabase.CreateAsset(asset, assetPath);
                    created++;
                }

                string prefabPath = $"{EnemyPrefabs}/Enemy_{definition.archetype}.prefab";
                if (File.Exists(prefabPath))
                    continue;

                GameObject root = new GameObject(definition.displayName);
                EnemyController controller = root.AddComponent<EnemyController>();
                controller.enabled = false;

                GameObject body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                body.name = "VisualPlaceholder";
                body.transform.SetParent(root.transform, false);
                body.transform.localScale = Vector3.one * Mathf.Max(0.5f, definition.bodyScale);
                body.transform.localPosition = new Vector3(0f, definition.bodyScale, 0f);
                Object.DestroyImmediate(body.GetComponent<Collider>());

                PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
                Object.DestroyImmediate(root);
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[ProjectTools] Prefabs de enemigos listos en {EnemyPrefabs} " +
                      $"({created} definiciones nuevas).");
        }

        [MenuItem("Sobreviviendo a la Carrera/Create Boss Prefabs", false, 61)]
        public static void CreateBossPrefabs()
        {
            EnsureFolders();

            int created = 0;
            for (int i = 0; i < ZoneDefinition.All.Length; i++)
            {
                ZoneDefinition zone = ZoneDefinition.All[i];
                string safeName = Sanitize(zone.BossName);
                string prefabPath = $"{BossPrefabs}/Boss_{i + 1:00}_{safeName}.prefab";
                if (File.Exists(prefabPath))
                    continue;

                GameObject root = new GameObject(zone.BossName);
                BossController controller = root.AddComponent<BossController>();
                controller.enabled = false;

                GameObject body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                body.name = "VisualPlaceholder";
                body.transform.SetParent(root.transform, false);
                body.transform.localScale = new Vector3(1.6f, 1.9f, 1.6f);
                body.transform.localPosition = new Vector3(0f, 1.9f, 0f);
                Object.DestroyImmediate(body.GetComponent<Collider>());

                PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
                Object.DestroyImmediate(root);
                created++;
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[ProjectTools] Prefabs de jefes listos en {BossPrefabs} ({created} nuevos).");
        }

        // ------------------------------------------------------------- validation

        [MenuItem("Sobreviviendo a la Carrera/Validate Project", false, 80)]
        public static void ValidateProject()
        {
            List<string> errors = new List<string>();
            List<string> warnings = new List<string>();

            // Scene + build settings.
            if (!File.Exists(DemoSceneBuilder.ScenePath))
                errors.Add($"Falta la escena {DemoSceneBuilder.ScenePath}.");
            else if (!IsSceneInBuildSettings(DemoSceneBuilder.ScenePath))
                warnings.Add("La escena no está en Build Settings; usa Setup Project.");

            // Difficulty override.
            if (!File.Exists(DifficultyAsset))
                warnings.Add("No existe un recurso DifficultySettings; se usará el valor por defecto.");

            // Zones.
            ZoneDefinition[] zones = ZoneDefinition.All;
            if (zones == null || zones.Length != 5)
                errors.Add($"Se esperaban 5 zonas y hay {(zones?.Length ?? 0)}.");

            if (zones != null)
            {
                int finals = 0;
                HashSet<string> bossNames = new HashSet<string>();
                for (int i = 0; i < zones.Length; i++)
                {
                    ZoneDefinition zone = zones[i];
                    if (zone == null)
                    {
                        errors.Add($"La zona {i + 1} es nula.");
                        continue;
                    }

                    if (zone.IsFinal)
                        finals++;

                    if (zone.Abilities == null || zone.Abilities.Length == 0)
                        errors.Add($"{zone.Name} no tiene habilidades de jefe configuradas.");

                    if (!bossNames.Add(zone.BossName))
                        warnings.Add($"Nombre de jefe repetido: {zone.BossName}.");

                    if (zone.BossHealth <= 0f)
                        errors.Add($"{zone.Name} tiene vida de jefe inválida.");
                }

                if (finals != 1)
                    errors.Add($"Debe existir exactamente un jefe final y hay {finals}.");

                List<ZoneDefinition> order = ZoneDefinition.CreateRunOrder();
                if (order.Count != zones.Length || !order[order.Count - 1].IsFinal)
                    errors.Add("El orden de carrera no deja el anfiteatro al final.");
            }

            // Enemy archetypes.
            EnemyDefinition[] enemies = EnemyDefinition.Defaults;
            HashSet<EnemyArchetype> archetypes = new HashSet<EnemyArchetype>();
            for (int i = 0; i < enemies.Length; i++)
            {
                if (!archetypes.Add(enemies[i].archetype))
                    errors.Add($"Arquetipo de enemigo duplicado: {enemies[i].archetype}.");
                if (enemies[i].baseHealth <= 0f)
                    errors.Add($"El enemigo {enemies[i].displayName} no tiene vida válida.");
            }

            for (int i = 0; i < TemporaryUpgradeCatalog.All.Count; i++)
            {
                TemporaryUpgrade upgrade = TemporaryUpgradeCatalog.All[i];
                if (upgrade == null || string.IsNullOrWhiteSpace(upgrade.Name))
                    errors.Add($"La mejora temporal {i + 1} no tiene nombre.");
            }

            // Save directory.
            try
            {
                Directory.CreateDirectory(Application.persistentDataPath);
            }
            catch (System.Exception error)
            {
                errors.Add("No se puede escribir en persistentDataPath: " + error.Message);
            }

            // Report.
            for (int i = 0; i < warnings.Count; i++)
                Debug.LogWarning("[ProjectTools] Aviso: " + warnings[i]);

            if (errors.Count == 0)
            {
                Debug.Log($"[ProjectTools] Validación correcta: 5 zonas, " +
                          $"{enemies.Length} enemigos, " +
                          $"{TemporaryUpgradeCatalog.All.Count} mejoras temporales, " +
                          $"{MetaProgress.UpgradeCount} mejoras permanentes.");
            }
            else
            {
                for (int i = 0; i < errors.Count; i++)
                    Debug.LogError("[ProjectTools] Error: " + errors[i]);
            }

            if (!Application.isBatchMode)
            {
                string message = errors.Count == 0
                    ? $"Proyecto válido.\n\nAvisos: {warnings.Count}"
                    : $"Se encontraron {errors.Count} error(es).\n\nRevisa la consola.";
                EditorUtility.DisplayDialog("Sobreviviendo a la Carrera", message, "Aceptar");
            }
        }

        // ------------------------------------------------------------- helpers

        private static void EnsureFolders()
        {
            string[] folders =
            {
                "Assets/Scenes",
                PrefabsRoot,
                EnemyPrefabs,
                BossPrefabs,
                EnemyDefinitions,
                Root + "/Resources"
            };

            for (int i = 0; i < folders.Length; i++)
            {
                if (!Directory.Exists(folders[i]))
                    Directory.CreateDirectory(folders[i]);
            }

            AssetDatabase.Refresh();
        }

        private static void EnsureSceneInBuildSettings(string path)
        {
            if (IsSceneInBuildSettings(path))
                return;

            EditorBuildSettingsScene[] existing = EditorBuildSettings.scenes;
            EditorBuildSettingsScene[] scenes = new EditorBuildSettingsScene[existing.Length + 1];
            scenes[0] = new EditorBuildSettingsScene(path, true);
            for (int i = 0; i < existing.Length; i++)
                scenes[i + 1] = existing[i];
            EditorBuildSettings.scenes = scenes;
        }

        private static bool IsSceneInBuildSettings(string path)
        {
            EditorBuildSettingsScene[] scenes = EditorBuildSettings.scenes;
            for (int i = 0; i < scenes.Length; i++)
            {
                if (scenes[i].path == path)
                    return true;
            }

            return false;
        }

        private static void CopyEnemy(EnemyDefinition source, EnemyDefinition target)
        {
            target.archetype = source.archetype;
            target.displayName = source.displayName;
            target.baseHealth = source.baseHealth;
            target.baseDamage = source.baseDamage;
            target.moveSpeed = source.moveSpeed;
            target.turnSpeed = source.turnSpeed;
            target.attackCooldown = source.attackCooldown;
            target.attackRange = source.attackRange;
            target.preferredDistance = source.preferredDistance;
            target.ranged = source.ranged;
            target.heavy = source.heavy;
            target.tank = source.tank;
            target.erratic = source.erratic;
            target.projectileCount = source.projectileCount;
            target.projectileSpeed = source.projectileSpeed;
            target.projectileDamageScale = source.projectileDamageScale;
            target.bodyScale = source.bodyScale;
            target.accentHex = source.accentHex;
            target.coreHex = source.coreHex;
            target.coinReward = source.coinReward;
            target.name = source.archetype.ToString();
        }

        private static string Sanitize(string value)
        {
            if (string.IsNullOrEmpty(value))
                return "Boss";

            char[] buffer = value.ToCharArray();
            for (int i = 0; i < buffer.Length; i++)
            {
                char c = buffer[i];
                bool valid = char.IsLetterOrDigit(c) || c == '_' || c == '-';
                if (!valid)
                    buffer[i] = '_';
            }

            return new string(buffer);
        }
    }

    /// <summary>
    /// Small import window for pixel-art spritesheets. It supports variable
    /// grids because columns/rows are configured per folder and applied to every
    /// texture found there, without touching other importers.
    /// </summary>
    public class SpriteImportWindow : EditorWindow
    {
        private const string PrefFolder = "SAC.SpriteImport.Folder";
        private const string PrefColumns = "SAC.SpriteImport.Columns";
        private const string PrefRows = "SAC.SpriteImport.Rows";
        private const string PrefPivotX = "SAC.SpriteImport.PivotX";
        private const string PrefPivotY = "SAC.SpriteImport.PivotY";
        private const string PrefPpu = "SAC.SpriteImport.Ppu";
        private const string PrefSlice = "SAC.SpriteImport.Slice";

        private string folder = "Assets/Art";
        private int columns = 4;
        private int rows = 4;
        private Vector2 pivot = new Vector2(0.5f, 0f);
        private float pixelsPerUnit = 32f;
        private bool sliceGrid = true;

        public static void ShowWindow()
        {
            SpriteImportWindow window = GetWindow<SpriteImportWindow>(true, "Configurar sprites");
            window.minSize = new Vector2(420f, 300f);
            window.Load();
            window.Show();
        }

        private void OnEnable()
        {
            Load();
        }

        private void Load()
        {
            folder = EditorPrefs.GetString(PrefFolder, folder);
            columns = Mathf.Max(1, EditorPrefs.GetInt(PrefColumns, columns));
            rows = Mathf.Max(1, EditorPrefs.GetInt(PrefRows, rows));
            pivot = new Vector2(
                EditorPrefs.GetFloat(PrefPivotX, pivot.x),
                EditorPrefs.GetFloat(PrefPivotY, pivot.y));
            pixelsPerUnit = Mathf.Max(1f, EditorPrefs.GetFloat(PrefPpu, pixelsPerUnit));
            sliceGrid = EditorPrefs.GetBool(PrefSlice, sliceGrid);
        }

        private void Save()
        {
            EditorPrefs.SetString(PrefFolder, folder);
            EditorPrefs.SetInt(PrefColumns, columns);
            EditorPrefs.SetInt(PrefRows, rows);
            EditorPrefs.SetFloat(PrefPivotX, pivot.x);
            EditorPrefs.SetFloat(PrefPivotY, pivot.y);
            EditorPrefs.SetFloat(PrefPpu, pixelsPerUnit);
            EditorPrefs.SetBool(PrefSlice, sliceGrid);
        }

        private void OnGUI()
        {
            EditorGUILayout.LabelField("Importación de sprites pixel-art", EditorStyles.boldLabel);
            EditorGUILayout.Space();

            EditorGUILayout.BeginHorizontal();
            folder = EditorGUILayout.TextField("Carpeta", folder);
            if (GUILayout.Button("Elegir", GUILayout.Width(70f)))
            {
                string selected = EditorUtility.OpenFolderPanel("Carpeta de sprites", folder, "");
                if (!string.IsNullOrEmpty(selected))
                {
                    if (selected.StartsWith(Application.dataPath))
                        folder = "Assets" + selected.Substring(Application.dataPath.Length);
                    else
                        EditorUtility.DisplayDialog("Ruta no válida",
                            "Selecciona una carpeta dentro de Assets.", "Aceptar");
                }
            }
            EditorGUILayout.EndHorizontal();

            sliceGrid = EditorGUILayout.Toggle("Cortar en cuadrícula", sliceGrid);
            using (new EditorGUI.DisabledScope(!sliceGrid))
            {
                columns = Mathf.Max(1, EditorGUILayout.IntField("Columnas", columns));
                rows = Mathf.Max(1, EditorGUILayout.IntField("Filas", rows));
            }

            pivot = EditorGUILayout.Vector2Field("Pivote (0-1)", pivot);
            pivot.x = Mathf.Clamp01(pivot.x);
            pivot.y = Mathf.Clamp01(pivot.y);
            pixelsPerUnit = Mathf.Max(1f, EditorGUILayout.FloatField("Píxeles por unidad", pixelsPerUnit));

            EditorGUILayout.Space();
            EditorGUILayout.HelpBox(
                "Se aplicarán filtro Point, sin compresión, sin mipmaps y mesh FullRect. " +
                "Solo se modifican las texturas de la carpeta elegida.",
                MessageType.Info);

            using (new EditorGUI.DisabledScope(!Directory.Exists(folder)))
            {
                if (GUILayout.Button("Aplicar a la carpeta"))
                    Apply();
            }
        }

        private void Apply()
        {
            Save();

            string[] files = Directory.GetFiles(folder, "*.*", SearchOption.AllDirectories);
            int applied = 0;

            for (int i = 0; i < files.Length; i++)
            {
                string file = files[i].Replace('\\', '/');
                if (!IsTexture(file))
                    continue;

                TextureImporter importer = AssetImporter.GetAtPath(file) as TextureImporter;
                if (importer == null)
                    continue;

                ApplySettings(importer, file, sliceGrid, columns, rows, pivot, pixelsPerUnit);
                applied++;
            }

            AssetDatabase.Refresh();
            Debug.Log($"[ProjectTools] Sprites configurados en '{folder}': {applied} textura(s).");
        }

        private static bool IsTexture(string path)
        {
            string extension = Path.GetExtension(path).ToLowerInvariant();
            return extension == ".png" || extension == ".jpg" || extension == ".jpeg" ||
                   extension == ".tga" || extension == ".psd";
        }

        private static void ApplySettings(TextureImporter importer, string path, bool slice,
            int columns, int rows, Vector2 pivot, float pixelsPerUnit)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = slice ? SpriteImportMode.Multiple : SpriteImportMode.Single;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.spritePixelsPerUnit = pixelsPerUnit;
            importer.maxTextureSize = 8192;

            // spriteMeshType only exists on TextureImporterSettings, not on
            // TextureImporter itself. Reading first preserves the values set above.
            TextureImporterSettings settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            importer.SetTextureSettings(settings);

            if (slice)
            {
                Texture2D texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                if (texture != null)
                {
                    int cellWidth = Mathf.Max(1, texture.width / Mathf.Max(1, columns));
                    int cellHeight = Mathf.Max(1, texture.height / Mathf.Max(1, rows));
                    string baseName = Path.GetFileNameWithoutExtension(path);

                    List<SpriteMetaData> meta = new List<SpriteMetaData>();
                    for (int row = 0; row < rows; row++)
                    {
                        for (int column = 0; column < columns; column++)
                        {
                            SpriteMetaData sprite = new SpriteMetaData
                            {
                                name = $"{baseName}_{row}_{column}",
                                rect = new Rect(column * cellWidth,
                                    (rows - 1 - row) * cellHeight, cellWidth, cellHeight),
                                alignment = (int)SpriteAlignment.Custom,
                                pivot = pivot
                            };
                            meta.Add(sprite);
                        }
                    }

                    importer.spritesheet = meta.ToArray();
                }
            }

            importer.SaveAndReimport();
        }
    }
}
