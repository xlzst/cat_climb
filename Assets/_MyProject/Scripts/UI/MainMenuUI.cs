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
        [SerializeField] private float pulseSpeed = 3.0f;
        [SerializeField] private float pulseAmount = 0.045f;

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

        private Vector3 originalButtonScale = Vector3.one;
        private RectTransform titleLogoRect;
        private Vector2 titleLogoBasePos;
        private bool titleLogoCached = false;
        private Text menuCoinText;
        private GameObject missionAlertBadge;
        private Text missionAlertText;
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

            if (menuPanel.GetComponent<SafeAreaFitter>() == null)
            {
                menuPanel.AddComponent<SafeAreaFitter>();
            }

            // 1. Lighten menu backdrop so the player's customized cat on the street floor is showcased in the center
            Image panelImg = menuPanel.GetComponent<Image>();
            if (panelImg != null)
            {
                panelImg.color = new Color(0.04f, 0.05f, 0.10f, 0.26f);
            }

            // 2. Top-Left Fish Coin Pill (Y = 0.935)
            Transform coinPillTr = menuPanel.transform.Find("MenuCoinPill");
            if (coinPillTr == null)
            {
                GameObject pillGo = new GameObject("MenuCoinPill", typeof(RectTransform), typeof(Image));
                pillGo.transform.SetParent(menuPanel.transform, false);
                RectTransform pillRt = pillGo.GetComponent<RectTransform>();
                pillRt.anchorMin = new Vector2(0.16f, 0.935f);
                pillRt.anchorMax = new Vector2(0.16f, 0.935f);
                pillRt.pivot = new Vector2(0.5f, 0.5f);
                pillRt.sizeDelta = new Vector2(236f, 68f);

                Image pillImg = pillGo.GetComponent<Image>();
                UIStyleKit.StyleInsetSlot(pillImg, UIStyleKit.SlotBgInset);
                pillImg.raycastTarget = false;

                UIStyleKit.EnsureIconChild(pillGo.transform, "FishIcon", UIStyleKit.GetFishIcon(), new Vector2(0.20f, 0.50f), new Vector2(40f, 40f));

                GameObject coinTxtGo = new GameObject("CoinPillText", typeof(RectTransform), typeof(Text));
                coinTxtGo.transform.SetParent(pillGo.transform, false);
                RectTransform ctRt = coinTxtGo.GetComponent<RectTransform>();
                ctRt.anchorMin = new Vector2(0.36f, 0f);
                ctRt.anchorMax = new Vector2(0.94f, 1f);
                ctRt.offsetMin = Vector2.zero;
                ctRt.offsetMax = Vector2.zero;

                menuCoinText = coinTxtGo.GetComponent<Text>();
                menuCoinText.alignment = TextAnchor.MiddleLeft;
                menuCoinText.fontStyle = FontStyle.Bold;
                menuCoinText.raycastTarget = false;
                UIStyleKit.StyleText(menuCoinText, 28, new Color(1f, 0.86f, 0.30f, 1f), addOutline: true, addShadow: true);
            }
            else
            {
                menuCoinText = coinPillTr.Find("CoinPillText")?.GetComponent<Text>();
            }

            // 3. Top-Center Best Score Pill (Y = 0.935)
            Transform bestPillTr = menuPanel.transform.Find("MenuBestPill");
            if (bestPillTr == null)
            {
                GameObject bestPillGo = new GameObject("MenuBestPill", typeof(RectTransform), typeof(Image));
                bestPillGo.transform.SetParent(menuPanel.transform, false);
                bestPillGo.transform.SetSiblingIndex(0);
                RectTransform bpRt = bestPillGo.GetComponent<RectTransform>();
                bpRt.anchorMin = new Vector2(0.53f, 0.935f);
                bpRt.anchorMax = new Vector2(0.53f, 0.935f);
                bpRt.pivot = new Vector2(0.5f, 0.5f);
                bpRt.sizeDelta = new Vector2(310f, 68f);

                Image bpImg = bestPillGo.GetComponent<Image>();
                UIStyleKit.StyleInsetSlot(bpImg, UIStyleKit.SlotBgInset);
                bpImg.raycastTarget = false;

                UIStyleKit.EnsureIconChild(bestPillGo.transform, "TrophyIcon", UIStyleKit.GetTrophyIcon(), new Vector2(0.15f, 0.50f), new Vector2(36f, 36f));
            }

            if (highScoreText != null)
            {
                RectTransform hsRt = highScoreText.GetComponent<RectTransform>();
                hsRt.anchorMin = new Vector2(0.56f, 0.935f);
                hsRt.anchorMax = new Vector2(0.56f, 0.935f);
                hsRt.pivot = new Vector2(0.5f, 0.5f);
                hsRt.sizeDelta = new Vector2(230f, 60f);
                hsRt.anchoredPosition = Vector2.zero;
                highScoreText.alignment = TextAnchor.MiddleCenter;
                UIStyleKit.StyleText(highScoreText, 26, new Color(1f, 0.92f, 0.42f, 1f), addOutline: true, addShadow: true);
            }

            // 4. Top-Right Square Settings Icon Button (84x84 at X = 0.90, Y = 0.935)
            if (soundButton != null)
            {
                RectTransform rt = soundButton.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(0.90f, 0.935f);
                rt.anchorMax = new Vector2(0.90f, 0.935f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.sizeDelta = new Vector2(84f, 84f);
                rt.anchoredPosition = Vector2.zero;

                UIStyleKit.StyleButton(soundButton, UIStyleKit.BtnSlate, 20, Color.white);
                UIStyleKit.EnsureIconChild(soundButton.transform, "GearIcon", UIStyleKit.GetGearIcon(), new Vector2(0.50f, 0.54f), new Vector2(44f, 44f));
            }

            // 5. Custom 16-bit Pixel-Art Title Logo Banner (Y = 0.785) & Hide Design-Stage Subtitle
            Image titleLogoImg = UIStyleKit.EnsureIconChild(
                menuPanel.transform,
                "TitleLogoBanner",
                UIStyleKit.GetMainMenuTitleLogoSprite(),
                new Vector2(0.5f, 0.785f),
                new Vector2(880f, 210f),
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

                UIStyleKit.StyleText(titleText, 86, new Color(1f, 0.54f, 0.36f, 1f), addOutline: true, addShadow: true);
                // Hide plain text component since TitleLogoBanner renders the custom 16-bit pixel-art "CAT CLIMB" logo
                titleText.enabled = false;
            }

            // Hide design-stage "WALL CLIMB & DOODLE JUMP" subtitle and any legacy SubtitleRibbon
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

            // 5. Pre-Run Booster Tray (Y = 0.395f, 360x152)
            EnsureBoosterTray();

            // 6. Primary Play CTA Button (Y = 0.235, 520x124)
            if (playButton != null)
            {
                RectTransform playRt = playButton.GetComponent<RectTransform>();
                playRt.anchorMin = new Vector2(0.5f, 0.235f);
                playRt.anchorMax = new Vector2(0.5f, 0.235f);
                playRt.pivot = new Vector2(0.5f, 0.5f);
                playRt.sizeDelta = new Vector2(520f, 124f);
                playRt.anchoredPosition = Vector2.zero;

                UIStyleKit.StyleButton(playButton, UIStyleKit.BtnGreen, 44, Color.white);
                UIStyleKit.EnsureIconChild(playButton.transform, "PlayIcon", UIStyleKit.GetPlayIcon(), new Vector2(0.17f, 0.54f), new Vector2(42f, 42f));

                Text playLbl = playButton.GetComponentInChildren<Text>(true);
                if (playLbl != null)
                {
                    playLbl.text = "TAP TO PLAY";
                    RectTransform lblRt = playLbl.GetComponent<RectTransform>();
                    lblRt.anchorMin = new Vector2(0.24f, 0.08f);
                    lblRt.anchorMax = new Vector2(0.94f, 0.96f);
                    lblRt.offsetMin = Vector2.zero;
                    lblRt.offsetMax = Vector2.zero;
                }
            }

            // 7. Bottom 3-Button Navigation Dock (Y = 0.115)
            ConfigureDockButton(skinsButton, new Vector2(0.20f, 0.115f), UIStyleKit.BtnOrange, UIStyleKit.GetWardrobeIcon(), "WARDROBE");
            ConfigureDockButton(missionButton, new Vector2(0.50f, 0.115f), UIStyleKit.BtnBlue, UIStyleKit.GetScrollIcon(), "MISSIONS");
            ConfigureDockButton(rankingButton, new Vector2(0.80f, 0.115f), UIStyleKit.BtnPurple, UIStyleKit.GetTrophyIcon(), "RANKING");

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
                    bRt.anchorMin = new Vector2(0.86f, 0.86f);
                    bRt.anchorMax = new Vector2(0.86f, 0.86f);
                    bRt.pivot = new Vector2(0.5f, 0.5f);
                    bRt.sizeDelta = new Vector2(64f, 42f);

                    Image bImg = missionAlertBadge.GetComponent<Image>();
                    UIStyleKit.StylePanel(bImg, new Color(0.98f, 0.26f, 0.32f, 1f), highlighted: true);
                    bImg.raycastTarget = false;

                    GameObject bTxtGo = new GameObject("BadgeText", typeof(RectTransform), typeof(Text));
                    bTxtGo.transform.SetParent(missionAlertBadge.transform, false);
                    RectTransform btRt = bTxtGo.GetComponent<RectTransform>();
                    btRt.anchorMin = Vector2.zero;
                    btRt.anchorMax = Vector2.one;
                    btRt.sizeDelta = Vector2.zero;

                    missionAlertText = bTxtGo.GetComponent<Text>();
                    missionAlertText.alignment = TextAnchor.MiddleCenter;
                    missionAlertText.fontStyle = FontStyle.Bold;
                    missionAlertText.raycastTarget = false;
                    UIStyleKit.StyleText(missionAlertText, 22, new Color(1f, 0.96f, 0.45f, 1f), addOutline: true);
                }
            }
        }

        private void ConfigureDockButton(Button btn, Vector2 anchor, Color btnColor, Sprite iconSprite, string labelText)
        {
            if (btn == null) return;

            RectTransform rt = btn.GetComponent<RectTransform>();
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(288f, 118f);
            rt.anchoredPosition = Vector2.zero;

            UIStyleKit.StyleButton(btn, btnColor, 24, Color.white);
            UIStyleKit.EnsureIconChild(btn.transform, "DockIcon", iconSprite, new Vector2(0.50f, 0.65f), new Vector2(44f, 44f));

            Text lbl = btn.GetComponentInChildren<Text>(true);
            if (lbl != null)
            {
                lbl.text = labelText;
                RectTransform lblRt = lbl.GetComponent<RectTransform>();
                lblRt.anchorMin = new Vector2(0.04f, 0.10f);
                lblRt.anchorMax = new Vector2(0.96f, 0.46f);
                lblRt.offsetMin = Vector2.zero;
                lblRt.offsetMax = Vector2.zero;
                UIStyleKit.StyleText(lbl, 24, Color.white, addOutline: true, addShadow: true);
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

            // Subtle pulsing animation on play button for high visual feedback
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
        }

        public void Show(int highScore)
        {
            EnsurePixelMenuLayout();

            if (menuPanel != null)
            {
                menuPanel.SetActive(true);
            }

            UpdateHighScore(highScore);
            UpdateCoinPill();
            UpdateSoundButtonVisual();
            UpdateMissionButtonBadge();
            UpdateBoosterPillsVisual();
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
            trayRt.anchorMin = new Vector2(0.5f, 0.395f);
            trayRt.anchorMax = new Vector2(0.5f, 0.395f);
            trayRt.pivot = new Vector2(0.5f, 0.5f);
            trayRt.sizeDelta = new Vector2(360f, 152f);
            trayRt.anchoredPosition = Vector2.zero;

            // Shield Booster Square Card (Left)
            if (shieldBoosterBtn == null)
            {
                shieldBoosterBtn = CreateBoosterCard(
                    trayTr,
                    "ShieldBoosterBtn",
                    new Vector2(-94f, 0f),
                    "SHIELD",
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
                    new Vector2(94f, 0f),
                    "SPRING",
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
            rt.sizeDelta = new Vector2(148f, 148f);

            Button btn = go.GetComponent<Button>();
            Image btnImg = go.GetComponent<Image>();
            btn.targetGraphic = btnImg;
            UIStyleKit.StyleButton(btn, UIStyleKit.BtnSlate);

            // Centered upper recessed dark icon slot
            Transform slotTr = go.transform.Find("IconSlot");
            GameObject slotGo = slotTr != null ? slotTr.gameObject : new GameObject("IconSlot", typeof(RectTransform), typeof(Image));
            slotGo.transform.SetParent(go.transform, false);
            RectTransform slotRt = slotGo.GetComponent<RectTransform>();
            slotRt.anchorMin = new Vector2(0.5f, 0.64f);
            slotRt.anchorMax = new Vector2(0.5f, 0.64f);
            slotRt.pivot = new Vector2(0.5f, 0.5f);
            slotRt.anchoredPosition = Vector2.zero;
            slotRt.sizeDelta = new Vector2(72f, 72f);
            Image slotImg = slotGo.GetComponent<Image>();
            UIStyleKit.StyleInsetSlot(slotImg, UIStyleKit.InsetBgDark);
            slotImg.raycastTarget = false;

            iconImg = UIStyleKit.EnsureIconChild(slotGo.transform, "BoosterIcon", itemIconSprite, new Vector2(0.5f, 0.5f), new Vector2(54f, 54f), Color.white);

            // Clean up legacy Label if present
            Transform legacyLbl = go.transform.Find("Label");
            if (legacyLbl != null) legacyLbl.gameObject.SetActive(false);

            // Title text centered below icon
            Transform titleTr = go.transform.Find("BoosterTitle");
            GameObject titleGo = titleTr != null ? titleTr.gameObject : new GameObject("BoosterTitle", typeof(RectTransform), typeof(Text));
            titleGo.transform.SetParent(go.transform, false);
            RectTransform tRt = titleGo.GetComponent<RectTransform>();
            tRt.anchorMin = new Vector2(0.06f, 0.25f);
            tRt.anchorMax = new Vector2(0.94f, 0.43f);
            tRt.offsetMin = Vector2.zero;
            tRt.offsetMax = Vector2.zero;
            titleTextComp = titleGo.GetComponent<Text>();
            titleTextComp.text = title;
            titleTextComp.raycastTarget = false;
            UIStyleKit.StyleText(titleTextComp, 20, Color.white, true, TextAnchor.MiddleCenter);

            // Small Fish icon next to price along bottom row
            fishIconImg = UIStyleKit.EnsureIconChild(go.transform, "CostFishIcon", UIStyleKit.GetFishIcon(), new Vector2(0.32f, 0.14f), new Vector2(22f, 22f), Color.white);

            // Sub text (Cost or READY!)
            Transform subTr = go.transform.Find("BoosterSub");
            GameObject subGo = subTr != null ? subTr.gameObject : new GameObject("BoosterSub", typeof(RectTransform), typeof(Text));
            subGo.transform.SetParent(go.transform, false);
            RectTransform sRt = subGo.GetComponent<RectTransform>();
            sRt.anchorMin = new Vector2(0.44f, 0.05f);
            sRt.anchorMax = new Vector2(0.92f, 0.24f);
            sRt.offsetMin = Vector2.zero;
            sRt.offsetMax = Vector2.zero;
            subTextComp = subGo.GetComponent<Text>();
            subTextComp.text = cost.ToString();
            subTextComp.raycastTarget = false;
            UIStyleKit.StyleText(subTextComp, 20, UIStyleKit.AccentGold, true, TextAnchor.MiddleLeft);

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
                "SHIELD",
                SHIELD_BOOSTER_COST);

            UpdateSingleBoosterCard(
                springBoosterBtn,
                springBoosterText,
                springBoosterSubText,
                springBoosterFishIcon,
                isSpringBoosterSelected,
                "SPRING",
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

            UIStyleKit.StyleButton(btn, selected ? UIStyleKit.BtnGold : UIStyleKit.BtnSlate);

            if (titleTxt != null)
            {
                titleTxt.text = title;
                titleTxt.color = Color.white;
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
                    sRt.anchorMin = new Vector2(0.06f, 0.05f);
                    sRt.anchorMax = new Vector2(0.94f, 0.24f);
                    subTxt.alignment = TextAnchor.MiddleCenter;
                    subTxt.text = "READY!";
                    subTxt.color = new Color(0.82f, 1.0f, 0.86f, 1f);
                }
                else
                {
                    sRt.anchorMin = new Vector2(0.44f, 0.05f);
                    sRt.anchorMax = new Vector2(0.92f, 0.24f);
                    subTxt.alignment = TextAnchor.MiddleLeft;
                    subTxt.text = cost.ToString();
                    subTxt.color = UIStyleKit.AccentGold;
                }
            }
        }

        private void OnShieldBoosterTapped()
        {
            int totalCoins = GameManager.Instance != null ? GameManager.Instance.TotalCoins : SaveData.Current.totalCoins;
            int totalNeeded = (!isShieldBoosterSelected ? SHIELD_BOOSTER_COST : 0) + (isSpringBoosterSelected ? SPRING_BOOSTER_COST : 0);

            if (!isShieldBoosterSelected && totalCoins < totalNeeded)
            {
                UIManager.Instance?.ShowToast($"NEED {SHIELD_BOOSTER_COST} FISH FOR SHIELD!", new Color(1f, 0.45f, 0.45f, 1f));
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
                UIManager.Instance?.ShowToast($"NEED {SPRING_BOOSTER_COST} FISH FOR SUPER-SPRING!", new Color(1f, 0.45f, 0.45f, 1f));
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
                btnText.text = "MISSIONS";
                btnText.color = Color.white;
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
                highScoreText.text = $"BEST: {highScore}m";
            }
            UpdateCoinPill();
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
                    UIManager.Instance?.ShowToast($"NEED {boosterTotal} FISH COINS!", new Color(1f, 0.45f, 0.45f, 1f));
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
