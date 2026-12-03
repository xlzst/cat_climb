using System;
using System.Collections.Generic;
using UnityEngine;

namespace MyProject
{
    public enum ControlScheme
    {
        VirtualJoystick = 0,
        TouchDrag = 1,
        Tilt = 2
    }

    /// <summary>
    /// Consolidated JSON save manager (CatClimb_Save_v1) with automatic migration from legacy PlayerPrefs keys
    /// and zero-GC dirty-flag batching so disk writes only occur at safe boundaries (pause, game over, app background).
    /// </summary>
    public static class SaveData
    {
        public const string SAVE_PREF_KEY = "CatClimb_Save_v1";
        public const int MAX_PERSONAL_RECORDS = 12;

        [Serializable]
        public class PersonalRunRecord
        {
            public string runId;
            public string playerName;
            public int meters;
            public int fishCollected;
            public int maxCombo;
            public int wallKicks;
            public int miceDefeated;
            public string skinId;
            public string dateStr;

            public PersonalRunRecord() { }

            public PersonalRunRecord(
                int metersVal,
                int fishVal,
                int comboVal,
                string skin,
                string date,
                string climberName = "YOU",
                string id = "",
                int kicksVal = 0,
                int miceVal = 0)
            {
                runId = string.IsNullOrEmpty(id) ? Guid.NewGuid().ToString("N") : id;
                playerName = string.IsNullOrWhiteSpace(climberName) ? "YOU" : climberName;
                meters = metersVal;
                fishCollected = fishVal;
                maxCombo = comboVal;
                wallKicks = kicksVal;
                miceDefeated = miceVal;
                skinId = string.IsNullOrEmpty(skin) ? "orange" : skin;
                dateStr = string.IsNullOrEmpty(date) ? DateTime.Now.ToString("MM/dd HH:mm") : date;
            }
        }

        [Serializable]
        public class SaveModel
        {
            public int version = 1;
            public string playerName = "YOU";
            public bool isGoogleSignedIn = false;
            public string googleUserId = "";
            public string googleDisplayName = "";
            public int bestMeters = 0;
            public int totalCoins = 0;
            public int totalRuns = 0;
            public int lifetimeDefeatedEnemies = 0;
            public int lifetimeWallKicks = 0;
            public string selectedSkin = "orange";
            public List<string> unlockedSkins = new List<string> { "orange" };
            public string selectedHat = "none";
            public List<string> unlockedHats = new List<string> { "none" };
            public string selectedTrail = "none";
            public List<string> unlockedTrails = new List<string> { "none" };
            public string selectedSky = "night";
            public List<string> unlockedSkies = new List<string> { "night" };

            // Personal Offline Leaderboard (Top 12 runs)
            public List<PersonalRunRecord> personalBestRuns = new List<PersonalRunRecord>();

            // Daily Missions tracking (resets at local midnight yyyyMMdd)
            public string dailyMissionDate = "";
            public int dailyBestMeters = 0;
            public int dailyFishCollected = 0;
            public int dailyMaxFishSingleRun = 0;
            public int dailyWallKicks = 0;
            public int dailyMiceDefeated = 0;
            public int dailyMaxCombo = 0;
            public int dailyRunsPlayed = 0;
            public List<string> claimedDailyMissionIds = new List<string>();

            // Daily Login Streak (7-day cycle)
            public string lastLoginRewardDate = "";
            public int loginStreakDay = 0; // 0 = not claimed yet, 1..7 = last claimed day

            // Active control mode (0 = VirtualJoystick, 1 = TouchDrag, 2 = Tilt)
            public int controlScheme = 0;

            // Selected UI language ("en", "ko", or "" for first-launch system auto-detect)
            public string languageCode = "";

            // Permanent Fish Coin Upgrades (Lv.0 = Base, Lv.1..5 = Upgraded)
            public int magnetUpgradeLevel = 0;
            public int shieldUpgradeLevel = 0;
            public int goldenFishUpgradeLevel = 0;
            public int feverUpgradeLevel = 0;
        }

        public const string LANGUAGE_PREF_KEY = "CatClimb_Language";

        public static string GetLanguageCode()
        {
            EnsureLoaded();
            if (data != null && !string.IsNullOrWhiteSpace(data.languageCode))
            {
                return data.languageCode.Trim().ToLowerInvariant();
            }
            string pref = PlayerPrefs.GetString(LANGUAGE_PREF_KEY, "");
            return string.IsNullOrWhiteSpace(pref) ? "" : pref.Trim().ToLowerInvariant();
        }

