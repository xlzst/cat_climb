using UnityEngine;
using UnityEngine.UI;
using MyProject;

namespace MyProject.UI
{
    public class MainMenuUI : MonoBehaviour
    {
        [Header("UI References")]
        [SerializeField] private GameObject menuPanel;
        [SerializeField] private Text titleText;
        [SerializeField] private Text subtitleText;
        [SerializeField] private Text highScoreText;
        [SerializeField] private Button playButton;
        [SerializeField] private Text playButtonText;
        [SerializeField] private Button skinsButton;
        [SerializeField] private Button missionButton;
        [SerializeField] private Button rankingButton;
        [SerializeField] private Button soundButton;
        [SerializeField] private Text soundButtonText;

        [Header("Animation Settings")]
        [SerializeField] private bool pulsePlayButton = true;
        [SerializeField] private float pulseSpeed = 2.6f;
        [SerializeField] private float pulseAmount = 0.04f;

        public const int SHIELD_BOOSTER_COST = 25;
        public const int SPRING_BOOSTER_COST = 40;

        private bool isShieldBoosterSelected = false;
        private bool isSpringBoosterSelected = false;

        private Button shieldBoosterBtn;
        private Text shieldBoosterText;
        private Text shieldBoosterSubText;
        private Image shieldBoosterFishIcon;
        private Button springBoosterBtn;
        private Text springBoosterText;
        private Text springBoosterSubText;
        private Image springBoosterFishIcon;
        private Image shieldBoosterIcon;
        private Image springBoosterIcon;

        private Button centerTapToPlayBtn;
        private Vector3 originalButtonScale = Vector3.one;
        private RectTransform titleLogoRect;
        private Vector2 titleLogoBasePos;
        private bool titleLogoCached = false;
        private Text menuCoinText;
        private GameObject missionAlertBadge;
        private Text missionAlertText;
        private GameObject shopUpgradeBadge;
        private Text shopUpgradeBadgeText;
        private bool layoutInitialized = false;

        private void Awake()
        {
            if (playButton != null)
            {
                originalButtonScale = playButton.transform.localScale;
                playButton.onClick.AddListener(OnPlayClicked);
            }
            if (skinsButton != null)
            {
                skinsButton.onClick.AddListener(OnSkinsClicked);
            }
            if (missionButton != null)
            {
                missionButton.onClick.AddListener(OnMissionClicked);
            }
            if (rankingButton != null)
            {
                rankingButton.onClick.AddListener(OnRankingClicked);
            }

            EnsureMenuButtons();
        }

        public void EnsureMenuButtons()
        {
            EnsureSoundButton();
            EnsurePixelMenuLayout();
            UpdateSoundButtonVisual();
        }

        private void EnsureSoundButton()
        {
            if (soundButton == null && menuPanel != null)
            {
                Transform existing = menuPanel.transform.Find("SoundToggleBtn");
                if (existing != null)
                {
                    soundButton = existing.GetComponent<Button>();
                    soundButtonText = existing.GetComponentInChildren<Text>();
                }
                else
                {
                    GameObject btnGo = new GameObject("SoundToggleBtn", typeof(RectTransform), typeof(Image), typeof(Button), typeof(ButtonPressFeedback));
                    btnGo.transform.SetParent(menuPanel.transform, false);

                    soundButton = btnGo.GetComponent<Button>();

                    GameObject txtGo = new GameObject("SoundBtnText", typeof(RectTransform), typeof(Text));
                    txtGo.transform.SetParent(btnGo.transform, false);
                    RectTransform txtRt = txtGo.GetComponent<RectTransform>();
                    txtRt.anchorMin = Vector2.zero;
                    txtRt.anchorMax = Vector2.one;
                    txtRt.sizeDelta = Vector2.zero;

                    soundButtonText = txtGo.GetComponent<Text>();
                }
            }

            if (soundButton != null)
            {
                soundButton.onClick.RemoveListener(OnSoundClicked);
                soundButton.onClick.AddListener(OnSoundClicked);
            }
        }

