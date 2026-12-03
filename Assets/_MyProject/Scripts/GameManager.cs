using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using System;
using MyProject.UI;

namespace MyProject
{
    public enum GameState
    {
        MainMenu,
        Playing,
        Paused,
        Revive,
        GameOver
    }

    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        public const string HIGH_SCORE_KEY = "CatClimb_HighScore";
        public const string BEST_METERS_KEY = "CatClimb_BestMeters";
        public const string COINS_KEY = "CatClimb_Coins";

        [System.Serializable]
        public struct RunStats
        {
            public int sessionCoins;
            public int wallKicks;
            public int miceDefeated;
            public int maxCombo;
            public float maxAltitude;
        }

        public static bool AutoStartNextRun = false;

        [Header("Settings")]
        [Tooltip("The buffer below the screen bottom where Game Over is triggered.")]
        [SerializeField] private float offScreenBuffer = 0.8f;

        public GameState CurrentState { get; private set; } = GameState.MainMenu;

        private PlayerController player;
        private Camera mainCamera;
        private bool isGameOver = false;

        private float initialPlayerY = 0f;
        private float highestHeightReached = 0f;
        private int lastAltitudeMilestone = 0;
        private int currentScore = 0; // Current run height in meters
        private int highScore = 0;
        private int bestMeters = 0;
        private int totalCoins = 0;
        private int sessionCoins = 0;
        private bool hasUsedReviveThisRun = false;
        private RunStats currentRunStats;
        private Coroutine hitStopCoroutine;
        private bool isProcessingDefeat = false;
        private Coroutine defeatSequenceCoroutine;

        public bool IsGameOver => isGameOver;
        public int CurrentScore => currentScore;
        public int CurrentMeters => currentScore;
        public int HighScore => highScore;
        public int BestMeters => bestMeters;
        public int TotalCoins => totalCoins;
        public int SessionCoins => sessionCoins;
        public bool HasUsedReviveThisRun => hasUsedReviveThisRun;
        public float CurrentAltitude => highestHeightReached;
        public RunStats CurrentRunStats => currentRunStats;
        private string currentRunId = "";
        public string CurrentRunId => currentRunId;

        public void RecordWallKick() => currentRunStats.wallKicks++;
        public void RecordMouseDefeated() => currentRunStats.miceDefeated++;
        public void ReportCombo(int combo)
        {
            if (combo > currentRunStats.maxCombo)
            {
                currentRunStats.maxCombo = combo;
            }
        }