        public static void SetLanguageCode(string code)
        {
            EnsureLoaded();
            string normalized = string.IsNullOrWhiteSpace(code) ? "" : code.Trim().ToLowerInvariant();
            if (data != null)
            {
                data.languageCode = normalized;
            }
            PlayerPrefs.SetString(LANGUAGE_PREF_KEY, normalized);
            MarkDirty();
            Flush();
        }

        public static ControlScheme GetControlScheme()
        {
            EnsureLoaded();
            int raw = data != null ? data.controlScheme : 0;
            if (raw < 0 || raw > 2) raw = 0;
            return (ControlScheme)raw;
        }

        public static void SetControlScheme(ControlScheme scheme)
        {
            EnsureLoaded();
            if (data != null)
            {
                data.controlScheme = Mathf.Clamp((int)scheme, 0, 2);
            }
            PlayerPrefs.SetInt("CatClimb_TiltEnabled", scheme == ControlScheme.Tilt ? 1 : 0);
            MarkDirty();
            Flush();
        }

        private static SaveModel data;
        private static bool isDirty = false;
        private static PersonalRunRecord activeSessionRunRecord = null;

        public static SaveModel Current
        {
            get
            {
                EnsureLoaded();
                return data;
            }
        }

        public static void EnsureLoaded()
        {
            if (data != null) return;

            string rawJson = PlayerPrefs.GetString(SAVE_PREF_KEY, "");
            if (!string.IsNullOrEmpty(rawJson))
            {
                try
                {
                    data = JsonUtility.FromJson<SaveModel>(rawJson);
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"[SaveData] Failed to parse JSON save, migrating from PlayerPrefs: {ex.Message}");
                    data = null;
                }
            }

            if (data == null)
            {
                data = MigrateFromLegacyPrefs();
                EnsurePersonalRecordsSeeded();
                MarkDirty();
                Flush();
            }
            else
            {
                // Keep synced with any direct PlayerPrefs writes
                SyncFromLegacyPrefsIfHigher();
                EnsurePersonalRecordsSeeded();
            }

            CheckDailyReset();
        }

        public static void Reload()
        {
            data = null;
            isDirty = false;
            activeSessionRunRecord = null;
            EnsureLoaded();
        }

        public static void EnsurePersonalRecordsSeeded()
        {
            if (data == null) return;
            if (string.IsNullOrWhiteSpace(data.playerName))
            {
                data.playerName = "YOU";
            }
            if (data.personalBestRuns == null)
            {
                data.personalBestRuns = new List<PersonalRunRecord>();
            }

            // Remove any invalid 0m entries and backfill missing playerName or runId on legacy records
            for (int i = data.personalBestRuns.Count - 1; i >= 0; i--)
            {
                if (data.personalBestRuns[i] == null || data.personalBestRuns[i].meters <= 0)
                {
                    data.personalBestRuns.RemoveAt(i);
                    isDirty = true;
                }
                else
                {
                    if (string.IsNullOrWhiteSpace(data.personalBestRuns[i].playerName))
                    {
                        data.personalBestRuns[i].playerName = data.playerName;
                        isDirty = true;
                    }
                    if (string.IsNullOrEmpty(data.personalBestRuns[i].runId))
                    {
                        data.personalBestRuns[i].runId = Guid.NewGuid().ToString("N");
                        isDirty = true;
                    }
                }
            }

            if (data.personalBestRuns.Count == 0 && data.bestMeters > 0)
            {
                data.personalBestRuns.Add(new PersonalRunRecord(
                    data.bestMeters,
                    0,
                    0,
                    data.selectedSkin,
                    "ALL-TIME BEST",
                    data.playerName,
                    "seed_best"));
                isDirty = true;
            }
        }

