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

        public bool IsOpen => missionPanel != null && missionPanel.activeSelf;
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
        private readonly List<CanvasGroup> cardCanvasGroups = new List<CanvasGroup>();
        private readonly List<GameObject> claimedBadges = new List<GameObject>();

        private Text headerCoinPillText;
        private Transform missionCabinetTr;
        private Transform cabinetInnerTrayTr;
        private ScrollRect missionScrollRect;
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

            int seed = 17;
            for (int i = 0; i < today.Length; i++)
            {
                seed = seed * 31 + today[i];
            }
            System.Random rng = new System.Random(seed);

            List<int> indices = new List<int>(MissionPool.Count);
            for (int i = 0; i < MissionPool.Count; i++) indices.Add(i);

            for (int i = indices.Count - 1; i > 0; i--)
            {
                int swapIdx = rng.Next(i + 1);
                int temp = indices[i];
                indices[i] = indices[swapIdx];
                indices[swapIdx] = temp;
            }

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

            UIStyleKit.ApplyWoodScreenBackdrop(missionPanel);

            // 1. Unified 104px Cozy Subscreen Header Bar + Golden Wood Coin Pill
            Transform coinPillTr = missionPanel.transform.Find("MissionCoinPill")
                ?? missionPanel.transform.Find("SubscreenHeaderBar/MissionCoinPill");
            if (coinPillTr == null)
            {
                GameObject pillGo = new GameObject("MissionCoinPill", typeof(RectTransform), typeof(Image));
                pillGo.transform.SetParent(missionPanel.transform, false);
                coinPillTr = pillGo.transform;

                GameObject txtGo = new GameObject("CoinValue", typeof(RectTransform), typeof(Text));
                txtGo.transform.SetParent(coinPillTr, false);
                RectTransform txtRt = txtGo.GetComponent<RectTransform>();
                txtRt.anchorMin = new Vector2(0.36f, 0f);
                txtRt.anchorMax = new Vector2(0.95f, 1f);
                txtRt.offsetMin = Vector2.zero;
                txtRt.offsetMax = Vector2.zero;

                headerCoinPillText = txtGo.GetComponent<Text>();
            }
            else if (headerCoinPillText == null)
            {
                headerCoinPillText = coinPillTr.Find("CoinValue")?.GetComponent<Text>();
            }

            Image pillImg = coinPillTr.GetComponent<Image>();
            UIStyleKit.StyleWoodCoinPill(pillImg);
            pillImg.raycastTarget = false;

            UIStyleKit.EnsureIconChild(
                coinPillTr,
                "FishIcon",
                UIStyleKit.GetFishIcon(),
                new Vector2(0.20f, 0.54f),
                new Vector2(36f, 36f),
                Color.white);

            if (headerCoinPillText != null)
            {
                UIStyleKit.StyleNumberText(headerCoinPillText, 28, UIStyleKit.TextOnDark, TextAnchor.MiddleLeft, onDarkBg: true);
            }

            RectTransform pillRt = coinPillTr.GetComponent<RectTransform>();
            pillRt.sizeDelta = new Vector2(236f, 68f);
            UIStyleKit.ConfigureSubscreenHeader(missionPanel.transform, backButton, titleText, Loc.Get("mission_title"), pillRt);

            // 2. Warm Cream Summary Banner Pill directly beneath header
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
                bannerRt.anchoredPosition = new Vector2(0f, -128f);
                bannerRt.sizeDelta = new Vector2(0f, 66f);
                UIStyleKit.StyleCreamPill(summaryBannerTr.GetComponent<Image>());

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
                UIStyleKit.StyleNumberText(summaryText, 22, UIStyleKit.TextDarkBrown, TextAnchor.MiddleCenter);
                summaryText.resizeTextForBestFit = true;
                summaryText.resizeTextMinSize = 15;
                summaryText.resizeTextMaxSize = 22;
            }

            // 3. Wood-Framed Mission Cabinet + Recessed Tray + Vertical ScrollRect
            EnsureMissionScrollCabinet();

            if (claimButtons.Count == 0)
            {
                Button[] foundBtns = missionPanel.GetComponentsInChildren<Button>(true);
                for (int i = 0; i < foundBtns.Length; i++)
                {
                    if (foundBtns[i] == backButton) continue;
                    if (foundBtns[i].name == "ClaimButton")
                    {
                        Transform card = foundBtns[i].transform.parent;
                        Text btnTxt = foundBtns[i].GetComponentInChildren<Text>(true);
                        Text progTxt = card != null ? card.Find("ProgressText")?.GetComponent<Text>() : null;
                        RegisterMissionCard(foundBtns[i], btnTxt, progTxt, "");
                    }
                }
            }

            if (claimButtons.Count == 0)
            {
                GameObject fallbackCard = CreateFallbackMissionCard(missionListContainerTr, 0);
                Button fbBtn = fallbackCard.transform.Find("ClaimButton")?.GetComponent<Button>();
                Text fbBtnTxt = fbBtn != null ? fbBtn.GetComponentInChildren<Text>(true) : null;
                Text fbProgTxt = fallbackCard.transform.Find("ProgressText")?.GetComponent<Text>();
                RegisterMissionCard(fbBtn, fbBtnTxt, fbProgTxt, "");
            }

            while (claimButtons.Count < DAILY_MISSION_COUNT && claimButtons.Count > 0)
            {
                Transform templateCard = claimButtons[0].transform.parent;
                if (templateCard == null) break;
                GameObject clonedCardGo = Instantiate(templateCard.gameObject, missionListContainerTr != null ? missionListContainerTr : missionPanel.transform);
                clonedCardGo.name = $"MissionCard_Slot_{claimButtons.Count}";
                Button clonedBtn = clonedCardGo.transform.Find("ClaimButton")?.GetComponent<Button>();
                Text clonedBtnTxt = clonedBtn != null ? clonedBtn.GetComponentInChildren<Text>(true) : null;
                Text clonedProgTxt = clonedCardGo.transform.Find("ProgressText")?.GetComponent<Text>();
                RegisterMissionCard(clonedBtn, clonedBtnTxt, clonedProgTxt, "");
            }

            for (int i = 0; i < claimButtons.Count; i++)
            {
                if (claimButtons[i] != null && claimButtons[i].transform.parent != null)
                {
                    UpgradeMissionCardLayout(claimButtons[i].transform.parent, i, claimButtons[i], i < progressTexts.Count ? progressTexts[i] : null);
                }
            }
        }

        private void EnsureMissionScrollCabinet()
        {
            if (missionPanel == null) return;

            missionCabinetTr = missionPanel.transform.Find("MissionCabinet");
            if (missionCabinetTr == null)
            {
                GameObject cabGo = new GameObject("MissionCabinet", typeof(RectTransform), typeof(Image));
                cabGo.transform.SetParent(missionPanel.transform, false);
                missionCabinetTr = cabGo.transform;
            }
            RectTransform cabRt = missionCabinetTr.GetComponent<RectTransform>();
            cabRt.anchorMin = new Vector2(0.04f, 0f);
            cabRt.anchorMax = new Vector2(0.96f, 1f);
            cabRt.offsetMin = new Vector2(0f, 56f);
            cabRt.offsetMax = new Vector2(0f, -208f);

            Image cabImg = missionCabinetTr.GetComponent<Image>();
            UIStyleKit.StyleWoodFrame(cabImg);
            cabImg.raycastTarget = false;

            cabinetInnerTrayTr = missionCabinetTr.Find("CabinetInnerTray");
            if (cabinetInnerTrayTr == null)
            {
                GameObject trayGo = new GameObject("CabinetInnerTray", typeof(RectTransform), typeof(Image));
                trayGo.transform.SetParent(missionCabinetTr, false);
                cabinetInnerTrayTr = trayGo.transform;
            }
            RectTransform trayRt = cabinetInnerTrayTr.GetComponent<RectTransform>();
            trayRt.anchorMin = Vector2.zero;
            trayRt.anchorMax = Vector2.one;
            trayRt.offsetMin = new Vector2(14f, 14f);
            trayRt.offsetMax = new Vector2(-14f, -14f);

            Image trayImg = cabinetInnerTrayTr.GetComponent<Image>();
            UIStyleKit.StyleWoodTray(trayImg);
            trayImg.raycastTarget = false;

            Transform scrollTr = cabinetInnerTrayTr.Find("MissionScrollView");
            if (scrollTr == null)
            {
                GameObject scrollGo = new GameObject("MissionScrollView", typeof(RectTransform), typeof(ScrollRect));
                scrollGo.transform.SetParent(cabinetInnerTrayTr, false);
                scrollTr = scrollGo.transform;
            }
            RectTransform scrollRt = scrollTr.GetComponent<RectTransform>();
            scrollRt.anchorMin = Vector2.zero;
            scrollRt.anchorMax = Vector2.one;
            scrollRt.offsetMin = new Vector2(6f, 6f);
            scrollRt.offsetMax = new Vector2(-6f, -6f);

            missionScrollRect = scrollTr.GetComponent<ScrollRect>();
            missionScrollRect.horizontal = false;
            missionScrollRect.vertical = true;
            missionScrollRect.movementType = ScrollRect.MovementType.Elastic;
            missionScrollRect.elasticity = 0.1f;
            missionScrollRect.inertia = true;
            missionScrollRect.decelerationRate = 0.135f;
            missionScrollRect.scrollSensitivity = 35f;

            Transform viewportTr = scrollTr.Find("Viewport");
            if (viewportTr == null)
            {
                GameObject vpGo = new GameObject("Viewport", typeof(RectTransform), typeof(Image), typeof(RectMask2D));
                vpGo.transform.SetParent(scrollTr, false);
                viewportTr = vpGo.transform;
            }
            RectTransform vpRt = viewportTr.GetComponent<RectTransform>();
            vpRt.anchorMin = Vector2.zero;
            vpRt.anchorMax = Vector2.one;
            vpRt.offsetMin = Vector2.zero;
            vpRt.offsetMax = Vector2.zero;

            Image vpImg = viewportTr.GetComponent<Image>();
            vpImg.sprite = null;
            vpImg.color = Color.clear;
            vpImg.raycastTarget = true;

            if (viewportTr.GetComponent<RectMask2D>() == null)
            {
                viewportTr.gameObject.AddComponent<RectMask2D>();
            }

            Transform existingList = viewportTr.Find("MissionListContainer")
                ?? missionPanel.transform.Find("MissionListContainer");
            if (existingList == null)
            {
                GameObject listGo = new GameObject("MissionListContainer", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
                listGo.transform.SetParent(viewportTr, false);
                existingList = listGo.transform;
            }
            else if (existingList.parent != viewportTr)
            {
                existingList.SetParent(viewportTr, false);
            }
            missionListContainerTr = existingList;

            RectTransform listRt = missionListContainerTr.GetComponent<RectTransform>();
            listRt.anchorMin = new Vector2(0f, 1f);
            listRt.anchorMax = new Vector2(1f, 1f);
            listRt.pivot = new Vector2(0.5f, 1f);
            listRt.anchoredPosition = Vector2.zero;
            listRt.sizeDelta = Vector2.zero;

            VerticalLayoutGroup vlg = missionListContainerTr.GetComponent<VerticalLayoutGroup>()
                ?? missionListContainerTr.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 14f;
            vlg.padding = new RectOffset(10, 10, 10, 14);
            vlg.childAlignment = TextAnchor.UpperCenter;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            ContentSizeFitter csf = missionListContainerTr.GetComponent<ContentSizeFitter>()
                ?? missionListContainerTr.gameObject.AddComponent<ContentSizeFitter>();
            csf.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            missionScrollRect.viewport = vpRt;
            missionScrollRect.content = listRt;
        }

        private static GameObject CreateFallbackMissionCard(Transform parent, int index)
        {
            GameObject cardGo = new GameObject($"MissionCard_Slot_{index}", typeof(RectTransform), typeof(Image));
            cardGo.transform.SetParent(parent, false);

            GameObject titleGo = new GameObject("MissionTitle", typeof(RectTransform), typeof(Text));
            titleGo.transform.SetParent(cardGo.transform, false);

            GameObject descGo = new GameObject("MissionDesc", typeof(RectTransform), typeof(Text));
            descGo.transform.SetParent(cardGo.transform, false);

            GameObject progGo = new GameObject("ProgressText", typeof(RectTransform), typeof(Text));
            progGo.transform.SetParent(cardGo.transform, false);

            GameObject btnGo = new GameObject("ClaimButton", typeof(RectTransform), typeof(Image), typeof(Button));
            btnGo.transform.SetParent(cardGo.transform, false);
            GameObject btnTxtGo = new GameObject("Label", typeof(RectTransform), typeof(Text));
            btnTxtGo.transform.SetParent(btnGo.transform, false);
            RectTransform btnTxtRt = btnTxtGo.GetComponent<RectTransform>();
            btnTxtRt.anchorMin = Vector2.zero;
            btnTxtRt.anchorMax = Vector2.one;
            btnTxtRt.offsetMin = Vector2.zero;
            btnTxtRt.offsetMax = Vector2.zero;

            return cardGo;
        }

        private static void EnsureSlotListSize<T>(List<T> list, int index, T value)
        {
            while (list.Count <= index)
            {
                list.Add(default(T));
            }
            list[index] = value;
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

            LayoutElement le = card.GetComponent<LayoutElement>() ?? card.gameObject.AddComponent<LayoutElement>();
            le.minHeight = 196f;
            le.preferredHeight = 208f;

            CanvasGroup cg = card.GetComponent<CanvasGroup>() ?? card.gameObject.AddComponent<CanvasGroup>();
            EnsureSlotListSize(cardCanvasGroups, index, cg);

            Image bgImg = card.GetComponent<Image>();
            EnsureSlotListSize(cardBgImages, index, bgImg);

            Text titleTxt = card.Find("MissionTitle")?.GetComponent<Text>();
            if (titleTxt != null)
            {
                RectTransform tRt = titleTxt.GetComponent<RectTransform>();
                tRt.anchorMin = new Vector2(0.035f, 0.65f);
                tRt.anchorMax = new Vector2(0.71f, 0.92f);
                tRt.pivot = new Vector2(0.5f, 0.5f);
                tRt.offsetMin = Vector2.zero;
                tRt.offsetMax = Vector2.zero;
                UIStyleKit.StyleBodyText(titleTxt, 26, UIStyleKit.TextDarkBrown, TextAnchor.MiddleLeft, FontStyle.Bold);
                titleTxt.resizeTextForBestFit = true;
                titleTxt.resizeTextMinSize = 18;
                titleTxt.resizeTextMaxSize = 26;
            }
            EnsureSlotListSize(cardTitleTexts, index, titleTxt);

            Text descTxt = card.Find("MissionDesc")?.GetComponent<Text>();
            if (descTxt != null)
            {
                RectTransform dRt = descTxt.GetComponent<RectTransform>();
                dRt.anchorMin = new Vector2(0.035f, 0.40f);
                dRt.anchorMax = new Vector2(0.71f, 0.64f);
                dRt.pivot = new Vector2(0.5f, 0.5f);
                dRt.offsetMin = Vector2.zero;
                dRt.offsetMax = Vector2.zero;
                UIStyleKit.StyleBodyText(descTxt, 19, UIStyleKit.TextMutedBrown, TextAnchor.MiddleLeft, FontStyle.Bold);
                descTxt.horizontalOverflow = HorizontalWrapMode.Wrap;
                descTxt.resizeTextForBestFit = true;
                descTxt.resizeTextMinSize = 14;
                descTxt.resizeTextMaxSize = 19;
            }
            EnsureSlotListSize(cardDescTexts, index, descTxt);

            // Mint-Green Beveled Progress Bar Track & Fill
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
            trackRt.anchorMin = new Vector2(0.035f, 0.11f);
            trackRt.anchorMax = new Vector2(0.71f, 0.36f);
            trackRt.pivot = new Vector2(0.5f, 0.5f);
            trackRt.offsetMin = Vector2.zero;
            trackRt.offsetMax = Vector2.zero;

            Image trackImg = trackTr.GetComponent<Image>();
            trackImg.sprite = UIStyleKit.GetProgressTrackSprite();
            trackImg.type = Image.Type.Sliced;
            trackImg.color = Color.white;
            trackImg.raycastTarget = false;

            Transform fillTr = trackTr.Find("ProgressBarFill");
            RectTransform fillRt = fillTr.GetComponent<RectTransform>();
            fillRt.anchorMin = new Vector2(0f, 0f);
            fillRt.anchorMax = new Vector2(0.5f, 1f);
            fillRt.offsetMin = new Vector2(4f, 4f);
            fillRt.offsetMax = new Vector2(-4f, -4f);

            Image fillImg = fillTr.GetComponent<Image>();
            fillImg.sprite = UIStyleKit.GetBevelBarFillSprite(UIStyleKit.AccentMint);
            fillImg.type = Image.Type.Sliced;
            fillImg.color = Color.white;
            fillImg.raycastTarget = false;

            EnsureSlotListSize(progressFillRects, index, fillRt);
            EnsureSlotListSize(progressFillImages, index, fillImg);

            if (progTxt != null)
            {
                progTxt.transform.SetAsLastSibling();
                RectTransform pRt = progTxt.GetComponent<RectTransform>();
                pRt.anchorMin = new Vector2(0.035f, 0.11f);
                pRt.anchorMax = new Vector2(0.71f, 0.36f);
                pRt.pivot = new Vector2(0.5f, 0.5f);
                pRt.offsetMin = Vector2.zero;
                pRt.offsetMax = Vector2.zero;
                UIStyleKit.StyleNumberText(progTxt, 20, UIStyleKit.TextOnDark, TextAnchor.MiddleCenter, onDarkBg: true);
            }

            if (claimBtn != null)
            {
                RectTransform bRt = claimBtn.GetComponent<RectTransform>();
                bRt.anchorMin = new Vector2(0.735f, 0.20f);
                bRt.anchorMax = new Vector2(0.965f, 0.80f);
                bRt.pivot = new Vector2(0.5f, 0.5f);
                bRt.offsetMin = Vector2.zero;
                bRt.offsetMax = Vector2.zero;

                Text btnTxt = claimBtn.GetComponentInChildren<Text>(true);
                if (btnTxt != null)
                {
                    UIStyleKit.StyleButtonText(btnTxt, 19, UIStyleKit.TextOnDark, useDisplayFont: false, addOutline: true);
                    btnTxt.resizeTextForBestFit = true;
                    btnTxt.resizeTextMinSize = 13;
                    btnTxt.resizeTextMaxSize = 19;
                }
            }

            // Lightweight CheckIcon + "CLAIMED" badge replacing heavy ClaimButton when claimed
            Transform badgeTr = card.Find("ClaimedBadge");
            if (badgeTr == null)
            {
                GameObject badgeGo = new GameObject("ClaimedBadge", typeof(RectTransform), typeof(Image));
                badgeGo.transform.SetParent(card, false);
                badgeTr = badgeGo.transform;

                UIStyleKit.EnsureIconChild(
                    badgeTr,
                    "CheckIcon",
                    UIStyleKit.GetCheckIcon(),
                    new Vector2(0.18f, 0.50f),
                    new Vector2(28f, 28f),
                    Color.white);

                GameObject lblGo = new GameObject("ClaimedText", typeof(RectTransform), typeof(Text));
                lblGo.transform.SetParent(badgeTr, false);
                RectTransform lblRt = lblGo.GetComponent<RectTransform>();
                lblRt.anchorMin = new Vector2(0.32f, 0.08f);
                lblRt.anchorMax = new Vector2(0.96f, 0.92f);
                lblRt.offsetMin = Vector2.zero;
                lblRt.offsetMax = Vector2.zero;

                Text lblTxt = lblGo.GetComponent<Text>();
                lblTxt.text = Loc.Get("mission_claimed");
                UIStyleKit.StyleBodyText(lblTxt, 19, UIStyleKit.AccentMintDark, TextAnchor.MiddleCenter, FontStyle.Bold);
                lblTxt.resizeTextForBestFit = true;
                lblTxt.resizeTextMinSize = 12;
                lblTxt.resizeTextMaxSize = 19;
            }

            RectTransform badgeRt = badgeTr.GetComponent<RectTransform>();
            badgeRt.anchorMin = new Vector2(0.735f, 0.24f);
            badgeRt.anchorMax = new Vector2(0.965f, 0.76f);
            badgeRt.pivot = new Vector2(0.5f, 0.5f);
            badgeRt.offsetMin = Vector2.zero;
            badgeRt.offsetMax = Vector2.zero;

            Image badgeImg = badgeTr.GetComponent<Image>();
            badgeImg.sprite = UIStyleKit.GetCreamCardSprite(UIStyleKit.AccentMintDark, new Color(0.91f, 0.96f, 0.91f, 1f), cornerAccents: false);
            badgeImg.type = Image.Type.Sliced;
            badgeImg.color = Color.white;
            badgeImg.raycastTarget = false;

            badgeTr.gameObject.SetActive(false);
            EnsureSlotListSize(claimedBadges, index, badgeTr.gameObject);
        }

        public void Show()
        {
            if (missionPanel != null)
            {
                missionPanel.SetActive(true);
            }

            RefreshUI();
            if (missionScrollRect != null)
            {
                missionScrollRect.verticalNormalizedPosition = 1f;
            }
        }

        public void Hide()
        {
            if (missionPanel != null)
            {
                missionPanel.SetActive(false);
            }
        }

        public void RefreshLocalizedUI()
        {
            if (missionPanel == null) return;
            if (titleText != null)
            {
                titleText.text = Loc.Get("mission_title");
                UIStyleKit.StyleHeaderText(titleText, 36, UIStyleKit.TextOnDark, TextAnchor.MiddleCenter, addShadow: true);
            }
            if (summaryText != null)
            {
                UIStyleKit.StyleNumberText(summaryText, 22, UIStyleKit.TextDarkBrown, TextAnchor.MiddleCenter);
            }
            if (headerCoinPillText != null)
            {
                UIStyleKit.StyleNumberText(headerCoinPillText, 28, UIStyleKit.TextOnDark, TextAnchor.MiddleLeft, onDarkBg: true);
            }
            for (int i = 0; i < cardTitleTexts.Count; i++)
            {
                if (cardTitleTexts[i] != null) UIStyleKit.StyleBodyText(cardTitleTexts[i], 26, UIStyleKit.TextDarkBrown, TextAnchor.MiddleLeft, FontStyle.Bold);
                if (i < cardDescTexts.Count && cardDescTexts[i] != null) UIStyleKit.StyleBodyText(cardDescTexts[i], 19, UIStyleKit.TextMutedBrown, TextAnchor.MiddleLeft, FontStyle.Bold);
                if (i < progressTexts.Count && progressTexts[i] != null) UIStyleKit.StyleNumberText(progressTexts[i], 20, UIStyleKit.TextOnDark, TextAnchor.MiddleCenter, onDarkBg: true);
            }
            RefreshUI();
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
                    cardTitleTexts[i].text = Loc.GetMissionTitle(mission.id, mission.title);
                }
                if (i < cardDescTexts.Count && cardDescTexts[i] != null)
                {
                    string locDesc = Loc.GetMissionDesc(mission.id, mission.description);
                    cardDescTexts[i].text = Loc.Format("mission_desc_reward", locDesc, mission.rewardCoins);
                }

                int displayProgress = Mathf.Min(currentProgress, mission.targetValue);
                float ratio = mission.targetValue > 0 ? Mathf.Clamp01((float)displayProgress / mission.targetValue) : 1f;

                if (i < progressFillRects.Count && progressFillRects[i] != null)
                {
                    progressFillRects[i].anchorMax = new Vector2(Mathf.Max(0.04f, ratio), 1f);
                }
                if (i < progressFillImages.Count && progressFillImages[i] != null)
                {
                    Color fillCol = isClaimed
                        ? Color.Lerp(UIStyleKit.AccentMint, UIStyleKit.CreamClaimedBg, 0.35f)
                        : UIStyleKit.AccentMint;
                    progressFillImages[i].sprite = UIStyleKit.GetBevelBarFillSprite(fillCol);
                    progressFillImages[i].type = Image.Type.Sliced;
                    progressFillImages[i].color = Color.white;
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

                // Clear Visual Hierarchy by State: Claimed (Alpha 0.75) vs Claimable (Gold frame + Coral CTA) vs In Progress
                if (i < cardCanvasGroups.Count && cardCanvasGroups[i] != null)
                {
                    cardCanvasGroups[i].alpha = isClaimed ? 0.75f : 1.0f;
                }

                if (i < cardBgImages.Count && cardBgImages[i] != null)
                {
                    if (isClaimed)
                    {
                        cardBgImages[i].sprite = UIStyleKit.GetClaimedCreamCardSprite();
                    }
                    else if (isCompleted)
                    {
                        cardBgImages[i].sprite = UIStyleKit.GetGoldCreamCardSprite();
                    }
                    else
                    {
                        cardBgImages[i].sprite = UIStyleKit.GetCreamCardSprite();
                    }
                    cardBgImages[i].type = Image.Type.Sliced;
                    cardBgImages[i].color = Color.white;
                }

                GameObject badgeGo = i < claimedBadges.Count ? claimedBadges[i] : null;
                Button btn = i < claimButtons.Count ? claimButtons[i] : null;
                Text btnTxt = i < claimButtonTexts.Count ? claimButtonTexts[i] : null;

                if (isClaimed)
                {
                    if (btn != null) btn.gameObject.SetActive(false);
                    if (badgeGo != null)
                    {
                        badgeGo.SetActive(true);
                        Text badgeTxt = badgeGo.transform.Find("ClaimedText")?.GetComponent<Text>();
                        if (badgeTxt != null)
                        {
                            badgeTxt.text = Loc.Get("mission_claimed");
                            UIStyleKit.StyleBodyText(badgeTxt, 19, UIStyleKit.AccentMintDark, TextAnchor.MiddleCenter, FontStyle.Bold);
                        }
                    }
                }
                else if (isCompleted)
                {
                    if (badgeGo != null) badgeGo.SetActive(false);
                    if (btn != null)
                    {
                        int slotIndex = i;
                        btn.gameObject.SetActive(true);
                        btn.onClick.RemoveAllListeners();
                        btn.onClick.AddListener(() => ClaimMissionBySlot(slotIndex));
                        btn.interactable = true;
                        UIStyleKit.StyleButton(btn, UIStyleKit.AccentCoral);
                    }
                    if (btnTxt != null)
                    {
                        btnTxt.text = Loc.Format("mission_claim_btn", mission.rewardCoins);
                        UIStyleKit.StyleButtonText(btnTxt, 19, UIStyleKit.TextOnDark, useDisplayFont: false, addOutline: true);
                    }
                }
                else
                {
                    if (badgeGo != null) badgeGo.SetActive(false);
                    if (btn != null)
                    {
                        int slotIndex = i;
                        btn.gameObject.SetActive(true);
                        btn.onClick.RemoveAllListeners();
                        btn.onClick.AddListener(() => ClaimMissionBySlot(slotIndex));
                        btn.interactable = false;

                        Image btnImg = btn.GetComponent<Image>();
                        if (btnImg != null)
                        {
                            btnImg.sprite = UIStyleKit.GetCreamCardSprite(null, UIStyleKit.CreamSecondaryBg, cornerAccents: false);
                            btnImg.type = Image.Type.Sliced;
                            btnImg.color = Color.white;
                        }
                        ColorBlock cb = btn.colors;
                        cb.disabledColor = Color.white;
                        btn.colors = cb;
                    }
                    if (btnTxt != null)
                    {
                        btnTxt.text = Loc.Format("mission_reward_chip", mission.rewardCoins);
                        UIStyleKit.StyleNumberText(btnTxt, 18, UIStyleKit.TextMutedBrown, TextAnchor.MiddleCenter);
                    }
                }
            }

            if (missionListContainerTr != null)
            {
                LayoutRebuilder.ForceRebuildLayoutImmediate(missionListContainerTr as RectTransform);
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

            summaryText.text = Loc.Format("mission_summary", completedCount, missions.Count, hours, mins);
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
                EnsureSlotListSize(cardTitleTexts, slotIndex, null);
                EnsureSlotListSize(cardDescTexts, slotIndex, null);
                EnsureSlotListSize(cardBgImages, slotIndex, null);
                EnsureSlotListSize(progressFillRects, slotIndex, null);
                EnsureSlotListSize(progressFillImages, slotIndex, null);
                EnsureSlotListSize(cardCanvasGroups, slotIndex, null);
                EnsureSlotListSize(claimedBadges, slotIndex, null);
            }

            if (claimBtn != null)
            {
                claimBtn.onClick.RemoveAllListeners();
                claimBtn.onClick.AddListener(() => ClaimMissionBySlot(slotIndex));
            }
        }
    }
}