        private void EnsurePixelMenuLayout()
        {
            if (layoutInitialized || menuPanel == null) return;
            layoutInitialized = true;

            SafeAreaFitter fitter = menuPanel.GetComponent<SafeAreaFitter>();
            if (fitter == null)
            {
                fitter = menuPanel.AddComponent<SafeAreaFitter>();
            }
            fitter.SetBackdropBleedEnabled(false);

            // 1. Nearly transparent warm backdrop so brick building background & bottom cat shine cleanly
            Image panelImg = menuPanel.GetComponent<Image>();
            if (panelImg != null)
            {
                panelImg.sprite = null;
                panelImg.color = new Color(0.14f, 0.08f, 0.04f, 0.04f);
                panelImg.raycastTarget = false;
            }

            // 1B. Invisible Open-Center Tap-to-Play Trigger (behind Boosters, Top HUD, and Bottom Dock)
            EnsureCenterTapToPlayArea();

            // 2. Top-Left Warm Cream Fish Pill (Y = 0.935)
            Transform coinPillTr = menuPanel.transform.Find("MenuCoinPill");
            if (coinPillTr == null)
            {
                GameObject pillGo = new GameObject("MenuCoinPill", typeof(RectTransform), typeof(Image));
                pillGo.transform.SetParent(menuPanel.transform, false);
                coinPillTr = pillGo.transform;

                GameObject coinTxtGo = new GameObject("CoinPillText", typeof(RectTransform), typeof(Text));
                coinTxtGo.transform.SetParent(pillGo.transform, false);
                RectTransform ctRt = coinTxtGo.GetComponent<RectTransform>();
                ctRt.anchorMin = new Vector2(0.36f, 0.04f);
                ctRt.anchorMax = new Vector2(0.94f, 0.96f);
                ctRt.offsetMin = Vector2.zero;
                ctRt.offsetMax = Vector2.zero;

                menuCoinText = coinTxtGo.GetComponent<Text>();
            }
            else
            {
                menuCoinText = coinPillTr.Find("CoinPillText")?.GetComponent<Text>();
            }

            RectTransform coinPillRt = coinPillTr.GetComponent<RectTransform>();
            coinPillRt.anchorMin = new Vector2(0.155f, 0.935f);
            coinPillRt.anchorMax = new Vector2(0.155f, 0.935f);
            coinPillRt.pivot = new Vector2(0.5f, 0.5f);
            coinPillRt.anchoredPosition = Vector2.zero;
            coinPillRt.sizeDelta = new Vector2(236f, 70f);

            Image pillImg = coinPillTr.GetComponent<Image>();
            UIStyleKit.StyleCreamPill(pillImg);
            pillImg.raycastTarget = false;
            UIStyleKit.EnsureIconChild(coinPillTr, "FishIcon", UIStyleKit.GetFishIcon(), new Vector2(0.20f, 0.52f), new Vector2(40f, 40f));

            if (menuCoinText != null)
            {
                menuCoinText.raycastTarget = false;
                UIStyleKit.StyleNumberText(menuCoinText, 30, UIStyleKit.TextDarkBrown, TextAnchor.MiddleLeft);
            }

            // 3. Top-Center Warm Cream Best Score Pill (Y = 0.935)
            Transform bestPillTr = menuPanel.transform.Find("MenuBestPill");
            if (bestPillTr == null)
            {
                GameObject bestPillGo = new GameObject("MenuBestPill", typeof(RectTransform), typeof(Image));
                bestPillGo.transform.SetParent(menuPanel.transform, false);
                bestPillTr = bestPillGo.transform;
            }

            RectTransform bpRt = bestPillTr.GetComponent<RectTransform>();
            bpRt.anchorMin = new Vector2(0.520f, 0.935f);
            bpRt.anchorMax = new Vector2(0.520f, 0.935f);
            bpRt.pivot = new Vector2(0.5f, 0.5f);
            bpRt.anchoredPosition = Vector2.zero;
            bpRt.sizeDelta = new Vector2(336f, 70f);

            Image bpImg = bestPillTr.GetComponent<Image>();
            UIStyleKit.StyleCreamPill(bpImg);
            bpImg.raycastTarget = false;
            UIStyleKit.EnsureIconChild(bestPillTr, "TrophyIcon", UIStyleKit.GetTrophyIcon(), new Vector2(0.13f, 0.52f), new Vector2(38f, 38f));

            if (highScoreText != null)
            {
                if (highScoreText.transform.parent != bestPillTr)
                {
                    highScoreText.transform.SetParent(bestPillTr, false);
                }
                RectTransform hsRt = highScoreText.GetComponent<RectTransform>();
                hsRt.anchorMin = new Vector2(0.24f, 0.05f);
                hsRt.anchorMax = new Vector2(0.95f, 0.95f);
                hsRt.pivot = new Vector2(0.5f, 0.5f);
                hsRt.offsetMin = Vector2.zero;
                hsRt.offsetMax = Vector2.zero;
                highScoreText.raycastTarget = false;
                UIStyleKit.StyleNumberText(highScoreText, 27, UIStyleKit.TextDarkBrown, TextAnchor.MiddleCenter);
                highScoreText.resizeTextForBestFit = true;
                highScoreText.resizeTextMinSize = 18;
                highScoreText.resizeTextMaxSize = 27;
            }

            // 4. Top-Right Wood-Framed Square Settings Icon Button (84x84 at X = 0.905, Y = 0.935)
            if (soundButton != null)
            {
                RectTransform rt = soundButton.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(0.905f, 0.935f);
                rt.anchorMax = new Vector2(0.905f, 0.935f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.sizeDelta = new Vector2(84f, 84f);
                rt.anchoredPosition = Vector2.zero;

                UIStyleKit.StyleButton(soundButton, UIStyleKit.WoodFrameBase, 20, UIStyleKit.TextOnDark);
                UIStyleKit.EnsureIconChild(soundButton.transform, "GearIcon", UIStyleKit.GetGearIcon(), new Vector2(0.50f, 0.54f), new Vector2(44f, 44f), UIStyleKit.CreamSecondaryBg);
            }

            // 5. Custom 16-bit Pixel-Art Title Logo Banner (Y = 0.785) & Hide Design-Stage Subtitle
            Image titleLogoImg = UIStyleKit.EnsureIconChild(
                menuPanel.transform,
                "TitleLogoBanner",
                UIStyleKit.GetMainMenuTitleLogoSprite(),
                new Vector2(0.5f, 0.785f),
                new Vector2(880f, 220f),
                Color.white);
            if (titleLogoImg != null)
            {
                titleLogoImg.preserveAspect = true;
                titleLogoImg.raycastTarget = false;
                titleLogoRect = titleLogoImg.rectTransform;
                titleLogoBasePos = titleLogoRect.anchoredPosition;
                titleLogoCached = true;
            }

            if (titleText != null)
            {
                RectTransform titleRt = titleText.GetComponent<RectTransform>();
                titleRt.anchorMin = new Vector2(0.5f, 0.785f);
                titleRt.anchorMax = new Vector2(0.5f, 0.785f);
                titleRt.pivot = new Vector2(0.5f, 0.5f);
                titleRt.sizeDelta = new Vector2(900f, 116f);
                titleRt.anchoredPosition = Vector2.zero;
                UIStyleKit.StyleHeaderText(titleText, 86, UIStyleKit.AccentGold);
                titleText.enabled = false;
            }

            Transform existingRibbon = menuPanel.transform.Find("SubtitleRibbon");
            if (existingRibbon != null)
            {
                existingRibbon.gameObject.SetActive(false);
            }
            if (subtitleText != null)
            {
                subtitleText.text = string.Empty;
                subtitleText.gameObject.SetActive(false);
            }

            // 6. Pre-Run Booster Tray (Y = 0.415f, square wood-framed beveled icon cards)
            EnsureBoosterTray();

            // 7. Clean Pulsing "TAP TO PLAY" + PlayIcon above bottom dock (no flat green rectangle!)
            if (playButton != null)
            {
                RectTransform playRt = playButton.GetComponent<RectTransform>();
                playRt.anchorMin = new Vector2(0.5f, 0.245f);
                playRt.anchorMax = new Vector2(0.5f, 0.245f);
                playRt.pivot = new Vector2(0.5f, 0.5f);
                playRt.sizeDelta = new Vector2(560f, 96f);
                playRt.anchoredPosition = Vector2.zero;

                Image playBgImg = playButton.GetComponent<Image>();
                if (playBgImg != null)
                {
                    playBgImg.sprite = null;
                    playBgImg.color = Color.clear;
                    playBgImg.raycastTarget = true;
                }

                playButton.transition = Selectable.Transition.None;
                ButtonPressFeedback playFeedback = playButton.GetComponent<ButtonPressFeedback>();
                if (playFeedback != null)
                {
                    playFeedback.SetSuppressed(true);
                }

                Text playLbl = playButton.GetComponentInChildren<Text>(true);
                if (playLbl != null)
                {
                    playLbl.text = Loc.Get("menu_tap_to_play");
                    RectTransform lblRt = playLbl.GetComponent<RectTransform>();
                    lblRt.anchorMin = new Vector2(0.04f, 0.05f);
                    lblRt.anchorMax = new Vector2(0.82f, 0.95f);
                    lblRt.offsetMin = Vector2.zero;
                    lblRt.offsetMax = Vector2.zero;
                    UIStyleKit.StyleHeaderText(playLbl, 48, new Color(1f, 0.92f, 0.64f, 1f), TextAnchor.MiddleCenter, addShadow: true);
                    playLbl.resizeTextForBestFit = true;
                    playLbl.resizeTextMinSize = 28;
                    playLbl.resizeTextMaxSize = 48;
                }

                UIStyleKit.EnsureIconChild(
                    playButton.transform,
                    "PlayIcon",
                    UIStyleKit.GetPlayIcon(),
                    new Vector2(0.86f, 0.50f),
                    new Vector2(40f, 40f),
                    UIStyleKit.TextOnDark);
            }

            // 8. Bottom 3-Button Warm Wood Navigation Dock with Corner Ribbons (Y = 0.115)
            ConfigureDockButton(skinsButton, new Vector2(0.195f, 0.115f), UIStyleKit.GetWardrobeIcon(), Loc.Get("menu_shop"), UIStyleKit.AccentCoral);
            ConfigureDockButton(missionButton, new Vector2(0.500f, 0.115f), UIStyleKit.GetScrollIcon(), Loc.Get("menu_missions"), UIStyleKit.AccentMint);
            ConfigureDockButton(rankingButton, new Vector2(0.805f, 0.115f), UIStyleKit.GetTrophyIcon(), Loc.Get("menu_ranking"), UIStyleKit.AccentMint);

            // Notification badge on Shop dock button when any permanent upgrade is affordable
            if (skinsButton != null && shopUpgradeBadge == null)
            {
                Transform existingUpBadge = skinsButton.transform.Find("ShopUpgradeBadge");
                if (existingUpBadge != null)
                {
                    shopUpgradeBadge = existingUpBadge.gameObject;
                    shopUpgradeBadgeText = existingUpBadge.GetComponentInChildren<Text>(true);
                }
                else
                {
                    shopUpgradeBadge = new GameObject("ShopUpgradeBadge", typeof(RectTransform), typeof(Image));
                    shopUpgradeBadge.transform.SetParent(skinsButton.transform, false);
                    RectTransform ubRt = shopUpgradeBadge.GetComponent<RectTransform>();
                    ubRt.anchorMin = new Vector2(0.84f, 0.87f);
                    ubRt.anchorMax = new Vector2(0.84f, 0.87f);
                    ubRt.pivot = new Vector2(0.5f, 0.5f);
                    ubRt.sizeDelta = new Vector2(68f, 40f);

                    Image ubImg = shopUpgradeBadge.GetComponent<Image>();
                    ubImg.sprite = UIStyleKit.GetColoredButtonSprite(UIStyleKit.AccentGold);
                    ubImg.type = Image.Type.Sliced;
                    ubImg.color = Color.white;
                    ubImg.raycastTarget = false;

                    GameObject ubTxtGo = new GameObject("BadgeText", typeof(RectTransform), typeof(Text));
                    ubTxtGo.transform.SetParent(shopUpgradeBadge.transform, false);
                    RectTransform ubtRt = ubTxtGo.GetComponent<RectTransform>();
                    ubtRt.anchorMin = Vector2.zero;
                    ubtRt.anchorMax = Vector2.one;
                    ubtRt.sizeDelta = Vector2.zero;

                    shopUpgradeBadgeText = ubTxtGo.GetComponent<Text>();
                    shopUpgradeBadgeText.text = Loc.Get("menu_badge_up");
                    shopUpgradeBadgeText.raycastTarget = false;
                    UIStyleKit.StyleNumberText(shopUpgradeBadgeText, 21, UIStyleKit.TextDarkBrown, TextAnchor.MiddleCenter);
                }
            }

            // Notification badge on Mission dock button
            if (missionButton != null && missionAlertBadge == null)
            {
                Transform existingBadge = missionButton.transform.Find("MissionAlertBadge");
                if (existingBadge != null)
                {
                    missionAlertBadge = existingBadge.gameObject;
                    missionAlertText = existingBadge.GetComponentInChildren<Text>(true);
                }
                else
                {
                    missionAlertBadge = new GameObject("MissionAlertBadge", typeof(RectTransform), typeof(Image));
                    missionAlertBadge.transform.SetParent(missionButton.transform, false);
                    RectTransform bRt = missionAlertBadge.GetComponent<RectTransform>();
                    bRt.anchorMin = new Vector2(0.84f, 0.87f);
                    bRt.anchorMax = new Vector2(0.84f, 0.87f);
                    bRt.pivot = new Vector2(0.5f, 0.5f);
                    bRt.sizeDelta = new Vector2(68f, 40f);

                    Image bImg = missionAlertBadge.GetComponent<Image>();
                    bImg.sprite = UIStyleKit.GetColoredButtonSprite(UIStyleKit.AccentCoral);
                    bImg.type = Image.Type.Sliced;
                    bImg.color = Color.white;
                    bImg.raycastTarget = false;

                    GameObject bTxtGo = new GameObject("BadgeText", typeof(RectTransform), typeof(Text));
                    bTxtGo.transform.SetParent(missionAlertBadge.transform, false);
                    RectTransform btRt = bTxtGo.GetComponent<RectTransform>();
                    btRt.anchorMin = Vector2.zero;
                    btRt.anchorMax = Vector2.one;
                    btRt.sizeDelta = Vector2.zero;

                    missionAlertText = bTxtGo.GetComponent<Text>();
                    missionAlertText.raycastTarget = false;
                    UIStyleKit.StyleNumberText(missionAlertText, 21, UIStyleKit.TextOnDark, TextAnchor.MiddleCenter, onDarkBg: true);
                }
            }

            // Ensure interactive trays/buttons always sit cleanly above the open-center Tap-to-Play hit zone
            if (centerTapToPlayBtn != null)
            {
                centerTapToPlayBtn.transform.SetAsFirstSibling();
            }
            if (soundButton != null) soundButton.transform.SetAsLastSibling();
            Transform trayTransform = menuPanel.transform.Find("BoosterTray");
            if (trayTransform != null) trayTransform.SetAsLastSibling();
            if (playButton != null) playButton.transform.SetAsLastSibling();
            if (skinsButton != null) skinsButton.transform.SetAsLastSibling();
            if (missionButton != null) missionButton.transform.SetAsLastSibling();
            if (rankingButton != null) rankingButton.transform.SetAsLastSibling();
        }

        private void EnsureCenterTapToPlayArea()
        {
            if (menuPanel == null) return;

            Transform tapTr = menuPanel.transform.Find("CenterTapToPlayArea");
            if (tapTr == null)
            {
                GameObject tapGo = new GameObject("CenterTapToPlayArea", typeof(RectTransform), typeof(Image), typeof(Button));
                tapGo.transform.SetParent(menuPanel.transform, false);
                tapTr = tapGo.transform;
            }

            RectTransform tapRt = tapTr.GetComponent<RectTransform>();
            tapRt.anchorMin = new Vector2(0f, 0.19f);
            tapRt.anchorMax = new Vector2(1f, 0.87f);
            tapRt.offsetMin = Vector2.zero;
            tapRt.offsetMax = Vector2.zero;

            Image tapImg = tapTr.GetComponent<Image>();
            tapImg.sprite = null;
            tapImg.color = Color.clear;
            tapImg.raycastTarget = true;

            centerTapToPlayBtn = tapTr.GetComponent<Button>();
            centerTapToPlayBtn.targetGraphic = tapImg;
            centerTapToPlayBtn.transition = Selectable.Transition.None;
            centerTapToPlayBtn.onClick.RemoveListener(OnPlayClicked);
            centerTapToPlayBtn.onClick.AddListener(OnPlayClicked);

            ButtonPressFeedback bpf = tapTr.GetComponent<ButtonPressFeedback>();
            if (bpf != null)
            {
                bpf.SetSuppressed(true);
            }
        }

        private void ConfigureDockButton(Button btn, Vector2 anchor, Sprite iconSprite, string labelText, Color ribbonColor)
        {
            if (btn == null) return;

            RectTransform rt = btn.GetComponent<RectTransform>();
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(296f, 122f);
            rt.anchoredPosition = Vector2.zero;

            UIStyleKit.StyleButton(btn, UIStyleKit.WoodFrameBase);

            Image trRibbon = UIStyleKit.EnsureIconChild(
                btn.transform,
                "CornerRibbonTR",
                UIStyleKit.GetCornerRibbonSprite(),
                new Vector2(0.91f, 0.86f),
                new Vector2(34f, 34f),
                ribbonColor);
            if (trRibbon != null)
            {
                trRibbon.rectTransform.localEulerAngles = Vector3.zero;
            }

            Image blRibbon = UIStyleKit.EnsureIconChild(
                btn.transform,
                "CornerRibbonBL",
                UIStyleKit.GetCornerRibbonSprite(),
                new Vector2(0.09f, 0.17f),
                new Vector2(34f, 34f),
                ribbonColor);
            if (blRibbon != null)
            {
                blRibbon.rectTransform.localEulerAngles = new Vector3(0f, 0f, 180f);
            }

            UIStyleKit.EnsureIconChild(btn.transform, "DockIcon", iconSprite, new Vector2(0.50f, 0.65f), new Vector2(46f, 46f), Color.white);

            Text lbl = btn.GetComponentInChildren<Text>(true);
            if (lbl != null)
            {
                lbl.text = labelText;
                RectTransform lblRt = lbl.GetComponent<RectTransform>();
                lblRt.anchorMin = new Vector2(0.06f, 0.10f);
                lblRt.anchorMax = new Vector2(0.94f, 0.44f);
                lblRt.offsetMin = Vector2.zero;
                lblRt.offsetMax = Vector2.zero;
                UIStyleKit.StyleButtonText(lbl, 23, UIStyleKit.TextOnDark, useDisplayFont: false, addOutline: true);
            }
        }

        private void UpdateSoundButtonVisual()
        {
            if (soundButtonText != null)
            {
                soundButtonText.text = "";
            }
        }

        private void OnSoundClicked()
        {
            AudioManager.Instance?.PlayClick();
            Haptics.Light();
            if (UIManager.Instance != null)
            {
                UIManager.Instance.ShowSettings();
            }
            else
            {
                SettingsUI.Instance?.Show();
            }
        }

        private void Update()
        {
            bool menuVisible = menuPanel != null && menuPanel.activeSelf;
            if (!menuVisible) return;

            // Subtle pulsing animation on play prompt for clear visual invitation
            if (pulsePlayButton && playButton != null)
            {
                float scaleOffset = Mathf.Sin(Time.time * pulseSpeed) * pulseAmount;
                playButton.transform.localScale = originalButtonScale * (1f + scaleOffset);
            }

            // Gentle floating bob on pixel title logo banner
            if (titleLogoCached && titleLogoRect != null)
            {
                float bobY = Mathf.Sin(Time.unscaledTime * 2.2f) * 7f;
                titleLogoRect.anchoredPosition = titleLogoBasePos + new Vector2(0f, bobY);
            }

            // Playful bounce on Mission notification badge when rewards are ready
            if (missionAlertBadge != null && missionAlertBadge.activeSelf)
            {
                float badgeScale = 1f + Mathf.Abs(Mathf.Sin(Time.unscaledTime * 4.2f)) * 0.12f;
                missionAlertBadge.transform.localScale = new Vector3(badgeScale, badgeScale, 1f);
            }

            // Playful bounce on Shop UP! badge when an upgrade is affordable
            if (shopUpgradeBadge != null && shopUpgradeBadge.activeSelf)
            {
                float upScale = 1f + Mathf.Abs(Mathf.Sin(Time.unscaledTime * 4.2f + 0.8f)) * 0.12f;
                shopUpgradeBadge.transform.localScale = new Vector3(upScale, upScale, 1f);
            }
        }

        public void RefreshLocalizedUI()
        {
            if (!layoutInitialized) return;

            if (playButton != null)
            {
                Text playLbl = playButton.GetComponentInChildren<Text>(true);
                if (playLbl != null)
                {
                    playLbl.text = Loc.Get("menu_tap_to_play");
                    UIStyleKit.StyleHeaderText(playLbl, 48, new Color(1f, 0.92f, 0.64f, 1f), TextAnchor.MiddleCenter, addShadow: true);
                }
            }

            UpdateDockLabel(skinsButton, Loc.Get("menu_shop"));
            UpdateDockLabel(missionButton, Loc.Get("menu_missions"));
            UpdateDockLabel(rankingButton, Loc.Get("menu_ranking"));

            if (menuCoinText != null)
            {
                UIStyleKit.StyleNumberText(menuCoinText, 30, UIStyleKit.TextDarkBrown, TextAnchor.MiddleLeft);
            }
            if (highScoreText != null)
            {
                UIStyleKit.StyleNumberText(highScoreText, 27, UIStyleKit.TextDarkBrown, TextAnchor.MiddleCenter);
            }
            if (shopUpgradeBadgeText != null)
            {
                UIStyleKit.StyleNumberText(shopUpgradeBadgeText, 21, UIStyleKit.TextDarkBrown, TextAnchor.MiddleCenter);
            }
            if (missionAlertText != null)
            {
                UIStyleKit.StyleNumberText(missionAlertText, 21, UIStyleKit.TextOnDark, TextAnchor.MiddleCenter, onDarkBg: true);
            }

            int bestMeters = GameManager.Instance != null ? GameManager.Instance.HighScore : SaveData.Current.bestMeters;
            UpdateHighScore(bestMeters);
            UpdateCoinPill();
            UpdateMissionButtonBadge();
            UpdateShopUpgradeBadge();
            UpdateBoosterPillsVisual();
        }

        private static void UpdateDockLabel(Button btn, string label)
        {
            if (btn == null) return;
            Text lbl = btn.GetComponentInChildren<Text>(true);
            if (lbl != null)
            {
                lbl.text = label;
                UIStyleKit.StyleButtonText(lbl, 23, UIStyleKit.TextOnDark, useDisplayFont: false, addOutline: true);
                lbl.horizontalOverflow = HorizontalWrapMode.Wrap;
                lbl.verticalOverflow = VerticalWrapMode.Truncate;
                lbl.resizeTextForBestFit = true;
                lbl.resizeTextMinSize = 15;
                lbl.resizeTextMaxSize = 23;
            }
        }

        public void Show(int highScore)
        {
            EnsurePixelMenuLayout();

            if (menuPanel != null)
            {
                menuPanel.SetActive(true);
            }

            RefreshLocalizedUI();
            UpdateHighScore(highScore);
        }

        public void RefreshCoinPill()
        {
            UpdateCoinPill();
            UpdateShopUpgradeBadge();
        }

        private void EnsureBoosterTray()
        {
            if (menuPanel == null) return;
            Transform trayTr = menuPanel.transform.Find("BoosterTray");
            if (trayTr == null)
            {
                GameObject trayGo = new GameObject("BoosterTray", typeof(RectTransform));
                trayGo.transform.SetParent(menuPanel.transform, false);
                trayTr = trayGo.transform;
            }

            RectTransform trayRt = trayTr.GetComponent<RectTransform>();
            trayRt.anchorMin = new Vector2(0.5f, 0.415f);
            trayRt.anchorMax = new Vector2(0.5f, 0.415f);
            trayRt.pivot = new Vector2(0.5f, 0.5f);
            trayRt.sizeDelta = new Vector2(384f, 160f);
            trayRt.anchoredPosition = Vector2.zero;

            // Shield Booster Square Card (Left)
            if (shieldBoosterBtn == null)
            {
                shieldBoosterBtn = CreateBoosterCard(
                    trayTr,
                    "ShieldBoosterBtn",
                    new Vector2(-102f, 0f),
                    Loc.Get("booster_shield"),
                    SHIELD_BOOSTER_COST,
                    UIStyleKit.GetShieldIcon(),
                    out shieldBoosterText,
                    out shieldBoosterSubText,
                    out shieldBoosterIcon,
                    out shieldBoosterFishIcon);
                shieldBoosterBtn.onClick.AddListener(OnShieldBoosterTapped);
            }

            // Super-Spring Booster Square Card (Right)
            if (springBoosterBtn == null)
            {
                springBoosterBtn = CreateBoosterCard(
                    trayTr,
                    "SpringBoosterBtn",
                    new Vector2(102f, 0f),
                    Loc.Get("booster_spring"),
                    SPRING_BOOSTER_COST,
                    UIStyleKit.GetSpringIcon(),
                    out springBoosterText,
                    out springBoosterSubText,
                    out springBoosterIcon,
                    out springBoosterFishIcon);
                springBoosterBtn.onClick.AddListener(OnSpringBoosterTapped);
            }

            UpdateBoosterPillsVisual();
        }

        private Button CreateBoosterCard(
            Transform parent,
            string name,
            Vector2 pos,
            string title,
            int cost,
            Sprite itemIconSprite,
            out Text titleTextComp,
            out Text subTextComp,
            out Image iconImg,
            out Image fishIconImg)
        {
            Transform existing = parent.Find(name);
            GameObject go = existing != null ? existing.gameObject : new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button), typeof(ButtonPressFeedback));
            go.transform.SetParent(parent, false);

            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(156f, 156f);

