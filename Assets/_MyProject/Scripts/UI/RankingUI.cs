using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;

namespace MyProject.UI
{
    [Serializable]
    public class RankingEntry
    {
        public string playerName;
        public int score;
        public bool isUser;
        public string skinId;
        public string subtitle;

        public RankingEntry(string name, int scoreVal, bool user = false, string skin = "orange", string sub = "")
        {
            playerName = name;
            score = scoreVal;
            isUser = user;
            skinId = string.IsNullOrEmpty(skin) ? "orange" : skin;
            subtitle = sub ?? "";
        }
    }

    public class RankingUI : MonoBehaviour
    {
        public enum RankingTab
        {
            OfflinePersonal = 0,
            OnlineGlobal = 1
        }

        [Header("UI Panel References")]
        [SerializeField] private GameObject rankingPanel;

        public bool IsOpen => rankingPanel != null && rankingPanel.activeSelf;
        public bool IsNameModalOpen => nameModalGo != null && nameModalGo.activeSelf;
        [SerializeField] private Text titleText;
        [SerializeField] private Text userRankText;
        [SerializeField] private Button backButton;

        [Header("Optional Keyless Public Leaderboard Endpoint")]
        [Tooltip("Optional public JSON endpoint URL for online score sync (leave empty for built-in Global Season ladder).")]
        [SerializeField] private string onlineLeaderboardEndpointUrl = "";

        private readonly List<Text> rankNumTexts = new List<Text>();
        private readonly List<Text> nameTexts = new List<Text>();
        private readonly List<Text> subTexts = new List<Text>();
        private readonly List<Text> scoreTexts = new List<Text>();
        private readonly List<Image> cardBackgrounds = new List<Image>();
        private readonly List<Image> rankBadgeBgs = new List<Image>();
        private readonly List<Image> avatarIcons = new List<Image>();

        private RankingTab activeTab = RankingTab.OfflinePersonal;

        private Transform cabinetTr;
        private Transform cabinetInnerTrayTr;
        private ScrollRect rankingScrollRect;
        private Transform rankCardsContainerTr;
        private Button tabOfflineBtn;
        private Button tabOnlineBtn;
        private Button editNameBtn;
        private Text statusSubheaderText;

        // Nickname Editor Modal elements
        private GameObject nameModalGo;
        private InputField nameInputField;

        private Coroutine syncCoroutine;
        private bool isOnlineSyncing = false;

        private GameObject onlineAuthGateGo;
        private Text onlineAuthTitleText;
        private Text onlineAuthSubText;
        private Button googleSignInBtn;

        public static event Action OnGoogleSignInRequested;

        private List<RankingEntry> remoteSyncedEntries = null;

        private void Awake()
        {
            if (backButton != null)
            {
                backButton.onClick.AddListener(OnBackClicked);
            }
            EnsurePixelRankingLayout();
        }

        private void EnsurePixelRankingLayout()
        {
            if (rankingPanel == null) return;

            UIStyleKit.ApplyWoodScreenBackdrop(rankingPanel);

            // 1. Unified Subscreen Header Bar (Coral Back Button, Wooden Signboard Title, Gold Edit Name Button)
            Transform statusTr = rankingPanel.transform.Find("RankingStatusSubheader")
                ?? rankingPanel.transform.Find("SubscreenHeaderBar/RankingStatusSubheader");
            if (statusTr == null)
            {
                GameObject statusGo = new GameObject("RankingStatusSubheader", typeof(RectTransform), typeof(Text));
                statusGo.transform.SetParent(rankingPanel.transform, false);
                statusTr = statusGo.transform;
            }
            statusSubheaderText = statusTr.GetComponent<Text>();
            UIStyleKit.StyleNumberText(statusSubheaderText, 18, UIStyleKit.TextOnDark, TextAnchor.MiddleCenter, onDarkBg: true);

            EnsureEditNameButton();
            RectTransform editNameRt = editNameBtn != null ? editNameBtn.GetComponent<RectTransform>() : null;
            if (editNameRt != null)
            {
                editNameRt.sizeDelta = new Vector2(204f, 68f);
            }
            UIStyleKit.ConfigureSubscreenHeader(rankingPanel.transform, backButton, titleText, Loc.Get("ranking_title"), editNameRt, statusSubheaderText);

            // 2. Connected 2-Tab Wood Ranking Cabinet & Vertical ScrollRect
            EnsureRankingCabinetAndTabs();

            // 3. Discover existing scene cards
            if (rankNumTexts.Count == 0)
            {
                for (int i = 0; i < 7; i++)
                {
                    Transform cardTr = rankingPanel.transform.Find($"RankCard_{i}");
                    if (cardTr == null && cabinetTr != null)
                    {
                        cardTr = cabinetTr.Find($"RankCard_{i}");
                    }
                    if (cardTr == null && rankCardsContainerTr != null)
                    {
                        cardTr = rankCardsContainerTr.Find($"RankCard_{i}");
                    }
                    if (cardTr == null) continue;
                    Text rTxt = cardTr.Find("RankNum")?.GetComponent<Text>();
                    Text nTxt = cardTr.Find("PlayerName")?.GetComponent<Text>();
                    Text sTxt = (cardTr.Find("Score") ?? cardTr.Find("ScoreText"))?.GetComponent<Text>();
                    Image bgImg = cardTr.GetComponent<Image>();
                    RegisterRankingCard(rTxt, nTxt, sTxt, bgImg);
                }
            }

            // Ensure all registered cards live inside RankCardsContainer with proper LayoutElement sizing
            for (int i = 0; i < cardBackgrounds.Count; i++)
            {
                if (cardBackgrounds[i] != null)
                {
                    UpgradeRankCardLayout(
                        i,
                        i < rankNumTexts.Count ? rankNumTexts[i] : null,
                        i < nameTexts.Count ? nameTexts[i] : null,
                        i < scoreTexts.Count ? scoreTexts[i] : null,
                        cardBackgrounds[i]);
                }
            }

            EnsureOnlineAuthGatePanel();
            EnsureNameEditModal();
        }

        private void EnsureEditNameButton()
        {
            Transform btnTr = rankingPanel.transform.Find("EditClimberNameButton")
                ?? rankingPanel.transform.Find("SubscreenHeaderBar/EditClimberNameButton");
            if (btnTr == null)
            {
                GameObject btnGo = new GameObject("EditClimberNameButton", typeof(RectTransform), typeof(Image), typeof(Button));
                btnGo.transform.SetParent(rankingPanel.transform, false);
                btnTr = btnGo.transform;

                GameObject lblGo = new GameObject("Label", typeof(RectTransform), typeof(Text));
                lblGo.transform.SetParent(btnTr, false);
                RectTransform lblRt = lblGo.GetComponent<RectTransform>();
                lblRt.anchorMin = Vector2.zero;
                lblRt.anchorMax = Vector2.one;
                lblRt.offsetMin = new Vector2(8f, 4f);
                lblRt.offsetMax = new Vector2(-8f, -2f);
            }

            RectTransform rt = btnTr.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(204f, 68f);

            editNameBtn = btnTr.GetComponent<Button>();
            editNameBtn.onClick.RemoveAllListeners();
            editNameBtn.onClick.AddListener(OpenNameEditModal);
            UIStyleKit.StyleButton(editNameBtn, UIStyleKit.AccentGold);

            Text label = btnTr.Find("Label")?.GetComponent<Text>();
            if (label != null)
            {
                string curName = SaveData.Current != null && !string.IsNullOrEmpty(SaveData.Current.playerName)
                    ? SaveData.Current.playerName
                    : "YOU";
                label.text = curName;
                UIStyleKit.StyleButtonText(label, 21, UIStyleKit.TextDarkBrown, useDisplayFont: false, addOutline: false);
                label.resizeTextForBestFit = true;
                label.resizeTextMinSize = 14;
                label.resizeTextMaxSize = 22;
            }
        }