        private static SaveModel MigrateFromLegacyPrefs()
        {
            SaveModel model = new SaveModel();

            int legacyHighScore = PlayerPrefs.GetInt(GameManager.HIGH_SCORE_KEY, 0);
            int migratedMeters = legacyHighScore > 0 ? Mathf.Max(1, legacyHighScore / 10) : 0;
            model.bestMeters = Mathf.Max(PlayerPrefs.GetInt(GameManager.BEST_METERS_KEY, 0), migratedMeters);
            model.totalCoins = PlayerPrefs.GetInt(GameManager.COINS_KEY, 0);
            model.totalRuns = PlayerPrefs.GetInt("CatClimb_TotalRuns", 0);
            model.lifetimeDefeatedEnemies = PlayerPrefs.GetInt("CatClimb_DefeatedEnemies", 0);
            model.selectedSkin = PlayerPrefs.GetString("CatClimb_SelectedSkin", "orange");
            model.selectedHat = PlayerPrefs.GetString("CatClimb_SelectedHat", "none");
            model.selectedTrail = PlayerPrefs.GetString("CatClimb_SelectedTrail", "none");
            model.selectedSky = PlayerPrefs.GetString("CatClimb_SelectedSky", "night");

            string[] skinIds = { "orange", "pink", "ninja", "gold", "cyan" };
            for (int i = 0; i < skinIds.Length; i++)
            {
                string id = skinIds[i];
                if (id == "orange" || PlayerPrefs.GetInt("CatClimb_SkinUnlocked_" + id, 0) == 1)
                {
                    if (!model.unlockedSkins.Contains(id))
                    {
                        model.unlockedSkins.Add(id);
                    }
                }
            }

            string[] hatIds = { "none", "party", "ninja_band", "crown", "astro" };
            for (int i = 0; i < hatIds.Length; i++)
            {
                string id = hatIds[i];
                if (id == "none" || PlayerPrefs.GetInt("CatClimb_HatUnlocked_" + id, 0) == 1)
                {
                    if (!model.unlockedHats.Contains(id))
                    {
                        model.unlockedHats.Add(id);
                    }
                }
            }

            string[] trailIds = { "none", "sakura", "starlight", "cyber" };
            for (int i = 0; i < trailIds.Length; i++)
            {
                string id = trailIds[i];
                if (id == "none" || PlayerPrefs.GetInt("CatClimb_TrailUnlocked_" + id, 0) == 1)
                {
                    if (!model.unlockedTrails.Contains(id))
                    {
                        model.unlockedTrails.Add(id);
                    }
                }
            }

            string[] skyIds = { "night", "day" };
            for (int i = 0; i < skyIds.Length; i++)
            {
                string id = skyIds[i];
                if (id == "night" || PlayerPrefs.GetInt("CatClimb_SkyUnlocked_" + id, 0) == 1)
                {
                    if (!model.unlockedSkies.Contains(id))
                    {
                        model.unlockedSkies.Add(id);
                    }
                }
            }

            model.dailyMissionDate = GetTodayDateKey();
            return model;
        }

        private static void SyncFromLegacyPrefsIfHigher()
        {
            int prefsBest = PlayerPrefs.GetInt(GameManager.BEST_METERS_KEY, 0);
            if (prefsBest > data.bestMeters)
            {
                data.bestMeters = prefsBest;
                isDirty = true;
            }

            int prefsCoins = PlayerPrefs.GetInt(GameManager.COINS_KEY, -1);
            if (prefsCoins >= 0 && prefsCoins != data.totalCoins)
            {
                data.totalCoins = prefsCoins;
                isDirty = true;
            }
        }

        public static string GetTodayDateKey()
        {
            return DateTime.Now.ToString("yyyyMMdd");
        }

        /// <summary>
        /// Checks if local midnight has passed since the last daily mission reset.
        /// If so, resets daily counters and claimed daily mission IDs for the new day.
        /// </summary>
        public static bool CheckDailyReset()
        {
            if (data == null) EnsureLoaded();

            string today = GetTodayDateKey();
            if (data.dailyMissionDate != today)
            {
                data.dailyMissionDate = today;
                data.dailyBestMeters = 0;
                data.dailyFishCollected = 0;
                data.dailyMaxFishSingleRun = 0;
                data.dailyWallKicks = 0;
                data.dailyMiceDefeated = 0;
                data.dailyMaxCombo = 0;
                data.dailyRunsPlayed = 0;
                data.claimedDailyMissionIds.Clear();
                isDirty = true;
                return true;
            }
            return false;
        }

        public static void RecordRunCompleted(GameManager.RunStats runStats, int runMeters)
        {
            RecordOrUpdateRun(Guid.NewGuid().ToString("N"), runStats, runMeters);
        }