            Button btn = go.GetComponent<Button>();
            Image btnImg = go.GetComponent<Image>();
            btn.targetGraphic = btnImg;
            UIStyleKit.StyleButton(btn, UIStyleKit.WoodFrameBase);

            // Warm Cream inner card face inside the wood-framed beveled badge
            Transform innerTr = go.transform.Find("CardInnerFace");
            GameObject innerGo = innerTr != null ? innerTr.gameObject : new GameObject("CardInnerFace", typeof(RectTransform), typeof(Image));
            innerGo.transform.SetParent(go.transform, false);
            innerGo.transform.SetAsFirstSibling();
            RectTransform innerRt = innerGo.GetComponent<RectTransform>();
            innerRt.anchorMin = new Vector2(0.08f, 0.11f);
            innerRt.anchorMax = new Vector2(0.92f, 0.92f);
            innerRt.offsetMin = Vector2.zero;
            innerRt.offsetMax = Vector2.zero;
            Image innerImg = innerGo.GetComponent<Image>();
            innerImg.sprite = UIStyleKit.GetCreamCardSprite(cornerAccents: false);
            innerImg.type = Image.Type.Sliced;
            innerImg.color = Color.white;
            innerImg.raycastTarget = false;

            // Hide any legacy dark IconSlot
            Transform legacySlot = go.transform.Find("IconSlot");
            if (legacySlot != null) legacySlot.gameObject.SetActive(false);

