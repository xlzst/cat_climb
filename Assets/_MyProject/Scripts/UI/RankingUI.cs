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
        [SerializeField] private Text titleText;
        [SerializeField] private Text userRankText;
        [SerializeField] private Button backButton;

        [Header("Optional Keyless Public Leaderboard Endpoint")]
        [Tooltip("Optional public JSON endpoint URL for online score sync (leave empty for built-in Global Season ladder).")]
        [SerializeField] private string onlineLeaderboardEndpointUrl = "";

        private const int CARDS_PER_PAGE = 6;

        private readonly List<Text> rankNumTexts = new List<Text>();
        private readonly List<Text> nameTexts = new List<Text>();
        private readonly List<Text> subTexts = new List<Text>();
        private readonly List<Text> scoreTexts = new List<Text>();
        private readonly List<Image> cardBackgrounds = new List<Image>();
        private readonly List<Image> rankBadgeBgs = new List<Image>();
        private readonly List<Image> avatarIcons = new List<Image>();

        private RankingTab activeTab = RankingTab.OfflinePersonal;
        private int currentPageIndex = 0;
        private int totalPages = 1;

        private Transform cabinetTr;
        private Transform cabinetInnerTrayTr;
        private Transform rankCardsContainerTr;
        private Button tabOfflineBtn;
        private Button tabOnlineBtn;
        private Button editNameBtn;
        private Text statusSubheaderText;

        // Pagination UI elements
        private Button prevPageBtn;
        private Button nextPageBtn;
        private Text pageIndicatorText;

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

            if (rankingPanel.GetComponent<SafeAreaFitter>() == null)
            {
                rankingPanel.AddComponent<SafeAreaFitter>();
            }

            Image panelBg = rankingPanel.GetComponent<Image>();
            if (panelBg != null)
            {
                panelBg.color = new Color(0.06f, 0.08f, 0.14f, 0.97f);
            }

            // 1. Unified Subscreen Header Bar (Back button, TOP CLIMBERS + status subheader, Edit Name button)
            Transform statusTr = rankingPanel.transform.Find("RankingStatusSubheader")
                ?? rankingPanel.transform.Find("SubscreenHeaderBar/RankingStatusSubheader");
            if (statusTr == null)
            {
                GameObject statusGo = new GameObject("RankingStatusSubheader", typeof(RectTransform), typeof(Text));
                statusGo.transform.SetParent(rankingPanel.transform, false);
                statusTr = statusGo.transform;
            }
            statusSubheaderText = statusTr.GetComponent<Text>();
            UIStyleKit.StyleText(statusSubheaderText, 17, UIStyleKit.AccentCyan, true, TextAnchor.MiddleCenter);

            EnsureEditNameButton();
            RectTransform editNameRt = editNameBtn != null ? editNameBtn.GetComponent<RectTransform>() : null;
            if (editNameRt != null)
            {
                editNameRt.sizeDelta = new Vector2(204f, 68f);
            }
            UIStyleKit.ConfigureSubscreenHeader(rankingPanel.transform, backButton, titleText, "TOP CLIMBERS", editNameRt, statusSubheaderText);

            // 2. Connected 2-Tab Ranking Cabinet (stretch-anchored vertically)
            EnsureRankingCabinetAndTabs();

            // 5. Discover existing cards & configure 6-card paginated layout inside cabinet
            if (rankNumTexts.Count == 0)
            {
                for (int i = 0; i < 7; i++)
                {
                    Transform cardTr = rankingPanel.transform.Find($"RankCard_{i}");
                    if (cardTr == null && cabinetTr != null)
                    {
                        cardTr = cabinetTr.Find($"RankCard_{i}");
                    }
                    if (cardTr == null) continue;
                    Text rTxt = cardTr.Find("RankNum")?.GetComponent<Text>();
                    Text nTxt = cardTr.Find("PlayerName")?.GetComponent<Text>();
                    Text sTxt = (cardTr.Find("Score") ?? cardTr.Find("ScoreText"))?.GetComponent<Text>();
                    Image bgImg = cardTr.GetComponent<Image>();
                    RegisterRankingCard(rTxt, nTxt, sTxt, bgImg);
                }
            }

            // Ensure all registered cards are parented inside cabinet and positioned for 6-per-page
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

            EnsurePaginationBar();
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
            UIStyleKit.StyleButton(editNameBtn, UIStyleKit.BtnBlue);

            Text label = btnTr.Find("Label")?.GetComponent<Text>();
            if (label != null)
            {
                string curName = SaveData.Current != null && !string.IsNullOrEmpty(SaveData.Current.playerName)
                    ? SaveData.Current.playerName
                    : "YOU";
                label.text = curName;
                UIStyleKit.StyleText(label, 21, Color.white, true, TextAnchor.MiddleCenter);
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
                cabinetTr.SetAsFirstSibling();
            }

            RectTransform cabRt = cabinetTr.GetComponent<RectTransform>();
            cabRt.anchorMin = new Vector2(0.04f, 0f);
            cabRt.anchorMax = new Vector2(0.96f, 1f);
            cabRt.pivot = new Vector2(0.5f, 0.5f);
            cabRt.offsetMin = new Vector2(0f, 64f);
            cabRt.offsetMax = new Vector2(0f, -206f);
            UIStyleKit.StylePanel(cabinetTr.GetComponent<Image>(), UIStyleKit.PanelBgDark, highlighted: true);

            // Inner recessed tray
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
            trayRt.offsetMin = new Vector2(14f, 96f);
            trayRt.offsetMax = new Vector2(-14f, -88f);
            Image trayImg = cabinetInnerTrayTr.GetComponent<Image>();
            UIStyleKit.StyleInsetSlot(trayImg, new Color(0.05f, 0.07f, 0.12f, 0.96f));
            trayImg.raycastTarget = false;

            // Responsive Vertical Layout Group container inside CabinetInnerTray
            rankCardsContainerTr = cabinetInnerTrayTr.Find("RankCardsContainer");
            if (rankCardsContainerTr == null)
            {
                GameObject listGo = new GameObject("RankCardsContainer", typeof(RectTransform), typeof(VerticalLayoutGroup));
                listGo.transform.SetParent(cabinetInnerTrayTr, false);
                rankCardsContainerTr = listGo.transform;
            }
            RectTransform listRt = rankCardsContainerTr.GetComponent<RectTransform>();
            listRt.anchorMin = Vector2.zero;
            listRt.anchorMax = Vector2.one;
            listRt.offsetMin = new Vector2(8f, 8f);
            listRt.offsetMax = new Vector2(-8f, -8f);

            VerticalLayoutGroup vlg = rankCardsContainerTr.GetComponent<VerticalLayoutGroup>();
            if (vlg == null) vlg = rankCardsContainerTr.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 10f;
            vlg.padding = new RectOffset(0, 0, 0, 0);
            vlg.childAlignment = TextAnchor.UpperCenter;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = true;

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

            tabOfflineBtn = CreateOrGetFolderTab(tabsBarTr, "Tab_Offline", "MY RECORDS", UIStyleKit.GetTrophyIcon(), 0, () => SelectTab(RankingTab.OfflinePersonal));
            tabOnlineBtn  = CreateOrGetFolderTab(tabsBarTr, "Tab_Online",  "GLOBAL ONLINE", UIStyleKit.GetSparkleIcon(), 1, () => SelectTab(RankingTab.OnlineGlobal));

            // Context Banner inside top of RankingCabinet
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
                UIStyleKit.StylePanel(bannerTr.GetComponent<Image>(), UIStyleKit.PanelBgDark, highlighted: true);

                userRankText.transform.SetParent(bannerTr, false);
                RectTransform urRt = userRankText.GetComponent<RectTransform>();
                urRt.anchorMin = Vector2.zero;
                urRt.anchorMax = Vector2.one;
                urRt.offsetMin = new Vector2(16f, 2f);
                urRt.offsetMax = new Vector2(-16f, -2f);
                UIStyleKit.StyleText(userRankText, 22, UIStyleKit.AccentGold, true, TextAnchor.MiddleCenter);
                userRankText.resizeTextForBestFit = true;
                userRankText.resizeTextMinSize = 15;
                userRankText.resizeTextMaxSize = 23;
            }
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
                UIStyleKit.StyleText(lbl, 24, Color.white, true, TextAnchor.MiddleLeft);
            }

            return btn;
        }

        private void UpgradeRankCardLayout(int index, Text rankTxt, Text nameTxt, Text scoreTxt, Image bgImg)
        {
            if (bgImg == null) return;
            Transform cardTr = bgImg.transform;

            if (index >= CARDS_PER_PAGE)
            {
                cardTr.gameObject.SetActive(false);
                while (rankBadgeBgs.Count <= index) rankBadgeBgs.Add(null);
                while (avatarIcons.Count <= index) avatarIcons.Add(null);
                while (subTexts.Count <= index) subTexts.Add(null);
                return;
            }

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

            // 1. Rank Badge Slot (Left)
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
            badgeRt.anchorMin = new Vector2(0.015f, 0.14f);
            badgeRt.anchorMax = new Vector2(0.145f, 0.86f);
            badgeRt.pivot = new Vector2(0.5f, 0.5f);
            badgeRt.offsetMin = Vector2.zero;
            badgeRt.offsetMax = Vector2.zero;

            Image badgeImg = badgeTr.GetComponent<Image>();
            UIStyleKit.StyleInsetSlot(badgeImg, UIStyleKit.InsetBgDark);
            while (rankBadgeBgs.Count <= index) rankBadgeBgs.Add(null);
            rankBadgeBgs[index] = badgeImg;

            if (rankTxt != null)
            {
                RectTransform rRt = rankTxt.GetComponent<RectTransform>();
                rRt.anchorMin = new Vector2(0.015f, 0.14f);
                rRt.anchorMax = new Vector2(0.145f, 0.86f);
                rRt.pivot = new Vector2(0.5f, 0.5f);
                rRt.offsetMin = Vector2.zero;
                rRt.offsetMax = Vector2.zero;
                UIStyleKit.StyleText(rankTxt, 25, Color.white, true, TextAnchor.MiddleCenter);
            }

            // 2. Cat Breed Avatar Slot
            Transform avatarSlotTr = cardTr.Find("CatAvatarSlot");
            if (avatarSlotTr == null)
            {
                GameObject slotGo = new GameObject("CatAvatarSlot", typeof(RectTransform), typeof(Image));
                slotGo.transform.SetParent(cardTr, false);
                avatarSlotTr = slotGo.transform;

                GameObject iconGo = new GameObject("AvatarIcon", typeof(RectTransform), typeof(Image));
                iconGo.transform.SetParent(avatarSlotTr, false);
                RectTransform iconRt = iconGo.GetComponent<RectTransform>();
                iconRt.anchorMin = new Vector2(0.08f, 0.08f);
                iconRt.anchorMax = new Vector2(0.92f, 0.92f);
                iconRt.offsetMin = Vector2.zero;
                iconRt.offsetMax = Vector2.zero;
            }
            RectTransform slotRt = avatarSlotTr.GetComponent<RectTransform>();
            slotRt.anchorMin = new Vector2(0.16f, 0.14f);
            slotRt.anchorMax = new Vector2(0.245f, 0.86f);
            slotRt.pivot = new Vector2(0.5f, 0.5f);
            slotRt.offsetMin = Vector2.zero;
            slotRt.offsetMax = Vector2.zero;
            UIStyleKit.StyleInsetSlot(avatarSlotTr.GetComponent<Image>(), UIStyleKit.InsetBgDark);

            Image avatarImg = avatarSlotTr.Find("AvatarIcon")?.GetComponent<Image>();
            if (avatarImg != null)
            {
                avatarImg.preserveAspect = true;
                avatarImg.raycastTarget = false;
            }
            while (avatarIcons.Count <= index) avatarIcons.Add(null);
            avatarIcons[index] = avatarImg;

            // 3. Primary Name Text & Secondary Sub-Stats Line
            if (nameTxt != null)
            {
                RectTransform nRt = nameTxt.GetComponent<RectTransform>();
                nRt.anchorMin = new Vector2(0.265f, 0.50f);
                nRt.anchorMax = new Vector2(0.755f, 0.90f);
                nRt.pivot = new Vector2(0.5f, 0.5f);
                nRt.offsetMin = Vector2.zero;
                nRt.offsetMax = Vector2.zero;
                UIStyleKit.StyleText(nameTxt, 25, Color.white, true, TextAnchor.MiddleLeft);
            }

            Transform subTr = cardTr.Find("SubStatsText");
            if (subTr == null)
            {
                GameObject subGo = new GameObject("SubStatsText", typeof(RectTransform), typeof(Text));
                subGo.transform.SetParent(cardTr, false);
                subTr = subGo.transform;
            }
            RectTransform subRt = subTr.GetComponent<RectTransform>();
            subRt.anchorMin = new Vector2(0.265f, 0.10f);
            subRt.anchorMax = new Vector2(0.755f, 0.48f);
            subRt.pivot = new Vector2(0.5f, 0.5f);
            subRt.offsetMin = Vector2.zero;
            subRt.offsetMax = Vector2.zero;
            Text subTxt = subTr.GetComponent<Text>();
            UIStyleKit.StyleText(subTxt, 17, UIStyleKit.TextSecondary, true, TextAnchor.MiddleLeft);
            while (subTexts.Count <= index) subTexts.Add(null);
            subTexts[index] = subTxt;

            // 4. Right Altitude Score Text
            if (scoreTxt != null)
            {
                RectTransform sRt = scoreTxt.GetComponent<RectTransform>();
                sRt.anchorMin = new Vector2(0.76f, 0.14f);
                sRt.anchorMax = new Vector2(0.98f, 0.86f);
                sRt.pivot = new Vector2(0.5f, 0.5f);
                sRt.offsetMin = Vector2.zero;
                sRt.offsetMax = Vector2.zero;
                UIStyleKit.StyleText(scoreTxt, 30, UIStyleKit.AccentCyan, true, TextAnchor.MiddleRight);
            }
        }

        private void EnsurePaginationBar()
        {
            if (cabinetTr == null) return;

            Transform pageBarTr = cabinetTr.Find("RankingPageBar");
            if (pageBarTr == null)
            {
                GameObject barGo = new GameObject("RankingPageBar", typeof(RectTransform));
                barGo.transform.SetParent(cabinetTr, false);
                pageBarTr = barGo.transform;
            }

            RectTransform barRt = pageBarTr.GetComponent<RectTransform>();
            barRt.anchorMin = new Vector2(0.02f, 0f);
            barRt.anchorMax = new Vector2(0.98f, 0f);
            barRt.pivot = new Vector2(0.5f, 0f);
            barRt.anchoredPosition = new Vector2(0f, 14f);
            barRt.sizeDelta = new Vector2(0f, 74f);

            prevPageBtn = CreateOrGetPageBtn(pageBarTr, "PrevPageBtn", "< PREV", new Vector2(-296f, 0f), () => ChangePage(-1));
            nextPageBtn = CreateOrGetPageBtn(pageBarTr, "NextPageBtn", "NEXT >", new Vector2(296f, 0f),  () => ChangePage(1));

            Transform indTr = pageBarTr.Find("PageIndicatorText");
            if (indTr == null)
            {
                GameObject indGo = new GameObject("PageIndicatorText", typeof(RectTransform), typeof(Text));
                indGo.transform.SetParent(pageBarTr, false);
                indTr = indGo.transform;
            }
            RectTransform indRt = indTr.GetComponent<RectTransform>();
            indRt.anchorMin = new Vector2(0.5f, 0.5f);
            indRt.anchorMax = new Vector2(0.5f, 0.5f);
            indRt.pivot = new Vector2(0.5f, 0.5f);
            indRt.anchoredPosition = Vector2.zero;
            indRt.sizeDelta = new Vector2(330f, 52f);

            pageIndicatorText = indTr.GetComponent<Text>();
            UIStyleKit.StyleText(pageIndicatorText, 21, UIStyleKit.TextSecondary, true, TextAnchor.MiddleCenter);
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

                UIStyleKit.StylePanel(onlineAuthGateGo.GetComponent<Image>(), UIStyleKit.PanelBgLight, highlighted: true);

                GameObject titleGo = new GameObject("AuthTitle", typeof(RectTransform), typeof(Text));
                titleGo.transform.SetParent(gateTr, false);
                RectTransform tRt = titleGo.GetComponent<RectTransform>();
                tRt.anchorMin = new Vector2(0.06f, 0.70f);
                tRt.anchorMax = new Vector2(0.94f, 0.88f);
                tRt.offsetMin = Vector2.zero;
                tRt.offsetMax = Vector2.zero;
                onlineAuthTitleText = titleGo.GetComponent<Text>();
                onlineAuthTitleText.text = "GOOGLE SIGN-IN REQUIRED";
                UIStyleKit.StyleText(onlineAuthTitleText, 30, UIStyleKit.AccentGold, true, TextAnchor.MiddleCenter);

                GameObject subGo = new GameObject("AuthSubtitle", typeof(RectTransform), typeof(Text));
                subGo.transform.SetParent(gateTr, false);
                RectTransform sRt = subGo.GetComponent<RectTransform>();
                sRt.anchorMin = new Vector2(0.08f, 0.36f);
                sRt.anchorMax = new Vector2(0.92f, 0.66f);
                sRt.offsetMin = Vector2.zero;
                sRt.offsetMax = Vector2.zero;
                onlineAuthSubText = subGo.GetComponent<Text>();
                onlineAuthSubText.text = "Online Ranking is empty because you are not signed in.\nSign in with your Google Account to upload your record and view global rankings.";
                onlineAuthSubText.horizontalOverflow = HorizontalWrapMode.Wrap;
                UIStyleKit.StyleText(onlineAuthSubText, 21, UIStyleKit.TextSecondary, true, TextAnchor.MiddleCenter);

                googleSignInBtn = CreateOrGetPageBtn(gateTr, "GoogleSignInBtn", "G  SIGN IN WITH GOOGLE", Vector2.zero, OnGoogleSignInClicked);
                RectTransform gRt = googleSignInBtn.GetComponent<RectTransform>();
                gRt.anchorMin = new Vector2(0.5f, 0.18f);
                gRt.anchorMax = new Vector2(0.5f, 0.18f);
                gRt.anchoredPosition = Vector2.zero;
                gRt.sizeDelta = new Vector2(460f, 76f);
                UIStyleKit.StyleButton(googleSignInBtn, UIStyleKit.BtnBlue);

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
                UIManager.Instance?.ShowToast("GOOGLE SIGN-IN NOT CONNECTED YET", UIStyleKit.AccentCyan);
            }
        }

        private Button CreateOrGetPageBtn(Transform parent, string name, string label, Vector2 pos, UnityEngine.Events.UnityAction onClick)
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
            UIStyleKit.StyleButton(btn, UIStyleKit.BtnSlate);

            Text txt = tr.Find("Label")?.GetComponent<Text>();
            if (txt != null)
            {
                txt.text = label;
                UIStyleKit.StyleText(txt, 25, Color.white, true, TextAnchor.MiddleCenter);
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
                nameModalGo.GetComponent<Image>().color = new Color(0.02f, 0.03f, 0.06f, 0.86f);

                // Dialog Box
                GameObject boxGo = new GameObject("DialogBox", typeof(RectTransform), typeof(Image));
                boxGo.transform.SetParent(modalTr, false);
                RectTransform boxRt = boxGo.GetComponent<RectTransform>();
                boxRt.anchorMin = new Vector2(0.5f, 0.55f);
                boxRt.anchorMax = new Vector2(0.5f, 0.55f);
                boxRt.pivot = new Vector2(0.5f, 0.5f);
                boxRt.sizeDelta = new Vector2(760f, 360f);
                UIStyleKit.StylePanel(boxGo.GetComponent<Image>(), UIStyleKit.PanelBgDark, highlighted: true);

                // Title
                GameObject titleGo = new GameObject("ModalTitle", typeof(RectTransform), typeof(Text));
                titleGo.transform.SetParent(boxGo.transform, false);
                RectTransform tRt = titleGo.GetComponent<RectTransform>();
                tRt.anchorMin = new Vector2(0.5f, 0.80f);
                tRt.anchorMax = new Vector2(0.5f, 0.80f);
                tRt.sizeDelta = new Vector2(680f, 54f);
                Text tTxt = titleGo.GetComponent<Text>();
                tTxt.text = "SET CLIMBER NICKNAME";
                UIStyleKit.StyleText(tTxt, 28, UIStyleKit.AccentGold, true, TextAnchor.MiddleCenter);

                // Input Slot
                GameObject inputGo = new GameObject("NameInputField", typeof(RectTransform), typeof(Image), typeof(InputField));
                inputGo.transform.SetParent(boxGo.transform, false);
                RectTransform inRt = inputGo.GetComponent<RectTransform>();
                inRt.anchorMin = new Vector2(0.5f, 0.52f);
                inRt.anchorMax = new Vector2(0.5f, 0.52f);
                inRt.sizeDelta = new Vector2(620f, 78f);
                UIStyleKit.StyleInsetSlot(inputGo.GetComponent<Image>(), UIStyleKit.InsetBgDark);

                GameObject textChild = new GameObject("Text", typeof(RectTransform), typeof(Text));
                textChild.transform.SetParent(inputGo.transform, false);
                RectTransform tcRt = textChild.GetComponent<RectTransform>();
                tcRt.anchorMin = Vector2.zero;
                tcRt.anchorMax = Vector2.one;
                tcRt.offsetMin = new Vector2(18f, 6f);
                tcRt.offsetMax = new Vector2(-18f, -6f);
                Text inTxt = textChild.GetComponent<Text>();
                inTxt.supportRichText = false;
                UIStyleKit.StyleText(inTxt, 28, Color.white, true, TextAnchor.MiddleCenter);

                GameObject placeholderChild = new GameObject("Placeholder", typeof(RectTransform), typeof(Text));
                placeholderChild.transform.SetParent(inputGo.transform, false);
                RectTransform phRt = placeholderChild.GetComponent<RectTransform>();
                phRt.anchorMin = Vector2.zero;
                phRt.anchorMax = Vector2.one;
                phRt.offsetMin = new Vector2(18f, 6f);
                phRt.offsetMax = new Vector2(-18f, -6f);
                Text phTxt = placeholderChild.GetComponent<Text>();
                phTxt.text = "Enter nickname (max 14 chars)...";
                UIStyleKit.StyleText(phTxt, 22, new Color(0.55f, 0.62f, 0.74f, 0.75f), false, TextAnchor.MiddleCenter);

                nameInputField = inputGo.GetComponent<InputField>();
                nameInputField.textComponent = inTxt;
                nameInputField.placeholder = phTxt;
                nameInputField.characterLimit = 14;

                // Cancel & Save Buttons
                Button cancelBtn = CreateOrGetPageBtn(boxGo.transform, "CancelBtn", "CANCEL", new Vector2(-165f, -108f), CloseNameEditModal);
                cancelBtn.GetComponent<RectTransform>().sizeDelta = new Vector2(260f, 68f);
                UIStyleKit.StyleButton(cancelBtn, UIStyleKit.BtnSlate);

                Button saveBtn = CreateOrGetPageBtn(boxGo.transform, "SaveBtn", "SAVE NAME", new Vector2(165f, -108f), ConfirmNameEdit);
                saveBtn.GetComponent<RectTransform>().sizeDelta = new Vector2(260f, 68f);
                UIStyleKit.StyleButton(saveBtn, UIStyleKit.BtnGreen);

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
            currentPageIndex = 0;

            if (activeTab == RankingTab.OnlineGlobal)
            {
                TriggerOnlineSyncAndJumpToPlayerPage();
            }
            else
            {
                RefreshUI();
            }
        }

        private void ChangePage(int delta)
        {
            int next = Mathf.Clamp(currentPageIndex + delta, 0, Mathf.Max(0, totalPages - 1));
            if (next == currentPageIndex) return;
            AudioManager.Instance?.PlayClick();
            currentPageIndex = next;
            RefreshUI();
        }

        public void Show()
        {
            if (rankingPanel != null)
            {
                rankingPanel.SetActive(true);
            }

            EnsurePixelRankingLayout();
            currentPageIndex = 0;
            if (activeTab == RankingTab.OnlineGlobal)
            {
                TriggerOnlineSyncAndJumpToPlayerPage();
            }
            else
            {
                RefreshUI();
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

        private void TriggerOnlineSyncAndJumpToPlayerPage()
        {
            List<RankingEntry> board = BuildOnlineLeaderboard(out int userIndex);
            totalPages = Mathf.Max(1, Mathf.CeilToInt(board.Count / (float)CARDS_PER_PAGE));
            currentPageIndex = userIndex >= 0
                ? Mathf.Clamp(userIndex / CARDS_PER_PAGE, 0, totalPages - 1)
                : 0;
            RefreshUI();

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
                // Keep synced in status header without tofu bullets
                if (statusSubheaderText != null && activeTab == RankingTab.OnlineGlobal)
                {
                    statusSubheaderText.text = "SYNC COMPLETE";
                }

                if (req.result == UnityWebRequest.Result.Success && !string.IsNullOrEmpty(req.downloadHandler.text))
                {
                    // Optional custom endpoint parsed if valid JSON wrapper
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
                        // Keep default Global Season roster on malformed response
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
                string breedName = GetBreedDisplayName(rec.skinId);
                string title = $"{recNick}   •   {breedName}";
                string sub = (i == 0)
                    ? $"BEST RECORD  •  {rec.dateStr}  •  {rec.fishCollected} FISH  •  x{rec.maxCombo}"
                    : $"{rec.dateStr}  •  {rec.fishCollected} FISH  •  MAX x{rec.maxCombo}";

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

        private static string GetLeagueTierLabel(int meters)
        {
            if (meters >= 400) return "GRANDMASTER • ORBIT";
            if (meters >= 220) return "DIAMOND • STRATOSPHERE";
            if (meters >= 100) return "GOLD • SKYLINE";
            if (meters >= 45)  return "SILVER • ROOFTOPS";
            return "BRONZE • ALLEY";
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
                    statusSubheaderText.text = "OFFLINE PERSONAL LOG • TOP 12 RUNS";
                    statusSubheaderText.color = UIStyleKit.AccentCyan;
                }

                if (userRankText != null)
                {
                    userRankText.text = $"PERSONAL BEST: {bestMeters}m   •   TOTAL RUNS: {totalRuns}   •   TOP-5 AVG: {top5Avg}m";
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
                        onlineAuthTitleText.text = isSignedIn ? "NO ONLINE RECORDS YET" : "GOOGLE SIGN-IN REQUIRED";
                    }
                    if (onlineAuthSubText != null)
                    {
                        onlineAuthSubText.text = isSignedIn
                            ? "Signed in with Google, but no global records have been uploaded yet."
                            : "Online Ranking is empty because you are not signed in.\nSign in with your Google Account to upload your record and view global rankings.";
                    }
                    if (googleSignInBtn != null)
                    {
                        googleSignInBtn.gameObject.SetActive(!isSignedIn);
                    }
                }

                if (statusSubheaderText != null)
                {
                    statusSubheaderText.text = isOnlineSyncing
                        ? "SYNCING GLOBAL LEADERBOARD..."
                        : (isSignedIn ? "GOOGLE ACCOUNT CONNECTED • ONLINE" : "NOT SIGNED IN • OFFLINE");
                    statusSubheaderText.color = isSignedIn ? UIStyleKit.BtnGreen : UIStyleKit.TextSecondary;
                }

                if (userRankText != null)
                {
                    if (!isSignedIn)
                    {
                        userRankText.text = "SIGN IN WITH GOOGLE TO VIEW & COMPETE IN ONLINE RANKINGS";
                    }
                    else if (displayList.Count == 0 || userIndex < 0)
                    {
                        userRankText.text = "NO ONLINE RECORDS FOUND YET";
                    }
                    else if (userIndex > 0)
                    {
                        int userRank = userIndex + 1;
                        int userScore = displayList[userIndex].score;
                        RankingEntry nextRival = displayList[userIndex - 1];
                        int metersToPass = Mathf.Max(1, (nextRival.score - userScore) + 1);
                        userRankText.text = $"GLOBAL RANK: #{userRank}/{displayList.Count}   •   NEXT RIVAL: {nextRival.playerName} (+{metersToPass}m to pass!)";
                    }
                    else
                    {
                        int userScore = displayList[userIndex].score;
                        userRankText.text = $"GLOBAL RANK: #1/{displayList.Count}   •   YOU RULE THE ROOFTOPS ({userScore}m)!";
                    }
                }
            }

            totalPages = Mathf.Max(1, Mathf.CeilToInt(displayList.Count / (float)CARDS_PER_PAGE));
            currentPageIndex = Mathf.Clamp(currentPageIndex, 0, totalPages - 1);

            UpdatePaginationControls(displayList.Count);
            PopulateVisibleCards(displayList);
        }

        private void StyleFolderTabs()
        {
            StyleSingleFolderTab(tabOfflineBtn, activeTab == RankingTab.OfflinePersonal);
            StyleSingleFolderTab(tabOnlineBtn,  activeTab == RankingTab.OnlineGlobal);
        }

        private static void StyleSingleFolderTab(Button btn, bool isActive)
        {
            if (btn == null) return;
            RectTransform rt = btn.GetComponent<RectTransform>();
            if (rt != null)
            {
                rt.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, isActive ? 74f : 64f);
            }
            UIStyleKit.StyleButton(btn, isActive ? UIStyleKit.BtnBlue : UIStyleKit.BtnSlate);
            Text lbl = btn.transform.Find("Label")?.GetComponent<Text>();
            if (lbl != null)
            {
                lbl.color = isActive ? Color.white : new Color(0.75f, 0.82f, 0.94f, 0.90f);
            }
        }

        private void UpdatePaginationControls(int totalEntries)
        {
            if (pageIndicatorText != null)
            {
                if (totalEntries == 0)
                {
                    pageIndicatorText.text = "NO RUNS RECORDED YET — PLAY A RUN!";
                }
                else
                {
                    pageIndicatorText.text = $"PAGE {currentPageIndex + 1} / {totalPages}";
                }
            }

            if (prevPageBtn != null)
            {
                prevPageBtn.interactable = (currentPageIndex > 0);
                UIStyleKit.StyleButton(prevPageBtn, currentPageIndex > 0 ? UIStyleKit.BtnBlue : UIStyleKit.BtnSlate);
            }

            if (nextPageBtn != null)
            {
                nextPageBtn.interactable = (currentPageIndex < totalPages - 1);
                UIStyleKit.StyleButton(nextPageBtn, currentPageIndex < totalPages - 1 ? UIStyleKit.BtnBlue : UIStyleKit.BtnSlate);
            }
        }

        private void PopulateVisibleCards(List<RankingEntry> displayList)
        {
            int startIndex = currentPageIndex * CARDS_PER_PAGE;
            int visibleSlots = Mathf.Min(CARDS_PER_PAGE, cardBackgrounds.Count);
            bool hideAllForAuthGate = (activeTab == RankingTab.OnlineGlobal && displayList.Count == 0);

            for (int i = 0; i < visibleSlots; i++)
            {
                Image cardBg = cardBackgrounds[i];
                if (cardBg == null) continue;

                if (hideAllForAuthGate)
                {
                    cardBg.gameObject.SetActive(false);
                    continue;
                }

                cardBg.gameObject.SetActive(true);
                int dataIndex = startIndex + i;
                int rankPos = dataIndex + 1;

                if (dataIndex >= displayList.Count)
                {
                    if (i < rankNumTexts.Count && rankNumTexts[i] != null)
                    {
                        rankNumTexts[i].text = $"#{rankPos}";
                        rankNumTexts[i].color = new Color(0.45f, 0.50f, 0.62f, 0.65f);
                    }
                    if (i < rankBadgeBgs.Count && rankBadgeBgs[i] != null)
                    {
                        UIStyleKit.StyleInsetSlot(rankBadgeBgs[i], new Color(0.06f, 0.08f, 0.13f, 0.75f));
                    }
                    if (i < avatarIcons.Count && avatarIcons[i] != null)
                    {
                        Sprite defaultSp = PlayerController.GetOrCreateRuntimeBreedPreviewSprite("orange");
                        if (defaultSp != null)
                        {
                            avatarIcons[i].sprite = defaultSp;
                        }
                        avatarIcons[i].color = new Color(0.18f, 0.22f, 0.32f, 0.45f);
                    }
                    if (i < nameTexts.Count && nameTexts[i] != null)
                    {
                        nameTexts[i].text = "--- EMPTY SLOT ---";
                        nameTexts[i].color = new Color(0.48f, 0.54f, 0.66f, 0.65f);
                    }
                    if (i < subTexts.Count && subTexts[i] != null)
                    {
                        subTexts[i].text = "NO RECORD YET";
                        subTexts[i].color = new Color(0.38f, 0.44f, 0.56f, 0.55f);
                    }
                    if (i < scoreTexts.Count && scoreTexts[i] != null)
                    {
                        scoreTexts[i].text = "-- m";
                        scoreTexts[i].color = new Color(0.45f, 0.50f, 0.62f, 0.60f);
                    }
                    UIStyleKit.StylePanel(cardBg, new Color(0.08f, 0.10f, 0.17f, 0.72f), highlighted: false);
                    continue;
                }

                RankingEntry entry = displayList[dataIndex];

                // 1. Rank Badge
                if (i < rankNumTexts.Count && rankNumTexts[i] != null)
                {
                    rankNumTexts[i].text = $"#{rankPos}";
                    if (rankPos == 1)
                    {
                        rankNumTexts[i].color = new Color(1f, 0.90f, 0.25f, 1f);
                    }
                    else if (rankPos == 2)
                    {
                        rankNumTexts[i].color = new Color(0.90f, 0.94f, 1f, 1f);
                    }
                    else if (rankPos == 3)
                    {
                        rankNumTexts[i].color = new Color(0.96f, 0.64f, 0.42f, 1f);
                    }
                    else
                    {
                        rankNumTexts[i].color = new Color(0.78f, 0.84f, 0.94f, 1f);
                    }
                }

                if (i < rankBadgeBgs.Count && rankBadgeBgs[i] != null)
                {
                    Color badgeTint = rankPos switch
                    {
                        1 => new Color(0.42f, 0.30f, 0.08f, 1f),
                        2 => new Color(0.24f, 0.28f, 0.38f, 1f),
                        3 => new Color(0.36f, 0.20f, 0.12f, 1f),
                        _ => UIStyleKit.InsetBgDark
                    };
                    UIStyleKit.StyleInsetSlot(rankBadgeBgs[i], badgeTint);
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
                    nameTexts[i].color = entry.isUser ? UIStyleKit.AccentGold : Color.white;
                }

                if (i < subTexts.Count && subTexts[i] != null)
                {
                    subTexts[i].text = entry.subtitle;
                    subTexts[i].color = entry.isUser
                        ? new Color(0.96f, 0.86f, 0.52f, 0.95f)
                        : new Color(0.66f, 0.76f, 0.90f, 0.92f);
                }

                // 4. Score
                if (i < scoreTexts.Count && scoreTexts[i] != null)
                {
                    scoreTexts[i].text = $"{entry.score}m";
                    scoreTexts[i].color = entry.isUser ? UIStyleKit.AccentCyan : new Color(0.84f, 0.90f, 0.98f, 1f);
                }

                // 5. Card Background Highlight
                Color cardTint = entry.isUser
                    ? new Color(0.20f, 0.30f, 0.48f, 0.98f)
                    : UIStyleKit.PanelBgLight;
                UIStyleKit.StylePanel(cardBg, cardTint, highlighted: entry.isUser || rankPos == 1);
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
