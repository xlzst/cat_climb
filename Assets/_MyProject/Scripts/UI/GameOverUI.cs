using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace MyProject.UI
{
    public class GameOverUI : MonoBehaviour
    {
        [Header("UI References")]
        [SerializeField] private GameObject gameOverPanel;

        public bool IsOpen => gameOverPanel != null && gameOverPanel.activeSelf;
        [SerializeField] private Text titleText;
        [SerializeField] private Text finalScoreText;
        [SerializeField] private Text highScoreText;
        [SerializeField] private Button restartButton;
        [SerializeField] private Text restartButtonText;
        [SerializeField] private Button homeButton;
        [SerializeField] private Text fishEarnedText;
        [SerializeField] private Text runStatsText;
        [SerializeField] private Text celebrationBannerText;

        [Header("Juice & Animation")]
        [SerializeField] private bool pulseRestartButton = true;
        private Vector3 originalRestartScale = Vector3.one;

        private InputField recordNameInput;
        private Text recordNamePlaceholder;
        private Button saveNameButton;
        private Text saveNameStatusText;

        private Button shareRecordButton;
        private Text shareRecordButtonText;
        private GameObject recordPosterModalGo;
        private RawImage posterPreviewImage;
        private Text posterTitleText;
        private Text posterSubtitleText;
        private Button shareNowButton;
        private Text shareNowButtonText;
        private Button closePosterButton;
        private Text closePosterButtonText;
        private Texture2D generatedPosterTexture;

        public bool IsPosterModalOpen => recordPosterModalGo != null && recordPosterModalGo.activeSelf;

        private Coroutine countUpCoroutine;
        private Coroutine cardPopCoroutine;
        private Transform summaryCardTransform;
        private int lastFinalMeters = 0;
        private int lastBestMeters = 0;
        private bool hasSavedNicknameThisShow = false;

        private void Awake()
        {
            EnsureUIReferences();
            BindButtons();
        }

        private void Start()
        {
            if (restartButton != null)
            {
                originalRestartScale = restartButton.transform.localScale;
            }
        }

        private void OnDestroy()
        {
            ReleasePosterTexture();
        }

        private void Update()
        {
            // Subtle pulse on the primary Try Again CTA button
            if (pulseRestartButton && restartButton != null && gameOverPanel != null && gameOverPanel.activeSelf)
            {
                float scaleOffset = Mathf.Sin(Time.unscaledTime * 3.2f) * 0.045f;
                restartButton.transform.localScale = originalRestartScale * (1f + scaleOffset);
            }
        }

        private void BindButtons()
        {
            if (restartButton != null)
            {
                restartButton.onClick.RemoveListener(OnRestartClicked);
                restartButton.onClick.AddListener(OnRestartClicked);
            }
            if (homeButton != null)
            {
                homeButton.onClick.RemoveListener(OnHomeClicked);
                homeButton.onClick.AddListener(OnHomeClicked);
            }
            if (shareRecordButton != null)
            {
                shareRecordButton.onClick.RemoveListener(OpenPosterModal);
                shareRecordButton.onClick.AddListener(OpenPosterModal);
            }
            if (shareNowButton != null)
            {
                shareNowButton.onClick.RemoveListener(OnShareNowClicked);
                shareNowButton.onClick.AddListener(OnShareNowClicked);
            }
            if (closePosterButton != null)
            {
                closePosterButton.onClick.RemoveListener(ClosePosterModal);
                closePosterButton.onClick.AddListener(ClosePosterModal);
            }
        }

        public void Show(int finalMeters, int bestMeters)
        {
            lastFinalMeters = finalMeters;
            lastBestMeters = bestMeters;
            hasSavedNicknameThisShow = false;

            EnsureUIReferences();
            BindButtons();
            if (gameOverPanel != null)
            {
                gameOverPanel.SetActive(true);
            }

            bool isNewRecord = finalMeters > 0 && finalMeters >= bestMeters;

            if (isNewRecord)
            {
                AudioManager.Instance?.PlayNewRecord();
                Haptics.DoublePulse();
                if (FXManager.Instance != null && Camera.main != null)
                {
                    FXManager.Instance.EmitRecordCelebration(Camera.main.transform.position + Vector3.forward * 2f, 4.2f);
                }
            }
            else
            {
                AudioManager.Instance?.PlayGameOver();
            }

            ApplyLocalizedTexts(finalMeters, bestMeters);

            if (recordNameInput != null)
            {
                string defaultNick = SaveData.Current != null && !string.IsNullOrWhiteSpace(SaveData.Current.playerName)
                    ? SaveData.Current.playerName
                    : "YOU";
                recordNameInput.text = defaultNick;
            }

            if (countUpCoroutine != null) StopCoroutine(countUpCoroutine);
            countUpCoroutine = StartCoroutine(CountUpMetersRoutine(finalMeters));

            if (cardPopCoroutine != null) StopCoroutine(cardPopCoroutine);
            if (summaryCardTransform != null && gameObject.activeInHierarchy)
            {
                cardPopCoroutine = StartCoroutine(PopCardRoutine(summaryCardTransform));
            }
        }

        public void RefreshLocalizedUI()
        {
            if (gameOverPanel == null) return;
            EnsureUIReferences();
            ApplyLocalizedTexts(lastFinalMeters, lastBestMeters);
        }

        private void ApplyLocalizedTexts(int finalMeters, int bestMeters)
        {
            bool isNewRecord = finalMeters > 0 && finalMeters >= bestMeters;

            if (titleText != null)
            {
                titleText.text = Loc.Get("gameover_title");
                UIStyleKit.StyleHeaderText(titleText, 118, UIStyleKit.AccentCoral, TextAnchor.MiddleCenter, addShadow: true);
                titleText.resizeTextForBestFit = true;
                titleText.resizeTextMinSize = 48;
                titleText.resizeTextMaxSize = 118;
            }

            if (celebrationBannerText != null)
            {
                if (isNewRecord)
                {
                    celebrationBannerText.gameObject.SetActive(true);
                    celebrationBannerText.text = Loc.Get("gameover_new_best");
                    UIStyleKit.StyleHeaderText(celebrationBannerText, 28, UIStyleKit.AccentGold, TextAnchor.MiddleCenter, addShadow: true);
                }
                else
                {
                    int diff = Mathf.Max(1, bestMeters - finalMeters);
                    celebrationBannerText.gameObject.SetActive(true);
                    celebrationBannerText.text = Loc.Format("gameover_near_best", diff);
                    UIStyleKit.StyleHeaderText(celebrationBannerText, 28, UIStyleKit.CreamCardBg, TextAnchor.MiddleCenter, addShadow: true);
                }
                ApplyBestFit(celebrationBannerText, 18, 28);
            }

            if (highScoreText != null)
            {
                highScoreText.text = Loc.Format("gameover_best_climb", bestMeters);
                UIStyleKit.StyleNumberText(highScoreText, 27, UIStyleKit.TextDarkBrown, TextAnchor.MiddleCenter);
                ApplyBestFit(highScoreText, 18, 27);
            }

            if (finalScoreText != null)
            {
                UIStyleKit.StyleNumberText(finalScoreText, 76, UIStyleKit.TextDarkBrown, TextAnchor.MiddleCenter);
            }

            if (saveNameStatusText != null)
            {
                saveNameStatusText.text = hasSavedNicknameThisShow ? Loc.Get("saved") : Loc.Get("save_name");
                UIStyleKit.StyleButtonText(saveNameStatusText, 21, UIStyleKit.TextDarkBrown, useDisplayFont: false, addOutline: false);
                ApplyBestFit(saveNameStatusText, 14, 21);
            }

            if (recordNameInput != null && recordNameInput.textComponent != null)
            {
                UIStyleKit.StyleBodyText(recordNameInput.textComponent, 24, UIStyleKit.TextDarkBrown, TextAnchor.MiddleLeft, FontStyle.Bold);
            }
            if (recordNamePlaceholder != null)
            {
                recordNamePlaceholder.text = Loc.Get("gameover_nick_placeholder");
                UIStyleKit.StyleBodyText(recordNamePlaceholder, 20, UIStyleKit.TextMutedBrown, TextAnchor.MiddleLeft, FontStyle.Normal);
            }

            if (GameManager.Instance != null)
            {
                var stats = GameManager.Instance.CurrentRunStats;
                int claimableMissions = MissionUI.GetClaimableMissionCount();
                if (fishEarnedText != null)
                {
                    fishEarnedText.text = claimableMissions > 0
                        ? Loc.Format("gameover_fish_and_mission", stats.sessionCoins, claimableMissions)
                        : Loc.Format("gameover_fish_earned", stats.sessionCoins);
                    UIStyleKit.StyleNumberText(fishEarnedText, 24, UIStyleKit.AccentGoldDark, TextAnchor.MiddleCenter);
                    ApplyBestFit(fishEarnedText, 16, 24);
                }
                if (runStatsText != null)
                {
                    runStatsText.text = Loc.Format("gameover_run_stats", stats.maxCombo, stats.wallKicks, stats.miceDefeated);
                    UIStyleKit.StyleNumberText(runStatsText, 19, UIStyleKit.TextMutedBrown, TextAnchor.MiddleCenter);
                    ApplyBestFit(runStatsText, 13, 19);
                }
            }

            if (restartButton != null)
            {
                Text txt = restartButtonText != null ? restartButtonText : restartButton.GetComponentInChildren<Text>();
                if (txt != null)
                {
                    txt.text = Loc.Get("gameover_try_again");
                    UIStyleKit.StyleButtonText(txt, 34, UIStyleKit.TextOnDark, useDisplayFont: true, addOutline: true);
                    ApplyBestFit(txt, 20, 34);
                }
            }

            if (homeButton != null)
            {
                Text txt = homeButton.GetComponentInChildren<Text>();
                if (txt != null)
                {
                    txt.text = Loc.Get("gameover_main_menu");
                    UIStyleKit.StyleButtonText(txt, 25, UIStyleKit.TextOnDark, useDisplayFont: false, addOutline: true);
                    ApplyBestFit(txt, 15, 25);
                }
            }

            if (shareRecordButtonText != null)
            {
                shareRecordButtonText.text = Loc.Get("gameover_share");
                UIStyleKit.StyleButtonText(shareRecordButtonText, 25, UIStyleKit.TextOnDark, useDisplayFont: false, addOutline: true);
                ApplyBestFit(shareRecordButtonText, 15, 25);
            }

            ApplyPosterModalLocalizedTexts(isNewRecord);
        }

        private void ApplyPosterModalLocalizedTexts(bool isNewRecord)
        {
            if (posterTitleText != null)
            {
                posterTitleText.text = Loc.Get("share_preview_title");
                UIStyleKit.StyleHeaderText(posterTitleText, 40, UIStyleKit.TextDarkBrown, TextAnchor.MiddleCenter, addShadow: false);
                ApplyBestFit(posterTitleText, 22, 40);
            }

            if (posterSubtitleText != null)
            {
                posterSubtitleText.text = isNewRecord ? Loc.Get("share_card_new_best") : Loc.Get("share_card_subtitle");
                Color subCol = isNewRecord ? UIStyleKit.AccentGoldDark : UIStyleKit.TextMutedBrown;
                UIStyleKit.StyleBodyText(posterSubtitleText, 24, subCol, TextAnchor.MiddleCenter, FontStyle.Bold);
                ApplyBestFit(posterSubtitleText, 15, 24);
            }

            if (shareNowButtonText != null)
            {
                shareNowButtonText.text = Loc.Get("share_now_btn");
                UIStyleKit.StyleButtonText(shareNowButtonText, 28, UIStyleKit.TextOnDark, useDisplayFont: true, addOutline: true);
                ApplyBestFit(shareNowButtonText, 16, 28);
            }

            if (closePosterButtonText != null)
            {
                closePosterButtonText.text = Loc.Get("close");
                UIStyleKit.StyleButtonText(closePosterButtonText, 28, UIStyleKit.TextOnDark, useDisplayFont: false, addOutline: true);
                ApplyBestFit(closePosterButtonText, 16, 28);
            }
        }

        private static void ApplyBestFit(Text txt, int minSize, int maxSize)
        {
            if (txt == null) return;
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            txt.verticalOverflow = VerticalWrapMode.Truncate;
            txt.resizeTextForBestFit = true;
            txt.resizeTextMinSize = minSize;
            txt.resizeTextMaxSize = maxSize;
        }

        private IEnumerator PopCardRoutine(Transform target)
        {
            float elapsed = 0f;
            float duration = 0.18f;
            target.localScale = new Vector3(0.88f, 0.88f, 1f);
            while (elapsed < duration && target != null)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float easeOutBack = 1f + 1.8f * Mathf.Pow(t - 1f, 3f) + 0.8f * Mathf.Pow(t - 1f, 2f);
                float s = Mathf.LerpUnclamped(0.88f, 1.0f, easeOutBack);
                target.localScale = new Vector3(s, s, 1f);
                yield return null;
            }
            if (target != null) target.localScale = Vector3.one;
            cardPopCoroutine = null;
        }

        private IEnumerator CountUpMetersRoutine(int targetMeters)
        {
            float duration = 0.65f;
            float elapsed = 0f;
            float tickTimer = 0f;

            while (elapsed < duration)
            {
                float dt = Time.unscaledDeltaTime;
                elapsed += dt;
                tickTimer += dt;
                float t = Mathf.Clamp01(elapsed / duration);
                int current = Mathf.RoundToInt(Mathf.Lerp(0, targetMeters, t));
                if (finalScoreText != null)
                {
                    finalScoreText.text = $"{current}m";
                }
                if (targetMeters > 0 && tickTimer >= 0.075f)
                {
                    tickTimer = 0f;
                    AudioManager.Instance?.PlayTick(0.95f + t * 0.35f, 0.35f);
                }
                yield return null;
            }

            if (finalScoreText != null)
            {
                finalScoreText.text = $"{targetMeters}m";
                if (targetMeters > 0)
                {
                    float punchElapsed = 0f;
                    float punchDuration = 0.16f;
                    while (punchElapsed < punchDuration)
                    {
                        punchElapsed += Time.unscaledDeltaTime;
                        float pt = Mathf.Clamp01(punchElapsed / punchDuration);
                        float s = Mathf.Lerp(1.24f, 1.0f, Mathf.Sin(pt * Mathf.PI * 0.5f));
                        finalScoreText.transform.localScale = new Vector3(s, s, 1f);
                        yield return null;
                    }
                    finalScoreText.transform.localScale = Vector3.one;
                }
            }
        }

        public void Hide()
        {
            if (countUpCoroutine != null)
            {
                StopCoroutine(countUpCoroutine);
                countUpCoroutine = null;
            }
            if (cardPopCoroutine != null)
            {
                StopCoroutine(cardPopCoroutine);
                cardPopCoroutine = null;
            }
            if (summaryCardTransform != null)
            {
                summaryCardTransform.localScale = Vector3.one;
            }
            if (finalScoreText != null)
            {
                finalScoreText.transform.localScale = Vector3.one;
            }

            if (restartButton != null)
            {
                restartButton.transform.localScale = originalRestartScale;
            }

            ClosePosterModal();
            ReleasePosterTexture();

            if (gameOverPanel != null)
            {
                gameOverPanel.SetActive(false);
            }
        }

        public void OpenPosterModal()
        {
            EnsureUIReferences();
            BindButtons();

            ReleasePosterTexture();

            string playerName = (SaveData.Current != null && !string.IsNullOrWhiteSpace(SaveData.Current.playerName))
                ? SaveData.Current.playerName
                : "CLIMBER";
            string skinId = (SaveData.Current != null && !string.IsNullOrEmpty(SaveData.Current.selectedSkin))
                ? SaveData.Current.selectedSkin
                : "orange";
            string hatId = SaveData.Current != null ? SaveData.Current.selectedHat : "none";
            string skyId = SaveData.Current != null ? SaveData.Current.selectedSky : "night";

            var stats = GameManager.Instance != null ? GameManager.Instance.CurrentRunStats : default;
            bool isNewBest = lastFinalMeters > 0 && lastFinalMeters >= lastBestMeters;
            int displayBest = Mathf.Max(lastBestMeters, lastFinalMeters);

            generatedPosterTexture = ShareCardGenerator.GeneratePosterTexture(
                lastFinalMeters,
                displayBest,
                isNewBest,
                stats.sessionCoins,
                stats.maxCombo,
                playerName,
                skinId,
                hatId,
                skyId);

            if (posterPreviewImage != null)
            {
                posterPreviewImage.texture = generatedPosterTexture;
                posterPreviewImage.color = Color.white;
            }

            ApplyPosterModalLocalizedTexts(isNewBest);

            if (recordPosterModalGo != null)
            {
                recordPosterModalGo.SetActive(true);
                recordPosterModalGo.transform.SetAsLastSibling();
            }

            AudioManager.Instance?.PlayClick();
            Haptics.Light();
        }

        public void ClosePosterModal()
        {
            if (recordPosterModalGo != null && recordPosterModalGo.activeSelf)
            {
                recordPosterModalGo.SetActive(false);
            }
        }

        private void OnShareNowClicked()
        {
            AudioManager.Instance?.PlayClick();
            Haptics.Light();
            bool isNewBest = lastFinalMeters > 0 && lastFinalMeters >= lastBestMeters;
            ShareCardGenerator.ShareRecordCard(generatedPosterTexture, lastFinalMeters, isNewBest);
            UIManager.Instance?.ShowToast(Loc.Get("share_card_saved_toast"), UIStyleKit.AccentMint);
        }

        private void ReleasePosterTexture()
        {
            if (posterPreviewImage != null)
            {
                posterPreviewImage.texture = null;
            }
            if (generatedPosterTexture != null)
            {
                if (Application.isPlaying)
                {
                    Destroy(generatedPosterTexture);
                }
                else
                {
                    DestroyImmediate(generatedPosterTexture);
                }
                generatedPosterTexture = null;
            }
        }

        private void OnRestartClicked()
        {
            CommitRunNickname(showToast: false);
            if (restartButton != null) restartButton.transform.localScale = originalRestartScale;
            AudioManager.Instance?.PlayClick();
            Haptics.Light();
            Debug.Log("[GameOverUI] Quick Retry clicked.");
            if (GameManager.Instance != null)
            {
                GameManager.Instance.RetryRun();
            }
        }

        private void OnHomeClicked()
        {
            CommitRunNickname(showToast: false);
            if (restartButton != null) restartButton.transform.localScale = originalRestartScale;
            AudioManager.Instance?.PlayClick();
            Haptics.Light();
            Debug.Log("[GameOverUI] Home button clicked.");
            if (GameManager.Instance != null)
            {
                GameManager.Instance.ReturnToMainMenu();
            }
        }

        private void OnSaveNameClicked()
        {
            AudioManager.Instance?.PlayClick();
            Haptics.Light();
            CommitRunNickname(showToast: true);
        }

        private void CommitRunNickname(bool showToast)
        {
            if (recordNameInput == null) return;
            string entered = recordNameInput.text != null ? recordNameInput.text.Trim() : "";
            if (string.IsNullOrEmpty(entered))
            {
                entered = "YOU";
            }
            if (entered.Length > 14)
            {
                entered = entered.Substring(0, 14);
            }

            recordNameInput.text = entered;
            string runId = GameManager.Instance != null ? GameManager.Instance.CurrentRunId : "";
            SaveData.UpdateRunNickname(runId, entered);

            hasSavedNicknameThisShow = true;
            if (saveNameStatusText != null)
            {
                saveNameStatusText.text = Loc.Get("saved");
            }
            if (showToast)
            {
                UIManager.Instance?.ShowToast(Loc.Format("toast_record_saved", entered), UIStyleKit.AccentGold);
            }
        }

        private void EnsureUIReferences()
        {
            if (gameOverPanel == null)
            {
                gameOverPanel = gameObject;
            }

            if (gameOverPanel.GetComponent<SafeAreaFitter>() == null)
            {
                gameOverPanel.AddComponent<SafeAreaFitter>();
            }

            Image overlayImg = gameOverPanel.GetComponent<Image>();
            if (overlayImg != null)
            {
                overlayImg.color = UIStyleKit.DimOverlayWarm;
            }

            // 0. Central Gold-Framed Warm Cream Summary Card
            Transform summaryCardTr = gameOverPanel.transform.Find("SummaryCard");
            if (summaryCardTr == null)
            {
                GameObject cardGo = new GameObject("SummaryCard", typeof(RectTransform), typeof(Image));
                cardGo.transform.SetParent(gameOverPanel.transform, false);
                summaryCardTr = cardGo.transform;
                summaryCardTr.SetAsFirstSibling();
            }
            summaryCardTransform = summaryCardTr;
            RectTransform cardRt = summaryCardTr.GetComponent<RectTransform>();
            cardRt.anchorMin = new Vector2(0.5f, 0.505f);
            cardRt.anchorMax = new Vector2(0.5f, 0.505f);
            cardRt.pivot = new Vector2(0.5f, 0.5f);
            cardRt.anchoredPosition = Vector2.zero;
            cardRt.sizeDelta = new Vector2(840f, 620f);
            UIStyleKit.StyleCreamCard(summaryCardTr.GetComponent<Image>(), goldHighlight: true);

            // 1. Celebration Banner (Top Feedback: New Best Record or Near-miss)
            if (celebrationBannerText == null && gameOverPanel != null)
            {
                Transform existing = gameOverPanel.transform.Find("CelebrationBanner");
                if (existing != null)
                {
                    celebrationBannerText = existing.GetComponent<Text>();
                }
                else
                {
                    GameObject bannerGo = new GameObject("CelebrationBanner", typeof(RectTransform), typeof(Text));
                    bannerGo.transform.SetParent(gameOverPanel.transform, false);
                    celebrationBannerText = bannerGo.GetComponent<Text>();
                }
            }
            if (celebrationBannerText != null)
            {
                RectTransform rt = celebrationBannerText.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(0.5f, 0.875f);
                rt.anchorMax = new Vector2(0.5f, 0.875f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.sizeDelta = new Vector2(840f, 56f);
                rt.anchoredPosition = Vector2.zero;
                UIStyleKit.StyleHeaderText(celebrationBannerText, 28, UIStyleKit.AccentGold, TextAnchor.MiddleCenter, addShadow: true);
            }

            // 2. Title ("GAME OVER")
            if (titleText == null && gameOverPanel != null)
            {
                titleText = gameOverPanel.transform.Find("GameOverTitle")?.GetComponent<Text>();
            }
            if (titleText != null)
            {
                RectTransform rt = titleText.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(0.5f, 0.772f);
                rt.anchorMax = new Vector2(0.5f, 0.772f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.sizeDelta = new Vector2(1020f, 180f);
                rt.anchoredPosition = Vector2.zero;
                titleText.text = Loc.Get("gameover_title");
                UIStyleKit.StyleHeaderText(titleText, 118, UIStyleKit.AccentCoral, TextAnchor.MiddleCenter, addShadow: true);
                titleText.horizontalOverflow = HorizontalWrapMode.Overflow;
                titleText.verticalOverflow = VerticalWrapMode.Overflow;
                titleText.resizeTextForBestFit = true;
                titleText.resizeTextMinSize = 48;
                titleText.resizeTextMaxSize = 118;
            }

            // 3. Final Score Text ("124m") inside SummaryCard
            if (finalScoreText == null && gameOverPanel != null)
            {
                finalScoreText = (summaryCardTr.Find("FinalScoreText") ?? gameOverPanel.transform.Find("FinalScoreText"))?.GetComponent<Text>();
            }
            if (finalScoreText != null)
            {
                if (finalScoreText.transform.parent != summaryCardTr)
                {
                    finalScoreText.transform.SetParent(summaryCardTr, false);
                }
                RectTransform rt = finalScoreText.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(0.5f, 0.5f);
                rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.sizeDelta = new Vector2(640f, 110f);
                rt.anchoredPosition = new Vector2(0f, 195f);
                UIStyleKit.StyleNumberText(finalScoreText, 76, UIStyleKit.TextDarkBrown, TextAnchor.MiddleCenter);
            }

            // 4. Fish Earned Text ("+N FISH") in a warm secondary pill inside SummaryCard
            Transform fishPillTr = summaryCardTr.Find("FishEarnedPillBg") ?? gameOverPanel.transform.Find("FishEarnedPillBg");
            if (fishPillTr == null)
            {
                GameObject pillGo = new GameObject("FishEarnedPillBg", typeof(RectTransform), typeof(Image));
                pillGo.transform.SetParent(summaryCardTr, false);
                fishPillTr = pillGo.transform;
            }
            else if (fishPillTr.parent != summaryCardTr)
            {
                fishPillTr.SetParent(summaryCardTr, false);
            }
            RectTransform pillRt = fishPillTr.GetComponent<RectTransform>();
            pillRt.anchorMin = new Vector2(0.5f, 0.5f);
            pillRt.anchorMax = new Vector2(0.5f, 0.5f);
            pillRt.pivot = new Vector2(0.5f, 0.5f);
            pillRt.anchoredPosition = new Vector2(0f, 76f);
            pillRt.sizeDelta = new Vector2(540f, 58f);
            UIStyleKit.StyleInsetSlot(fishPillTr.GetComponent<Image>(), UIStyleKit.CreamSecondaryBg);

            if (fishEarnedText == null && gameOverPanel != null)
            {
                Transform existing = summaryCardTr.Find("FishEarnedText") ?? gameOverPanel.transform.Find("FishEarnedText");
                if (existing != null)
                {
                    fishEarnedText = existing.GetComponent<Text>();
                }
                else
                {
                    GameObject fishGo = new GameObject("FishEarnedText", typeof(RectTransform), typeof(Text));
                    fishGo.transform.SetParent(summaryCardTr, false);
                    fishEarnedText = fishGo.GetComponent<Text>();
                }
            }
            if (fishEarnedText != null)
            {
                if (fishEarnedText.transform.parent != summaryCardTr)
                {
                    fishEarnedText.transform.SetParent(summaryCardTr, false);
                }
                fishEarnedText.transform.SetAsLastSibling();
                RectTransform rt = fishEarnedText.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(0.5f, 0.5f);
                rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.sizeDelta = new Vector2(740f, 48f);
                rt.anchoredPosition = new Vector2(0f, 76f);
                UIStyleKit.StyleNumberText(fishEarnedText, 24, UIStyleKit.AccentGoldDark, TextAnchor.MiddleCenter);
                ApplyBestFit(fishEarnedText, 16, 24);
            }

            // 5. High Score Text ("BEST CLIMB: 210m") inside SummaryCard
            if (highScoreText == null && gameOverPanel != null)
            {
                highScoreText = (summaryCardTr.Find("HighScoreText") ?? gameOverPanel.transform.Find("HighScoreText"))?.GetComponent<Text>();
            }
            if (highScoreText != null)
            {
                if (highScoreText.transform.parent != summaryCardTr)
                {
                    highScoreText.transform.SetParent(summaryCardTr, false);
                }
                RectTransform rt = highScoreText.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(0.5f, 0.5f);
                rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.sizeDelta = new Vector2(640f, 46f);
                rt.anchoredPosition = new Vector2(0f, -6f);
                UIStyleKit.StyleNumberText(highScoreText, 27, UIStyleKit.TextDarkBrown, TextAnchor.MiddleCenter);
            }

            // 6. Run Stats Text ("MAX COMBO: 5x • WALL KICKS: 12 • MICE: 2") inside SummaryCard
            if (runStatsText == null && gameOverPanel != null)
            {
                Transform existing = summaryCardTr.Find("RunStatsText") ?? gameOverPanel.transform.Find("RunStatsText");
                if (existing != null)
                {
                    runStatsText = existing.GetComponent<Text>();
                }
                else
                {
                    GameObject statsGo = new GameObject("RunStatsText", typeof(RectTransform), typeof(Text));
                    statsGo.transform.SetParent(summaryCardTr, false);
                    runStatsText = statsGo.GetComponent<Text>();
                }
            }
            if (runStatsText != null)
            {
                if (runStatsText.transform.parent != summaryCardTr)
                {
                    runStatsText.transform.SetParent(summaryCardTr, false);
                }
                RectTransform rt = runStatsText.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(0.5f, 0.5f);
                rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.sizeDelta = new Vector2(760f, 38f);
                rt.anchoredPosition = new Vector2(0f, -72f);
                UIStyleKit.StyleNumberText(runStatsText, 19, UIStyleKit.TextMutedBrown, TextAnchor.MiddleCenter);
            }

            // 6B. Per-Run Nickname Entry Row ("NICKNAME: [ Input ] [ SAVE NAME ]") inside SummaryCard
            EnsurePerRunNicknameRow(summaryCardTr);

            // 7. Restart Button ("TRY AGAIN") - Prominent Mint 3D beveled primary CTA
            if (restartButton == null && gameOverPanel != null)
            {
                restartButton = gameOverPanel.transform.Find("RestartButton")?.GetComponent<Button>();
            }
            if (restartButton != null)
            {
                RectTransform rt = restartButton.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(0.5f, 0.20f);
                rt.anchorMax = new Vector2(0.5f, 0.20f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.sizeDelta = new Vector2(500f, 106f);
                rt.anchoredPosition = Vector2.zero;

                UIStyleKit.StyleButton(restartButton, UIStyleKit.AccentMint);
                UIStyleKit.EnsureIconChild(
                    restartButton.transform,
                    "PlayIcon",
                    UIStyleKit.GetPlayIcon(),
                    new Vector2(0.18f, 0.54f),
                    new Vector2(38f, 38f),
                    UIStyleKit.TextOnDark);

                Text txt = restartButton.GetComponentInChildren<Text>();
                if (txt != null)
                {
                    txt.text = Loc.Get("gameover_try_again");
                    UIStyleKit.StyleButtonText(txt, 34, UIStyleKit.TextOnDark, useDisplayFont: true, addOutline: true);
                }
            }

            // 8. Home / Main Menu Button ("MAIN MENU") - Clean Wood 3D beveled button
            if (homeButton == null && gameOverPanel != null)
            {
                Transform existingHome = gameOverPanel.transform.Find("HomeButton");
                if (existingHome != null)
                {
                    homeButton = existingHome.GetComponent<Button>();
                }
            }

            if (homeButton == null && gameOverPanel != null)
            {
                GameObject homeGo = new GameObject("HomeButton", typeof(RectTransform), typeof(Image), typeof(Button));
                homeGo.transform.SetParent(gameOverPanel.transform, false);
                homeButton = homeGo.GetComponent<Button>();

                GameObject txtGo = new GameObject("HomeBtnText", typeof(RectTransform), typeof(Text));
                txtGo.transform.SetParent(homeGo.transform, false);
                RectTransform txtRt = txtGo.GetComponent<RectTransform>();
                txtRt.anchorMin = Vector2.zero;
                txtRt.anchorMax = Vector2.one;
                txtRt.offsetMin = Vector2.zero;
                txtRt.offsetMax = Vector2.zero;
            }

            if (homeButton != null)
            {
                RectTransform rt = homeButton.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(0.305f, 0.095f);
                rt.anchorMax = new Vector2(0.305f, 0.095f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.sizeDelta = new Vector2(376f, 82f);
                rt.anchoredPosition = Vector2.zero;

                UIStyleKit.StyleButton(homeButton, UIStyleKit.WoodFrameBase);

                Text txt = homeButton.GetComponentInChildren<Text>();
                if (txt != null)
                {
                    txt.text = Loc.Get("gameover_main_menu");
                    UIStyleKit.StyleButtonText(txt, 25, UIStyleKit.TextOnDark, useDisplayFont: false, addOutline: true);
                    ApplyBestFit(txt, 15, 25);
                }
            }

            // 9. Share Record Card Button ("SHARE CARD") - Right beside HomeButton
            EnsureShareRecordButton();

            // 10. Record Poster Modal Overlay (Preview + Share Now + Close)
            EnsureRecordPosterModal();
        }

        private void EnsureShareRecordButton()
        {
            if (gameOverPanel == null) return;

            if (shareRecordButton == null)
            {
                Transform existingShare = gameOverPanel.transform.Find("ShareRecordButton");
                if (existingShare != null)
                {
                    shareRecordButton = existingShare.GetComponent<Button>();
                    shareRecordButtonText = existingShare.GetComponentInChildren<Text>(true);
                }
            }

            if (shareRecordButton == null)
            {
                GameObject shareGo = new GameObject("ShareRecordButton", typeof(RectTransform), typeof(Image), typeof(Button), typeof(ButtonPressFeedback));
                shareGo.transform.SetParent(gameOverPanel.transform, false);
                shareRecordButton = shareGo.GetComponent<Button>();

                GameObject txtGo = new GameObject("ShareBtnText", typeof(RectTransform), typeof(Text));
                txtGo.transform.SetParent(shareGo.transform, false);
                RectTransform txtRt = txtGo.GetComponent<RectTransform>();
                txtRt.anchorMin = Vector2.zero;
                txtRt.anchorMax = Vector2.one;
                txtRt.offsetMin = new Vector2(56f, 4f);
                txtRt.offsetMax = new Vector2(-14f, -4f);
                shareRecordButtonText = txtGo.GetComponent<Text>();
            }

            if (shareRecordButton != null)
            {
                RectTransform rt = shareRecordButton.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(0.695f, 0.095f);
                rt.anchorMax = new Vector2(0.695f, 0.095f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.sizeDelta = new Vector2(376f, 82f);
                rt.anchoredPosition = Vector2.zero;

                UIStyleKit.StyleButton(shareRecordButton, UIStyleKit.BtnBlue);
                UIStyleKit.EnsureIconChild(
                    shareRecordButton.transform,
                    "ShareIcon",
                    UIStyleKit.GetShareIcon(),
                    new Vector2(0.14f, 0.52f),
                    new Vector2(32f, 32f),
                    Color.white);

                if (shareRecordButtonText == null)
                {
                    shareRecordButtonText = shareRecordButton.GetComponentInChildren<Text>(true);
                }
                if (shareRecordButtonText != null)
                {
                    shareRecordButtonText.text = Loc.Get("gameover_share");
                    UIStyleKit.StyleButtonText(shareRecordButtonText, 25, UIStyleKit.TextOnDark, useDisplayFont: false, addOutline: true);
                    ApplyBestFit(shareRecordButtonText, 15, 25);
                }
            }
        }

        private void EnsureRecordPosterModal()
        {
            if (gameOverPanel == null) return;

            Transform existingModal = gameOverPanel.transform.Find("RecordPosterModal");
            if (existingModal != null)
            {
                recordPosterModalGo = existingModal.gameObject;
                Transform cardTr = existingModal.Find("PosterCard");
                posterTitleText = cardTr?.Find("PosterTitle")?.GetComponent<Text>();
                posterPreviewImage = cardTr?.Find("PosterPreview")?.GetComponent<RawImage>();
                posterSubtitleText = cardTr?.Find("PosterSubtitle")?.GetComponent<Text>();
                shareNowButton = cardTr?.Find("ShareNowBtn")?.GetComponent<Button>();
                shareNowButtonText = shareNowButton != null ? shareNowButton.GetComponentInChildren<Text>(true) : null;
                closePosterButton = cardTr?.Find("ClosePosterBtn")?.GetComponent<Button>();
                closePosterButtonText = closePosterButton != null ? closePosterButton.GetComponentInChildren<Text>(true) : null;
                return;
            }

            recordPosterModalGo = new GameObject("RecordPosterModal", typeof(RectTransform), typeof(Image));
            recordPosterModalGo.transform.SetParent(gameOverPanel.transform, false);
            RectTransform modalRt = recordPosterModalGo.GetComponent<RectTransform>();
            modalRt.anchorMin = Vector2.zero;
            modalRt.anchorMax = Vector2.one;
            modalRt.offsetMin = Vector2.zero;
            modalRt.offsetMax = Vector2.zero;
            recordPosterModalGo.GetComponent<Image>().color = UIStyleKit.DimOverlayWarm;

            GameObject cardGo = new GameObject("PosterCard", typeof(RectTransform), typeof(Image));
            cardGo.transform.SetParent(recordPosterModalGo.transform, false);
            RectTransform cardRt = cardGo.GetComponent<RectTransform>();
            cardRt.anchorMin = new Vector2(0.5f, 0.5f);
            cardRt.anchorMax = new Vector2(0.5f, 0.5f);
            cardRt.pivot = new Vector2(0.5f, 0.5f);
            cardRt.sizeDelta = new Vector2(760f, 1020f);
            UIStyleKit.StyleCreamCard(cardGo.GetComponent<Image>(), goldHighlight: true);

            GameObject titleGo = new GameObject("PosterTitle", typeof(RectTransform), typeof(Text));
            titleGo.transform.SetParent(cardGo.transform, false);
            RectTransform titleRt = titleGo.GetComponent<RectTransform>();
            titleRt.anchorMin = new Vector2(0.5f, 0.92f);
            titleRt.anchorMax = new Vector2(0.5f, 0.92f);
            titleRt.pivot = new Vector2(0.5f, 0.5f);
            titleRt.sizeDelta = new Vector2(680f, 64f);
            posterTitleText = titleGo.GetComponent<Text>();

            GameObject frameGo = new GameObject("PosterPreviewFrame", typeof(RectTransform), typeof(Image));
            frameGo.transform.SetParent(cardGo.transform, false);
            RectTransform frameRt = frameGo.GetComponent<RectTransform>();
            frameRt.anchorMin = new Vector2(0.5f, 0.55f);
            frameRt.anchorMax = new Vector2(0.5f, 0.55f);
            frameRt.pivot = new Vector2(0.5f, 0.5f);
            frameRt.sizeDelta = new Vector2(466f, 616f);
            UIStyleKit.StyleInsetSlot(frameGo.GetComponent<Image>(), UIStyleKit.WoodShadow);

            GameObject previewGo = new GameObject("PosterPreview", typeof(RectTransform), typeof(RawImage));
            previewGo.transform.SetParent(cardGo.transform, false);
            RectTransform prevRt = previewGo.GetComponent<RectTransform>();
            prevRt.anchorMin = new Vector2(0.5f, 0.55f);
            prevRt.anchorMax = new Vector2(0.5f, 0.55f);
            prevRt.pivot = new Vector2(0.5f, 0.5f);
            prevRt.sizeDelta = new Vector2(450f, 600f);
            posterPreviewImage = previewGo.GetComponent<RawImage>();

            GameObject subGo = new GameObject("PosterSubtitle", typeof(RectTransform), typeof(Text));
            subGo.transform.SetParent(cardGo.transform, false);
            RectTransform subRt = subGo.GetComponent<RectTransform>();
            subRt.anchorMin = new Vector2(0.5f, 0.21f);
            subRt.anchorMax = new Vector2(0.5f, 0.21f);
            subRt.pivot = new Vector2(0.5f, 0.5f);
            subRt.sizeDelta = new Vector2(680f, 44f);
            posterSubtitleText = subGo.GetComponent<Text>();

            shareNowButton = CreateModalActionButton(
                cardGo.transform,
                "ShareNowBtn",
                new Vector2(0.309f, 0.095f),
                new Vector2(360f, 88f),
                UIStyleKit.AccentMint,
                out shareNowButtonText);

            closePosterButton = CreateModalActionButton(
                cardGo.transform,
                "ClosePosterBtn",
                new Vector2(0.753f, 0.095f),
                new Vector2(266f, 88f),
                UIStyleKit.WoodFrameBase,
                out closePosterButtonText);

            ApplyPosterModalLocalizedTexts(lastFinalMeters > 0 && lastFinalMeters >= lastBestMeters);
            recordPosterModalGo.SetActive(false);
        }

        private static Button CreateModalActionButton(Transform parent, string name, Vector2 anchor, Vector2 size, Color bgColor, out Text labelText)
        {
            GameObject btnGo = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button), typeof(ButtonPressFeedback));
            btnGo.transform.SetParent(parent, false);
            RectTransform rt = btnGo.GetComponent<RectTransform>();
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = size;

            Button btn = btnGo.GetComponent<Button>();
            UIStyleKit.StyleButton(btn, bgColor);

            GameObject lblGo = new GameObject("Label", typeof(RectTransform), typeof(Text));
            lblGo.transform.SetParent(btnGo.transform, false);
            RectTransform lblRt = lblGo.GetComponent<RectTransform>();
            lblRt.anchorMin = Vector2.zero;
            lblRt.anchorMax = Vector2.one;
            lblRt.offsetMin = new Vector2(14f, 4f);
            lblRt.offsetMax = new Vector2(-14f, -4f);
            labelText = lblGo.GetComponent<Text>();
            return btn;
        }

        private void EnsurePerRunNicknameRow(Transform summaryCardTr)
        {
            if (gameOverPanel == null) return;
            Transform hostTr = summaryCardTr != null ? summaryCardTr : gameOverPanel.transform;

            Transform rowTr = hostTr.Find("RecordNameRow") ?? gameOverPanel.transform.Find("RecordNameRow");
            if (rowTr == null)
            {
                GameObject rowGo = new GameObject("RecordNameRow", typeof(RectTransform));
                rowGo.transform.SetParent(hostTr, false);
                rowTr = rowGo.transform;

                // Input Box
                GameObject inputGo = new GameObject("RecordNameInput", typeof(RectTransform), typeof(Image), typeof(InputField));
                inputGo.transform.SetParent(rowTr, false);
                RectTransform inRt = inputGo.GetComponent<RectTransform>();
                inRt.anchorMin = new Vector2(0.5f, 0.5f);
                inRt.anchorMax = new Vector2(0.5f, 0.5f);
                inRt.pivot = new Vector2(0.5f, 0.5f);
                inRt.anchoredPosition = new Vector2(-115f, 0f);
                inRt.sizeDelta = new Vector2(490f, 64f);
                UIStyleKit.StyleInsetSlot(inputGo.GetComponent<Image>(), UIStyleKit.CreamSecondaryBg);

                GameObject txtChild = new GameObject("Text", typeof(RectTransform), typeof(Text));
                txtChild.transform.SetParent(inputGo.transform, false);
                RectTransform tcRt = txtChild.GetComponent<RectTransform>();
                tcRt.anchorMin = Vector2.zero;
                tcRt.anchorMax = Vector2.one;
                tcRt.offsetMin = new Vector2(16f, 4f);
                tcRt.offsetMax = new Vector2(-16f, -4f);
                Text inTxt = txtChild.GetComponent<Text>();
                inTxt.supportRichText = false;
                UIStyleKit.StyleBodyText(inTxt, 24, UIStyleKit.TextDarkBrown, TextAnchor.MiddleLeft, FontStyle.Bold);

                GameObject phChild = new GameObject("Placeholder", typeof(RectTransform), typeof(Text));
                phChild.transform.SetParent(inputGo.transform, false);
                RectTransform phRt = phChild.GetComponent<RectTransform>();
                phRt.anchorMin = Vector2.zero;
                phRt.anchorMax = Vector2.one;
                phRt.offsetMin = new Vector2(16f, 4f);
                phRt.offsetMax = new Vector2(-16f, -4f);
                Text phTxt = phChild.GetComponent<Text>();
                phTxt.text = Loc.Get("gameover_nick_placeholder");
                UIStyleKit.StyleBodyText(phTxt, 20, UIStyleKit.TextMutedBrown, TextAnchor.MiddleLeft, FontStyle.Normal);
                recordNamePlaceholder = phTxt;

                recordNameInput = inputGo.GetComponent<InputField>();
                recordNameInput.textComponent = inTxt;
                recordNameInput.placeholder = phTxt;
                recordNameInput.characterLimit = 14;

                // Save Name Button
                GameObject btnGo = new GameObject("SaveRecordNameBtn", typeof(RectTransform), typeof(Image), typeof(Button));
                btnGo.transform.SetParent(rowTr, false);
                RectTransform btnRt = btnGo.GetComponent<RectTransform>();
                btnRt.anchorMin = new Vector2(0.5f, 0.5f);
                btnRt.anchorMax = new Vector2(0.5f, 0.5f);
                btnRt.pivot = new Vector2(0.5f, 0.5f);
                btnRt.anchoredPosition = new Vector2(250f, 0f);
                btnRt.sizeDelta = new Vector2(210f, 64f);

                saveNameButton = btnGo.GetComponent<Button>();
                UIStyleKit.StyleButton(saveNameButton, UIStyleKit.AccentGold);

                GameObject lblGo = new GameObject("Label", typeof(RectTransform), typeof(Text));
                lblGo.transform.SetParent(btnGo.transform, false);
                RectTransform lblRt = lblGo.GetComponent<RectTransform>();
                lblRt.anchorMin = Vector2.zero;
                lblRt.anchorMax = Vector2.one;
                lblRt.offsetMin = Vector2.zero;
                lblRt.offsetMax = Vector2.zero;
                saveNameStatusText = lblGo.GetComponent<Text>();
                saveNameStatusText.text = Loc.Get("save_name");
                UIStyleKit.StyleButtonText(saveNameStatusText, 21, UIStyleKit.TextDarkBrown, useDisplayFont: false, addOutline: false);
            }
            else
            {
                if (rowTr.parent != hostTr)
                {
                    rowTr.SetParent(hostTr, false);
                }
                recordNameInput = rowTr.Find("RecordNameInput")?.GetComponent<InputField>();
                recordNamePlaceholder = rowTr.Find("RecordNameInput/Placeholder")?.GetComponent<Text>();
                saveNameButton = rowTr.Find("SaveRecordNameBtn")?.GetComponent<Button>();
                saveNameStatusText = rowTr.Find("SaveRecordNameBtn/Label")?.GetComponent<Text>();
            }

            RectTransform rRt = rowTr.GetComponent<RectTransform>();
            rRt.anchorMin = new Vector2(0.5f, 0.5f);
            rRt.anchorMax = new Vector2(0.5f, 0.5f);
            rRt.pivot = new Vector2(0.5f, 0.5f);
            // SummaryCard is 620px tall (-310..+310); -182f places this 64px-tall row at [-214..-150], 96px inside the bottom border
            rRt.anchoredPosition = new Vector2(0f, -182f);
            rRt.sizeDelta = new Vector2(740f, 68f);

            if (saveNameButton != null)
            {
                saveNameButton.onClick.RemoveListener(OnSaveNameClicked);
                saveNameButton.onClick.AddListener(OnSaveNameClicked);
            }
        }
    }
}