        private void EnsureRankingCabinetAndTabs()
        {
            cabinetTr = rankingPanel.transform.Find("RankingCabinet");
            if (cabinetTr == null)
            {
                GameObject cabGo = new GameObject("RankingCabinet", typeof(RectTransform), typeof(Image));
                cabGo.transform.SetParent(rankingPanel.transform, false);
                cabinetTr = cabGo.transform;
            }

            RectTransform cabRt = cabinetTr.GetComponent<RectTransform>();
            cabRt.anchorMin = new Vector2(0.04f, 0f);
            cabRt.anchorMax = new Vector2(0.96f, 1f);
            cabRt.pivot = new Vector2(0.5f, 0.5f);
            cabRt.offsetMin = new Vector2(0f, 56f);
            cabRt.offsetMax = new Vector2(0f, -216f);
            UIStyleKit.StyleWoodFrame(cabinetTr.GetComponent<Image>());

            // Hide legacy pagination footer if present
            Transform legacyPageBar = cabinetTr.Find("RankingPageBar");
            if (legacyPageBar != null)
            {
                legacyPageBar.gameObject.SetActive(false);
            }

            // Inner recessed wooden tray filling the cabinet beneath UserRankBannerCard
            cabinetInnerTrayTr = cabinetTr.Find("CabinetInnerTray");
            if (cabinetInnerTrayTr == null)
            {
                GameObject trayGo = new GameObject("CabinetInnerTray", typeof(RectTransform), typeof(Image));
                trayGo.transform.SetParent(cabinetTr, false);
                cabinetInnerTrayTr = trayGo.transform;
                cabinetInnerTrayTr.SetAsFirstSibling();
            }
            RectTransform trayRt = cabinetInnerTrayTr.GetComponent<RectTransform>();
            trayRt.anchorMin = Vector2.zero;
            trayRt.anchorMax = Vector2.one;
            trayRt.pivot = new Vector2(0.5f, 0.5f);
            trayRt.offsetMin = new Vector2(14f, 14f);
            trayRt.offsetMax = new Vector2(-14f, -86f);
            Image trayImg = cabinetInnerTrayTr.GetComponent<Image>();
            UIStyleKit.StyleWoodTray(trayImg);
            trayImg.raycastTarget = false;

            EnsureRankingScrollView();

            // Connected 2-Tab Bar mounted flush on the top rim of RankingCabinet
            Transform tabsBarTr = cabinetTr.Find("RankingTabsBar");
            if (tabsBarTr == null)
            {
                GameObject tabsGo = new GameObject("RankingTabsBar", typeof(RectTransform));
                tabsGo.transform.SetParent(cabinetTr, false);
                tabsBarTr = tabsGo.transform;
            }
            RectTransform tabsRt = tabsBarTr.GetComponent<RectTransform>();
            tabsRt.anchorMin = new Vector2(0f, 1f);
            tabsRt.anchorMax = new Vector2(1f, 1f);
            tabsRt.pivot = new Vector2(0.5f, 0f);
            tabsRt.anchoredPosition = new Vector2(0f, -6f);
            tabsRt.sizeDelta = new Vector2(0f, 74f);

            tabOfflineBtn = CreateOrGetFolderTab(tabsBarTr, "Tab_Offline", Loc.Get("ranking_tab_offline"), UIStyleKit.GetTrophyIcon(), 0, () => SelectTab(RankingTab.OfflinePersonal));
            tabOnlineBtn = CreateOrGetFolderTab(tabsBarTr, "Tab_Online", Loc.Get("ranking_tab_online"), UIStyleKit.GetSparkleIcon(), 1, () => SelectTab(RankingTab.OnlineGlobal));

            // Warm Cream Context Banner inside top of RankingCabinet
            if (userRankText != null)
            {
                Transform bannerTr = rankingPanel.transform.Find("UserRankBannerCard") ?? cabinetTr.Find("UserRankBannerCard");
                if (bannerTr == null)
                {
                    GameObject bannerGo = new GameObject("UserRankBannerCard", typeof(RectTransform), typeof(Image));
                    bannerTr = bannerGo.transform;
                }
                bannerTr.SetParent(cabinetTr, false);
                RectTransform bannerRt = bannerTr.GetComponent<RectTransform>();
                bannerRt.anchorMin = new Vector2(0.02f, 1f);
                bannerRt.anchorMax = new Vector2(0.98f, 1f);
                bannerRt.pivot = new Vector2(0.5f, 1f);
                bannerRt.anchoredPosition = new Vector2(0f, -14f);
                bannerRt.sizeDelta = new Vector2(0f, 64f);
                UIStyleKit.StylePanel(bannerTr.GetComponent<Image>(), UIStyleKit.CreamSecondaryBg);

                userRankText.transform.SetParent(bannerTr, false);
                RectTransform urRt = userRankText.GetComponent<RectTransform>();
                urRt.anchorMin = Vector2.zero;
                urRt.anchorMax = Vector2.one;
                urRt.offsetMin = new Vector2(16f, 2f);
                urRt.offsetMax = new Vector2(-16f, -2f);
                UIStyleKit.StyleNumberText(userRankText, 21, UIStyleKit.TextDarkBrown, TextAnchor.MiddleCenter);
                userRankText.resizeTextForBestFit = true;
                userRankText.resizeTextMinSize = 14;
                userRankText.resizeTextMaxSize = 21;
            }
        }