        /// <summary>
        /// Records a run on initial death, or updates that exact run record in-place if the player revived and died a second time.
        /// </summary>
        public static void RecordOrUpdateRun(string runId, GameManager.RunStats runStats, int runMeters, string customNickname = null)
        {
            EnsureLoaded();
            CheckDailyReset();

            if (string.IsNullOrEmpty(runId))
            {
                runId = Guid.NewGuid().ToString("N");
            }

            if (data.personalBestRuns == null)
            {
                data.personalBestRuns = new List<PersonalRunRecord>();
            }

            // Find if this runId was already recorded on first death (before Revive)
            PersonalRunRecord existingRec = null;
            for (int i = 0; i < data.personalBestRuns.Count; i++)
            {
                if (data.personalBestRuns[i] != null && data.personalBestRuns[i].runId == runId)
                {
                    existingRec = data.personalBestRuns[i];
                    break;
                }
            }
            if (existingRec == null && activeSessionRunRecord != null && activeSessionRunRecord.runId == runId)
            {
                existingRec = activeSessionRunRecord;
            }

            bool isUpdateAfterRevive = (existingRec != null);

            if (!isUpdateAfterRevive)
            {
                data.dailyRunsPlayed++;
                data.dailyFishCollected += runStats.sessionCoins;
                data.dailyWallKicks += runStats.wallKicks;
                data.lifetimeWallKicks += runStats.wallKicks;
                data.dailyMiceDefeated += runStats.miceDefeated;
            }
            else
            {
                int deltaFish = Mathf.Max(0, runStats.sessionCoins - existingRec.fishCollected);
                int deltaKicks = Mathf.Max(0, runStats.wallKicks - existingRec.wallKicks);
                int deltaMice = Mathf.Max(0, runStats.miceDefeated - existingRec.miceDefeated);

                data.dailyFishCollected += deltaFish;
                data.dailyWallKicks += deltaKicks;
                data.lifetimeWallKicks += deltaKicks;
                data.dailyMiceDefeated += deltaMice;
            }

            if (runMeters > data.dailyBestMeters)
            {
                data.dailyBestMeters = runMeters;
            }
            if (runStats.sessionCoins > data.dailyMaxFishSingleRun)
            {
                data.dailyMaxFishSingleRun = runStats.sessionCoins;
            }
            if (runStats.maxCombo > data.dailyMaxCombo)
            {
                data.dailyMaxCombo = runStats.maxCombo;
            }

            if (runMeters > data.bestMeters)
            {
                data.bestMeters = runMeters;
            }
            data.totalCoins = GameManager.Instance != null ? GameManager.Instance.TotalCoins : data.totalCoins;
            data.totalRuns = PlayerPrefs.GetInt("CatClimb_TotalRuns", data.totalRuns);
            data.lifetimeDefeatedEnemies = PlayerPrefs.GetInt("CatClimb_DefeatedEnemies", data.lifetimeDefeatedEnemies);

            string equippedSkin = !string.IsNullOrEmpty(data.selectedSkin)
                ? data.selectedSkin
                : PlayerPrefs.GetString("CatClimb_SelectedSkin", "orange");
            string climberName = !string.IsNullOrWhiteSpace(customNickname)
                ? customNickname.Trim()
                : (!string.IsNullOrWhiteSpace(data.playerName) ? data.playerName : "YOU");

            if (existingRec != null)
            {
                // Update existing record in-place with newer post-revive stats
                existingRec.meters = Mathf.Max(existingRec.meters, runMeters);
                existingRec.fishCollected = Mathf.Max(existingRec.fishCollected, runStats.sessionCoins);
                existingRec.maxCombo = Mathf.Max(existingRec.maxCombo, runStats.maxCombo);
                existingRec.wallKicks = Mathf.Max(existingRec.wallKicks, runStats.wallKicks);
                existingRec.miceDefeated = Mathf.Max(existingRec.miceDefeated, runStats.miceDefeated);
                existingRec.skinId = equippedSkin;
                existingRec.dateStr = DateTime.Now.ToString("MM/dd HH:mm");
                if (!string.IsNullOrWhiteSpace(customNickname))
                {
                    existingRec.playerName = climberName;
                }

                if (existingRec.meters > 0 && !data.personalBestRuns.Contains(existingRec))
                {
                    data.personalBestRuns.Add(existingRec);
                }
            }
            else
            {
                PersonalRunRecord newRec = new PersonalRunRecord(
                    runMeters,
                    runStats.sessionCoins,
                    runStats.maxCombo,
                    equippedSkin,
                    DateTime.Now.ToString("MM/dd HH:mm"),
                    climberName,
                    runId,
                    runStats.wallKicks,
                    runStats.miceDefeated);

                activeSessionRunRecord = newRec;
                if (runMeters > 0)
                {
                    data.personalBestRuns.Add(newRec);
                }
            }

            SortAndTrimPersonalRecords();
            MarkDirty();
        }