            iconImg = UIStyleKit.EnsureIconChild(go.transform, "BoosterIcon", itemIconSprite, new Vector2(0.50f, 0.65f), new Vector2(58f, 58f), Color.white);

            // Clean up legacy Label if present
            Transform legacyLbl = go.transform.Find("Label");
            if (legacyLbl != null) legacyLbl.gameObject.SetActive(false);

            // Title text centered below icon
            Transform titleTr = go.transform.Find("BoosterTitle");
            GameObject titleGo = titleTr != null ? titleTr.gameObject : new GameObject("BoosterTitle", typeof(RectTransform), typeof(Text));
            titleGo.transform.SetParent(go.transform, false);
            RectTransform tRt = titleGo.GetComponent<RectTransform>();
            tRt.anchorMin = new Vector2(0.08f, 0.29f);
            tRt.anchorMax = new Vector2(0.92f, 0.45f);
            tRt.offsetMin = Vector2.zero;
            tRt.offsetMax = Vector2.zero;
            titleTextComp = titleGo.GetComponent<Text>();
            titleTextComp.text = title;
            titleTextComp.raycastTarget = false;
            UIStyleKit.StyleBodyText(titleTextComp, 19, UIStyleKit.TextDarkBrown, TextAnchor.MiddleCenter);

            // Small Fish icon next to price along bottom row
            fishIconImg = UIStyleKit.EnsureIconChild(go.transform, "CostFishIcon", UIStyleKit.GetFishIcon(), new Vector2(0.32f, 0.21f), new Vector2(20f, 20f), Color.white);

