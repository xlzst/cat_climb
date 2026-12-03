using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace MyProject.UI
{
    public class GameplayHUDUI : MonoBehaviour
    {
        [Header("UI References")]
        [SerializeField] private GameObject hudPanel;
        [SerializeField] private Text scoreText;
        [SerializeField] private Text highScoreText;
        [SerializeField] private Text coinText;
        [SerializeField] private GameObject magnetBadge;
        [SerializeField] private Text magnetBadgeText;
        [SerializeField] private GameObject shieldBadge;
        [SerializeField] private Text shieldBadgeText;
        [SerializeField] private Button pauseButton;

        public static GameplayHUDUI Instance { get; private set; }

        private PlayerController cachedPlayer;

        [Header("Toast Banner Feedback")]
        private GameObject toastBannerGo;
        private Text toastBannerText;
        private CanvasGroup toastCanvasGroup;
        private Coroutine toastCoroutine;
        private MonoBehaviour toastCoroutineHost;

        [Header("Combo & HUD Feedback")]
        private GameObject comboBadgeGo;
        private Text comboBadgeText;
        private Coroutine comboPulseCoroutine;
        private RectTransform coinCardRect;
        private Coroutine coinPopCoroutine;
        private Coroutine scorePopCoroutine;
        private int lastDisplayedCoins = 0;
        private int lastDisplayedBestMeters = 0;
        private int lastDisplayedCombo = 0;
        private int lastPulsedMilestone = 0;
        private int lastDisplayedMagnetTenths = -1;
        private int lastDisplayedShieldTenths = -1;
        private GameObject biomeGimmickBadge;
        private Text biomeGimmickBadgeText;
        private int lastDisplayedBiomeGimmickState = 0;

        [Header("Combo Fever HUD")]
        private GameObject feverGaugeCardGo;
        private Image feverCardBgImg;
        private Image feverIconImg;
        private Text feverTitleText;
        private Text feverTimerText;
        private RectTransform feverBarFillRect;
        private Image feverBarFillImg;
        private Sprite feverFillMintSprite;
        private Sprite feverFillGoldSprite;
        private Sprite feverFillCoralSprite;
        private GameObject feverEdgeGlowGo;
        private Image[] feverEdgeGlowStrips;
        private float displayedFeverFill = 0f;
        private int lastDisplayedFeverTenths = -1;
        private int lastDisplayedFeverPercent = -1;
        private int lastPoppedFeverMilestone = 0;
        private bool lastDisplayedFeverActive = false;
        private Coroutine feverCardPopCoroutine;

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
            }

            if (GetComponent<SafeAreaFitter>() == null)
            {
                gameObject.AddComponent<SafeAreaFitter>();
            }

            if (pauseButton != null)
            {
                pauseButton.onClick.AddListener(OnPauseClicked);
            }
            EnsurePixelHUDLayout();
            EnsureCoinCard();
            EnsureMagnetBadge();
            EnsureShieldBadge();
            EnsureComboBadge();
            EnsureFeverGauge();
            EnsureToastBanner();
        }

        private void Start()
        {
            PlayerController player = GetPlayer();
            if (player != null)
            {
                player.OnComboChanged += UpdateComboBadge;
                player.OnFeverChargeProgressChanged += HandleFeverChargeProgressChanged;
                player.OnFeverStateChanged += HandleFeverStateChanged;
            }
        }

        private void OnDisable()
        {
            comboPulseCoroutine = null;
            coinPopCoroutine = null;
            scorePopCoroutine = null;
            feverCardPopCoroutine = null;
            if (comboBadgeGo != null)
            {
                RectTransform badgeRect = comboBadgeGo.GetComponent<RectTransform>();
                if (badgeRect != null)
                {
                    badgeRect.localScale = Vector3.one;
                }
            }
            if (feverGaugeCardGo != null) feverGaugeCardGo.transform.localScale = Vector3.one;
            if (feverEdgeGlowGo != null && feverEdgeGlowGo.activeSelf) feverEdgeGlowGo.SetActive(false);
            if (coinCardRect != null) coinCardRect.localScale = Vector3.one;
            if (scoreText != null) scoreText.transform.localScale = Vector3.one;
            if (magnetBadge != null) magnetBadge.transform.localScale = Vector3.one;
            if (shieldBadge != null) shieldBadge.transform.localScale = Vector3.one;
            if (toastCoroutineHost == this)
            {
                toastCoroutine = null;
                toastCoroutineHost = null;
            }
        }

        private void OnDestroy()
        {
            if (cachedPlayer != null)
            {
                cachedPlayer.OnComboChanged -= UpdateComboBadge;
                cachedPlayer.OnFeverChargeProgressChanged -= HandleFeverChargeProgressChanged;
                cachedPlayer.OnFeverStateChanged -= HandleFeverStateChanged;
            }
            if (Instance == this)
            {
                Instance = null;
            }
        }

        public void EnsurePixelHUDLayout()
        {
            // 1. Style Pause Button with 9-sliced 3D beveled frame + crisp pixel '||' icon (top-right safe inset)
            if (pauseButton == null)
            {
                Transform pauseTr = transform.Find("PauseButton");
                if (pauseTr != null) pauseButton = pauseTr.GetComponent<Button>();
            }

            if (pauseButton != null)
            {
                RectTransform pauseRt = pauseButton.GetComponent<RectTransform>();
                if (pauseRt != null)
                {
                    pauseRt.anchorMin = new Vector2(1f, 1f);
                    pauseRt.anchorMax = new Vector2(1f, 1f);
                    pauseRt.pivot = new Vector2(1f, 1f);
                    pauseRt.anchoredPosition = new Vector2(-26f, -20f);
                    pauseRt.sizeDelta = new Vector2(88f, 88f);
                }

                UIStyleKit.StyleButton(pauseButton, UIStyleKit.WoodFrameBase);
                UIStyleKit.EnsureIconChild(
                    pauseButton.transform,
                    "PauseGlyph",
                    UIStyleKit.GetPauseIcon(),
                    new Vector2(0.5f, 0.54f),
                    new Vector2(44f, 44f),
                    UIStyleKit.TextOnDark);
            }

            // 2. Combined Top-Left Warm Cream Score Card
            Transform scoreCardTr = transform.Find("ScoreCard");
            if (scoreCardTr != null)
            {
                RectTransform scRt = scoreCardTr.GetComponent<RectTransform>();
                if (scRt != null)
                {
                    scRt.anchorMin = new Vector2(0f, 1f);
                    scRt.anchorMax = new Vector2(0f, 1f);
                    scRt.pivot = new Vector2(0f, 1f);
                    scRt.anchoredPosition = new Vector2(26f, -20f);
                    scRt.sizeDelta = new Vector2(326f, 130f);
                }

                Image scImg = scoreCardTr.GetComponent<Image>();
                if (scImg != null)
                {
                    UIStyleKit.StyleCreamCard(scImg, goldHighlight: false);
                    scImg.raycastTarget = false;
                }

                if (scoreText != null)
                {
                    RectTransform stRt = scoreText.GetComponent<RectTransform>();
                    if (stRt != null)
                    {
                        stRt.anchorMin = new Vector2(0.5f, 0.65f);
                        stRt.anchorMax = new Vector2(0.5f, 0.65f);
                        stRt.pivot = new Vector2(0.5f, 0.5f);
                        stRt.anchoredPosition = Vector2.zero;
                        stRt.sizeDelta = new Vector2(298f, 62f);
                    }
                    UIStyleKit.StyleNumberText(scoreText, 44, UIStyleKit.TextDarkBrown, TextAnchor.MiddleCenter);
                }

                if (highScoreText != null)
                {
                    if (highScoreText.transform.parent != scoreCardTr)
                    {
                        highScoreText.transform.SetParent(scoreCardTr, false);
                    }
                    RectTransform hsRt = highScoreText.GetComponent<RectTransform>();
                    if (hsRt != null)
                    {
                        hsRt.anchorMin = new Vector2(0.5f, 0.23f);
                        hsRt.anchorMax = new Vector2(0.5f, 0.23f);
                        hsRt.pivot = new Vector2(0.5f, 0.5f);
                        hsRt.anchoredPosition = Vector2.zero;
                        hsRt.sizeDelta = new Vector2(298f, 40f);
                    }
                    UIStyleKit.StyleNumberText(highScoreText, 26, UIStyleKit.AccentGoldDark, TextAnchor.MiddleCenter);
                }
            }
        }

        public void EnsureCoinCard()
        {
            Transform coinCardTr = transform.Find("CoinCard");
            if (coinText == null && coinCardTr != null)
            {
                Transform found = coinCardTr.Find("CoinText");
                if (found != null)
                {
                    coinText = found.GetComponent<Text>();
                }
            }

            if (coinText == null)
            {
                // Create CoinCard container dynamically on HUD
                GameObject coinCard = new GameObject("CoinCard", typeof(RectTransform), typeof(Image));
                coinCard.transform.SetParent(transform, false);
                coinCardTr = coinCard.transform;

                GameObject coinTextGo = new GameObject("CoinText", typeof(RectTransform), typeof(Text));
                coinTextGo.transform.SetParent(coinCard.transform, false);
                coinText = coinTextGo.GetComponent<Text>();
                coinText.text = Loc.Format("hud_fish_count", 0);
                coinText.raycastTarget = false;
            }

            if (coinCardTr != null)
            {
                coinCardRect = coinCardTr.GetComponent<RectTransform>();
                if (coinCardRect != null)
                {
                    coinCardRect.anchorMin = new Vector2(0f, 1f);
                    coinCardRect.anchorMax = new Vector2(0f, 1f);
                    coinCardRect.pivot = new Vector2(0f, 1f);
                    coinCardRect.anchoredPosition = new Vector2(26f, -162f);
                    coinCardRect.sizeDelta = new Vector2(286f, 76f);
                }

                Image img = coinCardTr.GetComponent<Image>();
                if (img != null)
                {
                    UIStyleKit.StyleCreamPill(img);
                    img.raycastTarget = false;
                }

                UIStyleKit.EnsureIconChild(
                    coinCardTr,
                    "FishIcon",
                    UIStyleKit.GetFishIcon(),
                    new Vector2(0.16f, 0.52f),
                    new Vector2(42f, 42f),
                    Color.white);
            }

            if (coinText != null)
            {
                RectTransform textRect = coinText.GetComponent<RectTransform>();
                if (textRect != null)
                {
                    textRect.anchorMin = new Vector2(0.62f, 0.52f);
                    textRect.anchorMax = new Vector2(0.62f, 0.52f);
                    textRect.pivot = new Vector2(0.5f, 0.5f);
                    textRect.anchoredPosition = Vector2.zero;
                    textRect.sizeDelta = new Vector2(202f, 54f);
                }
                UIStyleKit.StyleNumberText(coinText, 30, UIStyleKit.TextDarkBrown, TextAnchor.MiddleLeft);
                coinText.resizeTextForBestFit = true;
                coinText.resizeTextMinSize = 15;
                coinText.resizeTextMaxSize = 30;
            }
        }

        public void EnsureMagnetBadge()
        {
            if (magnetBadge == null)
            {
                Transform found = transform.Find("MagnetBadge");
                if (found != null)
                {
                    magnetBadge = found.gameObject;
                    magnetBadgeText = found.Find("MagnetText")?.GetComponent<Text>();
                }
            }

            if (magnetBadge == null)
            {
                GameObject badgeGo = new GameObject("MagnetBadge", typeof(RectTransform), typeof(Image));
                badgeGo.transform.SetParent(transform, false);
                RectTransform badgeRect = badgeGo.GetComponent<RectTransform>();
                badgeRect.anchorMin = new Vector2(0f, 1f);
                badgeRect.anchorMax = new Vector2(0f, 1f);
                badgeRect.pivot = new Vector2(0f, 1f);
                badgeRect.anchoredPosition = new Vector2(26f, -250f);
                badgeRect.sizeDelta = new Vector2(286f, 54f);

                Image img = badgeGo.GetComponent<Image>();
                img.sprite = UIStyleKit.GetColoredButtonSprite(UIStyleKit.AccentCoral);
                img.type = Image.Type.Sliced;
                img.color = Color.white;
                img.raycastTarget = false;

                GameObject textGo = new GameObject("MagnetText", typeof(RectTransform), typeof(Text));
                textGo.transform.SetParent(badgeGo.transform, false);
                RectTransform textRect = textGo.GetComponent<RectTransform>();
                textRect.anchorMin = Vector2.zero;
                textRect.anchorMax = Vector2.one;
                textRect.sizeDelta = Vector2.zero;

                magnetBadgeText = textGo.GetComponent<Text>();
                magnetBadgeText.text = Loc.Format("hud_timer_fmt", Loc.Get("hud_magnet_name"), 8.0f);
                UIStyleKit.StyleNumberText(magnetBadgeText, 21, UIStyleKit.TextOnDark, TextAnchor.MiddleCenter, onDarkBg: true);
                magnetBadgeText.resizeTextForBestFit = true;
                magnetBadgeText.resizeTextMinSize = 14;
                magnetBadgeText.resizeTextMaxSize = 21;
                magnetBadgeText.raycastTarget = false;

                magnetBadge = badgeGo;
                magnetBadge.SetActive(false);
            }
            else
            {
                RectTransform badgeRect = magnetBadge.GetComponent<RectTransform>();
                if (badgeRect != null)
                {
                    badgeRect.anchorMin = new Vector2(0f, 1f);
                    badgeRect.anchorMax = new Vector2(0f, 1f);
                    badgeRect.pivot = new Vector2(0f, 1f);
                    badgeRect.anchoredPosition = new Vector2(26f, -250f);
                    badgeRect.sizeDelta = new Vector2(286f, 54f);
                }
                Image img = magnetBadge.GetComponent<Image>();
                if (img != null)
                {
                    img.sprite = UIStyleKit.GetColoredButtonSprite(UIStyleKit.AccentCoral);
                    img.type = Image.Type.Sliced;
                    img.color = Color.white;
                }
                if (magnetBadgeText != null)
                {
                    UIStyleKit.StyleNumberText(magnetBadgeText, 21, UIStyleKit.TextOnDark, TextAnchor.MiddleCenter, onDarkBg: true);
                    magnetBadgeText.resizeTextForBestFit = true;
                    magnetBadgeText.resizeTextMinSize = 14;
                    magnetBadgeText.resizeTextMaxSize = 21;
                }
            }
        }

        public void EnsureShieldBadge()
        {
            if (shieldBadge == null)
            {
                Transform found = transform.Find("ShieldBadge");
                if (found != null)
                {
                    shieldBadge = found.gameObject;
                    shieldBadgeText = found.Find("ShieldText")?.GetComponent<Text>();
                }
            }

            if (shieldBadge == null)
            {
                GameObject badgeGo = new GameObject("ShieldBadge", typeof(RectTransform), typeof(Image));
                badgeGo.transform.SetParent(transform, false);
                RectTransform badgeRect = badgeGo.GetComponent<RectTransform>();
                badgeRect.anchorMin = new Vector2(0f, 1f);
                badgeRect.anchorMax = new Vector2(0f, 1f);
                badgeRect.pivot = new Vector2(0f, 1f);
                badgeRect.anchoredPosition = new Vector2(26f, -314f);
                badgeRect.sizeDelta = new Vector2(286f, 54f);

                Image img = badgeGo.GetComponent<Image>();
                img.sprite = UIStyleKit.GetColoredButtonSprite(UIStyleKit.AccentMint);
                img.type = Image.Type.Sliced;
                img.color = Color.white;
                img.raycastTarget = false;

                GameObject textGo = new GameObject("ShieldText", typeof(RectTransform), typeof(Text));
                textGo.transform.SetParent(badgeGo.transform, false);
                RectTransform textRect = textGo.GetComponent<RectTransform>();
                textRect.anchorMin = Vector2.zero;
                textRect.anchorMax = Vector2.one;
                textRect.sizeDelta = Vector2.zero;

                shieldBadgeText = textGo.GetComponent<Text>();
                shieldBadgeText.text = Loc.Format("hud_timer_fmt", Loc.Get("hud_shield_name"), 8.0f);
                UIStyleKit.StyleNumberText(shieldBadgeText, 21, UIStyleKit.TextOnDark, TextAnchor.MiddleCenter, onDarkBg: true);
                shieldBadgeText.resizeTextForBestFit = true;
                shieldBadgeText.resizeTextMinSize = 14;
                shieldBadgeText.resizeTextMaxSize = 21;
                shieldBadgeText.raycastTarget = false;

                shieldBadge = badgeGo;
                shieldBadge.SetActive(false);
            }
            else
            {
                RectTransform badgeRect = shieldBadge.GetComponent<RectTransform>();
                if (badgeRect != null)
                {
                    badgeRect.anchorMin = new Vector2(0f, 1f);
                    badgeRect.anchorMax = new Vector2(0f, 1f);
                    badgeRect.pivot = new Vector2(0f, 1f);
                    badgeRect.anchoredPosition = new Vector2(26f, -314f);
                    badgeRect.sizeDelta = new Vector2(286f, 54f);
                }
                Image img = shieldBadge.GetComponent<Image>();
                if (img != null)
                {
                    img.sprite = UIStyleKit.GetColoredButtonSprite(UIStyleKit.AccentMint);
                    img.type = Image.Type.Sliced;
                    img.color = Color.white;
                }
                if (shieldBadgeText != null)
                {
                    UIStyleKit.StyleNumberText(shieldBadgeText, 21, UIStyleKit.TextOnDark, TextAnchor.MiddleCenter, onDarkBg: true);
                    shieldBadgeText.resizeTextForBestFit = true;
                    shieldBadgeText.resizeTextMinSize = 14;
                    shieldBadgeText.resizeTextMaxSize = 21;
                }
            }
        }

        private Transform GetToastHostParent()
        {
            if (UIManager.Instance != null) return UIManager.Instance.transform;
            return transform.parent != null ? transform.parent : transform;
        }

        public void EnsureToastBanner()
        {
            Transform hostParent = GetToastHostParent();

            if (toastBannerGo == null)
            {
                Transform found = hostParent.Find("ToastBanner");
                if (found == null)
                {
                    found = transform.Find("ToastBanner");
                }
                if (found != null)
                {
                    toastBannerGo = found.gameObject;
                    toastBannerText = found.Find("ToastText")?.GetComponent<Text>();
                    toastCanvasGroup = found.GetComponent<CanvasGroup>();
                }
            }

            if (toastBannerGo == null)
            {
                // Dynamic ToastBanner card anchored at top-center on the always-active Canvas
                toastBannerGo = new GameObject("ToastBanner", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
                toastBannerGo.transform.SetParent(hostParent, false);
                toastCanvasGroup = toastBannerGo.GetComponent<CanvasGroup>();

                GameObject textGo = new GameObject("ToastText", typeof(RectTransform), typeof(Text));
                textGo.transform.SetParent(toastBannerGo.transform, false);
                toastBannerText = textGo.GetComponent<Text>();
                toastBannerText.raycastTarget = false;

                toastBannerGo.SetActive(false);
            }
            else if (toastBannerGo.transform.parent != hostParent)
            {
                toastBannerGo.transform.SetParent(hostParent, false);
            }

            if (toastCanvasGroup == null)
            {
                toastCanvasGroup = toastBannerGo.GetComponent<CanvasGroup>();
            }

            RectTransform rect = toastBannerGo.GetComponent<RectTransform>();
            if (rect != null)
            {
                rect.anchorMin = new Vector2(0.5f, 0.76f);
                rect.anchorMax = new Vector2(0.5f, 0.76f);
                rect.pivot = new Vector2(0.5f, 0.5f);
                rect.anchoredPosition = Vector2.zero;
                rect.sizeDelta = new Vector2(560f, 68f);
            }

            Image img = toastBannerGo.GetComponent<Image>();
            if (img != null)
            {
                img.sprite = UIStyleKit.GetWoodSignBannerSprite();
                img.type = Image.Type.Sliced;
                img.color = Color.white;
                img.raycastTarget = false;
            }

            if (toastBannerText != null)
            {
                RectTransform textRect = toastBannerText.GetComponent<RectTransform>();
                if (textRect != null)
                {
                    textRect.anchorMin = Vector2.zero;
                    textRect.anchorMax = Vector2.one;
                    textRect.offsetMin = new Vector2(18f, 6f);
                    textRect.offsetMax = new Vector2(-18f, -6f);
                }

                UIStyleKit.StyleHeaderText(toastBannerText, 24, UIStyleKit.TextOnDark, TextAnchor.MiddleCenter, addShadow: false);
                toastBannerText.horizontalOverflow = HorizontalWrapMode.Wrap;
                toastBannerText.resizeTextForBestFit = true;
                toastBannerText.resizeTextMinSize = 14;
                toastBannerText.resizeTextMaxSize = 24;
                toastBannerText.raycastTarget = false;
            }
        }

        public void ShowToast(string message, Color? textColor = null)
        {
            if (toastBannerGo == null)
            {
                EnsureToastBanner();
            }

            if (toastBannerGo == null || toastBannerText == null) return;

            Transform hostParent = GetToastHostParent();
            if (toastBannerGo.transform.parent != hostParent)
            {
                toastBannerGo.transform.SetParent(hostParent, false);
            }
            toastBannerGo.transform.SetAsLastSibling();

            MonoBehaviour runner = (UIManager.Instance != null && UIManager.Instance.isActiveAndEnabled)
                ? (MonoBehaviour)UIManager.Instance
                : (isActiveAndEnabled ? (MonoBehaviour)this : null);
            if (runner == null) return;

            if (toastCoroutine != null && toastCoroutineHost != null)
            {
                toastCoroutineHost.StopCoroutine(toastCoroutine);
            }

            toastCoroutineHost = runner;
            toastCoroutine = runner.StartCoroutine(ToastRoutine(message, textColor ?? UIStyleKit.TextOnDark));
        }

        private System.Collections.IEnumerator ToastRoutine(string message, Color col)
        {
            toastBannerGo.SetActive(true);
            toastBannerText.text = message;
            toastBannerText.color = col;

            RectTransform rect = toastBannerGo.GetComponent<RectTransform>();
            if (toastCanvasGroup != null) toastCanvasGroup.alpha = 1f;

            // 1. Pop-in scale bounce (1.35x -> 1.0x)
            float elapsed = 0f;
            float popDuration = 0.14f;
            while (elapsed < popDuration)
            {
                float t = elapsed / popDuration;
                float s = Mathf.Lerp(1.35f, 1f, t);
                rect.localScale = new Vector3(s, s, 1f);
                yield return null;
                elapsed += Time.unscaledDeltaTime;
            }
            rect.localScale = Vector3.one;

            // 2. Sustain hold
            yield return new WaitForSecondsRealtime(1.0f);

            // 3. Smooth fade-out
            elapsed = 0f;
            float fadeDuration = 0.3f;
            while (elapsed < fadeDuration)
            {
                float t = elapsed / fadeDuration;
                if (toastCanvasGroup != null) toastCanvasGroup.alpha = Mathf.Lerp(1f, 0f, t);
                yield return null;
                elapsed += Time.unscaledDeltaTime;
            }

            if (toastCanvasGroup != null) toastCanvasGroup.alpha = 0f;
            if (toastBannerGo != null) toastBannerGo.SetActive(false);
            toastCoroutine = null;
            toastCoroutineHost = null;
        }

        private PlayerController GetPlayer()
        {
            if (cachedPlayer == null)
            {
                cachedPlayer = FindAnyObjectByType<PlayerController>();
            }
            return cachedPlayer;
        }

        private void Update()
        {
            UpdateMagnetHUD();
            UpdateFeverHUD();
        }

        private void UpdateMagnetHUD()
        {
            PlayerController player = GetPlayer();

            if (player != null && player.IsMagnetActive)
            {
                if (magnetBadge == null) EnsureMagnetBadge();
                UpdateTimedPowerupBadge(
                    magnetBadge,
                    magnetBadgeText,
                    Loc.Get("hud_magnet_name"),
                    player.MagnetRemainingTime,
                    player.IsMagnetPausedByFever,
                    ref lastDisplayedMagnetTenths);
            }
            else if (magnetBadge != null && magnetBadge.activeSelf)
            {
                magnetBadge.transform.localScale = Vector3.one;
                magnetBadge.SetActive(false);
                lastDisplayedMagnetTenths = -1;
            }

            if (player != null && player.IsShieldActive)
            {
                if (shieldBadge == null) EnsureShieldBadge();
                UpdateTimedPowerupBadge(
                    shieldBadge,
                    shieldBadgeText,
                    Loc.Get("hud_shield_name"),
                    player.ShieldRemainingTime,
                    player.IsShieldPausedByFever,
                    ref lastDisplayedShieldTenths);
            }
            else if (shieldBadge != null && shieldBadge.activeSelf)
            {
                shieldBadge.transform.localScale = Vector3.one;
                shieldBadge.SetActive(false);
                lastDisplayedShieldTenths = -1;
            }

            int gimmickState = 0;
            BiomeManager bm = BiomeManager.Instance;
            if (bm != null)
            {
                if (bm.IsLowGravityActive) gimmickState = 3;
                else if (bm.IsUpdraftActive) gimmickState = 2;
                else if (bm.IsUpdraftTelegraphing) gimmickState = 1;
            }
            UpdateBiomeGimmickBadge(gimmickState);

            // Pack visible left-side badges cleanly below CoinCard without gaps or overlaps
            float nextBadgeY = -250f;
            const float badgeStepY = 64f;
            nextBadgeY = StackLeftBadge(magnetBadge, nextBadgeY, badgeStepY);
            nextBadgeY = StackLeftBadge(shieldBadge, nextBadgeY, badgeStepY);
            nextBadgeY = StackLeftBadge(comboBadgeGo, nextBadgeY, badgeStepY);
            StackLeftBadge(biomeGimmickBadge, nextBadgeY, badgeStepY);
        }

        public void EnsureBiomeGimmickBadge()
        {
            if (biomeGimmickBadge == null)
            {
                Transform found = transform.Find("BiomeGimmickBadge");
                if (found != null)
                {
                    biomeGimmickBadge = found.gameObject;
                    biomeGimmickBadgeText = found.Find("BiomeGimmickText")?.GetComponent<Text>();
                }
            }

            if (biomeGimmickBadge == null)
            {
                biomeGimmickBadge = new GameObject("BiomeGimmickBadge", typeof(RectTransform), typeof(Image));
                biomeGimmickBadge.transform.SetParent(transform, false);
                RectTransform rect = biomeGimmickBadge.GetComponent<RectTransform>();
                rect.anchorMin = new Vector2(0f, 1f);
                rect.anchorMax = new Vector2(0f, 1f);
                rect.pivot = new Vector2(0f, 1f);
                rect.anchoredPosition = new Vector2(26f, -442f);
                rect.sizeDelta = new Vector2(286f, 54f);

                Image img = biomeGimmickBadge.GetComponent<Image>();
                img.sprite = UIStyleKit.GetColoredButtonSprite(UIStyleKit.TabSkyBlue);
                img.type = Image.Type.Sliced;
                img.color = Color.white;
                img.raycastTarget = false;

                GameObject textGo = new GameObject("BiomeGimmickText", typeof(RectTransform), typeof(Text));
                textGo.transform.SetParent(biomeGimmickBadge.transform, false);
                RectTransform textRect = textGo.GetComponent<RectTransform>();
                textRect.anchorMin = Vector2.zero;
                textRect.anchorMax = Vector2.one;
                textRect.sizeDelta = Vector2.zero;

                biomeGimmickBadgeText = textGo.GetComponent<Text>();
                biomeGimmickBadgeText.text = "";
                UIStyleKit.StyleNumberText(biomeGimmickBadgeText, 21, UIStyleKit.TextDarkBrown, TextAnchor.MiddleCenter);
                biomeGimmickBadgeText.resizeTextForBestFit = true;
                biomeGimmickBadgeText.resizeTextMinSize = 14;
                biomeGimmickBadgeText.resizeTextMaxSize = 21;
                biomeGimmickBadgeText.raycastTarget = false;

                biomeGimmickBadge.SetActive(false);
            }
        }

        private void UpdateBiomeGimmickBadge(int gimmickState)
        {
            if (gimmickState == 0)
            {
                if (biomeGimmickBadge != null && biomeGimmickBadge.activeSelf)
                {
                    biomeGimmickBadge.transform.localScale = Vector3.one;
                    biomeGimmickBadge.SetActive(false);
                }
                lastDisplayedBiomeGimmickState = 0;
                return;
            }

            if (biomeGimmickBadge == null) EnsureBiomeGimmickBadge();
            if (biomeGimmickBadge == null) return;

            if (!biomeGimmickBadge.activeSelf)
            {
                biomeGimmickBadge.SetActive(true);
            }

            if (gimmickState != lastDisplayedBiomeGimmickState)
            {
                lastDisplayedBiomeGimmickState = gimmickState;

                Color bgCol;
                string label;
                Color txtCol;
                bool onDark;

                switch (gimmickState)
                {
                    case 1:
                        bgCol = UIStyleKit.TabSkyBlue;
                        label = Loc.Get("hud_updraft_soon");
                        txtCol = UIStyleKit.TextDarkBrown;
                        onDark = false;
                        break;
                    case 2:
                        bgCol = UIStyleKit.TabCerulean;
                        label = Loc.Get("hud_updraft_lift");
                        txtCol = UIStyleKit.TextDarkBrown;
                        onDark = false;
                        break;
                    default:
                        bgCol = UIStyleKit.TabPeriwinkle;
                        label = Loc.Get("hud_low_gravity");
                        txtCol = UIStyleKit.TextOnDark;
                        onDark = true;
                        break;
                }

                Image bgImg = biomeGimmickBadge.GetComponent<Image>();
                if (bgImg != null)
                {
                    bgImg.sprite = UIStyleKit.GetColoredButtonSprite(bgCol);
                    bgImg.type = Image.Type.Sliced;
                    bgImg.color = Color.white;
                }
                if (biomeGimmickBadgeText != null)
                {
                    biomeGimmickBadgeText.text = label;
                    UIStyleKit.StyleNumberText(biomeGimmickBadgeText, 21, txtCol, TextAnchor.MiddleCenter, onDarkBg: onDark);
                    biomeGimmickBadgeText.resizeTextForBestFit = true;
                    biomeGimmickBadgeText.resizeTextMinSize = 14;
                    biomeGimmickBadgeText.resizeTextMaxSize = 21;
                }
            }

            if (gimmickState == 2)
            {
                float pulse = 1f + Mathf.Sin(Time.unscaledTime * 10f) * 0.05f;
                biomeGimmickBadge.transform.localScale = new Vector3(pulse, pulse, 1f);
            }
            else if (biomeGimmickBadge.transform.localScale != Vector3.one)
            {
                biomeGimmickBadge.transform.localScale = Vector3.one;
            }
        }

        private static void UpdateTimedPowerupBadge(
            GameObject badge,
            Text badgeText,
            string prefix,
            float remainingTime,
            bool isPausedByFever,
            ref int lastTenths)
        {
            if (badge == null) return;

            if (!badge.activeSelf)
            {
                badge.SetActive(true);
                lastTenths = -1;
            }

            if (isPausedByFever)
            {
                if (badgeText != null && lastTenths != -2)
                {
                    lastTenths = -2;
                    badgeText.text = Loc.Format("hud_paused_suffix", prefix);
                }
                if (badge.transform.localScale != Vector3.one) badge.transform.localScale = Vector3.one;
                if (badgeText != null) badgeText.color = UIStyleKit.TextOnDark;
                return;
            }

            int currentTenths = Mathf.Max(0, Mathf.CeilToInt(remainingTime * 10f));
            if (badgeText != null && currentTenths != lastTenths)
            {
                lastTenths = currentTenths;
                badgeText.text = Loc.Format("hud_timer_fmt", prefix, currentTenths * 0.1f);
            }

            if (remainingTime < 2.0f)
            {
                float pulse = 1f + Mathf.Sin(Time.unscaledTime * 14f) * 0.06f;
                badge.transform.localScale = new Vector3(pulse, pulse, 1f);
                if (badgeText != null)
                {
                    float a = Mathf.Lerp(0.45f, 1f, Mathf.PingPong(Time.unscaledTime * 8f, 1f));
                    badgeText.color = new Color(UIStyleKit.TextOnDark.r, UIStyleKit.TextOnDark.g, UIStyleKit.TextOnDark.b, a);
                }
            }
            else
            {
                if (badge.transform.localScale != Vector3.one) badge.transform.localScale = Vector3.one;
                if (badgeText != null) badgeText.color = UIStyleKit.TextOnDark;
            }
        }

        private static float StackLeftBadge(GameObject badge, float targetY, float stepY)
        {
            if (badge == null || !badge.activeSelf) return targetY;
            RectTransform rt = badge.GetComponent<RectTransform>();
            if (rt != null && (!Mathf.Approximately(rt.anchoredPosition.x, 26f) || !Mathf.Approximately(rt.anchoredPosition.y, targetY)))
            {
                rt.anchoredPosition = new Vector2(26f, targetY);
            }
            return targetY - stepY;
        }

        private void OnPauseClicked()
        {
            AudioManager.Instance?.PlayClick();
            Debug.Log("[GameplayHUDUI] Pause button clicked.");
            if (GameManager.Instance != null)
            {
                GameManager.Instance.PauseGame();
            }
        }

        public void Show(int currentScore, int highScore)
        {
            if (hudPanel != null)
            {
                hudPanel.SetActive(true);
            }

            lastPulsedMilestone = 0;
            lastDisplayedCombo = 0;
            lastDisplayedCoins = GameManager.Instance != null ? GameManager.Instance.SessionCoins : 0;

            EnsurePixelHUDLayout();
            EnsureFeverGauge();
            displayedFeverFill = 0f;
            lastDisplayedFeverTenths = -1;
            lastDisplayedFeverPercent = -1;
            lastPoppedFeverMilestone = 0;
            lastDisplayedFeverActive = false;
            lastDisplayedBiomeGimmickState = 0;
            if (biomeGimmickBadge != null) biomeGimmickBadge.SetActive(false);
            if (feverEdgeGlowGo != null) feverEdgeGlowGo.SetActive(false);
            if (feverCardBgImg != null) UIStyleKit.StyleCreamCard(feverCardBgImg, goldHighlight: false);
            if (feverTitleText != null)
            {
                feverTitleText.text = Loc.Format("hud_fever_pct", 0);
                feverTitleText.color = UIStyleKit.TextDarkBrown;
            }
            if (feverTimerText != null) feverTimerText.text = "";
            if (feverBarFillRect != null) feverBarFillRect.anchorMax = new Vector2(0f, 1f);
            if (feverBarFillImg != null)
            {
                feverBarFillImg.sprite = feverFillMintSprite;
                feverBarFillImg.color = Color.white;
                feverBarFillImg.enabled = false;
            }

            UpdateScore(currentScore);
            UpdateHighScore(highScore);
            UpdateCoins(lastDisplayedCoins);
        }

        public void RefreshLocalizedUI()
        {
            EnsurePixelHUDLayout();
            EnsureCoinCard();
            EnsureMagnetBadge();
            EnsureShieldBadge();
            EnsureComboBadge();
            EnsureBiomeGimmickBadge();
            EnsureFeverGauge();

            if (toastBannerText != null)
            {
                UIStyleKit.StyleHeaderText(toastBannerText, 24, toastBannerText.color, TextAnchor.MiddleCenter, addShadow: false);
            }
            if (feverTitleText != null)
            {
                UIStyleKit.StyleNumberText(feverTitleText, 20, feverTitleText.color, TextAnchor.MiddleLeft);
            }
            if (feverTimerText != null)
            {
                UIStyleKit.StyleNumberText(feverTimerText, 20, feverTimerText.color, TextAnchor.MiddleRight);
            }

            lastDisplayedMagnetTenths = -1;
            lastDisplayedShieldTenths = -1;
            lastDisplayedFeverPercent = -1;
            lastDisplayedFeverTenths = -1;
            lastDisplayedBiomeGimmickState = 0;

            UpdateHighScore(lastDisplayedBestMeters);
            UpdateCoins(lastDisplayedCoins);
            UpdateComboBadge(lastDisplayedCombo);
            UpdateMagnetHUD();
            UpdateFeverHUD();
        }

        public void Hide()
        {
            lastDisplayedBiomeGimmickState = 0;
            if (biomeGimmickBadge != null && biomeGimmickBadge.activeSelf)
            {
                biomeGimmickBadge.SetActive(false);
            }
            if (feverEdgeGlowGo != null && feverEdgeGlowGo.activeSelf)
            {
                feverEdgeGlowGo.SetActive(false);
            }
            if (hudPanel != null)
            {
                hudPanel.SetActive(false);
            }
        }

        public void UpdateScore(int meters)
        {
            if (scoreText != null)
            {
                scoreText.text = $"{meters}m";
                if (meters > 0 && meters % 25 == 0 && meters != lastPulsedMilestone && isActiveAndEnabled)
                {
                    lastPulsedMilestone = meters;
                    if (scorePopCoroutine != null) StopCoroutine(scorePopCoroutine);
                    scorePopCoroutine = StartCoroutine(PulseScaleRoutine(scoreText.transform, 1.22f, 0.18f, () => scorePopCoroutine = null));
                }
            }
        }

        public void UpdateHighScore(int bestMeters)
        {
            lastDisplayedBestMeters = bestMeters;
            if (highScoreText != null)
            {
                highScoreText.text = Loc.Format("best_meters_colon", bestMeters);
            }
        }

        public void UpdateCoins(int coins)
        {
            if (coinText == null)
            {
                EnsureCoinCard();
            }

            if (coinText != null)
            {
                coinText.text = Loc.Format("hud_fish_count", coins);
            }

            if (coins > lastDisplayedCoins && isActiveAndEnabled && coinCardRect != null &&
                GameManager.Instance != null && GameManager.Instance.CurrentState == GameState.Playing)
            {
                if (coinPopCoroutine != null) StopCoroutine(coinPopCoroutine);
                coinPopCoroutine = StartCoroutine(PulseScaleRoutine(coinCardRect, 1.16f, 0.15f, () => coinPopCoroutine = null));
            }
            lastDisplayedCoins = coins;
        }

        private IEnumerator PulseScaleRoutine(Transform target, float peakScale, float duration, System.Action onDone)
        {
            if (target == null)
            {
                onDone?.Invoke();
                yield break;
            }
            float elapsed = 0f;
            while (elapsed < duration && target != null)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float s = Mathf.Lerp(peakScale, 1f, Mathf.Sin(t * Mathf.PI * 0.5f));
                target.localScale = new Vector3(s, s, 1f);
                yield return null;
            }
            if (target != null) target.localScale = Vector3.one;
            onDone?.Invoke();
        }

        public void EnsureComboBadge()
        {
            if (comboBadgeGo == null)
            {
                Transform found = transform.Find("ComboBadge");
                if (found != null)
                {
                    comboBadgeGo = found.gameObject;
                    comboBadgeText = found.Find("ComboText")?.GetComponent<Text>();
                }
            }

            if (comboBadgeGo == null)
            {
                comboBadgeGo = new GameObject("ComboBadge", typeof(RectTransform), typeof(Image));
                comboBadgeGo.transform.SetParent(transform, false);
                RectTransform rect = comboBadgeGo.GetComponent<RectTransform>();
                rect.anchorMin = new Vector2(0f, 1f);
                rect.anchorMax = new Vector2(0f, 1f);
                rect.pivot = new Vector2(0f, 1f);
                rect.anchoredPosition = new Vector2(26f, -378f);
                rect.sizeDelta = new Vector2(286f, 54f);

                Image img = comboBadgeGo.GetComponent<Image>();
                img.sprite = UIStyleKit.GetColoredButtonSprite(UIStyleKit.AccentGold);
                img.type = Image.Type.Sliced;
                img.color = Color.white;
                img.raycastTarget = false;

                GameObject textGo = new GameObject("ComboText", typeof(RectTransform), typeof(Text));
                textGo.transform.SetParent(comboBadgeGo.transform, false);
                RectTransform textRect = textGo.GetComponent<RectTransform>();
                textRect.anchorMin = Vector2.zero;
                textRect.anchorMax = Vector2.one;
                textRect.sizeDelta = Vector2.zero;

                comboBadgeText = textGo.GetComponent<Text>();
                comboBadgeText.text = Loc.Format("hud_combo", 2);
                UIStyleKit.StyleNumberText(comboBadgeText, 22, UIStyleKit.TextDarkBrown, TextAnchor.MiddleCenter);
                comboBadgeText.resizeTextForBestFit = true;
                comboBadgeText.resizeTextMinSize = 14;
                comboBadgeText.resizeTextMaxSize = 22;
                comboBadgeText.raycastTarget = false;

                comboBadgeGo.SetActive(false);
            }
            else
            {
                RectTransform rect = comboBadgeGo.GetComponent<RectTransform>();
                if (rect != null)
                {
                    rect.anchorMin = new Vector2(0f, 1f);
                    rect.anchorMax = new Vector2(0f, 1f);
                    rect.pivot = new Vector2(0f, 1f);
                    rect.anchoredPosition = new Vector2(26f, -378f);
                    rect.sizeDelta = new Vector2(286f, 54f);
                }
                Image img = comboBadgeGo.GetComponent<Image>();
                if (img != null)
                {
                    img.sprite = UIStyleKit.GetColoredButtonSprite(UIStyleKit.AccentGold);
                    img.type = Image.Type.Sliced;
                    img.color = Color.white;
                }
                if (comboBadgeText != null)
                {
                    UIStyleKit.StyleNumberText(comboBadgeText, 22, UIStyleKit.TextDarkBrown, TextAnchor.MiddleCenter);
                    comboBadgeText.resizeTextForBestFit = true;
                    comboBadgeText.resizeTextMinSize = 14;
                    comboBadgeText.resizeTextMaxSize = 22;
                }
            }
        }

        public void UpdateComboBadge(int combo)
        {
            lastDisplayedCombo = combo;
            if (comboBadgeGo == null) EnsureComboBadge();
            if (comboBadgeGo == null) return;

            if (combo <= 1)
            {
                if (comboBadgeGo.activeSelf) comboBadgeGo.SetActive(false);
                return;
            }

            comboBadgeGo.SetActive(true);

            Color badgeBgCol = combo switch
            {
                <= 3 => UIStyleKit.AccentMint,
                <= 7 => UIStyleKit.TabSkyBlue,
                <= 11 => UIStyleKit.AccentGold,
                _ => UIStyleKit.AccentCoral
            };
            bool darkText = combo > 7 && combo <= 11;

            Image bgImg = comboBadgeGo.GetComponent<Image>();
            if (bgImg != null)
            {
                bgImg.sprite = UIStyleKit.GetColoredButtonSprite(badgeBgCol);
                bgImg.type = Image.Type.Sliced;
                bgImg.color = Color.white;
            }

            string label = combo switch
            {
                <= 3 => Loc.Format("hud_combo", combo),
                <= 7 => Loc.Format("hud_streak", combo),
                <= 11 => Loc.Format("hud_on_fire", combo),
                _ => Loc.Format("hud_unstoppable", combo)
            };

            if (comboBadgeText != null)
            {
                comboBadgeText.text = label;
                UIStyleKit.StyleNumberText(
                    comboBadgeText,
                    22,
                    darkText ? UIStyleKit.TextDarkBrown : UIStyleKit.TextOnDark,
                    TextAnchor.MiddleCenter,
                    onDarkBg: !darkText);
            }

            if (comboPulseCoroutine != null)
            {
                StopCoroutine(comboPulseCoroutine);
                comboPulseCoroutine = null;
            }

            RectTransform badgeRect = comboBadgeGo.GetComponent<RectTransform>();
            if (!isActiveAndEnabled)
            {
                if (badgeRect != null) badgeRect.localScale = Vector3.one;
                return;
            }

            comboPulseCoroutine = StartCoroutine(PulseBadgeRoutine(badgeRect));
        }

        private IEnumerator PulseBadgeRoutine(RectTransform rect)
        {
            if (rect == null) yield break;
            float elapsed = 0f;
            float duration = 0.12f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = elapsed / duration;
                float s = Mathf.Lerp(1.25f, 1f, t);
                rect.localScale = new Vector3(s, s, 1f);
                yield return null;
            }
            rect.localScale = Vector3.one;
            comboPulseCoroutine = null;
        }

        public void EnsureFeverGauge()
        {
            if (feverFillMintSprite == null) feverFillMintSprite = UIStyleKit.GetBevelBarFillSprite(UIStyleKit.AccentMint);
            if (feverFillGoldSprite == null) feverFillGoldSprite = UIStyleKit.GetBevelBarFillSprite(UIStyleKit.AccentGold);
            if (feverFillCoralSprite == null) feverFillCoralSprite = UIStyleKit.GetBevelBarFillSprite(UIStyleKit.AccentCoral);

            // 1. Non-blocking perimeter edge glow (rendered behind HUD cards)
            if (feverEdgeGlowGo == null)
            {
                Transform existingGlow = transform.Find("FeverEdgeGlow");
                if (existingGlow != null)
                {
                    feverEdgeGlowGo = existingGlow.gameObject;
                }
                else
                {
                    feverEdgeGlowGo = new GameObject("FeverEdgeGlow", typeof(RectTransform));
                    feverEdgeGlowGo.transform.SetParent(transform, false);
                    feverEdgeGlowGo.transform.SetAsFirstSibling();

                    RectTransform glowRt = feverEdgeGlowGo.GetComponent<RectTransform>();
                    glowRt.anchorMin = Vector2.zero;
                    glowRt.anchorMax = Vector2.one;
                    glowRt.offsetMin = Vector2.zero;
                    glowRt.offsetMax = Vector2.zero;

                    CreateEdgeGlowStrip(feverEdgeGlowGo.transform, "TopStrip", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -14f), Vector2.zero);
                    CreateEdgeGlowStrip(feverEdgeGlowGo.transform, "BottomStrip", new Vector2(0f, 0f), new Vector2(1f, 0f), Vector2.zero, new Vector2(0f, 14f));
                    CreateEdgeGlowStrip(feverEdgeGlowGo.transform, "LeftStrip", new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 14f), new Vector2(14f, -14f));
                    CreateEdgeGlowStrip(feverEdgeGlowGo.transform, "RightStrip", new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(-14f, 14f), new Vector2(0f, -14f));

                    feverEdgeGlowGo.SetActive(false);
                }
            }

            if (feverEdgeGlowGo != null && (feverEdgeGlowStrips == null || feverEdgeGlowStrips.Length != 4))
            {
                feverEdgeGlowStrips = new Image[4];
                feverEdgeGlowStrips[0] = feverEdgeGlowGo.transform.Find("TopStrip")?.GetComponent<Image>();
                feverEdgeGlowStrips[1] = feverEdgeGlowGo.transform.Find("BottomStrip")?.GetComponent<Image>();
                feverEdgeGlowStrips[2] = feverEdgeGlowGo.transform.Find("LeftStrip")?.GetComponent<Image>();
                feverEdgeGlowStrips[3] = feverEdgeGlowGo.transform.Find("RightStrip")?.GetComponent<Image>();
            }

            // 2. Top-Center Cozy Cream Fever Gauge Card (anchored cleanly between ScoreCard and PauseButton)
            if (feverGaugeCardGo == null)
            {
                Transform existingCard = transform.Find("FeverGaugeCard");
                if (existingCard != null)
                {
                    feverGaugeCardGo = existingCard.gameObject;
                }
                else
                {
                    feverGaugeCardGo = new GameObject("FeverGaugeCard", typeof(RectTransform), typeof(Image));
                    feverGaugeCardGo.transform.SetParent(transform, false);

                    GameObject titleGo = new GameObject("FeverTitleText", typeof(RectTransform), typeof(Text));
                    titleGo.transform.SetParent(feverGaugeCardGo.transform, false);
                    RectTransform titleRt = titleGo.GetComponent<RectTransform>();
                    titleRt.anchorMin = new Vector2(0.12f, 0.50f);
                    titleRt.anchorMax = new Vector2(0.72f, 0.94f);
                    titleRt.offsetMin = Vector2.zero;
                    titleRt.offsetMax = Vector2.zero;

                    GameObject timerGo = new GameObject("FeverTimerText", typeof(RectTransform), typeof(Text));
                    timerGo.transform.SetParent(feverGaugeCardGo.transform, false);
                    RectTransform timerRt = timerGo.GetComponent<RectTransform>();
                    timerRt.anchorMin = new Vector2(0.72f, 0.50f);
                    timerRt.anchorMax = new Vector2(0.95f, 0.94f);
                    timerRt.offsetMin = Vector2.zero;
                    timerRt.offsetMax = Vector2.zero;

                    GameObject trackGo = new GameObject("FeverBarTrack", typeof(RectTransform), typeof(Image));
                    trackGo.transform.SetParent(feverGaugeCardGo.transform, false);
                    RectTransform trackRt = trackGo.GetComponent<RectTransform>();
                    trackRt.anchorMin = new Vector2(0.04f, 0.14f);
                    trackRt.anchorMax = new Vector2(0.96f, 0.44f);
                    trackRt.offsetMin = Vector2.zero;
                    trackRt.offsetMax = Vector2.zero;

                    GameObject fillGo = new GameObject("FeverBarFill", typeof(RectTransform), typeof(Image));
                    fillGo.transform.SetParent(trackGo.transform, false);
                    RectTransform fillRt = fillGo.GetComponent<RectTransform>();
                    fillRt.anchorMin = new Vector2(0f, 0f);
                    fillRt.anchorMax = new Vector2(0f, 1f);
                    fillRt.offsetMin = new Vector2(4f, 4f);
                    fillRt.offsetMax = new Vector2(-4f, -4f);
                }
            }

            RectTransform cardRt = feverGaugeCardGo.GetComponent<RectTransform>();
            if (cardRt != null)
            {
                cardRt.anchorMin = new Vector2(0f, 1f);
                cardRt.anchorMax = new Vector2(1f, 1f);
                cardRt.pivot = new Vector2(0.5f, 1f);
                cardRt.offsetMin = new Vector2(368f, -108f);
                cardRt.offsetMax = new Vector2(-130f, -20f);
            }

            feverCardBgImg = feverGaugeCardGo.GetComponent<Image>();
            if (feverCardBgImg != null)
            {
                UIStyleKit.StyleCreamCard(feverCardBgImg, goldHighlight: lastDisplayedFeverActive);
                feverCardBgImg.raycastTarget = false;
            }

            feverIconImg = UIStyleKit.EnsureIconChild(
                feverGaugeCardGo.transform,
                "FeverIcon",
                UIStyleKit.GetSparkleIcon(),
                new Vector2(0.06f, 0.72f),
                new Vector2(26f, 26f),
                Color.white);

            feverTitleText = feverGaugeCardGo.transform.Find("FeverTitleText")?.GetComponent<Text>();
            if (feverTitleText != null)
            {
                if (string.IsNullOrEmpty(feverTitleText.text))
                {
                    feverTitleText.text = Loc.Format("hud_fever_pct", 0);
                }
                UIStyleKit.StyleNumberText(feverTitleText, 20, UIStyleKit.TextDarkBrown, TextAnchor.MiddleLeft);
                feverTitleText.resizeTextForBestFit = true;
                feverTitleText.resizeTextMinSize = 13;
                feverTitleText.resizeTextMaxSize = 20;
                feverTitleText.raycastTarget = false;
            }

            feverTimerText = feverGaugeCardGo.transform.Find("FeverTimerText")?.GetComponent<Text>();
            if (feverTimerText != null)
            {
                UIStyleKit.StyleNumberText(feverTimerText, 20, UIStyleKit.AccentCoral, TextAnchor.MiddleRight);
                feverTimerText.resizeTextForBestFit = true;
                feverTimerText.resizeTextMinSize = 13;
                feverTimerText.resizeTextMaxSize = 20;
                feverTimerText.raycastTarget = false;
            }

            Transform trackTr = feverGaugeCardGo.transform.Find("FeverBarTrack");
            if (trackTr != null)
            {
                Image trackImg = trackTr.GetComponent<Image>();
                if (trackImg != null)
                {
                    trackImg.sprite = UIStyleKit.GetProgressTrackSprite();
                    trackImg.type = Image.Type.Sliced;
                    trackImg.color = Color.white;
                    trackImg.raycastTarget = false;
                }

                Transform fillTr = trackTr.Find("FeverBarFill");
                if (fillTr != null)
                {
                    feverBarFillRect = fillTr.GetComponent<RectTransform>();
                    feverBarFillImg = fillTr.GetComponent<Image>();
                    if (feverBarFillImg != null)
                    {
                        if (feverBarFillImg.sprite == null) feverBarFillImg.sprite = feverFillMintSprite;
                        feverBarFillImg.type = Image.Type.Sliced;
                        feverBarFillImg.raycastTarget = false;
                    }
                }
            }
        }

        private static void CreateEdgeGlowStrip(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            GameObject stripGo = new GameObject(name, typeof(RectTransform), typeof(Image));
            stripGo.transform.SetParent(parent, false);
            RectTransform rt = stripGo.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;

            Image img = stripGo.GetComponent<Image>();
            img.color = new Color(UIStyleKit.AccentGold.r, UIStyleKit.AccentGold.g, UIStyleKit.AccentGold.b, 0.25f);
            img.raycastTarget = false;
        }

        private void HandleFeverChargeProgressChanged(float current, float max, bool fromFish)
        {
            if (current <= 0f)
            {
                lastPoppedFeverMilestone = 0;
                return;
            }
            if (fromFish)
            {
                TriggerFeverCardPop(1.09f, 0.12f);
                return;
            }
            int milestone = Mathf.FloorToInt((current / Mathf.Max(1f, max)) * 4f);
            if (milestone > lastPoppedFeverMilestone && milestone > 0)
            {
                lastPoppedFeverMilestone = milestone;
                TriggerFeverCardPop(1.06f, 0.11f);
            }
        }

        private void HandleFeverStateChanged(bool active)
        {
            if (active)
            {
                lastPoppedFeverMilestone = 0;
                TriggerFeverCardPop(1.14f, 0.18f);
            }
        }

        private void TriggerFeverCardPop(float peakScale, float duration)
        {
            if (!isActiveAndEnabled || feverGaugeCardGo == null) return;
            if (feverCardPopCoroutine != null)
            {
                StopCoroutine(feverCardPopCoroutine);
                feverCardPopCoroutine = null;
            }
            feverCardPopCoroutine = StartCoroutine(PulseScaleRoutine(feverGaugeCardGo.transform, peakScale, duration, () => feverCardPopCoroutine = null));
        }

        private void UpdateFeverHUD()
        {
            PlayerController player = GetPlayer();
            if (player == null) return;

            if (feverGaugeCardGo == null)
            {
                EnsureFeverGauge();
            }

            bool isFever = player.IsFeverActive;
            float targetFill = isFever ? player.FeverRemainingNormalized : player.FeverChargeNormalized;
            displayedFeverFill = Mathf.MoveTowards(displayedFeverFill, targetFill, Time.unscaledDeltaTime * 10f);

            if (feverBarFillRect != null)
            {
                feverBarFillRect.anchorMax = new Vector2(Mathf.Clamp01(displayedFeverFill), 1f);
            }
            if (feverBarFillImg != null)
            {
                feverBarFillImg.enabled = displayedFeverFill > 0.005f;
            }

            if (isFever != lastDisplayedFeverActive)
            {
                lastDisplayedFeverActive = isFever;
                if (feverCardBgImg != null)
                {
                    UIStyleKit.StyleCreamCard(feverCardBgImg, goldHighlight: isFever);
                }
                if (!isFever)
                {
                    lastDisplayedFeverTenths = -1;
                    lastDisplayedFeverPercent = -1;
                    lastPoppedFeverMilestone = 0;
                    if (feverTimerText != null) feverTimerText.text = "";
                    if (feverBarFillImg != null) feverBarFillImg.color = Color.white;
                }
            }

            if (isFever)
            {
                if (feverEdgeGlowGo != null && !feverEdgeGlowGo.activeSelf)
                {
                    feverEdgeGlowGo.SetActive(true);
                }
                if (feverEdgeGlowStrips != null)
                {
                    float glowAlpha = Mathf.Lerp(0.18f, 0.42f, 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 8.5f));
                    Color glowCol = new Color(UIStyleKit.AccentGold.r, UIStyleKit.AccentGold.g, UIStyleKit.AccentGold.b, glowAlpha);
                    for (int i = 0; i < feverEdgeGlowStrips.Length; i++)
                    {
                        if (feverEdgeGlowStrips[i] != null) feverEdgeGlowStrips[i].color = glowCol;
                    }
                }

                if (feverTitleText != null)
                {
                    string feverLabel = Loc.Get("hud_catnip_rush");
                    if (feverTitleText.text != feverLabel)
                    {
                        feverTitleText.text = feverLabel;
                    }
                    feverTitleText.color = UIStyleKit.AccentCoral;
                }

                int tenths = Mathf.Max(0, Mathf.CeilToInt(player.FeverRemainingTime * 10f));
                if (feverTimerText != null && tenths != lastDisplayedFeverTenths)
                {
                    lastDisplayedFeverTenths = tenths;
                    feverTimerText.text = Loc.Format("unit_sec_fmt", tenths * 0.1f);
                    feverTimerText.color = (player.FeverRemainingTime < 1.5f) ? UIStyleKit.AccentCoral : UIStyleKit.AccentGoldDark;
                }

                if (feverBarFillImg != null)
                {
                    Sprite desiredSprite = (player.FeverRemainingTime < 1.5f) ? feverFillCoralSprite : feverFillGoldSprite;
                    if (feverBarFillImg.sprite != desiredSprite)
                    {
                        feverBarFillImg.sprite = desiredSprite;
                    }
                    float shimmer = 0.85f + 0.15f * Mathf.Sin(Time.unscaledTime * 12f);
                    feverBarFillImg.color = new Color(1f, 1f, shimmer, 1f);
                }
            }
            else
            {
                if (feverEdgeGlowGo != null && feverEdgeGlowGo.activeSelf)
                {
                    feverEdgeGlowGo.SetActive(false);
                }

                int pct = player.FeverChargePercent;
                if (pct != lastDisplayedFeverPercent)
                {
                    lastDisplayedFeverPercent = pct;
                    bool almostReady = pct >= 80;

                    if (feverTitleText != null)
                    {
                        feverTitleText.text = Loc.Format(almostReady ? "hud_fever_pct_ready" : "hud_fever_pct", pct);
                        feverTitleText.color = almostReady ? UIStyleKit.AccentCoral : UIStyleKit.TextDarkBrown;
                    }
                    if (feverTimerText != null && !string.IsNullOrEmpty(feverTimerText.text))
                    {
                        feverTimerText.text = "";
                    }
                    if (feverBarFillImg != null)
                    {
                        Sprite desiredSprite = almostReady ? feverFillGoldSprite : feverFillMintSprite;
                        if (feverBarFillImg.sprite != desiredSprite)
                        {
                            feverBarFillImg.sprite = desiredSprite;
                        }
                        feverBarFillImg.color = Color.white;
                    }
                }
            }
        }
    }
}