        /// <summary>
        /// Updates the nickname of a specific run record (identified by runId) without overwriting previous runs' nicknames.
        /// Also updates data.playerName as the default pre-fill for the next run.
        /// </summary>
        public static void UpdateRunNickname(string runId, string newNickname)
        {
            EnsureLoaded();
            string sanitized = string.IsNullOrWhiteSpace(newNickname) ? "YOU" : newNickname.Trim();
            if (sanitized.Length > 14)
            {
                sanitized = sanitized.Substring(0, 14);
            }

            data.playerName = sanitized;

            if (!string.IsNullOrEmpty(runId))
            {
                if (data.personalBestRuns != null)
                {
                    for (int i = 0; i < data.personalBestRuns.Count; i++)
                    {
                        if (data.personalBestRuns[i] != null && data.personalBestRuns[i].runId == runId)
                        {
                            data.personalBestRuns[i].playerName = sanitized;
                            break;
                        }
                    }
                }
                if (activeSessionRunRecord != null && activeSessionRunRecord.runId == runId)
                {
                    activeSessionRunRecord.playerName = sanitized;
                }
            }

            MarkDirty();
            Flush();
        }

        private static void SortAndTrimPersonalRecords()
        {
            if (data == null || data.personalBestRuns == null) return;

            for (int i = data.personalBestRuns.Count - 1; i >= 0; i--)
            {
                if (data.personalBestRuns[i] == null || data.personalBestRuns[i].meters <= 0)
                {
                    data.personalBestRuns.RemoveAt(i);
                }
            }

            data.personalBestRuns.Sort((a, b) =>
            {
                int cmp = b.meters.CompareTo(a.meters);
                return cmp != 0 ? cmp : b.fishCollected.CompareTo(a.fishCollected);
            });

            while (data.personalBestRuns.Count > MAX_PERSONAL_RECORDS)
            {
                data.personalBestRuns.RemoveAt(data.personalBestRuns.Count - 1);
            }
        }

        public static bool IsDailyMissionClaimed(string missionId)
        {
            EnsureLoaded();
            CheckDailyReset();
            return data.claimedDailyMissionIds.Contains(missionId);
        }

        public static void MarkDailyMissionClaimed(string missionId)
        {
            EnsureLoaded();
            CheckDailyReset();
            if (!data.claimedDailyMissionIds.Contains(missionId))
            {
                data.claimedDailyMissionIds.Add(missionId);
                MarkDirty();
                Flush();
            }
        }

        public static void MarkDirty()
        {
            isDirty = true;
        }