            // Sub text (Cost or READY!)
            Transform subTr = go.transform.Find("BoosterSub");
            GameObject subGo = subTr != null ? subTr.gameObject : new GameObject("BoosterSub", typeof(RectTransform), typeof(Text));
            subGo.transform.SetParent(go.transform, false);
            RectTransform sRt = subGo.GetComponent<RectTransform>();
            sRt.anchorMin = new Vector2(0.44f, 0.13f);
            sRt.anchorMax = new Vector2(0.90f, 0.30f);
            sRt.offsetMin = Vector2.zero;
            sRt.offsetMax = Vector2.zero;
            subTextComp = subGo.GetComponent<Text>();
            subTextComp.text = cost.ToString();
            subTextComp.raycastTarget = false;
            UIStyleKit.StyleNumberText(subTextComp, 20, UIStyleKit.TextMutedBrown, TextAnchor.MiddleLeft);

            return btn;
        }

        public void UpdateBoosterPillsVisual()
        {
            UpdateSingleBoosterCard(
                shieldBoosterBtn,
                shieldBoosterText,
                shieldBoosterSubText,
                shieldBoosterFishIcon,
                isShieldBoosterSelected,
                Loc.Get("booster_shield"),
                SHIELD_BOOSTER_COST);

            UpdateSingleBoosterCard(
                springBoosterBtn,
                springBoosterText,
                springBoosterSubText,
                springBoosterFishIcon,
                isSpringBoosterSelected,
                Loc.Get("booster_spring"),
                SPRING_BOOSTER_COST);
        }

