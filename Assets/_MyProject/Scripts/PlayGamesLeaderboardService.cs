using System;
using System.Reflection;
using UnityEngine;
using MyProject.UI;

namespace MyProject
{
    /// <summary>
    /// Option A integration bridge for Google Play Games Services (GPGS v2).
    /// Zero hard compile-time dependency until the official GPGS v2 .unitypackage is imported in Step 2:
    /// automatically discovers GooglePlayGames.PlayGamesPlatform via reflection, connects RankingUI's
    /// Sign-In button, syncs authenticated Play Games profile metadata into SaveData, and submits new
    /// personal best altitude scores to the Play Console leaderboard.
    /// </summary>
    public class PlayGamesLeaderboardService : MonoBehaviour
    {
        public static PlayGamesLeaderboardService Instance { get; private set; }

        [Header("Google Play Console Leaderboard ID")]
        [Tooltip("Paste the CgkI... Leaderboard ID generated in Google Play Console once created in Step 2 (never hardcode API secrets).")]
        [SerializeField] private string playConsoleLeaderboardId = "";

        private bool isGpgsInitialized = false;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void EnsureServiceExists()
        {
            if (Instance != null) return;
            GameObject go = new GameObject("PlayGamesLeaderboardService");
            DontDestroyOnLoad(go);
            Instance = go.AddComponent<PlayGamesLeaderboardService>();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        private void OnEnable()
        {
            RankingUI.OnGoogleSignInRequested += HandleGoogleSignInRequested;
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnHighScoreChanged += HandleNewBestMeters;
            }
        }

        private void OnDisable()
        {
            RankingUI.OnGoogleSignInRequested -= HandleGoogleSignInRequested;
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnHighScoreChanged -= HandleNewBestMeters;
            }
        }

        public static bool IsGpgsPluginAvailable()
        {
            return ResolvePlayGamesPlatformType() != null;
        }

        private static Type ResolvePlayGamesPlatformType()
        {
            Type t = Type.GetType("GooglePlayGames.PlayGamesPlatform, Google.Play.Games");
            if (t != null) return t;

            Assembly[] assemblies = AppDomain.CurrentDomain.GetAssemblies();
            for (int i = 0; i < assemblies.Length; i++)
            {
                t = assemblies[i].GetType("GooglePlayGames.PlayGamesPlatform", false);
                if (t != null) return t;
            }
            return null;
        }

        private object GetOrActivatePlatform()
        {
            Type platformType = ResolvePlayGamesPlatformType();
            if (platformType == null) return null;

            if (!isGpgsInitialized)
            {
                MethodInfo activateMethod = platformType.GetMethod("Activate", BindingFlags.Public | BindingFlags.Static);
                activateMethod?.Invoke(null, null);
                isGpgsInitialized = true;
            }

            PropertyInfo instanceProp = platformType.GetProperty("Instance", BindingFlags.Public | BindingFlags.Static);
            return instanceProp?.GetValue(null);
        }

        public void HandleGoogleSignInRequested()
        {
            object platform = GetOrActivatePlatform();
            if (platform == null)
            {
                UIManager.Instance?.ShowToast("IMPORT GPGS v2 SDK IN STEP 2 TO ENABLE PLAY GAMES LOGIN", UIStyleKit.AccentCyan);
                Debug.Log("[PlayGames] Sign-In requested, waiting for Google Play Games Services v2 plugin import (Step 2).");
                return;
            }

            MethodInfo authMethod = platform.GetType().GetMethod("ManuallyAuthenticate", BindingFlags.Public | BindingFlags.Instance)
                ?? platform.GetType().GetMethod("Authenticate", BindingFlags.Public | BindingFlags.Instance);

            if (authMethod == null)
            {
                UIManager.Instance?.ShowToast("GPGS v2 AUTH METHOD NOT FOUND", UIStyleKit.AccentGold);
                return;
            }

            ParameterInfo[] parameters = authMethod.GetParameters();
            if (parameters.Length == 1 && parameters[0].ParameterType.IsGenericType)
            {
                Type[] genericArgs = parameters[0].ParameterType.GetGenericArguments();
                if (genericArgs.Length == 1)
                {
                    MethodInfo factory = typeof(PlayGamesLeaderboardService).GetMethod(
                        nameof(CreateAuthCallback),
                        BindingFlags.Instance | BindingFlags.NonPublic);
                    MethodInfo typedFactory = factory.MakeGenericMethod(genericArgs[0]);
                    object del = typedFactory.Invoke(this, null);
                    authMethod.Invoke(platform, new object[] { del });
                }
            }
        }

        private Action<T> CreateAuthCallback<T>()
        {
            return status => OnGpgsSignInStatusReceived(status);
        }

        private void OnGpgsSignInStatusReceived(object statusObj)
        {
            bool success = statusObj != null && string.Equals(statusObj.ToString(), "Success", StringComparison.OrdinalIgnoreCase);
            SaveData.EnsureLoaded();
            SaveData.Current.isGoogleSignedIn = success;

            if (success)
            {
                object platform = GetOrActivatePlatform();
                if (platform != null)
                {
                    string userId = platform.GetType().GetMethod("GetUserId")?.Invoke(platform, null) as string;
                    string userDisplayName = platform.GetType().GetMethod("GetUserDisplayName")?.Invoke(platform, null) as string;

                    SaveData.Current.googleUserId = userId ?? "";
                    if (!string.IsNullOrWhiteSpace(userDisplayName))
                    {
                        SaveData.Current.googleDisplayName = userDisplayName;
                        SaveData.Current.playerName = userDisplayName.Length > 14 ? userDisplayName.Substring(0, 14) : userDisplayName;
                    }
                }

                SaveData.MarkDirty();
                SaveData.Flush();
                UIManager.Instance?.ShowToast("SIGNED IN WITH GOOGLE PLAY GAMES!", UIStyleKit.BtnGreen);

                if (SaveData.Current.bestMeters > 0)
                {
                    TrySubmitBestScore(SaveData.Current.bestMeters);
                }

                RankingUI rankingUI = UnityEngine.Object.FindFirstObjectByType<RankingUI>(FindObjectsInactive.Include);
                rankingUI?.RefreshUI();
            }
            else
            {
                SaveData.Current.isGoogleSignedIn = false;
                SaveData.MarkDirty();
                SaveData.Flush();
                UIManager.Instance?.ShowToast("GOOGLE PLAY SIGN-IN CANCELLED", UIStyleKit.TextSecondary);
            }
        }

        private void HandleNewBestMeters(int newBestMeters)
        {
            if (SaveData.Current != null && SaveData.Current.isGoogleSignedIn && newBestMeters > 0)
            {
                TrySubmitBestScore(newBestMeters);
            }
        }

        public void TrySubmitBestScore(int meters)
        {
            if (meters <= 0 || string.IsNullOrEmpty(playConsoleLeaderboardId)) return;

            object platform = GetOrActivatePlatform();
            if (platform == null || SaveData.Current == null || !SaveData.Current.isGoogleSignedIn) return;

            MethodInfo reportScore = platform.GetType().GetMethod(
                "ReportScore",
                BindingFlags.Public | BindingFlags.Instance,
                null,
                new[] { typeof(long), typeof(string), typeof(Action<bool>) },
                null);

            reportScore?.Invoke(platform, new object[]
            {
                (long)meters,
                playConsoleLeaderboardId,
                new Action<bool>(ok => Debug.Log($"[PlayGames] Score {meters}m submitted: {ok}"))
            });
        }
    }
}