        public static void Flush()
        {
            if (data == null) return;

            if (isDirty)
            {
                if (GameManager.Instance != null)
                {
                    data.bestMeters = Mathf.Max(data.bestMeters, GameManager.Instance.BestMeters);
                    data.totalCoins = GameManager.Instance.TotalCoins;
                }

                string json = JsonUtility.ToJson(data);
                PlayerPrefs.SetString(SAVE_PREF_KEY, json);
                isDirty = false;
            }

            PlayerPrefs.Save();
        }
    }

    public enum UpgradeType
    {
        Magnet = 0,
        Shield = 1,
        GoldenFish = 2,
        Fever = 3
    }

    public sealed class UpgradeDefinition
    {
        public UpgradeType type;
        public string id;
        public string displayName;
        public string shortName;
        public string description;
        public string statLabel;
        public float baseValue;
        public float stepPerLevel;
        public bool isPercent;
        public int[] costs;
        public Color accentColor;
    }

    /// <summary>
    /// Central catalog and purchase API for Permanent Fish Coin Upgrades (Lv.0 base through Lv.5 MAX).
    /// </summary>
    public static class PermanentUpgrades
    {
        public const int MAX_LEVEL = 5;

        public const float BASE_MAGNET_DURATION = 8.0f;
        public const float MAGNET_STEP_SECONDS = 1.5f;

        public const float BASE_SHIELD_DURATION = 8.0f;
        public const float SHIELD_STEP_SECONDS = 1.5f;

        public const float BASE_GOLDEN_FISH_CHANCE = 0.35f;
        public const float GOLDEN_FISH_STEP_CHANCE = 0.08f;

        public const float BASE_FEVER_DURATION = 5.0f;
        public const float FEVER_STEP_SECONDS = 0.8f;

        public static event Action<UpgradeType, int> OnUpgradePurchased;

        public static readonly UpgradeDefinition[] All = new UpgradeDefinition[]
        {
            new UpgradeDefinition
            {
                type = UpgradeType.Magnet,
                id = "magnet",
                displayName = "FISH MAGNET",
                shortName = "MAGNET",
                description = "Pulls distant Fish Treats toward your cat for longer after each pickup.",
                statLabel = "DURATION",
                baseValue = BASE_MAGNET_DURATION,
                stepPerLevel = MAGNET_STEP_SECONDS,
                isPercent = false,
                costs = new[] { 40, 80, 140, 220, 340 },
                accentColor = new Color(0.91f, 0.42f, 0.35f, 1f)
            },
            new UpgradeDefinition
            {
                type = UpgradeType.Shield,
                id = "shield",
                displayName = "CATNIP SHIELD",
                shortName = "SHIELD",
                description = "Extends protective Shield bubbles from pickups and pre-run boosters.",
                statLabel = "DURATION",
                baseValue = BASE_SHIELD_DURATION,
                stepPerLevel = SHIELD_STEP_SECONDS,
                isPercent = false,
                costs = new[] { 40, 80, 140, 220, 340 },
                accentColor = new Color(0.33f, 0.78f, 0.61f, 1f)
            },
            new UpgradeDefinition
            {
                type = UpgradeType.GoldenFish,
                id = "golden_fish",
                displayName = "GOLDEN FISH LUCK",
                shortName = "GOLD LUCK",
                description = "Increases 5x Golden Fish spawn rate on risky moving and fragile platforms.",
                statLabel = "SPAWN RATE",
                baseValue = BASE_GOLDEN_FISH_CHANCE,
                stepPerLevel = GOLDEN_FISH_STEP_CHANCE,
                isPercent = true,
                costs = new[] { 50, 100, 175, 275, 420 },
                accentColor = new Color(0.96f, 0.71f, 0.10f, 1f)
            },
            new UpgradeDefinition
            {
                type = UpgradeType.Fever,
                id = "fever",
                displayName = "CATNIP RUSH",
                shortName = "FEVER",
                description = "Extends invincible 2x Fish Fever Mode duration once the gauge fills.",
                statLabel = "DURATION",
                baseValue = BASE_FEVER_DURATION,
                stepPerLevel = FEVER_STEP_SECONDS,
                isPercent = false,
                costs = new[] { 60, 120, 200, 320, 480 },
                accentColor = new Color(0.95f, 0.56f, 0.14f, 1f)
            }
        };

        public static UpgradeDefinition GetDefinition(UpgradeType type)
        {
            for (int i = 0; i < All.Length; i++)
            {
                if (All[i].type == type)
                {
                    return All[i];
                }
            }
            return All[0];
        }

        public static int GetLevel(UpgradeType type)
        {
            var save = SaveData.Current;
            int raw = 0;
            switch (type)
            {
                case UpgradeType.Magnet: raw = save.magnetUpgradeLevel; break;
                case UpgradeType.Shield: raw = save.shieldUpgradeLevel; break;
                case UpgradeType.GoldenFish: raw = save.goldenFishUpgradeLevel; break;
                case UpgradeType.Fever: raw = save.feverUpgradeLevel; break;
            }
            return Mathf.Clamp(raw, 0, MAX_LEVEL);
        }

        private static void SetLevel(UpgradeType type, int level)
        {
            var save = SaveData.Current;
            int clamped = Mathf.Clamp(level, 0, MAX_LEVEL);
            switch (type)
            {
                case UpgradeType.Magnet: save.magnetUpgradeLevel = clamped; break;
                case UpgradeType.Shield: save.shieldUpgradeLevel = clamped; break;
                case UpgradeType.GoldenFish: save.goldenFishUpgradeLevel = clamped; break;
                case UpgradeType.Fever: save.feverUpgradeLevel = clamped; break;
            }
        }

        public static bool IsMaxLevel(UpgradeType type)
        {
            return GetLevel(type) >= MAX_LEVEL;
        }

        public static int GetNextCost(UpgradeType type)
        {
            int level = GetLevel(type);
            if (level >= MAX_LEVEL) return -1;
            UpgradeDefinition def = GetDefinition(type);
            if (def.costs == null || level < 0 || level >= def.costs.Length) return -1;
            return def.costs[level];
        }

        public static float GetValueAtLevel(UpgradeType type, int level)
        {
            UpgradeDefinition def = GetDefinition(type);
            int clamped = Mathf.Clamp(level, 0, MAX_LEVEL);
            float val = def.baseValue + clamped * def.stepPerLevel;
            return def.isPercent ? Mathf.Clamp01(val) : val;
        }

        public static float GetCurrentValue(UpgradeType type)
        {
            return GetValueAtLevel(type, GetLevel(type));
        }

        public static float GetNextValue(UpgradeType type)
        {
            int nextLvl = Mathf.Min(MAX_LEVEL, GetLevel(type) + 1);
            return GetValueAtLevel(type, nextLvl);
        }

        public static string FormatValue(UpgradeType type, int level)
        {
            UpgradeDefinition def = GetDefinition(type);
            float val = GetValueAtLevel(type, level);
            if (def.isPercent)
            {
                return $"{Mathf.RoundToInt(val * 100f)}%";
            }
            string num = val.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture);
            return Loc.Format("unit_sec_str_fmt", num);
        }

        public static string FormatDelta(UpgradeType type)
        {
            UpgradeDefinition def = GetDefinition(type);
            if (def.isPercent)
            {
                return $"+{Mathf.RoundToInt(def.stepPerLevel * 100f)}%";
            }
            string num = def.stepPerLevel.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture);
            return Loc.Format("unit_sec_delta_fmt", num);
        }

        public static float GetMagnetDuration(float baseDuration = BASE_MAGNET_DURATION)
        {
            return Mathf.Max(0.1f, baseDuration + GetLevel(UpgradeType.Magnet) * MAGNET_STEP_SECONDS);
        }

        public static float GetShieldDuration(float baseDuration = BASE_SHIELD_DURATION)
        {
            return Mathf.Max(0.1f, baseDuration + GetLevel(UpgradeType.Shield) * SHIELD_STEP_SECONDS);
        }

        public static float GetPreRunShieldDuration(float baseBoosterDuration = 15.0f)
        {
            return Mathf.Max(0.1f, baseBoosterDuration + GetLevel(UpgradeType.Shield) * SHIELD_STEP_SECONDS);
        }

        public static float GetGoldenFishChance(float baseChance = BASE_GOLDEN_FISH_CHANCE)
        {
            return Mathf.Clamp01(baseChance + GetLevel(UpgradeType.GoldenFish) * GOLDEN_FISH_STEP_CHANCE);
        }

        public static float GetFeverDuration(float baseDuration = BASE_FEVER_DURATION)
        {
            return Mathf.Max(0.1f, baseDuration + GetLevel(UpgradeType.Fever) * FEVER_STEP_SECONDS);
        }

        public static int GetAffordableUpgradeCount(int availableCoins)
        {
            int count = 0;
            for (int i = 0; i < All.Length; i++)
            {
                int cost = GetNextCost(All[i].type);
                if (cost > 0 && availableCoins >= cost)
                {
                    count++;
                }
            }
            return count;
        }

        public static bool CanAffordAnyUpgrade(int availableCoins)
        {
            return GetAffordableUpgradeCount(availableCoins) > 0;
        }

        public static bool TryPurchaseUpgrade(UpgradeType type)
        {
            int currentLevel = GetLevel(type);
            if (currentLevel >= MAX_LEVEL) return false;

            int cost = GetNextCost(type);
            if (cost <= 0) return false;

            if (GameManager.Instance != null)
            {
                if (!GameManager.Instance.TrySpendCoins(cost))
                {
                    return false;
                }
            }
            else
            {
                var save = SaveData.Current;
                if (save.totalCoins < cost)
                {
                    return false;
                }
                save.totalCoins -= cost;
                PlayerPrefs.SetInt(GameManager.COINS_KEY, save.totalCoins);
            }

            int newLevel = Mathf.Min(MAX_LEVEL, currentLevel + 1);
            SetLevel(type, newLevel);
            SaveData.MarkDirty();
            SaveData.Flush();

            OnUpgradePurchased?.Invoke(type, newLevel);
            return true;
        }
    }
}