        private static void UpdateSingleBoosterCard(
            Button btn,
            Text titleTxt,
            Text subTxt,
            Image fishIcon,
            bool selected,
            string title,
            int cost)
        {
            if (btn == null) return;

            UIStyleKit.StyleButton(btn, selected ? UIStyleKit.AccentGold : UIStyleKit.WoodFrameBase);

            Transform innerFaceTr = btn.transform.Find("CardInnerFace");
            if (innerFaceTr != null)
            {
                Image innerImg = innerFaceTr.GetComponent<Image>();
                if (innerImg != null)
                {
                    innerImg.sprite = selected ? UIStyleKit.GetGoldCreamCardSprite() : UIStyleKit.GetCreamCardSprite(cornerAccents: false);
                    innerImg.type = Image.Type.Sliced;
                    innerImg.color = Color.white;
                }
            }

            if (titleTxt != null)
            {
                titleTxt.text = title;
                UIStyleKit.StyleBodyText(titleTxt, 19, UIStyleKit.TextDarkBrown, TextAnchor.MiddleCenter);
                titleTxt.horizontalOverflow = HorizontalWrapMode.Wrap;
                titleTxt.verticalOverflow = VerticalWrapMode.Truncate;
                titleTxt.resizeTextForBestFit = true;
                titleTxt.resizeTextMinSize = 13;
                titleTxt.resizeTextMaxSize = 19;
            }

            if (fishIcon != null)
            {
                fishIcon.gameObject.SetActive(!selected);
            }

            if (subTxt != null)
            {
                RectTransform sRt = subTxt.rectTransform;
                if (selected)
                {
                    sRt.anchorMin = new Vector2(0.08f, 0.13f);
                    sRt.anchorMax = new Vector2(0.92f, 0.30f);
                    subTxt.text = Loc.Get("booster_ready");
                    UIStyleKit.StyleNumberText(subTxt, 20, UIStyleKit.AccentMintDark, TextAnchor.MiddleCenter);
                    subTxt.horizontalOverflow = HorizontalWrapMode.Wrap;
                    subTxt.verticalOverflow = VerticalWrapMode.Truncate;
                    subTxt.resizeTextForBestFit = true;
                    subTxt.resizeTextMinSize = 13;
                    subTxt.resizeTextMaxSize = 20;
                }
                else
                {
                    sRt.anchorMin = new Vector2(0.44f, 0.13f);
                    sRt.anchorMax = new Vector2(0.90f, 0.30f);
                    subTxt.text = cost.ToString();
                    UIStyleKit.StyleNumberText(subTxt, 20, UIStyleKit.TextMutedBrown, TextAnchor.MiddleLeft);
                }
            }
        }