        private void EnsureRankingScrollView()
        {
            if (cabinetInnerTrayTr == null) return;

            Transform scrollTr = cabinetInnerTrayTr.Find("RankingScrollView");
            if (scrollTr == null)
            {
                GameObject scrollGo = new GameObject("RankingScrollView", typeof(RectTransform), typeof(ScrollRect));
                scrollGo.transform.SetParent(cabinetInnerTrayTr, false);
                scrollTr = scrollGo.transform;
            }
            RectTransform scrollRt = scrollTr.GetComponent<RectTransform>();
            scrollRt.anchorMin = Vector2.zero;
            scrollRt.anchorMax = Vector2.one;
            scrollRt.offsetMin = new Vector2(6f, 6f);
            scrollRt.offsetMax = new Vector2(-6f, -6f);

            rankingScrollRect = scrollTr.GetComponent<ScrollRect>();
            rankingScrollRect.horizontal = false;
            rankingScrollRect.vertical = true;
            rankingScrollRect.movementType = ScrollRect.MovementType.Elastic;
            rankingScrollRect.elasticity = 0.1f;
            rankingScrollRect.inertia = true;
            rankingScrollRect.decelerationRate = 0.135f;
            rankingScrollRect.scrollSensitivity = 35f;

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

            // Reparent existing RankCardsContainer into Viewport if it lived directly under CabinetInnerTray
            Transform existingContainer = viewportTr.Find("RankCardsContainer")
                ?? cabinetInnerTrayTr.Find("RankCardsContainer");
            if (existingContainer == null)
            {
                GameObject listGo = new GameObject("RankCardsContainer", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
                listGo.transform.SetParent(viewportTr, false);
                existingContainer = listGo.transform;
            }
            else if (existingContainer.parent != viewportTr)
            {
                existingContainer.SetParent(viewportTr, false);
            }
            rankCardsContainerTr = existingContainer;

            RectTransform listRt = rankCardsContainerTr.GetComponent<RectTransform>();
            listRt.anchorMin = new Vector2(0f, 1f);
            listRt.anchorMax = new Vector2(1f, 1f);
            listRt.pivot = new Vector2(0.5f, 1f);
            listRt.anchoredPosition = Vector2.zero;
            listRt.sizeDelta = Vector2.zero;

            VerticalLayoutGroup vlg = rankCardsContainerTr.GetComponent<VerticalLayoutGroup>()
                ?? rankCardsContainerTr.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 12f;
            vlg.padding = new RectOffset(10, 10, 10, 14);
            vlg.childAlignment = TextAnchor.UpperCenter;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            ContentSizeFitter csf = rankCardsContainerTr.GetComponent<ContentSizeFitter>()
                ?? rankCardsContainerTr.gameObject.AddComponent<ContentSizeFitter>();
            csf.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            rankingScrollRect.viewport = vpRt;
            rankingScrollRect.content = listRt;
        }

        private Button CreateOrGetFolderTab(Transform parent, string name, string title, Sprite iconSprite, int tabIndex, UnityEngine.Events.UnityAction onClick)
        {
            Transform tr = parent.Find(name);
            if (tr == null)
            {
                GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
                go.transform.SetParent(parent, false);
                tr = go.transform;

                GameObject lblGo = new GameObject("Label", typeof(RectTransform), typeof(Text));
                lblGo.transform.SetParent(tr, false);
                RectTransform lblRt = lblGo.GetComponent<RectTransform>();
                lblRt.anchorMin = new Vector2(0.22f, 0.08f);
                lblRt.anchorMax = new Vector2(0.94f, 0.94f);
                lblRt.offsetMin = Vector2.zero;
                lblRt.offsetMax = Vector2.zero;
            }

            RectTransform rt = tr.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(tabIndex * 0.5f, 0f);
            rt.anchorMax = new Vector2((tabIndex + 1) * 0.5f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.offsetMin = new Vector2(5f, 0f);
            rt.offsetMax = new Vector2(-5f, 0f);
            rt.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, 68f);

            UIStyleKit.EnsureIconChild(tr, "TabIcon", iconSprite, new Vector2(0.14f, 0.52f), new Vector2(34f, 34f), Color.white);

            Button btn = tr.GetComponent<Button>();
            btn.onClick.RemoveAllListeners();
            btn.onClick.AddListener(onClick);

            Text lbl = tr.Find("Label")?.GetComponent<Text>();
            if (lbl != null)
            {
                lbl.text = title;
                UIStyleKit.StyleButtonText(lbl, 23, UIStyleKit.TextDarkBrown, useDisplayFont: false, addOutline: false);
                lbl.alignment = TextAnchor.MiddleLeft;
            }

            return btn;
        }

        private void EnsureRankCardPoolCount(int neededCount)
        {
            if (rankCardsContainerTr == null) return;

            if (cardBackgrounds.Count == 0)
            {
                GameObject fallbackGo = CreateFallbackRankCardObject(rankCardsContainerTr, 0);
                Text rTxt = fallbackGo.transform.Find("RankNum")?.GetComponent<Text>();
                Text nTxt = fallbackGo.transform.Find("PlayerName")?.GetComponent<Text>();
                Text sTxt = fallbackGo.transform.Find("Score")?.GetComponent<Text>();
                Image bgImg = fallbackGo.GetComponent<Image>();
                RegisterRankingCard(rTxt, nTxt, sTxt, bgImg);
            }

            while (cardBackgrounds.Count < neededCount)
            {
                GameObject clonedGo = Instantiate(cardBackgrounds[0].gameObject, rankCardsContainerTr);
                clonedGo.name = $"RankCard_{cardBackgrounds.Count}";
                Text rTxt = clonedGo.transform.Find("RankNum")?.GetComponent<Text>();
                Text nTxt = clonedGo.transform.Find("PlayerName")?.GetComponent<Text>();
                Text sTxt = (clonedGo.transform.Find("Score") ?? clonedGo.transform.Find("ScoreText"))?.GetComponent<Text>();
                Image bgImg = clonedGo.GetComponent<Image>();
                RegisterRankingCard(rTxt, nTxt, sTxt, bgImg);
            }
        }

        private static GameObject CreateFallbackRankCardObject(Transform parent, int index)
        {
            GameObject cardGo = new GameObject($"RankCard_{index}", typeof(RectTransform), typeof(Image));
            cardGo.transform.SetParent(parent, false);

            GameObject rankNumGo = new GameObject("RankNum", typeof(RectTransform), typeof(Text));
            rankNumGo.transform.SetParent(cardGo.transform, false);

            GameObject nameGo = new GameObject("PlayerName", typeof(RectTransform), typeof(Text));
            nameGo.transform.SetParent(cardGo.transform, false);

            GameObject scoreGo = new GameObject("Score", typeof(RectTransform), typeof(Text));
            scoreGo.transform.SetParent(cardGo.transform, false);

            return cardGo;
        }

        private void UpgradeRankCardLayout(int index, Text rankTxt, Text nameTxt, Text scoreTxt, Image bgImg)
        {
            if (bgImg == null) return;
            Transform cardTr = bgImg.transform;

            Transform containerTarget = rankCardsContainerTr != null ? rankCardsContainerTr : cabinetTr;
            if (containerTarget != null && cardTr.parent != containerTarget)
            {
                cardTr.SetParent(containerTarget, false);
            }

            RectTransform cardRt = cardTr.GetComponent<RectTransform>();
            if (cardRt != null)
            {
                cardRt.localScale = Vector3.one;
                cardRt.anchorMin = Vector2.zero;
                cardRt.anchorMax = Vector2.one;
                cardRt.offsetMin = Vector2.zero;
                cardRt.offsetMax = Vector2.zero;
            }

            LayoutElement le = cardTr.GetComponent<LayoutElement>() ?? cardTr.gameObject.AddComponent<LayoutElement>();
            le.minHeight = 124f;
            le.preferredHeight = 132f;

            // 1. Rank Medal Badge Slot (Left)
            Transform badgeTr = cardTr.Find("RankBadgeBg");
            if (badgeTr == null)
            {
                GameObject badgeGo = new GameObject("RankBadgeBg", typeof(RectTransform), typeof(Image));
                badgeGo.transform.SetParent(cardTr, false);
                badgeTr = badgeGo.transform;
                if (rankTxt != null)
                {
                    badgeTr.SetSiblingIndex(rankTxt.transform.GetSiblingIndex());
                }
            }
            RectTransform badgeRt = badgeTr.GetComponent<RectTransform>();
            badgeRt.anchorMin = new Vector2(0.018f, 0.14f);
            badgeRt.anchorMax = new Vector2(0.148f, 0.86f);
            badgeRt.pivot = new Vector2(0.5f, 0.5f);
            badgeRt.offsetMin = Vector2.zero;
            badgeRt.offsetMax = Vector2.zero;

            Image badgeImg = badgeTr.GetComponent<Image>();
            badgeImg.raycastTarget = false;
            UIStyleKit.StyleInsetSlot(badgeImg, UIStyleKit.CreamSecondaryBg);
            while (rankBadgeBgs.Count <= index) rankBadgeBgs.Add(null);
            rankBadgeBgs[index] = badgeImg;

            if (rankTxt != null)
            {
                RectTransform rRt = rankTxt.GetComponent<RectTransform>();
                rRt.anchorMin = new Vector2(0.018f, 0.14f);
                rRt.anchorMax = new Vector2(0.148f, 0.86f);
                rRt.pivot = new Vector2(0.5f, 0.5f);
                rRt.offsetMin = Vector2.zero;
                rRt.offsetMax = Vector2.zero;
                UIStyleKit.StyleNumberText(rankTxt, 26, UIStyleKit.TextDarkBrown, TextAnchor.MiddleCenter);
            }

            // 2. Cat Breed Avatar Wooden Cubby Slot
            Transform avatarSlotTr = cardTr.Find("CatAvatarSlot");
            if (avatarSlotTr == null)
            {
                GameObject slotGo = new GameObject("CatAvatarSlot", typeof(RectTransform), typeof(Image));
                slotGo.transform.SetParent(cardTr, false);
                avatarSlotTr = slotGo.transform;

                GameObject iconGo = new GameObject("AvatarIcon", typeof(RectTransform), typeof(Image));
                iconGo.transform.SetParent(avatarSlotTr, false);
                RectTransform iconRt = iconGo.GetComponent<RectTransform>();
                iconRt.anchorMin = new Vector2(0.10f, 0.10f);
                iconRt.anchorMax = new Vector2(0.90f, 0.90f);
                iconRt.offsetMin = Vector2.zero;
                iconRt.offsetMax = Vector2.zero;
            }
            RectTransform slotRt = avatarSlotTr.GetComponent<RectTransform>();
            slotRt.anchorMin = new Vector2(0.162f, 0.14f);
            slotRt.anchorMax = new Vector2(0.252f, 0.86f);
            slotRt.pivot = new Vector2(0.5f, 0.5f);
            slotRt.offsetMin = Vector2.zero;
            slotRt.offsetMax = Vector2.zero;
            UIStyleKit.StyleWoodCubby(avatarSlotTr.GetComponent<Image>());

            Image avatarImg = avatarSlotTr.Find("AvatarIcon")?.GetComponent<Image>();
            if (avatarImg != null)
            {
                avatarImg.preserveAspect = true;
                avatarImg.raycastTarget = false;
            }
            while (avatarIcons.Count <= index) avatarIcons.Add(null);
            avatarIcons[index] = avatarImg;

            // 3. Primary Name Text & Secondary Sub-Stats Line (no harsh outline on cream!)
            if (nameTxt != null)
            {
                RectTransform nRt = nameTxt.GetComponent<RectTransform>();
                nRt.anchorMin = new Vector2(0.270f, 0.50f);
                nRt.anchorMax = new Vector2(0.745f, 0.90f);
                nRt.pivot = new Vector2(0.5f, 0.5f);
                nRt.offsetMin = Vector2.zero;
                nRt.offsetMax = Vector2.zero;
                UIStyleKit.StyleBodyText(nameTxt, 24, UIStyleKit.TextDarkBrown, TextAnchor.MiddleLeft, FontStyle.Bold);
                nameTxt.resizeTextForBestFit = true;
                nameTxt.resizeTextMinSize = 16;
                nameTxt.resizeTextMaxSize = 24;
            }

            Transform subTr = cardTr.Find("SubStatsText");
            if (subTr == null)
            {
                GameObject subGo = new GameObject("SubStatsText", typeof(RectTransform), typeof(Text));
                subGo.transform.SetParent(cardTr, false);
                subTr = subGo.transform;
            }
            RectTransform subRt = subTr.GetComponent<RectTransform>();
            subRt.anchorMin = new Vector2(0.270f, 0.10f);
            subRt.anchorMax = new Vector2(0.745f, 0.48f);
            subRt.pivot = new Vector2(0.5f, 0.5f);
            subRt.offsetMin = Vector2.zero;
            subRt.offsetMax = Vector2.zero;
            Text subTxt = subTr.GetComponent<Text>();
            UIStyleKit.StyleBodyText(subTxt, 17, UIStyleKit.TextMutedBrown, TextAnchor.MiddleLeft, FontStyle.Bold);
            subTxt.resizeTextForBestFit = true;
            subTxt.resizeTextMinSize = 12;
            subTxt.resizeTextMaxSize = 17;
            while (subTexts.Count <= index) subTexts.Add(null);
            subTexts[index] = subTxt;

            // 4. Right Altitude Height Record (ultra legible digits!)
            if (scoreTxt != null)
            {
                RectTransform sRt = scoreTxt.GetComponent<RectTransform>();
                sRt.anchorMin = new Vector2(0.755f, 0.14f);
                sRt.anchorMax = new Vector2(0.975f, 0.86f);
                sRt.pivot = new Vector2(0.5f, 0.5f);
                sRt.offsetMin = Vector2.zero;
                sRt.offsetMax = Vector2.zero;
                UIStyleKit.StyleNumberText(scoreTxt, 36, UIStyleKit.TextDarkBrown, TextAnchor.MiddleRight);
            }
        }

        private void EnsureOnlineAuthGatePanel()
        {
            if (cabinetTr == null) return;
            Transform gateParent = cabinetInnerTrayTr != null ? cabinetInnerTrayTr : cabinetTr;

            Transform gateTr = gateParent.Find("OnlineAuthGatePanel") ?? cabinetTr.Find("OnlineAuthGatePanel");
            if (gateTr == null)
            {
                onlineAuthGateGo = new GameObject("OnlineAuthGatePanel", typeof(RectTransform), typeof(Image));
                onlineAuthGateGo.transform.SetParent(gateParent, false);
                gateTr = onlineAuthGateGo.transform;

                GameObject titleGo = new GameObject("AuthTitle", typeof(RectTransform), typeof(Text));
                titleGo.transform.SetParent(gateTr, false);
                RectTransform tRt = titleGo.GetComponent<RectTransform>();
                tRt.anchorMin = new Vector2(0.06f, 0.70f);
                tRt.anchorMax = new Vector2(0.94f, 0.88f);
                tRt.offsetMin = Vector2.zero;
                tRt.offsetMax = Vector2.zero;
                onlineAuthTitleText = titleGo.GetComponent<Text>();
                onlineAuthTitleText.text = Loc.Get("ranking_auth_title_req");

                GameObject subGo = new GameObject("AuthSubtitle", typeof(RectTransform), typeof(Text));
                subGo.transform.SetParent(gateTr, false);
                RectTransform sRt = subGo.GetComponent<RectTransform>();
                sRt.anchorMin = new Vector2(0.08f, 0.36f);
                sRt.anchorMax = new Vector2(0.92f, 0.66f);
                sRt.offsetMin = Vector2.zero;
                sRt.offsetMax = Vector2.zero;
                onlineAuthSubText = subGo.GetComponent<Text>();
                onlineAuthSubText.text = Loc.Get("ranking_auth_sub_guest");

                googleSignInBtn = CreateOrGetActionBtn(gateTr, "GoogleSignInBtn", Loc.Get("ranking_google_btn"), Vector2.zero, OnGoogleSignInClicked);
                RectTransform gRt = googleSignInBtn.GetComponent<RectTransform>();
                gRt.anchorMin = new Vector2(0.5f, 0.18f);
                gRt.anchorMax = new Vector2(0.5f, 0.18f);
                gRt.anchoredPosition = Vector2.zero;
                gRt.sizeDelta = new Vector2(460f, 76f);

                onlineAuthGateGo.SetActive(false);
            }
            else
            {
                if (gateTr.parent != gateParent) gateTr.SetParent(gateParent, false);
                onlineAuthGateGo = gateTr.gameObject;
                onlineAuthTitleText = gateTr.Find("AuthTitle")?.GetComponent<Text>();
                onlineAuthSubText = gateTr.Find("AuthSubtitle")?.GetComponent<Text>();
                googleSignInBtn = gateTr.Find("GoogleSignInBtn")?.GetComponent<Button>();
            }

            UIStyleKit.StyleCreamCard(onlineAuthGateGo.GetComponent<Image>(), goldHighlight: true);
            if (onlineAuthTitleText != null)
            {
                UIStyleKit.StyleHeaderText(onlineAuthTitleText, 28, UIStyleKit.AccentCoral, TextAnchor.MiddleCenter, addShadow: false);
            }
            if (onlineAuthSubText != null)
            {
                onlineAuthSubText.horizontalOverflow = HorizontalWrapMode.Wrap;
                UIStyleKit.StyleBodyText(onlineAuthSubText, 21, UIStyleKit.TextDarkBrown, TextAnchor.MiddleCenter, FontStyle.Bold);
            }
            if (googleSignInBtn != null)
            {
                UIStyleKit.StyleButton(googleSignInBtn, UIStyleKit.BtnBlue);
                Text gLbl = googleSignInBtn.GetComponentInChildren<Text>(true);
                if (gLbl != null) UIStyleKit.StyleButtonText(gLbl, 24, UIStyleKit.TextOnDark, useDisplayFont: false, addOutline: true);
            }

            RectTransform gateRt = onlineAuthGateGo.GetComponent<RectTransform>();
            gateRt.anchorMin = new Vector2(0.05f, 0.18f);
            gateRt.anchorMax = new Vector2(0.95f, 0.82f);
            gateRt.pivot = new Vector2(0.5f, 0.5f);
            gateRt.offsetMin = Vector2.zero;
            gateRt.offsetMax = Vector2.zero;
        }

        private void OnGoogleSignInClicked()
        {
            AudioManager.Instance?.PlayClick();
            Haptics.Light();
            if (OnGoogleSignInRequested != null)
            {
                OnGoogleSignInRequested.Invoke();
            }
            else
            {
                UIManager.Instance?.ShowToast(Loc.Get("ranking_toast_signin_unconnected"), UIStyleKit.AccentGold);
            }
        }

        private Button CreateOrGetActionBtn(Transform parent, string name, string label, Vector2 pos, UnityEngine.Events.UnityAction onClick)
        {
            Transform tr = parent.Find(name);
            if (tr == null)
            {
                GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
                go.transform.SetParent(parent, false);
                tr = go.transform;

                GameObject lblGo = new GameObject("Label", typeof(RectTransform), typeof(Text));
                lblGo.transform.SetParent(tr, false);
                RectTransform lblRt = lblGo.GetComponent<RectTransform>();
                lblRt.anchorMin = Vector2.zero;
                lblRt.anchorMax = Vector2.one;
                lblRt.offsetMin = Vector2.zero;
                lblRt.offsetMax = Vector2.zero;
            }

            RectTransform rt = tr.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(236f, 68f);

            Button btn = tr.GetComponent<Button>();
            btn.onClick.RemoveAllListeners();
            btn.onClick.AddListener(onClick);
            UIStyleKit.StyleButton(btn, UIStyleKit.WoodFrameBase);

            Text txt = tr.Find("Label")?.GetComponent<Text>();
            if (txt != null)
            {
                txt.text = label;
                UIStyleKit.StyleButtonText(txt, 24, UIStyleKit.TextOnDark, useDisplayFont: false, addOutline: true);
            }

            return btn;
        }

        private void EnsureNameEditModal()
        {
            Transform modalTr = rankingPanel.transform.Find("ClimberNameModal");
            if (modalTr == null)
            {
                nameModalGo = new GameObject("ClimberNameModal", typeof(RectTransform), typeof(Image));
                nameModalGo.transform.SetParent(rankingPanel.transform, false);
                modalTr = nameModalGo.transform;

                RectTransform overlayRt = nameModalGo.GetComponent<RectTransform>();
                overlayRt.anchorMin = Vector2.zero;
                overlayRt.anchorMax = Vector2.one;
                overlayRt.offsetMin = Vector2.zero;
                overlayRt.offsetMax = Vector2.zero;
                nameModalGo.GetComponent<Image>().color = UIStyleKit.DimOverlayWarm;

                // Wood-Framed Cream Dialog Box
                GameObject boxGo = new GameObject("DialogBox", typeof(RectTransform), typeof(Image));
                boxGo.transform.SetParent(modalTr, false);
                RectTransform boxRt = boxGo.GetComponent<RectTransform>();
                boxRt.anchorMin = new Vector2(0.5f, 0.55f);
                boxRt.anchorMax = new Vector2(0.5f, 0.55f);
                boxRt.pivot = new Vector2(0.5f, 0.5f);
                boxRt.sizeDelta = new Vector2(760f, 360f);
                UIStyleKit.StyleCreamCard(boxGo.GetComponent<Image>(), goldHighlight: true);

                // Title
                GameObject titleGo = new GameObject("ModalTitle", typeof(RectTransform), typeof(Text));
                titleGo.transform.SetParent(boxGo.transform, false);
                RectTransform tRt = titleGo.GetComponent<RectTransform>();
                tRt.anchorMin = new Vector2(0.5f, 0.80f);
                tRt.anchorMax = new Vector2(0.5f, 0.80f);
                tRt.sizeDelta = new Vector2(680f, 54f);
                Text tTxt = titleGo.GetComponent<Text>();
                tTxt.text = Loc.Get("ranking_modal_title");
                UIStyleKit.StyleHeaderText(tTxt, 28, UIStyleKit.TextDarkBrown, TextAnchor.MiddleCenter, addShadow: false);

                // Input Slot
                GameObject inputGo = new GameObject("NameInputField", typeof(RectTransform), typeof(Image), typeof(InputField));
                inputGo.transform.SetParent(boxGo.transform, false);
                RectTransform inRt = inputGo.GetComponent<RectTransform>();
                inRt.anchorMin = new Vector2(0.5f, 0.52f);
                inRt.anchorMax = new Vector2(0.5f, 0.52f);
                inRt.sizeDelta = new Vector2(620f, 78f);
                UIStyleKit.StyleInsetSlot(inputGo.GetComponent<Image>(), UIStyleKit.CreamSecondaryBg);

                GameObject textChild = new GameObject("Text", typeof(RectTransform), typeof(Text));
                textChild.transform.SetParent(inputGo.transform, false);
                RectTransform tcRt = textChild.GetComponent<RectTransform>();
                tcRt.anchorMin = Vector2.zero;
                tcRt.anchorMax = Vector2.one;
                tcRt.offsetMin = new Vector2(18f, 6f);
                tcRt.offsetMax = new Vector2(-18f, -6f);
                Text inTxt = textChild.GetComponent<Text>();
                inTxt.supportRichText = false;
                UIStyleKit.StyleBodyText(inTxt, 28, UIStyleKit.TextDarkBrown, TextAnchor.MiddleCenter, FontStyle.Bold);

                GameObject placeholderChild = new GameObject("Placeholder", typeof(RectTransform), typeof(Text));
                placeholderChild.transform.SetParent(inputGo.transform, false);
                RectTransform phRt = placeholderChild.GetComponent<RectTransform>();
                phRt.anchorMin = Vector2.zero;
                phRt.anchorMax = Vector2.one;
                phRt.offsetMin = new Vector2(18f, 6f);
                phRt.offsetMax = new Vector2(-18f, -6f);
                Text phTxt = placeholderChild.GetComponent<Text>();
                phTxt.text = Loc.Get("ranking_modal_placeholder");
                UIStyleKit.StyleBodyText(phTxt, 22, UIStyleKit.TextMutedBrown, TextAnchor.MiddleCenter, FontStyle.Normal);

                nameInputField = inputGo.GetComponent<InputField>();
                nameInputField.textComponent = inTxt;
                nameInputField.placeholder = phTxt;
                nameInputField.characterLimit = 14;

                // Cancel & Save Buttons
                Button cancelBtn = CreateOrGetActionBtn(boxGo.transform, "CancelBtn", Loc.Get("cancel"), new Vector2(-165f, -108f), CloseNameEditModal);
                cancelBtn.GetComponent<RectTransform>().sizeDelta = new Vector2(260f, 68f);
                UIStyleKit.StyleButton(cancelBtn, UIStyleKit.WoodFrameBase);

                Button saveBtn = CreateOrGetActionBtn(boxGo.transform, "SaveBtn", Loc.Get("save_name"), new Vector2(165f, -108f), ConfirmNameEdit);
                saveBtn.GetComponent<RectTransform>().sizeDelta = new Vector2(260f, 68f);
                UIStyleKit.StyleButton(saveBtn, UIStyleKit.AccentMint);

                nameModalGo.SetActive(false);
            }
            else
            {
                nameModalGo = modalTr.gameObject;
                nameInputField = modalTr.GetComponentInChildren<InputField>(true);
            }
        }

        private void OpenNameEditModal()
        {
            AudioManager.Instance?.PlayClick();
            EnsureNameEditModal();
            if (nameModalGo != null)
            {
                nameModalGo.transform.SetAsLastSibling();
                nameModalGo.SetActive(true);
                if (nameInputField != null)
                {
                    nameInputField.text = SaveData.Current != null && !string.IsNullOrEmpty(SaveData.Current.playerName)
                        ? SaveData.Current.playerName
                        : "YOU";
                    nameInputField.ActivateInputField();
                }
            }
        }

        public void CloseNameModal()
        {
            CloseNameEditModal();
        }

        private void CloseNameEditModal()
        {
            AudioManager.Instance?.PlayClick();
            if (nameModalGo != null)
            {
                nameModalGo.SetActive(false);
            }
        }

        private void ConfirmNameEdit()
        {
            AudioManager.Instance?.PlayClick();
            if (nameInputField != null && SaveData.Current != null)
            {
                string trimmed = nameInputField.text != null ? nameInputField.text.Trim() : "";
                if (string.IsNullOrEmpty(trimmed))
                {
                    trimmed = "YOU";
                }
                if (trimmed.Length > 14)
                {
                    trimmed = trimmed.Substring(0, 14);
                }
                SaveData.Current.playerName = trimmed;
                SaveData.MarkDirty();
                SaveData.Flush();
            }

            if (nameModalGo != null)
            {
                nameModalGo.SetActive(false);
            }

            EnsureEditNameButton();
            RefreshUI();
        }

        private void SelectTab(RankingTab tab)
        {
            if (activeTab == tab) return;
            AudioManager.Instance?.PlayClick();
            activeTab = tab;

            if (activeTab == RankingTab.OnlineGlobal)
            {
                TriggerOnlineSyncAndFocusPlayer();
            }
            else
            {
                RefreshUI();
                if (rankingScrollRect != null)
                {
                    rankingScrollRect.verticalNormalizedPosition = 1f;
                }
            }
        }

        public void Show()
        {
            if (rankingPanel != null)
            {
                rankingPanel.SetActive(true);
            }

            EnsurePixelRankingLayout();
            if (activeTab == RankingTab.OnlineGlobal)
            {
                TriggerOnlineSyncAndFocusPlayer();
            }
            else
            {
                RefreshUI();
                if (rankingScrollRect != null)
                {
                    rankingScrollRect.verticalNormalizedPosition = 1f;
                }
            }
        }

        public void Hide()
        {
            if (syncCoroutine != null)
            {
                StopCoroutine(syncCoroutine);
                syncCoroutine = null;
            }
            isOnlineSyncing = false;

            if (nameModalGo != null)
            {
                nameModalGo.SetActive(false);
            }

            if (rankingPanel != null)
            {
                rankingPanel.SetActive(false);
            }
        }

        private void TriggerOnlineSyncAndFocusPlayer()
        {
            List<RankingEntry> board = BuildOnlineLeaderboard(out int userIndex);
            RefreshUI();
            if (rankingScrollRect != null)
            {
                if (userIndex > 2 && board.Count > 5)
                {
                    float norm = 1f - Mathf.Clamp01(userIndex / (float)Mathf.Max(1, board.Count - 1));
                    rankingScrollRect.verticalNormalizedPosition = norm;
                }
                else
                {
                    rankingScrollRect.verticalNormalizedPosition = 1f;
                }
            }

            bool isSignedIn = SaveData.Current != null && SaveData.Current.isGoogleSignedIn;
            if (isSignedIn && !string.IsNullOrWhiteSpace(onlineLeaderboardEndpointUrl) && gameObject.activeInHierarchy)
            {
                if (syncCoroutine != null) StopCoroutine(syncCoroutine);
                syncCoroutine = StartCoroutine(SyncOnlineLeaderboardRoutine());
            }
        }

        private IEnumerator SyncOnlineLeaderboardRoutine()
        {
            isOnlineSyncing = true;
            using (UnityWebRequest req = UnityWebRequest.Get(onlineLeaderboardEndpointUrl))
            {
                req.timeout = 4;
                yield return req.SendWebRequest();
                isOnlineSyncing = false;
                if (statusSubheaderText != null && activeTab == RankingTab.OnlineGlobal)
                {
                    statusSubheaderText.text = Loc.Get("ranking_sync_done");
                }

                if (req.result == UnityWebRequest.Result.Success && !string.IsNullOrEmpty(req.downloadHandler.text))
                {
                    try
                    {
                        OnlineLeaderboardPayload payload = JsonUtility.FromJson<OnlineLeaderboardPayload>(req.downloadHandler.text);
                        if (payload != null && payload.entries != null && payload.entries.Count > 0)
                        {
                            remoteSyncedEntries = payload.entries;
                        }
                    }
                    catch (Exception)
                    {
                        // Keep existing entries on malformed response
                    }
                }
            }

            RefreshUI();
            syncCoroutine = null;
        }

        [Serializable]
        private class OnlineLeaderboardPayload
        {
            public List<RankingEntry> entries = new List<RankingEntry>();
        }

        public List<RankingEntry> BuildOnlineLeaderboard(out int userRankIndex)
        {
            userRankIndex = -1;

            bool isSignedIn = SaveData.Current != null && SaveData.Current.isGoogleSignedIn;
            if (!isSignedIn)
            {
                return new List<RankingEntry>();
            }

            if (remoteSyncedEntries == null || remoteSyncedEntries.Count == 0)
            {
                return new List<RankingEntry>();
            }

            List<RankingEntry> leaderboard = new List<RankingEntry>(remoteSyncedEntries);
            leaderboard.Sort((a, b) =>
            {
                int cmp = b.score.CompareTo(a.score);
                if (cmp != 0) return cmp;
                return b.isUser.CompareTo(a.isUser);
            });

            for (int i = 0; i < leaderboard.Count; i++)
            {
                if (leaderboard[i].isUser)
                {
                    userRankIndex = i;
                    break;
                }
            }
            return leaderboard;
        }

        private List<RankingEntry> BuildOfflinePersonalLeaderboard(out int bestMeters, out int totalRuns, out int top5Avg)
        {
            SaveData.EnsureLoaded();
            SaveData.EnsurePersonalRecordsSeeded();

            bestMeters = GameManager.Instance != null
                ? Mathf.Max(GameManager.Instance.BestMeters, SaveData.Current.bestMeters)
                : SaveData.Current.bestMeters;
            totalRuns = Mathf.Max(SaveData.Current.totalRuns, SaveData.Current.personalBestRuns.Count);

            List<SaveData.PersonalRunRecord> records = SaveData.Current.personalBestRuns;
            List<RankingEntry> entries = new List<RankingEntry>(records.Count);

            int sumTop5 = 0;
            int countTop5 = Mathf.Min(5, records.Count);
            string currentNick = !string.IsNullOrWhiteSpace(SaveData.Current.playerName)
                ? SaveData.Current.playerName
                : "YOU";

            for (int i = 0; i < records.Count; i++)
            {
                SaveData.PersonalRunRecord rec = records[i];
                if (i < 5) sumTop5 += rec.meters;

                string recNick = !string.IsNullOrWhiteSpace(rec.playerName) ? rec.playerName : currentNick;
                string breedName = Loc.GetSkinName(rec.skinId, GetBreedDisplayName(rec.skinId));
                string title = $"{recNick}   •   {breedName}";
                string dateDisplay = rec.dateStr == "ALL-TIME BEST" ? Loc.Get("ranking_all_time_best") : rec.dateStr;
                string sub = (i == 0)
                    ? Loc.Format("ranking_best_tag", dateDisplay, rec.fishCollected, rec.maxCombo)
                    : Loc.Format("ranking_entry_sub", dateDisplay, rec.fishCollected, rec.maxCombo);

                entries.Add(new RankingEntry(title, rec.meters, i == 0, rec.skinId, sub));
            }

            top5Avg = countTop5 > 0 ? Mathf.RoundToInt(sumTop5 / (float)countTop5) : bestMeters;
            return entries;
        }

        private static string GetBreedDisplayName(string skinId)
        {
            if (string.IsNullOrEmpty(skinId)) return "Orange Tabby";
            for (int i = 0; i < ShopUI.AvailableSkins.Count; i++)
            {
                if (ShopUI.AvailableSkins[i].id == skinId)
                {
                    return ShopUI.AvailableSkins[i].skinName;
                }
            }
            return "Orange Tabby";
        }

        public void RefreshLocalizedUI()
        {
            if (rankingPanel == null) return;

            if (titleText != null)
            {
                titleText.text = Loc.Get("ranking_title");
                UIStyleKit.StyleHeaderText(titleText, 36, UIStyleKit.TextOnDark, TextAnchor.MiddleCenter, addShadow: true);
            }
            if (tabOfflineBtn != null)
            {
                Text lbl = tabOfflineBtn.transform.Find("Label")?.GetComponent<Text>();
                if (lbl != null) lbl.text = Loc.Get("ranking_tab_offline");
            }
            if (tabOnlineBtn != null)
            {
                Text lbl = tabOnlineBtn.transform.Find("Label")?.GetComponent<Text>();
                if (lbl != null) lbl.text = Loc.Get("ranking_tab_online");
            }
            if (nameModalGo != null)
            {
                Text mTitle = nameModalGo.transform.Find("DialogBox/ModalTitle")?.GetComponent<Text>();
                if (mTitle != null)
                {
                    mTitle.text = Loc.Get("ranking_modal_title");
                    UIStyleKit.StyleHeaderText(mTitle, 28, UIStyleKit.TextDarkBrown, TextAnchor.MiddleCenter, addShadow: false);
                }
                if (nameInputField != null)
                {
                    if (nameInputField.textComponent != null)
                    {
                        UIStyleKit.StyleBodyText(nameInputField.textComponent, 28, UIStyleKit.TextDarkBrown, TextAnchor.MiddleCenter, FontStyle.Bold);
                    }
                    Text ph = nameInputField.placeholder as Text;
                    if (ph != null)
                    {
                        ph.text = Loc.Get("ranking_modal_placeholder");
                        UIStyleKit.StyleBodyText(ph, 22, UIStyleKit.TextMutedBrown, TextAnchor.MiddleCenter, FontStyle.Normal);
                    }
                }
                Text cancelTxt = nameModalGo.transform.Find("DialogBox/CancelBtn/Label")?.GetComponent<Text>();
                if (cancelTxt != null)
                {
                    cancelTxt.text = Loc.Get("cancel");
                    UIStyleKit.StyleButtonText(cancelTxt, 24, UIStyleKit.TextOnDark, useDisplayFont: false, addOutline: true);
                }
                Text saveTxt = nameModalGo.transform.Find("DialogBox/SaveBtn/Label")?.GetComponent<Text>();
                if (saveTxt != null)
                {
                    saveTxt.text = Loc.Get("save_name");
                    UIStyleKit.StyleButtonText(saveTxt, 24, UIStyleKit.TextOnDark, useDisplayFont: false, addOutline: true);
                }
            }
            RefreshUI();
        }

        public void RefreshUI()
        {
            EnsurePixelRankingLayout();
            StyleFolderTabs();

            List<RankingEntry> displayList;

            if (activeTab == RankingTab.OfflinePersonal)
            {
                if (onlineAuthGateGo != null) onlineAuthGateGo.SetActive(false);

                displayList = BuildOfflinePersonalLeaderboard(out int bestMeters, out int totalRuns, out int top5Avg);

                if (statusSubheaderText != null)
                {
                    statusSubheaderText.text = Loc.Get("ranking_sub_offline");
                    UIStyleKit.StyleNumberText(statusSubheaderText, 18, UIStyleKit.TextOnDark, TextAnchor.MiddleCenter, onDarkBg: true);
                }

                if (userRankText != null)
                {
                    userRankText.text = Loc.Format("ranking_summary_offline", bestMeters, totalRuns, top5Avg);
                    UIStyleKit.StyleNumberText(userRankText, 21, UIStyleKit.TextDarkBrown, TextAnchor.MiddleCenter);
                }
            }
            else
            {
                displayList = BuildOnlineLeaderboard(out int userIndex);
                bool isSignedIn = SaveData.Current != null && SaveData.Current.isGoogleSignedIn;

                if (onlineAuthGateGo != null)
                {
                    onlineAuthGateGo.SetActive(displayList.Count == 0);
                    if (onlineAuthTitleText != null)
                    {
                        onlineAuthTitleText.text = isSignedIn ? Loc.Get("ranking_auth_title_empty") : Loc.Get("ranking_auth_title_req");
                        UIStyleKit.StyleHeaderText(onlineAuthTitleText, 28, UIStyleKit.AccentCoral, TextAnchor.MiddleCenter, addShadow: false);
                        ApplyBestFit(onlineAuthTitleText, 18, 28);
                    }
                    if (onlineAuthSubText != null)
                    {
                        onlineAuthSubText.text = isSignedIn
                            ? Loc.Get("ranking_auth_sub_signed")
                            : Loc.Get("ranking_auth_sub_guest");
                        UIStyleKit.StyleBodyText(onlineAuthSubText, 21, UIStyleKit.TextDarkBrown, TextAnchor.MiddleCenter, FontStyle.Bold);
                        ApplyBestFit(onlineAuthSubText, 15, 21);
                    }
                    if (googleSignInBtn != null)
                    {
                        googleSignInBtn.gameObject.SetActive(!isSignedIn);
                        Text gLbl = googleSignInBtn.GetComponentInChildren<Text>(true);
                        if (gLbl != null)
                        {
                            gLbl.text = Loc.Get("ranking_google_btn");
                            UIStyleKit.StyleButtonText(gLbl, 24, UIStyleKit.TextOnDark, useDisplayFont: false, addOutline: true);
                            ApplyBestFit(gLbl, 15, 24);
                        }
                    }
                }

                if (statusSubheaderText != null)
                {
                    statusSubheaderText.text = isOnlineSyncing
                        ? Loc.Get("ranking_syncing")
                        : (isSignedIn ? Loc.Get("ranking_online_connected") : Loc.Get("ranking_online_offline"));
                    Color statusCol = isSignedIn ? UIStyleKit.AccentMint : UIStyleKit.CreamSecondaryBg;
                    UIStyleKit.StyleNumberText(statusSubheaderText, 18, statusCol, TextAnchor.MiddleCenter, onDarkBg: true);
                }

                if (userRankText != null)
                {
                    UIStyleKit.StyleNumberText(userRankText, 21, UIStyleKit.TextDarkBrown, TextAnchor.MiddleCenter);
                    if (!isSignedIn)
                    {
                        userRankText.text = Loc.Get("ranking_summary_guest");
                    }
                    else if (displayList.Count == 0 || userIndex < 0)
                    {
                        userRankText.text = Loc.Get("ranking_summary_empty");
                    }
                    else if (userIndex > 0)
                    {
                        int userRank = userIndex + 1;
                        int userScore = displayList[userIndex].score;
                        RankingEntry nextRival = displayList[userIndex - 1];
                        int metersToPass = Mathf.Max(1, (nextRival.score - userScore) + 1);
                        userRankText.text = Loc.Format("ranking_summary_rival", userRank, displayList.Count, nextRival.playerName, metersToPass);
                    }
                    else
                    {
                        int userScore = displayList[userIndex].score;
                        userRankText.text = Loc.Format("ranking_summary_first", displayList.Count, userScore);
                    }
                }
            }

            PopulateScrollableCards(displayList);
        }

        private void StyleFolderTabs()
        {
            StyleSingleFolderTab(tabOfflineBtn, activeTab == RankingTab.OfflinePersonal, UIStyleKit.AccentGold);
            StyleSingleFolderTab(tabOnlineBtn, activeTab == RankingTab.OnlineGlobal, UIStyleKit.TabSkyBlue);
        }

        private static void StyleSingleFolderTab(Button btn, bool isActive, Color activeColor)
        {
            if (btn == null) return;
            RectTransform rt = btn.GetComponent<RectTransform>();
            if (rt != null)
            {
                rt.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, isActive ? 74f : 64f);
            }
            UIStyleKit.StyleTabButton(btn, isActive, activeColor);
            Text tabLbl = btn.GetComponentInChildren<Text>(true);
            ApplyBestFit(tabLbl, 14, 22);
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

        private void PopulateScrollableCards(List<RankingEntry> displayList)
        {
            bool hideAllForAuthGate = (activeTab == RankingTab.OnlineGlobal && displayList.Count == 0);
            int targetSlotCount = hideAllForAuthGate ? 0 : Mathf.Max(6, displayList.Count);
            if (targetSlotCount > 0)
            {
                EnsureRankCardPoolCount(targetSlotCount);
            }

            for (int i = 0; i < cardBackgrounds.Count; i++)
            {
                Image cardBg = cardBackgrounds[i];
                if (cardBg == null) continue;

                if (hideAllForAuthGate || i >= targetSlotCount)
                {
                    cardBg.gameObject.SetActive(false);
                    continue;
                }

                cardBg.gameObject.SetActive(true);
                int rankPos = i + 1;

                if (i >= displayList.Count)
                {
                    if (i < rankNumTexts.Count && rankNumTexts[i] != null)
                    {
                        rankNumTexts[i].text = $"#{rankPos}";
                        UIStyleKit.StyleNumberText(rankNumTexts[i], 24, UIStyleKit.TextMutedBrown, TextAnchor.MiddleCenter);
                    }
                    if (i < rankBadgeBgs.Count && rankBadgeBgs[i] != null)
                    {
                        UIStyleKit.StyleInsetSlot(rankBadgeBgs[i], UIStyleKit.CreamSecondaryBg);
                    }
                    if (i < avatarIcons.Count && avatarIcons[i] != null)
                    {
                        Sprite defaultSp = PlayerController.GetOrCreateRuntimeBreedPreviewSprite("orange");
                        if (defaultSp != null)
                        {
                            avatarIcons[i].sprite = defaultSp;
                        }
                        avatarIcons[i].color = new Color(0.56f, 0.50f, 0.44f, 0.45f);
                    }
                    if (i < nameTexts.Count && nameTexts[i] != null)
                    {
                        nameTexts[i].text = Loc.Get("ranking_empty_slot");
                        UIStyleKit.StyleBodyText(nameTexts[i], 23, UIStyleKit.TextMutedBrown, TextAnchor.MiddleLeft, FontStyle.Bold);
                    }
                    if (i < subTexts.Count && subTexts[i] != null)
                    {
                        subTexts[i].text = Loc.Get("ranking_no_record");
                        UIStyleKit.StyleBodyText(subTexts[i], 17, UIStyleKit.TextMutedBrown, TextAnchor.MiddleLeft, FontStyle.Normal);
                    }
                    if (i < scoreTexts.Count && scoreTexts[i] != null)
                    {
                        scoreTexts[i].text = "-- m";
                        UIStyleKit.StyleNumberText(scoreTexts[i], 30, UIStyleKit.TextMutedBrown, TextAnchor.MiddleRight);
                    }

                    cardBg.sprite = UIStyleKit.GetClaimedCreamCardSprite();
                    cardBg.type = Image.Type.Sliced;
                    cardBg.color = new Color(1f, 1f, 1f, 0.78f);
                    continue;
                }

                RankingEntry entry = displayList[i];
                cardBg.color = Color.white;

                // 1. Gold, Silver & Bronze Beveled Medal Badges for Top 3
                if (i < rankBadgeBgs.Count && rankBadgeBgs[i] != null)
                {
                    if (rankPos == 1)
                    {
                        rankBadgeBgs[i].sprite = UIStyleKit.GetColoredButtonSprite(UIStyleKit.AccentGold);
                        rankBadgeBgs[i].type = Image.Type.Sliced;
                        rankBadgeBgs[i].color = Color.white;
                    }
                    else if (rankPos == 2)
                    {
                        rankBadgeBgs[i].sprite = UIStyleKit.GetColoredButtonSprite(UIStyleKit.AccentSilver);
                        rankBadgeBgs[i].type = Image.Type.Sliced;
                        rankBadgeBgs[i].color = Color.white;
                    }
                    else if (rankPos == 3)
                    {
                        rankBadgeBgs[i].sprite = UIStyleKit.GetColoredButtonSprite(UIStyleKit.AccentBronze);
                        rankBadgeBgs[i].type = Image.Type.Sliced;
                        rankBadgeBgs[i].color = Color.white;
                    }
                    else
                    {
                        UIStyleKit.StyleInsetSlot(rankBadgeBgs[i], UIStyleKit.CreamSecondaryBg);
                    }
                }

                if (i < rankNumTexts.Count && rankNumTexts[i] != null)
                {
                    rankNumTexts[i].text = $"#{rankPos}";
                    if (rankPos == 1)
                    {
                        UIStyleKit.StyleNumberText(rankNumTexts[i], 28, UIStyleKit.TextDarkBrown, TextAnchor.MiddleCenter);
                    }
                    else if (rankPos == 2)
                    {
                        UIStyleKit.StyleNumberText(rankNumTexts[i], 27, UIStyleKit.TextDarkBrown, TextAnchor.MiddleCenter);
                    }
                    else if (rankPos == 3)
                    {
                        UIStyleKit.StyleNumberText(rankNumTexts[i], 27, UIStyleKit.TextOnDark, TextAnchor.MiddleCenter, onDarkBg: true);
                    }
                    else
                    {
                        UIStyleKit.StyleNumberText(rankNumTexts[i], 24, UIStyleKit.TextMutedBrown, TextAnchor.MiddleCenter);
                    }
                }

                // 2. Cat Breed Avatar Icon
                if (i < avatarIcons.Count && avatarIcons[i] != null)
                {
                    Sprite breedSp = PlayerController.GetOrCreateRuntimeBreedPreviewSprite(entry.skinId);
                    if (breedSp != null)
                    {
                        avatarIcons[i].sprite = breedSp;
                        avatarIcons[i].color = Color.white;
                    }
                }

                // 3. Name & Subtitle
                if (i < nameTexts.Count && nameTexts[i] != null)
                {
                    nameTexts[i].text = entry.playerName;
                    UIStyleKit.StyleBodyText(nameTexts[i], 24, UIStyleKit.TextDarkBrown, TextAnchor.MiddleLeft, FontStyle.Bold);
                }

                if (i < subTexts.Count && subTexts[i] != null)
                {
                    subTexts[i].text = entry.subtitle;
                    UIStyleKit.StyleBodyText(subTexts[i], 17, UIStyleKit.TextMutedBrown, TextAnchor.MiddleLeft, FontStyle.Bold);
                }

                // 4. High-Legibility Height Record
                if (i < scoreTexts.Count && scoreTexts[i] != null)
                {
                    scoreTexts[i].text = $"{entry.score}m";
                    Color scoreCol = (entry.isUser || rankPos == 1) ? UIStyleKit.AccentGoldDark : UIStyleKit.TextDarkBrown;
                    UIStyleKit.StyleNumberText(scoreTexts[i], 36, scoreCol, TextAnchor.MiddleRight);
                }

                // 5. Warm Cream Row Background (Gold border on Rank #1 / User row)
                cardBg.sprite = (entry.isUser || rankPos == 1)
                    ? UIStyleKit.GetGoldCreamCardSprite()
                    : UIStyleKit.GetCreamCardSprite();
                cardBg.type = Image.Type.Sliced;
            }

            if (rankCardsContainerTr != null)
            {
                LayoutRebuilder.ForceRebuildLayoutImmediate(rankCardsContainerTr as RectTransform);
            }
        }

        private void OnBackClicked()
        {
            AudioManager.Instance?.PlayClick();
            Hide();
            if (UIManager.Instance != null)
            {
                UIManager.Instance.HideRanking();
            }
        }

        public void RegisterRankingCard(Text rankTxt, Text nameTxt, Text scoreTxt, Image bgImg)
        {
            int index = rankNumTexts.Count;
            rankNumTexts.Add(rankTxt);
            nameTexts.Add(nameTxt);
            scoreTexts.Add(scoreTxt);
            cardBackgrounds.Add(bgImg);
            UpgradeRankCardLayout(index, rankTxt, nameTxt, scoreTxt, bgImg);
        }
    }
}