        public event Action<GameState> OnGameStateChanged;
        public event Action<int> OnScoreChanged;
        public event Action<int> OnHighScoreChanged;
        public event Action<int> OnCoinsChanged;

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
            }
            else
            {
                Destroy(gameObject);
                return;
            }

            SaveData.EnsureLoaded();

            // Target 60 FPS and prevent mobile screen dimming during active sessions
            Application.targetFrameRate = 60;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;

            // Load persistent high score and total coins
            totalCoins = Mathf.Max(PlayerPrefs.GetInt(COINS_KEY, 0), SaveData.Current.totalCoins);

            if (PlayerPrefs.HasKey(BEST_METERS_KEY))
            {
                bestMeters = Mathf.Max(PlayerPrefs.GetInt(BEST_METERS_KEY, 0), SaveData.Current.bestMeters);
                highScore = bestMeters;
            }
            else
            {
                // Legacy migration: if HighScore existed as points (e.g. 10x height), migrate to meters
                int legacyHighScore = PlayerPrefs.GetInt(HIGH_SCORE_KEY, 0);
                bestMeters = legacyHighScore > 0 ? Mathf.Max(1, legacyHighScore / 10) : SaveData.Current.bestMeters;
                PlayerPrefs.SetInt(BEST_METERS_KEY, bestMeters);
                highScore = bestMeters;
            }

            // Self-heal core system managers if missing from scene
            if (DifficultyDirector.Instance == null)
            {
                GameObject diffGo = new GameObject("DifficultyDirector");
                diffGo.AddComponent<DifficultyDirector>();
            }
            if (AudioManager.Instance == null)
            {
                GameObject audioGo = new GameObject("AudioManager");
                audioGo.AddComponent<AudioManager>();
            }
            if (BiomeManager.Instance == null)
            {
                GameObject biomeGo = new GameObject("BiomeManager");
                biomeGo.AddComponent<BiomeManager>();
            }
        }

        private void Start()
        {
            // Find references automatically to ensure scene setup works cleanly
            player = FindFirstObjectByType<PlayerController>();
            mainCamera = Camera.main;

            if (player == null)
            {
                Debug.LogWarning("[GameManager] PlayerController not found in the scene.");
            }
            else
            {
                initialPlayerY = player.transform.position.y;
            }

            if (mainCamera == null)
            {
                Debug.LogWarning("[GameManager] Main Camera not found in the scene.");
            }

            if (BestHeightMarker.Instance == null)
            {
                GameObject markerGo = new GameObject("BestHeightMarker");
                markerGo.AddComponent<BestHeightMarker>();
            }

            if (AutoStartNextRun)
            {
                AutoStartNextRun = false;
                StartGame();
            }
            else
            {
                // Initial state is MainMenu
                SetState(GameState.MainMenu);
            }
        }

        public void SetState(GameState newState)
        {
            CurrentState = newState;

            switch (CurrentState)
            {
                case GameState.MainMenu:
                    Time.timeScale = 1f;
                    isGameOver = false;
                    isProcessingDefeat = false;
                    if (defeatSequenceCoroutine != null) { StopCoroutine(defeatSequenceCoroutine); defeatSequenceCoroutine = null; }
                    if (hitStopCoroutine != null) { StopCoroutine(hitStopCoroutine); hitStopCoroutine = null; }
                    currentScore = 0;
                    highestHeightReached = 0f;
                    lastAltitudeMilestone = 0;
                    sessionCoins = 0;
                    hasUsedReviveThisRun = false;
                    if (player != null)
                    {
                        player.ResetDeathVisualState(makeStatic: false);
                        player.ResetFeverState();
                        player.enabled = true;
                    }
                    FlushSave();
                    break;

                case GameState.Playing:
                    Time.timeScale = 1f;
                    isGameOver = false;
                    if (player != null)
                    {
                        player.enabled = true;
                        if (pendingShieldBooster)
                        {
                            player.ApplyPreRunShieldBooster();
                            pendingShieldBooster = false;
                        }
                        if (pendingSuperSpringBooster)
                        {
                            player.ApplySuperSpringBooster();
                            pendingSuperSpringBooster = false;
                        }
                    }
                    break;

                case GameState.Paused:
                case GameState.Revive:
                    Time.timeScale = 0f;
                    FlushSave();
                    break;

                case GameState.GameOver:
                    Time.timeScale = 1f;
                    isGameOver = true;
                    isProcessingDefeat = false;
                    if (player != null)
                    {
                        player.enabled = false;
                        player.ResetDeathVisualState(makeStatic: true);
                    }
                    FlushSave();
                    break;
            }

            OnGameStateChanged?.Invoke(CurrentState);
        }

        private bool pendingShieldBooster = false;
        private bool pendingSuperSpringBooster = false;

        public bool PendingShieldBooster => pendingShieldBooster;
        public bool PendingSuperSpringBooster => pendingSuperSpringBooster;

        public void StartGameWithBoosters(bool shieldBooster, bool superSpringBooster)
        {
            pendingShieldBooster = shieldBooster;
            pendingSuperSpringBooster = superSpringBooster;
            StartGame();
        }

        public void StartGame()
        {
            int totalRuns = Mathf.Max(PlayerPrefs.GetInt("CatClimb_TotalRuns", 0), SaveData.Current.totalRuns) + 1;
            PlayerPrefs.SetInt("CatClimb_TotalRuns", totalRuns);
            SaveData.Current.totalRuns = totalRuns;
            SaveData.MarkDirty();

            if (defeatSequenceCoroutine != null) { StopCoroutine(defeatSequenceCoroutine); defeatSequenceCoroutine = null; }
            if (hitStopCoroutine != null) { StopCoroutine(hitStopCoroutine); hitStopCoroutine = null; }
            isProcessingDefeat = false;
            if (player != null)
            {
                player.ResetDeathVisualState(makeStatic: false);
                player.ResetFeverState();
                initialPlayerY = player.transform.position.y;
            }
            highestHeightReached = 0f;
            currentScore = 0;
            hasUsedReviveThisRun = false;
            sessionCoins = 0;
            lastAltitudeMilestone = 0;
            currentRunStats = default;
            currentRunId = Guid.NewGuid().ToString("N");
            SetState(GameState.Playing);
        }

        public void AddCoins(int amount)
        {
            if (amount <= 0) return;
            sessionCoins += amount;
            totalCoins += amount;
            currentRunStats.sessionCoins += amount;
            PlayerPrefs.SetInt(COINS_KEY, totalCoins);
            // Batched save: disk write deferred to game over / pause / app exit to eliminate gameplay frame drops
            OnCoinsChanged?.Invoke(totalCoins);
            Debug.Log($"[GameManager] Collected {amount} Fish Coins! Session: {sessionCoins}, Total: {totalCoins}");
        }

        public bool TrySpendCoins(int amount)
        {
            if (totalCoins >= amount)
            {
                totalCoins -= amount;
                PlayerPrefs.SetInt(COINS_KEY, totalCoins);
                PlayerPrefs.Save();
                OnCoinsChanged?.Invoke(totalCoins);
                Debug.Log($"[GameManager] Spent {amount} Fish Coins. Remaining: {totalCoins}");
                return true;
            }
            return false;
        }

        public void PauseGame()
        {
            if (CurrentState == GameState.Playing)
            {
                Debug.Log("[GameManager] Game Paused.");
                SetState(GameState.Paused);
            }
        }

        public void ResumeGame()
        {
            if (CurrentState == GameState.Paused)
            {
                Debug.Log("[GameManager] Game Resumed.");
                SetState(GameState.Playing);
            }
        }

        public void ResumeWithCountdown()
        {
            if (CurrentState != GameState.Paused) return;

            if (player != null && player.Rb != null)
            {
                player.Rb.linearVelocity = Vector2.zero;
            }

            if (UI.UIManager.Instance != null)
            {
                UI.UIManager.Instance.ShowResumeCountdown(() =>
                {
                    ResumeGame();
                    if (player != null)
                    {
                        player.TriggerInvulnerability(1.5f);
                    }
                });
            }
            else
            {
                ResumeGame();
            }
        }

        public void ReturnToMainMenu()
        {
            Debug.Log("[GameManager] Returning to Main Menu...");
            if (UI.UIManager.Instance != null)
            {
                UI.UIManager.Instance.CancelResumeCountdown();
            }
            Time.timeScale = 1f;
            RestartGame();
        }

        private void Update()
        {
            if (Keyboard.current != null && (Keyboard.current.escapeKey.wasPressedThisFrame || Keyboard.current.pKey.wasPressedThisFrame))
            {
                if (CurrentState == GameState.Playing)
                {
                    PauseGame();
                    return;
                }
                else if (CurrentState == GameState.Paused)
                {
                    ResumeWithCountdown();
                    return;
                }
            }

            if (CurrentState == GameState.GameOver)
            {
                HandleRestartInput();
                return;
            }

            if (CurrentState != GameState.Playing)
            {
                return;
            }

            // Update score based on highest Y position reached
            if (player != null)
            {
                float heightDiff = player.transform.position.y - initialPlayerY;
                if (heightDiff > highestHeightReached)
                {
                    highestHeightReached = heightDiff;
                    int newScore = Mathf.Max(0, Mathf.FloorToInt(highestHeightReached)); // 1 unit = 1 meter
                    if (newScore != currentScore)
                    {
                        currentScore = newScore;
                        OnScoreChanged?.Invoke(currentScore);

                        // Altitude Milestone feedback every 25 meters (250 score)
                        int currentMilestone = Mathf.FloorToInt(highestHeightReached / 25f);
                        if (currentMilestone > lastAltitudeMilestone && currentMilestone > 0)
                        {
                            lastAltitudeMilestone = currentMilestone;
                            int meters = currentMilestone * 25;
                            string milestoneText = meters switch
                            {
                                25 => Loc.Get("milestone_25"),
                                50 => Loc.Get("milestone_50"),
                                75 => Loc.Get("milestone_75"),
                                100 => Loc.Get("milestone_100"),
                                150 => Loc.Get("milestone_150"),
                                200 => Loc.Get("milestone_200"),
                                _ => Loc.Format("milestone_other", meters)
                            };
                            UIManager.Instance?.ShowToast(milestoneText, new Color(1f, 0.88f, 0.25f, 1f));
                            CameraFollowTarget.Instance?.AddTrauma(0.18f);
                            AudioManager.Instance?.PlayStreak();
                        }
                    }
                }
            }

            // Check if the player fell below the visible camera screen
            if (player != null && mainCamera != null)
            {
                float cameraBottomY = mainCamera.transform.position.y - mainCamera.orthographicSize;
                if (player.transform.position.y < cameraBottomY - offScreenBuffer)
                {
                    HandlePlayerDefeat(false);
                }
            }
        }

        public void HandlePlayerDefeat(bool isHazard = false)
        {
            if (CurrentState == GameState.GameOver || CurrentState == GameState.Revive || isProcessingDefeat) return;

            isProcessingDefeat = true;
            Debug.Log($"[GameManager] HandlePlayerDefeat called. isHazard: {isHazard}, hasUsedReviveThisRun: {hasUsedReviveThisRun}");

            if (isHazard && gameObject.activeInHierarchy)
            {
                if (hitStopCoroutine != null) StopCoroutine(hitStopCoroutine);
                if (defeatSequenceCoroutine != null) StopCoroutine(defeatSequenceCoroutine);
                defeatSequenceCoroutine = StartCoroutine(HazardDeathSequenceRoutine());
                return;
            }

            if (!isHazard && gameObject.activeInHierarchy)
            {
                if (defeatSequenceCoroutine != null) StopCoroutine(defeatSequenceCoroutine);
                defeatSequenceCoroutine = StartCoroutine(FallDeathSequenceRoutine());
                return;
            }

            ProcessDefeat();
        }

        private System.Collections.IEnumerator HazardDeathSequenceRoutine()
        {
            Time.timeScale = 0.05f;
            yield return new WaitForSecondsRealtime(0.06f);
            Time.timeScale = 1f;

            const float tumbleDuration = 0.42f;
            if (player != null)
            {
                player.PlayDeathTumbleAnimation(tumbleDuration);
            }

            yield return new WaitForSecondsRealtime(tumbleDuration);
            defeatSequenceCoroutine = null;
            ProcessDefeat();
        }

        private System.Collections.IEnumerator FallDeathSequenceRoutine()
        {
            AudioManager.Instance?.PlayFallDeath();
            Haptics.Medium();
            CameraFollowTarget.Instance?.AddTrauma(0.28f);

            if (mainCamera == null) mainCamera = Camera.main;
            float bottomY = (mainCamera != null ? mainCamera.transform.position.y - mainCamera.orthographicSize : (player != null ? player.transform.position.y : 0f)) + 0.45f;
            float x = player != null ? Mathf.Clamp(player.transform.position.x, -2.1f, 2.1f) : 0f;
            Vector3 edgePos = new Vector3(x, bottomY, 0f);

            FXManager.Instance?.EmitFallPuff(edgePos);
            FXManager.Instance?.SpawnFloatingText(edgePos + Vector3.up * 0.35f, "MEOW!", new Color(1f, 0.55f, 0.42f, 1f), 1.35f);

            yield return new WaitForSecondsRealtime(0.28f);
            defeatSequenceCoroutine = null;
            ProcessDefeat();
        }

        private void ProcessDefeat()
        {
            isProcessingDefeat = false;
            if (CurrentState == GameState.GameOver || CurrentState == GameState.Revive) return;

            // Offer 1 Revive / Second Chance per run
            if (!hasUsedReviveThisRun)
            {
                hasUsedReviveThisRun = true;
                // Record the run on first death; if the player revives and dies again, this same record (currentRunId) is updated in-place.
                RecordCurrentRunSnapshot();
                SetState(GameState.Revive);
            }
            else
            {
                ConfirmGameOver();
            }
        }

        public void RevivePlayer()
        {
            Debug.Log("[GameManager] Reviving player into safe zone!");
            if (defeatSequenceCoroutine != null) { StopCoroutine(defeatSequenceCoroutine); defeatSequenceCoroutine = null; }
            if (hitStopCoroutine != null) { StopCoroutine(hitStopCoroutine); hitStopCoroutine = null; }
            isProcessingDefeat = false;
            Time.timeScale = 1f;

            if (player == null)
            {
                player = UnityEngine.Object.FindFirstObjectByType<PlayerController>();
            }

            if (mainCamera == null)
            {
                mainCamera = Camera.main;
            }

            if (player != null)
            {
                float camY = (mainCamera != null) ? mainCamera.transform.position.y : player.transform.position.y + 2f;
                Vector3 respawnPos = new Vector3(0f, camY - 0.5f, 0f);

                // Safely query PlatformManager for an active, non-fragile, spike-free platform
                if (PlatformManager.Instance != null &&
                    PlatformManager.Instance.TryGetSafeRespawnPoint(camY - 2.5f, camY + 0.5f, out Vector3 safePos))
                {
                    respawnPos = safePos;
                }

                player.RespawnAt(respawnPos);
                if (player.Rb != null)
                {
                    player.Rb.linearVelocity = Vector2.zero;
                }
                AudioManager.Instance?.PlayRevive();
                FXManager.Instance?.EmitReviveBurst(respawnPos);
            }

            if (UI.UIManager.Instance != null)
            {
                UI.UIManager.Instance.ShowResumeCountdown(() =>
                {
                    Time.timeScale = 1f;
                    SetState(GameState.Playing);
                    if (player != null)
                    {
                        player.TriggerInvulnerability(2.0f);
                    }
                });
            }
            else
            {
                Time.timeScale = 1f;
                SetState(GameState.Playing);
            }
        }

        public void ConfirmGameOver()
        {
            Time.timeScale = 1f;
            TriggerGameOver();
        }

        public void TriggerGameOver()
        {
            if (CurrentState == GameState.GameOver) return;

            RecordCurrentRunSnapshot();
            Debug.Log($"[GameManager] Game Over! Final Altitude: {currentScore}m, Best Altitude: {bestMeters}m");
            SetState(GameState.GameOver);
        }

        private void RecordCurrentRunSnapshot()
        {
            if (string.IsNullOrEmpty(currentRunId))
            {
                currentRunId = Guid.NewGuid().ToString("N");
            }

            currentRunStats.maxAltitude = highestHeightReached;

            // Check and update Best Meters & High Score
            if (currentScore > bestMeters)
            {
                bestMeters = currentScore;
                highScore = bestMeters;
                PlayerPrefs.SetInt(BEST_METERS_KEY, bestMeters);
                PlayerPrefs.SetInt(HIGH_SCORE_KEY, bestMeters * 10); // Maintain legacy key for backwards compatibility
                OnHighScoreChanged?.Invoke(bestMeters);
            }

            SaveData.RecordOrUpdateRun(currentRunId, currentRunStats, currentScore);
            FlushSave();
        }

        private void OnApplicationPause(bool pauseStatus)
        {
            if (pauseStatus)
            {
                if (CurrentState == GameState.Playing)
                {
                    PauseGame();
                }
                FlushSave();
            }
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus)
            {
                if (CurrentState == GameState.Playing)
                {
                    PauseGame();
                }
                FlushSave();
            }
        }

        public void FlushSave()
        {
            SaveData.MarkDirty();
            SaveData.Flush();
        }

        public void RetryRun()
        {
            AutoStartNextRun = true;
            RestartGame();
        }

        private void HandleRestartInput()
        {
            bool restartPressed = false;

            if (Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame)
            {
                restartPressed = true;
            }

            if (restartPressed)
            {
                RestartGame();
            }
        }

        public void RestartGame()
        {
            Debug.Log("[GameManager] Restarting game...");
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }
    }
}