        private void OnShieldBoosterTapped()
        {
            int totalCoins = GameManager.Instance != null ? GameManager.Instance.TotalCoins : SaveData.Current.totalCoins;
            int totalNeeded = (!isShieldBoosterSelected ? SHIELD_BOOSTER_COST : 0) + (isSpringBoosterSelected ? SPRING_BOOSTER_COST : 0);

            if (!isShieldBoosterSelected && totalCoins < totalNeeded)
            {
                UIManager.Instance?.ShowToast(Loc.Format("toast_need_shield", SHIELD_BOOSTER_COST), UIStyleKit.AccentCoral);
                AudioManager.Instance?.PlayError();
                Haptics.Warning();
                return;
            }

            AudioManager.Instance?.PlayClick();
            Haptics.Light();
            isShieldBoosterSelected = !isShieldBoosterSelected;
            UpdateBoosterPillsVisual();
        }

        private void OnSpringBoosterTapped()
        {
            int totalCoins = GameManager.Instance != null ? GameManager.Instance.TotalCoins : SaveData.Current.totalCoins;
            int totalNeeded = (isShieldBoosterSelected ? SHIELD_BOOSTER_COST : 0) + (!isSpringBoosterSelected ? SPRING_BOOSTER_COST : 0);

            if (!isSpringBoosterSelected && totalCoins < totalNeeded)
            {
                UIManager.Instance?.ShowToast(Loc.Format("toast_need_spring", SPRING_BOOSTER_COST), UIStyleKit.AccentCoral);
                AudioManager.Instance?.PlayError();
                Haptics.Warning();
                return;
            }

            AudioManager.Instance?.PlayClick();
            Haptics.Light();
            isSpringBoosterSelected = !isSpringBoosterSelected;
            UpdateBoosterPillsVisual();
        }

