using System;
using System.IO;
using UnityEngine;

namespace RogueLiteDemo
{
    /// <summary>
    /// Versioned JSON persistence for the player profile. The file lives in
    /// Application.persistentDataPath, corruption is quarantined, and old
    /// PlayerPrefs progress is imported the first time the new file is created.
    /// </summary>
    public static class SaveManager
    {
        private const string FileName = "sobreviviendo_sac.json";
        private static readonly string[] LegacyIntKeys =
        {
            "SAC.Coins",
            "SAC.Upgrade.Health",
            "SAC.Upgrade.Damage",
            "SAC.Upgrade.Defense",
            "SAC.Upgrade.Speed"
        };

        private static SaveData data;
        private static bool loaded;

        public static string SavePath => Path.Combine(Application.persistentDataPath, FileName);
        public static string BackupPath => SavePath + ".bak";

        public static SaveData Data
        {
            get
            {
                EnsureLoaded();
                return data;
            }
        }

        public static void EnsureLoaded()
        {
            if (loaded)
                return;

            loaded = true;
            data = Read();
            data.Normalize();
        }

        public static void Save()
        {
            EnsureLoaded();
            data.Normalize();
            data.version = SaveData.CurrentVersion;

            try
            {
                string directory = Path.GetDirectoryName(SavePath);
                if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
                    Directory.CreateDirectory(directory);

                string json = JsonUtility.ToJson(data, true);
                string temp = SavePath + ".tmp";
                File.WriteAllText(temp, json);

                if (File.Exists(SavePath))
                {
                    try
                    {
                        File.Copy(SavePath, BackupPath, true);
                    }
                    catch (Exception backupError)
                    {
                        Debug.LogWarning("[SaveManager] Could not write backup: " + backupError.Message);
                    }

                    File.Delete(SavePath);
                }

                File.Move(temp, SavePath);
            }
            catch (Exception error)
            {
                Debug.LogError("[SaveManager] Could not save progress: " + error);
            }
        }

        public static void DeleteSave()
        {
            loaded = true;
            data = new SaveData();
            data.Normalize();

            try
            {
                if (File.Exists(SavePath))
                    File.Delete(SavePath);
                if (File.Exists(BackupPath))
                    File.Delete(BackupPath);
                if (File.Exists(SavePath + ".tmp"))
                    File.Delete(SavePath + ".tmp");
            }
            catch (Exception error)
            {
                Debug.LogWarning("[SaveManager] Could not delete save: " + error.Message);
            }
        }

        /// <summary>Drops the in-memory copy so the next access re-reads the disk.</summary>
        public static void Reload()
        {
            loaded = false;
            data = null;
        }

        private static SaveData Read()
        {
            if (!File.Exists(SavePath))
                return MigrateLegacyProgress();

            try
            {
                string json = File.ReadAllText(SavePath);
                if (string.IsNullOrWhiteSpace(json))
                    throw new InvalidDataException("Save file is empty");

                SaveData parsed = JsonUtility.FromJson<SaveData>(json);
                if (parsed == null)
                    throw new InvalidDataException("Save file could not be parsed");

                if (parsed.version > SaveData.CurrentVersion)
                {
                    Debug.LogWarning($"[SaveManager] Save version {parsed.version} is newer than " +
                                     $"{SaveData.CurrentVersion}; loading what we can.");
                }

                return parsed;
            }
            catch (Exception error)
            {
                Debug.LogError("[SaveManager] Corrupt save detected: " + error.Message);
                QuarantineCorruptFile();
                return new SaveData();
            }
        }

        private static void QuarantineCorruptFile()
        {
            try
            {
                string quarantine = SavePath + ".corrupt";
                if (File.Exists(quarantine))
                    File.Delete(quarantine);

                if (File.Exists(SavePath))
                    File.Move(SavePath, quarantine);
            }
            catch (Exception error)
            {
                Debug.LogWarning("[SaveManager] Could not quarantine corrupt save: " + error.Message);
            }
        }

        private static SaveData MigrateLegacyProgress()
        {
            SaveData migrated = new SaveData();

            int coins = PlayerPrefs.GetInt(LegacyIntKeys[0], 0);
            migrated.coins = Mathf.Max(0, coins);
            migrated.SetUpgradeLevel(0, PlayerPrefs.GetInt(LegacyIntKeys[1], 0));
            migrated.SetUpgradeLevel(1, PlayerPrefs.GetInt(LegacyIntKeys[2], 0));
            migrated.SetUpgradeLevel(2, PlayerPrefs.GetInt(LegacyIntKeys[3], 0));
            migrated.SetUpgradeLevel(3, PlayerPrefs.GetInt(LegacyIntKeys[4], 0));
            migrated.Normalize();

            if (migrated.HasProgress)
            {
                Debug.Log("[SaveManager] Imported legacy PlayerPrefs progress into JSON save.");
                data = migrated;
                Save();
            }

            return migrated;
        }
    }
}
