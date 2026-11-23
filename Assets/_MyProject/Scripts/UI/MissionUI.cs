using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace MyProject.UI
{
    [Serializable]
    public class MissionItem
    {
        public string id;
        public string title;
        public string description;
        public int targetValue;
        public string rewardText;
        public int rewardCoins;
        public MissionType type;
    }

    public enum MissionType
    {
        ReachHeight,
        PlayRuns,
        DefeatEnemies,
        CollectFishSingleRun,
        CollectFishDaily,
        WallKicksDaily,
        ReachCombo
    }

    public class MissionUI : MonoBehaviour
    {
        [Header("UI Panel References")]
        [SerializeField] private GameObject missionPanel;
        [SerializeField] private Text titleText;
        [SerializeField] private Text summaryText;
        [SerializeField] private Button backButton;

        public const int DAILY_MISSION_COUNT = 6;

        /// <summary>
        /// Master pool of 12 daily mission templates.
        /// Each calendar day (seeded by local yyyyMMdd), 6 distinct missions are deterministically selected.
        /// </summary>
        public static readonly List<MissionItem> MissionPool = new List<MissionItem>
        {
            new MissionItem { id = "climb_35", title = "Warmup Climb", description = "Reach 35m in height", targetValue = 35, rewardText = "50 Fish", rewardCoins = 50, type = MissionType.ReachHeight },
            new MissionItem { id = "climb_90", title = "Rooftop Sprinter", description = "Reach 90m in height", targetValue = 90, rewardText = "90 Fish", rewardCoins = 90, type = MissionType.ReachHeight },
            new MissionItem { id = "climb_180", title = "Stratosphere Cat", description = "Reach 180m in height", targetValue = 180, rewardText = "180 Fish", rewardCoins = 180, type = MissionType.ReachHeight },
            new MissionItem { id = "fish_run_12", title = "Snack Grabber", description = "Collect 12 Fish in one run", targetValue = 12, rewardText = "65 Fish", rewardCoins = 65, type = MissionType.CollectFishSingleRun },
            new MissionItem { id = "fish_daily_35", title = "Fish Feast", description = "Collect 35 Fish today", targetValue = 35, rewardText = "100 Fish", rewardCoins = 100, type = MissionType.CollectFishDaily },
            new MissionItem { id = "fish_daily_75", title = "Gourmet Hunter", description = "Collect 75 Fish today", targetValue = 75, rewardText = "160 Fish", rewardCoins = 160, type = MissionType.CollectFishDaily },
            new MissionItem { id = "kicks_20", title = "Wall Acrobat", description = "Perform 20 Wall-Kicks today", targetValue = 20, rewardText = "70 Fish", rewardCoins = 70, type = MissionType.WallKicksDaily },
            new MissionItem { id = "kicks_50", title = "Parkour Ninja", description = "Perform 50 Wall-Kicks today", targetValue = 50, rewardText = "130 Fish", rewardCoins = 130, type = MissionType.WallKicksDaily },
            new MissionItem { id = "combo_5", title = "Rhythm Jumper", description = "Reach a 5x Jump Combo", targetValue = 5, rewardText = "80 Fish", rewardCoins = 80, type = MissionType.ReachCombo },
            new MissionItem { id = "combo_9", title = "Unstoppable Flow", description = "Reach a 9x Jump Combo", targetValue = 9, rewardText = "140 Fish", rewardCoins = 140, type = MissionType.ReachCombo },
            new MissionItem { id = "runs_3", title = "Persistent Paws", description = "Play 3 climb runs today", targetValue = 3, rewardText = "60 Fish", rewardCoins = 60, type = MissionType.PlayRuns },
            new MissionItem { id = "mice_3", title = "Mouse Patrol", description = "Defeat 3 Enemy Mice today", targetValue = 3, rewardText = "120 Fish", rewardCoins = 120, type = MissionType.DefeatEnemies }
        };

        private static string cachedDayKey = "";
        private static readonly List<MissionItem> activeDailyMissions = new List<MissionItem>(DAILY_MISSION_COUNT);

        public static List<MissionItem> AvailableMissions
        {
            get
            {
                EnsureDailyMissionsGenerated();
                return activeDailyMissions;
            }
        }

        private readonly List<Button> claimButtons = new List<Button>();
        private readonly List<Text> claimButtonTexts = new List<Text>();
        private readonly List<Text> progressTexts = new List<Text>();
        private readonly List<Text> cardTitleTexts = new List<Text>();
        private readonly List<Text> cardDescTexts = new List<Text>();
        private readonly List<Image> cardBgImages = new List<Image>();
        private readonly List<RectTransform> progressFillRects = new List<RectTransform>();
        private readonly List<Image> progressFillImages = new List<Image>();
        private Text headerCoinPillText;
        private Transform missionListContainerTr;

        private float timerRefreshAccumulator = 0f;

        public static void EnsureDailyMissionsGenerated()
        {
            SaveData.CheckDailyReset();
            string today = SaveData.GetTodayDateKey();
            if (cachedDayKey == today && activeDailyMissions.Count == DAILY_MISSION_COUNT)
            {
                return;
            }

            cachedDayKey = today;
            activeDailyMissions.Clear();

            // Deterministic hash from yyyyMMdd
            int seed = 17;
            for (int i = 0; i < today.Length; i++)
            {
                seed = seed * 31 + today[i];
            }
            System.Random rng = new System.Random(seed);

            // Pick DAILY_MISSION_COUNT (6) varied missions from MissionPool
            List<int> indices = new List<int>(MissionPool.Count);
            for (int i = 0; i < MissionPool.Count; i++) indices.Add(i);

            // Fisher-Yates shuffle with deterministic seed
            for (int i = indices.Count - 1; i > 0; i--)
            {
                int swapIdx = rng.Next(i + 1);
                int temp = indices[i];
                indices[i] = indices[swapIdx];
                indices[swapIdx] = temp;
            }

            // First pass: prefer distinct MissionTypes so the daily slots feel varied
            HashSet<MissionType> usedTypes = new HashSet<MissionType>();
            for (int i = 0; i < indices.Count && activeDailyMissions.Count < DAILY_MISSION_COUNT; i++)
            {
                MissionItem candidate = MissionPool[indices[i]];
                if (!usedTypes.Contains(candidate.type))
                {
                    usedTypes.Add(candidate.type);
                    activeDailyMissions.Add(candidate);
                }
            }

            // Fallback fill up to DAILY_MISSION_COUNT
            for (int i = 0; i < indices.Count && activeDailyMissions.Count < DAILY_MISSION_COUNT; i++)
            {
                MissionItem candidate = MissionPool[indices[i]];
                if (!activeDailyMissions.Contains(candidate))
                {
                    activeDailyMissions.Add(candidate);
                }
            }
        }

        public static int GetMissionProgress(MissionItem mission)
        {
            var save = SaveData.Current;
            int bestMetersAllTime = GameManager.Instance != null ? GameManager.Instance.BestMeters : save.bestMeters;

            return mission.type switch
            {
                MissionType.ReachHeight => Mathf.Max(save.dailyBestMeters, bestMetersAllTime),
                MissionType.PlayRuns => Mathf.Max(save.dailyRunsPlayed, PlayerPrefs.GetInt("CatClimb_TotalRuns", 0)),
                MissionType.DefeatEnemies => Mathf.Max(save.dailyMiceDefeated, PlayerPrefs.GetInt("CatClimb_DefeatedEnemies", 0)),
                MissionType.CollectFishSingleRun => save.dailyMaxFishSingleRun,
                MissionType.CollectFishDaily => save.dailyFishCollected,
                MissionType.WallKicksDaily => save.dailyWallKicks,
                MissionType.ReachCombo => save.dailyMaxCombo,
                _ => 0
            };
        }

        public static bool IsMissionClaimed(string missionId)
        {
            return SaveData.IsDailyMissionClaimed(missionId) ||
                   PlayerPrefs.GetInt($"CatClimb_Mission_Claimed_{missionId}", 0) == 1;
        }

        public static int GetClaimableMissionCount()
        {
            var missions = AvailableMissions;
            int count = 0;
            for (int i = 0; i < missions.Count; i++)
            {
                var m = missions[i];
                if (!IsMissionClaimed(m.id) && GetMissionProgress(m) >= m.targetValue)
                {
                    count++;
                }
            }
            return count;
        }

        private void Awake()
        {
            if (backButton != null)
            {
                backButton.onClick.AddListener(OnBackClicked);
            }
            CacheDynamicCardLabelsIfNeeded();
        }

        private void Update()
        {
            if (missionPanel == null || !missionPanel.activeSelf) return;

            timerRefreshAccumulator += Time.unscaledDeltaTime;
            if (timerRefreshAccumulator >= 1.0f)
            {
                timerRefreshAccumulator = 0f;
                if (SaveData.CheckDailyReset())
                {
                    RefreshUI();
                }
                else
                {
                    UpdateSummaryHeader();
                }
            }
        }

        private void CacheDynamicCardLabelsIfNeeded()
        {
            if (missionPanel == null) return;

            if (missionPanel.GetComponent<SafeAreaFitter>() == null)
            {
                missionPanel.AddComponent<SafeAreaFitter>();
            }

            Image panelBg = missionPanel.GetComponent<Image>();
            if (panelBg != null)
            {
                panelBg.color = new Color(0.06f, 0.08f, 0.14f, 0.97f);
            }

            // 1. Unified 104px Subscreen Header Bar + Top-Right Coin Pill
            Transform coinPillTr = missionPanel.transform.Find("MissionCoinPill")
                ?? missionPanel.transform.Find("SubscreenHeaderBar/MissionCoinPill");
            if (coinPillTr == null)
            {
                GameObject pillGo = new GameObject("MissionCoinPill", typeof(RectTransform), typeof(Image));
                pillGo.transform.SetParent(missionPanel.transform, false);
                coinPillTr = pillGo.transform;

                RectTransform rt = pillGo.GetComponent<RectTransform>();
                rt.sizeDelta = new Vector2(236f, 68f);

                Image img = pillGo.GetComponent<Image>();
                UIStyleKit.StylePanel(img, UIStyleKit.PanelBgDark);
                img.raycastTarget = false;

                UIStyleKit.EnsureIconChild(
                    coinPillTr,
                    "FishIcon",
                    UIStyleKit.GetFishIcon(),
                    new Vector2(0.19f, 0.52f),
                    new Vector2(36f, 36f),
                    Color.white);

                GameObject txtGo = new GameObject("CoinValue", typeof(RectTransform), typeof(Text));
                txtGo.transform.SetParent(coinPillTr, false);
                RectTransform txtRt = txtGo.GetComponent<RectTransform>();
                txtRt.anchorMin = new Vector2(0.36f, 0f);
                txtRt.anchorMax = new Vector2(0.95f, 1f);
                txtRt.offsetMin = Vector2.zero;
                txtRt.offsetMax = Vector2.zero;

                headerCoinPillText = txtGo.GetComponent<Text>();
                UIStyleKit.StyleText(headerCoinPillText, 26, UIStyleKit.AccentGold, true, TextAnchor.MiddleLeft);
            }
            else if (headerCoinPillText == null)
            {
                headerCoinPillText = coinPillTr.Find("CoinValue")?.GetComponent<Text>();
            }

            RectTransform pillRt = coinPillTr.GetComponent<RectTransform>();
            pillRt.sizeDelta = new Vector2(236f, 68f);
            UIStyleKit.ConfigureSubscreenHeader(missionPanel.transform, backButton, titleText, "DAILY MISSIONS", pillRt);

            // 2. Top-Stretched Summary Banner Pill directly beneath header
            if (summaryText != null)
            {
                Transform summaryBannerTr = missionPanel.transform.Find("SummaryBannerCard");
                if (summaryBannerTr == null)
                {
                    GameObject bannerGo = new GameObject("SummaryBannerCard", typeof(RectTransform), typeof(Image));
                    bannerGo.transform.SetParent(missionPanel.transform, false);
                    summaryBannerTr = bannerGo.transform;
                }
                RectTransform bannerRt = summaryBannerTr.GetComponent<RectTransform>();
                bannerRt.anchorMin = new Vector2(0.04f, 1f);
                bannerRt.anchorMax = new Vector2(0.96f, 1f);
                bannerRt.pivot = new Vector2(0.5f, 1f);
                bannerRt.anchoredPosition = new Vector2(0f, -130f);
                bannerRt.sizeDelta = new Vector2(0f, 68f);
                UIStyleKit.StylePanel(summaryBannerTr.GetComponent<Image>(), UIStyleKit.PanelBgDark);

                if (summaryText.transform.parent != summaryBannerTr)
                {
                    summaryText.transform.SetParent(summaryBannerTr, false);
                }
                RectTransform sumRt = summaryText.GetComponent<RectTransform>();
                if (sumRt != null)
                {
                    sumRt.anchorMin = new Vector2(0.03f, 0.08f);
                    sumRt.anchorMax = new Vector2(0.97f, 0.92f);
                    sumRt.pivot = new Vector2(0.5f, 0.5f);
                    sumRt.offsetMin = Vector2.zero;
                    sumRt.offsetMax = Vector2.zero;
                }
                UIStyleKit.StyleText(summaryText, 23, UIStyleKit.AccentCyan, true, TextAnchor.MiddleCenter);
            }

            // 3. Responsive Stretch Vertical Container filling the remaining portrait space
            missionListContainerTr = missionPanel.transform.Find("MissionListContainer");
            if (missionListContainerTr == null)
            {
                GameObject listGo = new GameObject("MissionListContainer", typeof(RectTransform), typeof(VerticalLayoutGroup));
                listGo.transform.SetParent(missionPanel.transform, false);
                missionListContainerTr = listGo.transform;
            }
            RectTransform listRt = missionListContainerTr.GetComponent<RectTransform>();
            listRt.anchorMin = new Vector2(0.04f, 0f);
            listRt.anchorMax = new Vector2(0.96f, 1f);
            listRt.offsetMin = new Vector2(0f, 64f);
            listRt.offsetMax = new Vector2(0f, -214f);

            VerticalLayoutGroup vlg = missionListContainerTr.GetComponent<VerticalLayoutGroup>();
            if (vlg == null) vlg = missionListContainerTr.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 12f;
            vlg.padding = new RectOffset(0, 0, 0, 0);
            vlg.childAlignment = TextAnchor.UpperCenter;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = true;

            if (claimButtons.Count == 0)
            {
                Button[] foundBtns = missionPanel.GetComponentsInChildren<Button>(true);
                for (int i = 0; i < foundBtns.Length; i++)
                {
                    if (foundBtns[i] == backButton) continue;
                    if (foundBtns[i].name == "ClaimButton")
                    {
                        Transform card = foundBtns[i].transform.parent;
                        Text btnTxt = foundBtns[i].GetComponentInChildren<Text>();
                        Text progTxt = card != null ? card.Find("ProgressText")?.GetComponent<Text>() : null;
                        RegisterMissionCard(foundBtns[i], btnTxt, progTxt, "");
                    }
                }
            }

            while (claimButtons.Count < DAILY_MISSION_COUNT && claimButtons.Count > 0)
            {
                Transform templateCard = claimButtons[0].transform.parent;
                if (templateCard == null) break;
                GameObject clonedCardGo = Instantiate(templateCard.gameObject, missionListContainerTr != null ? missionListContainerTr : missionPanel.transform);
                clonedCardGo.name = $"MissionCard_Slot_{claimButtons.Count}";
                Button clonedBtn = clonedCardGo.transform.Find("ClaimButton")?.GetComponent<Button>();
                Text clonedBtnTxt = clonedBtn != null ? clonedBtn.GetComponentInChildren<Text>() : null;
                Text clonedProgTxt = clonedCardGo.transform.Find("ProgressText")?.GetComponent<Text>();
                RegisterMissionCard(clonedBtn, clonedBtnTxt, clonedProgTxt, "");
            }

            if (cardTitleTexts.Count < claimButtons.Count)
            {
                cardTitleTexts.Clear();
                cardDescTexts.Clear();
                cardBgImages.Clear();
                progressFillRects.Clear();
                progressFillImages.Clear();

                for (int i = 0; i < claimButtons.Count; i++)
                {
                    if (claimButtons[i] != null && claimButtons[i].transform.parent != null)
                    {
                        Transform card = claimButtons[i].transform.parent;
                        UpgradeMissionCardLayout(card, i, claimButtons[i], progressTexts[i]);
                    }
                    else
                    {
                        cardTitleTexts.Add(null);
                        cardDescTexts.Add(null);
                        cardBgImages.Add(null);
                        progressFillRects.Add(null);
                        progressFillImages.Add(null);
                    }
                }
            }
        }

        private void UpgradeMissionCardLayout(Transform card, int index, Button claimBtn, Text progTxt)
        {
            if (missionListContainerTr != null && card.parent != missionListContainerTr)
            {
                card.SetParent(missionListContainerTr, false);
            }

            RectTransform cardRt = card.GetComponent<RectTransform>();
            if (cardRt != null)
            {
                cardRt.localScale = Vector3.one;
                cardRt.anchorMin = Vector2.zero;
                cardRt.anchorMax = Vector2.one;
                cardRt.offsetMin = Vector2.zero;
                cardRt.offsetMax = Vector2.zero;
            }

            Image bgImg = card.GetComponent<Image>();
            cardBgImages.Add(bgImg);

            Text titleTxt = card.Find("MissionTitle")?.GetComponent<Text>();
            if (titleTxt != null)
            {
                RectTransform tRt = titleTxt.GetComponent<RectTransform>();
                tRt.anchorMin = new Vector2(0.035f, 0.62f);
                tRt.anchorMax = new Vector2(0.735f, 0.92f);
                tRt.pivot = new Vector2(0.5f, 0.5f);
                tRt.offsetMin = Vector2.zero;
                tRt.offsetMax = Vector2.zero;
                UIStyleKit.StyleText(titleTxt, 24, UIStyleKit.TextPrimary, true, TextAnchor.MiddleLeft);
            }
            cardTitleTexts.Add(titleTxt);

            Text descTxt = card.Find("MissionDesc")?.GetComponent<Text>();
            if (descTxt != null)
            {
                RectTransform dRt = descTxt.GetComponent<RectTransform>();
                dRt.anchorMin = new Vector2(0.035f, 0.38f);
                dRt.anchorMax = new Vector2(0.735f, 0.62f);
                dRt.pivot = new Vector2(0.5f, 0.5f);
                dRt.offsetMin = Vector2.zero;
                dRt.offsetMax = Vector2.zero;
                UIStyleKit.StyleText(descTxt, 18, UIStyleKit.TextSecondary, true, TextAnchor.MiddleLeft);
            }
            cardDescTexts.Add(descTxt);

            // Visual Progress Bar Track & Fill
            Transform trackTr = card.Find("ProgressBarTrack");
            if (trackTr == null)
            {
                GameObject trackGo = new GameObject("ProgressBarTrack", typeof(RectTransform), typeof(Image));
                trackGo.transform.SetParent(card, false);
                trackTr = trackGo.transform;

                GameObject fillGo = new GameObject("ProgressBarFill", typeof(RectTransform), typeof(Image));
                fillGo.transform.SetParent(trackTr, false);
            }

            RectTransform trackRt = trackTr.GetComponent<RectTransform>();
            trackRt.anchorMin = new Vector2(0.035f, 0.10f);
            trackRt.anchorMax = new Vector2(0.735f, 0.34f);
            trackRt.pivot = new Vector2(0.5f, 0.5f);
            trackRt.offsetMin = Vector2.zero;
            trackRt.offsetMax = Vector2.zero;

            Image trackImg = trackTr.GetComponent<Image>();
            UIStyleKit.StyleInsetSlot(trackImg, UIStyleKit.InsetBgDark);

            Transform fillTr = trackTr.Find("ProgressBarFill");
            RectTransform fillRt = fillTr.GetComponent<RectTransform>();
            fillRt.anchorMin = new Vector2(0f, 0f);
            fillRt.anchorMax = new Vector2(0.5f, 1f);
            fillRt.offsetMin = new Vector2(4f, 4f);
            fillRt.offsetMax = new Vector2(-4f, -4f);

            Image fillImg = fillTr.GetComponent<Image>();
            fillImg.sprite = UIStyleKit.GetBarFillSprite();
            fillImg.type = Image.Type.Sliced;
            fillImg.raycastTarget = false;

            progressFillRects.Add(fillRt);
            progressFillImages.Add(fillImg);

            if (progTxt != null)
            {
                progTxt.transform.SetAsLastSibling();
                RectTransform pRt = progTxt.GetComponent<RectTransform>();
                pRt.anchorMin = new Vector2(0.035f, 0.10f);
                pRt.anchorMax = new Vector2(0.735f, 0.34f);
                pRt.pivot = new Vector2(0.5f, 0.5f);
                pRt.offsetMin = Vector2.zero;
                pRt.offsetMax = Vector2.zero;
                UIStyleKit.StyleText(progTxt, 17, Color.white, true, TextAnchor.MiddleCenter);
            }

            if (claimBtn != null)
            {
                RectTransform bRt = claimBtn.GetComponent<RectTransform>();
                bRt.anchorMin = new Vector2(0.76f, 0.24f);
                bRt.anchorMax = new Vector2(0.96f, 0.76f);
                bRt.pivot = new Vector2(0.5f, 0.5f);
                bRt.offsetMin = Vector2.zero;
                bRt.offsetMax = Vector2.zero;

                Text btnTxt = claimBtn.GetComponentInChildren<Text>();
                if (btnTxt != null)
                {
                    UIStyleKit.StyleText(btnTxt, 18, Color.white, true, TextAnchor.MiddleCenter);
                    btnTxt.resizeTextForBestFit = true;
                    btnTxt.resizeTextMinSize = 13;
                    btnTxt.resizeTextMaxSize = 18;
                }
            }
        }

        public void Show()
        {
            if (missionPanel != null)
            {
                missionPanel.SetActive(true);
            }

            RefreshUI();
        }

        public void Hide()
        {
            if (missionPanel != null)
            {
                missionPanel.SetActive(false);
            }
        }

        public void RefreshUI()
        {
            EnsureDailyMissionsGenerated();
            CacheDynamicCardLabelsIfNeeded();

            int totalCoins = GameManager.Instance != null ? GameManager.Instance.TotalCoins : PlayerPrefs.GetInt(GameManager.COINS_KEY, 0);
            if (headerCoinPillText != null)
            {
                headerCoinPillText.text = $"{totalCoins}";
            }

            var missions = AvailableMissions;

            for (int i = 0; i < missions.Count; i++)
            {
                var mission = missions[i];
                int currentProgress = GetMissionProgress(mission);
                bool isClaimed = IsMissionClaimed(mission.id);
                bool isCompleted = currentProgress >= mission.targetValue;

                if (i < cardTitleTexts.Count && cardTitleTexts[i] != null)
                {
                    cardTitleTexts[i].text = mission.title;
                }
                if (i < cardDescTexts.Count && cardDescTexts[i] != null)
                {
                    cardDescTexts[i].text = $"{mission.description}  •  Reward: +{mission.rewardCoins} Fish";
                }

                int displayProgress = Mathf.Min(currentProgress, mission.targetValue);
                float ratio = mission.targetValue > 0 ? Mathf.Clamp01((float)displayProgress / mission.targetValue) : 1f;

                if (i < progressFillRects.Count && progressFillRects[i] != null)
                {
                    progressFillRects[i].anchorMax = new Vector2(Mathf.Max(0.04f, ratio), 1f);
                }
                if (i < progressFillImages.Count && progressFillImages[i] != null)
                {
                    progressFillImages[i].color = isClaimed
                        ? new Color(0.28f, 0.56f, 0.38f, 1f)
                        : (isCompleted ? UIStyleKit.BtnGreen : new Color(0.22f, 0.68f, 0.96f, 1f));
                }

                if (i < progressTexts.Count && progressTexts[i] != null)
                {
                    if (mission.type == MissionType.ReachHeight)
                    {
                        progressTexts[i].text = $"{displayProgress}m / {mission.targetValue}m";
                    }
                    else if (mission.type == MissionType.ReachCombo)
                    {
                        progressTexts[i].text = $"{displayProgress}x / {mission.targetValue}x";
                    }
                    else
                    {
                        progressTexts[i].text = $"{displayProgress} / {mission.targetValue}";
                    }
                }

                if (i < cardBgImages.Count && cardBgImages[i] != null)
                {
                    Color cardTint = isClaimed
                        ? new Color(0.12f, 0.16f, 0.22f, 0.94f)
                        : (isCompleted ? new Color(0.18f, 0.28f, 0.36f, 0.98f) : UIStyleKit.PanelBgLight);
                    UIStyleKit.StylePanel(cardBgImages[i], cardTint, highlighted: isCompleted && !isClaimed);
                }

                if (i < claimButtonTexts.Count && claimButtonTexts[i] != null)
                {
                    if (isClaimed)
                    {
                        claimButtonTexts[i].text = "CLAIMED";
                        claimButtonTexts[i].color = new Color(0.70f, 0.92f, 0.76f, 1f);
                    }
                    else if (isCompleted)
                    {
                        claimButtonTexts[i].text = $"CLAIM +{mission.rewardCoins}";
                        claimButtonTexts[i].color = Color.white;
                    }
                    else
                    {
                        claimButtonTexts[i].text = $"+{mission.rewardCoins} FISH";
                        claimButtonTexts[i].color = UIStyleKit.AccentGold;
                    }
                }

                if (i < claimButtons.Count && claimButtons[i] != null)
                {
                    int slotIndex = i;
                    claimButtons[i].onClick.RemoveAllListeners();
                    claimButtons[i].onClick.AddListener(() => ClaimMissionBySlot(slotIndex));

                    claimButtons[i].interactable = isCompleted && !isClaimed;
                    Color btnColor = isClaimed
                        ? UIStyleKit.BtnSlate
                        : (isCompleted ? UIStyleKit.BtnGreen : new Color(0.20f, 0.24f, 0.36f, 1f));
                    UIStyleKit.StyleButton(claimButtons[i], btnColor);
                }
            }

            UpdateSummaryHeader();
        }

        private void UpdateSummaryHeader()
        {
            if (summaryText == null) return;

            var missions = AvailableMissions;
            int completedCount = 0;
            for (int i = 0; i < missions.Count; i++)
            {
                if (IsMissionClaimed(missions[i].id))
                {
                    completedCount++;
                }
            }

            DateTime now = DateTime.Now;
            DateTime nextMidnight = now.Date.AddDays(1);
            TimeSpan remaining = nextMidnight - now;
            int hours = Mathf.Max(0, (int)remaining.TotalHours);
            int mins = Mathf.Max(0, remaining.Minutes);

            summaryText.text = $"COMPLETED: {completedCount}/{missions.Count}   •   RESETS IN {hours:D2}h {mins:D2}m";
        }

        private void ClaimMissionBySlot(int slotIndex)
        {
            var missions = AvailableMissions;
            if (slotIndex < 0 || slotIndex >= missions.Count) return;
            ClaimMission(missions[slotIndex].id);
        }

        public void ClaimMission(string missionId)
        {
            var mission = AvailableMissions.Find(m => m.id == missionId) ?? MissionPool.Find(m => m.id == missionId);
            if (mission == null || IsMissionClaimed(missionId)) return;

            if (mission.rewardCoins > 0 && GameManager.Instance != null)
            {
                GameManager.Instance.AddCoins(mission.rewardCoins);
            }

            SaveData.MarkDailyMissionClaimed(missionId);
            Debug.Log($"[MissionUI] Claimed daily mission reward for: {missionId} (+{mission.rewardCoins} Fish Coins)");
            AudioManager.Instance?.PlayPurchase();
            Haptics.DoublePulse();
            RefreshUI();
        }

        private void OnBackClicked()
        {
            AudioManager.Instance?.PlayClick();
            Hide();
            if (UIManager.Instance != null)
            {
                UIManager.Instance.HideMissions();
            }
        }

        public void RegisterMissionCard(Button claimBtn, Text claimBtnTxt, Text progressTxt, string missionId)
        {
            int slotIndex = claimButtons.Count;
            claimButtons.Add(claimBtn);
            claimButtonTexts.Add(claimBtnTxt);
            progressTexts.Add(progressTxt);

            if (claimBtn != null && claimBtn.transform.parent != null)
            {
                Transform card = claimBtn.transform.parent;
                UpgradeMissionCardLayout(card, slotIndex, claimBtn, progressTxt);
            }
            else
            {
                cardTitleTexts.Add(null);
                cardDescTexts.Add(null);
                cardBgImages.Add(null);
                progressFillRects.Add(null);
                progressFillImages.Add(null);
            }

            if (claimBtn != null)
            {
                claimBtn.onClick.RemoveAllListeners();
                claimBtn.onClick.AddListener(() => ClaimMissionBySlot(slotIndex));
            }
        }
    }
}