        private void UpdateCoinPill()
        {
            if (menuCoinText == null) return;
            int totalCoins = GameManager.Instance != null
                ? GameManager.Instance.TotalCoins
                : SaveData.Current.totalCoins;
            menuCoinText.text = totalCoins.ToString();
        }

        private void UpdateMissionButtonBadge()
        {
            if (missionButton == null) return;
            Text btnText = missionButton.GetComponentInChildren<Text>();
            if (btnText != null)
            {
                btnText.text = Loc.Get("menu_missions");
                btnText.color = UIStyleKit.TextOnDark;
            }

            int claimable = MissionUI.GetClaimableMissionCount();
            if (missionAlertBadge != null)
            {
                missionAlertBadge.SetActive(claimable > 0);
                if (claimable > 0 && missionAlertText != null)
                {
                    missionAlertText.text = $"! {claimable}";
                }
            }
        }

        private void UpdateShopUpgradeBadge()
        {
            if (shopUpgradeBadge == null) return;
            int totalCoins = GameManager.Instance != null
                ? GameManager.Instance.TotalCoins
                : SaveData.Current.totalCoins;
            bool canAfford = PermanentUpgrades.CanAffordAnyUpgrade(totalCoins);
            shopUpgradeBadge.SetActive(canAfford);
            if (canAfford && shopUpgradeBadgeText != null)
            {
                shopUpgradeBadgeText.text = Loc.Get("menu_badge_up");
            }
        }

        public void Hide()
        {
            if (menuPanel != null)
            {
                menuPanel.SetActive(false);
            }
        }

        public void UpdateHighScore(int highScore)
        {
            if (highScoreText != null)
            {
                highScoreText.text = Loc.Format("best_meters_colon", highScore);
            }
            UpdateCoinPill();
            UpdateShopUpgradeBadge();
        }

        private void OnPlayClicked()
        {
            AudioManager.Instance?.PlayClick();
            Debug.Log("[MainMenuUI] Play button pressed. Starting gameplay...");

            int boosterTotal = (isShieldBoosterSelected ? SHIELD_BOOSTER_COST : 0) + (isSpringBoosterSelected ? SPRING_BOOSTER_COST : 0);
            if (boosterTotal > 0)
            {
                if (GameManager.Instance != null && !GameManager.Instance.TrySpendCoins(boosterTotal))
                {
                    UIManager.Instance?.ShowToast(Loc.Format("toast_need_fish", boosterTotal), UIStyleKit.AccentCoral);
                    AudioManager.Instance?.PlayError();
                    Haptics.Warning();
                    isShieldBoosterSelected = false;
                    isSpringBoosterSelected = false;
                    UpdateBoosterPillsVisual();
                    return;
                }
            }

            if (GameManager.Instance != null)
            {
                GameManager.Instance.StartGameWithBoosters(isShieldBoosterSelected, isSpringBoosterSelected);
            }

            isShieldBoosterSelected = false;
            isSpringBoosterSelected = false;
            UpdateBoosterPillsVisual();
        }

        private void OnSkinsClicked()
        {
            AudioManager.Instance?.PlayClick();
            Debug.Log("[MainMenuUI] Skins button pressed. Opening Shop...");
            if (UIManager.Instance != null)
            {
                UIManager.Instance.ShowShop();
            }
        }

        private void OnMissionClicked()
        {
            AudioManager.Instance?.PlayClick();
            Debug.Log("[MainMenuUI] Mission button pressed. Opening Missions...");
            if (UIManager.Instance != null)
            {
                UIManager.Instance.ShowMissions();
            }
        }

        private void OnRankingClicked()
        {
            AudioManager.Instance?.PlayClick();
            Debug.Log("[MainMenuUI] Ranking button pressed. Opening Leaderboard...");
            if (UIManager.Instance != null)
            {
                UIManager.Instance.ShowRanking();
            }
        }
    }
}
