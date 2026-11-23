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
}
