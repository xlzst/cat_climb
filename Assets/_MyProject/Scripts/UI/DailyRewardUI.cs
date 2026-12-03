using System;
using UnityEngine;
using UnityEngine.UI;

namespace MyProject.UI
{
    /// <summary>
    /// 7-Day Daily Login Streak popup.
    /// Automatically checks local date on Main Menu entry and offers escalating Fish Coin rewards
    /// to drive Day-1 to Day-7 retention.
    /// </summary>
    public class DailyRewardUI : MonoBehaviour
    {
        public static DailyRewardUI Instance { get; private set; }

        public bool IsOpen => panelGo != null && panelGo.activeSelf;

        public static readonly int[] DayRewards = { 25, 40, 60, 80, 100, 150, 250 };

        private GameObject panelGo;
        private RectTransform modalCardRect;
        private Coroutine cardPopCoroutine;
        private Text titleText;
        private Text subtitleText;
        private Button claimButton;
        private Text claimButtonText;
        private readonly Image[] dayCardBgs = new Image[7];
        private readonly Text[] dayLabels = new Text[7];
        private readonly Text[] rewardLabels = new Text[7];
        private readonly Text[] dayStatusTexts = new Text[7];

        private int currentRewardDayIndex = 0; // 0..6 (Day 1..7)
        private bool canClaimToday = false;

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
            }
            else if (Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            EnsureUIHierarchy();
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        /// <summary>
        /// Checks if today's login reward has not yet been claimed, and if so, opens the popup.
        /// </summary>
        public void CheckAndPromptIfAvailable()
        {
            EvaluateStreakState();
            if (canClaimToday)
            {
                Show();
            }
        }

        private void EvaluateStreakState()
        {
            var save = SaveData.Current;
            string todayStr = SaveData.GetTodayDateKey();

            if (save.lastLoginRewardDate == todayStr)
            {
                canClaimToday = false;
                currentRewardDayIndex = Mathf.Clamp(save.loginStreakDay - 1, 0, 6);
                return;
            }

            canClaimToday = true;

            // Check if yesterday was the last claim date to continue streak
            string yesterdayStr = DateTime.Now.AddDays(-1).ToString("yyyyMMdd");
            if (save.lastLoginRewardDate == yesterdayStr && save.loginStreakDay >= 1 && save.loginStreakDay < 7)
            {
                currentRewardDayIndex = save.loginStreakDay; // Next day in 0..6
            }
            else
            {
                // Start new 7-day cycle at Day 1 (index 0)
                currentRewardDayIndex = 0;
            }
        }

        private void Update()
        {
            if (panelGo != null && panelGo.activeSelf && canClaimToday &&
                currentRewardDayIndex >= 0 && currentRewardDayIndex < dayCardBgs.Length &&
                dayCardBgs[currentRewardDayIndex] != null)
            {
                float s = 1f + Mathf.Sin(Time.unscaledTime * 4.5f) * 0.025f;
                dayCardBgs[currentRewardDayIndex].transform.localScale = new Vector3(s, s, 1f);
            }
        }

        public void Show()
        {
            EnsureUIHierarchy();
            EvaluateStreakState();
            if (panelGo != null)
            {
                panelGo.SetActive(true);
            }
            RefreshVisuals();

            if (cardPopCoroutine != null) StopCoroutine(cardPopCoroutine);
            if (modalCardRect != null && gameObject.activeInHierarchy)
            {
                cardPopCoroutine = StartCoroutine(PopCardRoutine(modalCardRect));
            }
        }

        public void Hide()
        {
            if (cardPopCoroutine != null)
            {
                StopCoroutine(cardPopCoroutine);
                cardPopCoroutine = null;
            }
            if (modalCardRect != null)
            {
                modalCardRect.localScale = Vector3.one;
            }
            for (int i = 0; i < dayCardBgs.Length; i++)
            {
                if (dayCardBgs[i] != null) dayCardBgs[i].transform.localScale = Vector3.one;
            }
            if (panelGo != null)
            {
                panelGo.SetActive(false);
            }
        }

        private System.Collections.IEnumerator PopCardRoutine(RectTransform target)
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

        public void RefreshLocalizedUI()
        {
            if (panelGo == null) return;
            EvaluateStreakState();
            RefreshVisuals();
        }

        private void RefreshVisuals()
        {
            int displayDay = currentRewardDayIndex + 1;
            int rewardAmount = DayRewards[currentRewardDayIndex];

            if (titleText != null)
            {
                titleText.text = Loc.Get("daily_title");
                UIStyleKit.StyleHeaderText(titleText, 48, UIStyleKit.TextDarkBrown, TextAnchor.MiddleCenter, addShadow: false);
                ApplyBestFit(titleText, 26, 48);
            }

            if (subtitleText != null)
            {
                subtitleText.text = canClaimToday
                    ? Loc.Format("daily_sub_ready", displayDay)
                    : Loc.Format("daily_sub_tomorrow", (displayDay % 7) + 1);
                UIStyleKit.StyleBodyText(subtitleText, 23, UIStyleKit.TextMutedBrown, TextAnchor.MiddleCenter, FontStyle.Bold);
                ApplyBestFit(subtitleText, 15, 23);
            }

            for (int i = 0; i < 7; i++)
            {
                if (dayLabels[i] != null)
                {
                    dayLabels[i].text = Loc.Format("daily_day_num", i + 1);
                    UIStyleKit.StyleBodyText(dayLabels[i], 24, UIStyleKit.TextDarkBrown, TextAnchor.MiddleLeft, FontStyle.Bold);
                    ApplyBestFit(dayLabels[i], 15, 24);
                }
                if (rewardLabels[i] != null)
                {
                    rewardLabels[i].text = Loc.Format("daily_reward_fish", DayRewards[i]);
                    UIStyleKit.StyleBodyText(rewardLabels[i], 26, UIStyleKit.AccentGoldDark, TextAnchor.MiddleLeft, FontStyle.Bold);
                    ApplyBestFit(rewardLabels[i], 16, 26);
                }

                if (dayCardBgs[i] == null || dayStatusTexts[i] == null) continue;
                dayCardBgs[i].transform.localScale = Vector3.one;

                if (i < currentRewardDayIndex || (!canClaimToday && i == currentRewardDayIndex))
                {
                    // Already claimed
                    UIStyleKit.StyleInsetSlot(dayCardBgs[i], new Color(0.88f, 0.96f, 0.90f, 1f));
                    dayStatusTexts[i].text = Loc.Get("daily_claimed");
                    UIStyleKit.StyleBodyText(dayStatusTexts[i], 21, UIStyleKit.AccentMintDark, TextAnchor.MiddleRight, FontStyle.Bold);
                }
                else if (i == currentRewardDayIndex && canClaimToday)
                {
                    // Today's active reward
                    UIStyleKit.StyleCreamCard(dayCardBgs[i], goldHighlight: true);
                    dayStatusTexts[i].text = Loc.Get("daily_today");
                    UIStyleKit.StyleBodyText(dayStatusTexts[i], 21, UIStyleKit.AccentCoral, TextAnchor.MiddleRight, FontStyle.Bold);
                }
                else
                {
                    // Future day
                    UIStyleKit.StyleInsetSlot(dayCardBgs[i], UIStyleKit.CreamSecondaryBg);
                    dayStatusTexts[i].text = i == 6 ? Loc.Get("daily_mega") : Loc.Get("daily_locked");
                    UIStyleKit.StyleBodyText(dayStatusTexts[i], 21, UIStyleKit.TextMutedBrown, TextAnchor.MiddleRight, FontStyle.Bold);
                }
                ApplyBestFit(dayStatusTexts[i], 14, 21);
            }

            if (claimButton != null)
            {
                UIStyleKit.StyleButton(claimButton, canClaimToday ? UIStyleKit.AccentMint : UIStyleKit.AccentGold);
                claimButton.interactable = true;
            }
            if (claimButtonText != null)
            {
                claimButtonText.text = canClaimToday
                    ? Loc.Format("daily_claim_cta", rewardAmount)
                    : Loc.Get("daily_awesome");
                UIStyleKit.StyleButtonText(
                    claimButtonText,
                    32,
                    canClaimToday ? UIStyleKit.TextOnDark : UIStyleKit.TextDarkBrown,
                    useDisplayFont: true,
                    addOutline: canClaimToday);
                ApplyBestFit(claimButtonText, 18, 32);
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

        private void OnClaimClicked()
        {
            if (!canClaimToday)
            {
                AudioManager.Instance?.PlayClick();
                Hide();
                return;
            }

            int rewardAmount = DayRewards[currentRewardDayIndex];
            var save = SaveData.Current;
            save.lastLoginRewardDate = SaveData.GetTodayDateKey();
            save.loginStreakDay = currentRewardDayIndex + 1;
            SaveData.MarkDirty();

            if (GameManager.Instance != null)
            {
                GameManager.Instance.AddCoins(rewardAmount);
                GameManager.Instance.FlushSave();
            }
            else
            {
                SaveData.Flush();
            }

            canClaimToday = false;
            AudioManager.Instance?.PlayPurchase();
            Haptics.DoublePulse();
            if (FXManager.Instance != null && Camera.main != null)
            {
                FXManager.Instance.EmitCoinSparkle(Camera.main.transform.position + Vector3.forward * 2f);
            }

            Hide();
        }

        private void EnsureUIHierarchy()
        {
            if (panelGo != null) return;

            Canvas canvas = GetComponentInParent<Canvas>();
            if (canvas == null) canvas = FindFirstObjectByType<Canvas>();
            if (canvas == null) return;

            panelGo = new GameObject("DailyRewardPanel", typeof(RectTransform), typeof(Image));
            panelGo.transform.SetParent(canvas.transform, false);

            RectTransform fullRect = panelGo.GetComponent<RectTransform>();
            fullRect.anchorMin = Vector2.zero;
            fullRect.anchorMax = Vector2.one;
            fullRect.offsetMin = Vector2.zero;
            fullRect.offsetMax = Vector2.zero;

            Image dimBg = panelGo.GetComponent<Image>();
            dimBg.color = UIStyleKit.DimOverlayWarm;

            if (panelGo.GetComponent<SafeAreaFitter>() == null)
            {
                panelGo.AddComponent<SafeAreaFitter>();
            }

            // Center Gold-Framed Warm Cream Modal Card
            GameObject cardGo = new GameObject("RewardModalCard", typeof(RectTransform), typeof(Image));
            cardGo.transform.SetParent(panelGo.transform, false);
            modalCardRect = cardGo.GetComponent<RectTransform>();
            RectTransform cardRect = modalCardRect;
            cardRect.anchorMin = new Vector2(0.5f, 0.5f);
            cardRect.anchorMax = new Vector2(0.5f, 0.5f);
            cardRect.pivot = new Vector2(0.5f, 0.5f);
            cardRect.sizeDelta = new Vector2(880f, 1180f);

            Image cardImg = cardGo.GetComponent<Image>();
            UIStyleKit.StyleCreamCard(cardImg, goldHighlight: true);

            // Title
            titleText = CreateText(cardGo.transform, "Title", Loc.Get("daily_title"), 48, FontStyle.Bold, UIStyleKit.TextDarkBrown);
            UIStyleKit.StyleHeaderText(titleText, 48, UIStyleKit.TextDarkBrown, TextAnchor.MiddleCenter, addShadow: false);
            RectTransform titleRt = titleText.GetComponent<RectTransform>();
            titleRt.anchorMin = new Vector2(0.5f, 0.91f);
            titleRt.anchorMax = new Vector2(0.5f, 0.91f);
            titleRt.sizeDelta = new Vector2(800f, 70f);

            // Subtitle
            subtitleText = CreateText(cardGo.transform, "Subtitle", Loc.Format("daily_sub_ready", 1), 23, FontStyle.Bold, UIStyleKit.TextMutedBrown);
            RectTransform subRt = subtitleText.GetComponent<RectTransform>();
            subRt.anchorMin = new Vector2(0.5f, 0.84f);
            subRt.anchorMax = new Vector2(0.5f, 0.84f);
            subRt.sizeDelta = new Vector2(780f, 45f);

            // 7 Day Rows
            float startY = 0.75f;
            float stepY = 0.085f;
            for (int i = 0; i < 7; i++)
            {
                float rowY = startY - i * stepY;
                GameObject rowGo = new GameObject($"DayRow_{i + 1}", typeof(RectTransform), typeof(Image));
                rowGo.transform.SetParent(cardGo.transform, false);
                RectTransform rowRt = rowGo.GetComponent<RectTransform>();
                rowRt.anchorMin = new Vector2(0.5f, rowY);
                rowRt.anchorMax = new Vector2(0.5f, rowY);
                rowRt.sizeDelta = new Vector2(760f, 82f);

                dayCardBgs[i] = rowGo.GetComponent<Image>();
                UIStyleKit.StyleInsetSlot(dayCardBgs[i], UIStyleKit.CreamSecondaryBg);

                dayLabels[i] = CreateText(rowGo.transform, "DayLabel", Loc.Format("daily_day_num", i + 1), 24, FontStyle.Bold, UIStyleKit.TextDarkBrown, TextAnchor.MiddleLeft);
                RectTransform dlRt = dayLabels[i].GetComponent<RectTransform>();
                dlRt.anchorMin = new Vector2(0.06f, 0.5f);
                dlRt.anchorMax = new Vector2(0.06f, 0.5f);
                dlRt.pivot = new Vector2(0f, 0.5f);
                dlRt.sizeDelta = new Vector2(200f, 50f);

                UIStyleKit.EnsureIconChild(
                    rowGo.transform,
                    "FishIcon",
                    UIStyleKit.GetFishIcon(),
                    new Vector2(0.38f, 0.52f),
                    new Vector2(32f, 32f),
                    Color.white);

                rewardLabels[i] = CreateText(rowGo.transform, "RewardLabel", Loc.Format("daily_reward_fish", DayRewards[i]), 26, FontStyle.Bold, UIStyleKit.AccentGoldDark, TextAnchor.MiddleLeft);
                RectTransform rlRt = rewardLabels[i].GetComponent<RectTransform>();
                rlRt.anchorMin = new Vector2(0.42f, 0.5f);
                rlRt.anchorMax = new Vector2(0.42f, 0.5f);
                rlRt.pivot = new Vector2(0f, 0.5f);
                rlRt.sizeDelta = new Vector2(240f, 50f);

                dayStatusTexts[i] = CreateText(rowGo.transform, "StatusLabel", Loc.Get("daily_locked"), 21, FontStyle.Bold, UIStyleKit.TextMutedBrown, TextAnchor.MiddleRight);
                RectTransform stRt = dayStatusTexts[i].GetComponent<RectTransform>();
                stRt.anchorMin = new Vector2(0.94f, 0.5f);
                stRt.anchorMax = new Vector2(0.94f, 0.5f);
                stRt.pivot = new Vector2(1f, 0.5f);
                stRt.sizeDelta = new Vector2(220f, 50f);
            }

            // Claim CTA Button
            GameObject btnGo = new GameObject("ClaimRewardButton", typeof(RectTransform), typeof(Image), typeof(Button), typeof(ButtonPressFeedback));
            btnGo.transform.SetParent(cardGo.transform, false);
            RectTransform btnRt = btnGo.GetComponent<RectTransform>();
            btnRt.anchorMin = new Vector2(0.5f, 0.10f);
            btnRt.anchorMax = new Vector2(0.5f, 0.10f);
            btnRt.pivot = new Vector2(0.5f, 0.5f);
            btnRt.sizeDelta = new Vector2(540f, 102f);

            claimButton = btnGo.GetComponent<Button>();
            UIStyleKit.StyleButton(claimButton, UIStyleKit.AccentMint);
            claimButton.onClick.AddListener(OnClaimClicked);

            claimButtonText = CreateText(btnGo.transform, "ClaimBtnText", Loc.Format("daily_claim_cta", 25), 32, FontStyle.Bold, UIStyleKit.TextOnDark);
            UIStyleKit.StyleButtonText(claimButtonText, 32, UIStyleKit.TextOnDark, useDisplayFont: true, addOutline: true);
            RectTransform cbtRt = claimButtonText.GetComponent<RectTransform>();
            cbtRt.anchorMin = Vector2.zero;
            cbtRt.anchorMax = Vector2.one;
            cbtRt.offsetMin = new Vector2(18f, 4f);
            cbtRt.offsetMax = new Vector2(-18f, -4f);

            panelGo.SetActive(false);
        }

        private Text CreateText(Transform parent, string name, string content, int fontSize, FontStyle style, Color color, TextAnchor anchor = TextAnchor.MiddleCenter)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            Text txt = go.GetComponent<Text>();
            txt.text = content;
            UIStyleKit.StyleBodyText(txt, fontSize, color, anchor, style);
            return txt;
        }
    }
}
