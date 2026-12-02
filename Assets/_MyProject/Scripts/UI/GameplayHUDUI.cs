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
        private int lastPulsedMilestone = 0;
        private int lastDisplayedMagnetTenths = -1;
        private int lastDisplayedShieldTenths = -1;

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
            EnsureToastBanner();
        }

        private void Start()
        {
            PlayerController player = GetPlayer();
            if (player != null)
            {
                player.OnComboChanged += UpdateComboBadge;
            }
        }

        private void OnDisable()
        {
            comboPulseCoroutine = null;
            coinPopCoroutine = null;
            scorePopCoroutine = null;
            if (comboBadgeGo != null)
            {
                RectTransform badgeRect = comboBadgeGo.GetComponent<RectTransform>();
                if (badgeRect != null)
                {
                    badgeRect.localScale = Vector3.one;
                }
            }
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
                coinText.text = "FISH: 0";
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
                magnetBadgeText.text = "MAGNET: 8.0s";
                UIStyleKit.StyleNumberText(magnetBadgeText, 21, UIStyleKit.TextOnDark, TextAnchor.MiddleCenter, onDarkBg: true);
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
                if (magnetBadgeText != null) UIStyleKit.StyleNumberText(magnetBadgeText, 21, UIStyleKit.TextOnDark, TextAnchor.MiddleCenter, onDarkBg: true);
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
                shieldBadgeText.text = "SHIELD: 8.0s";
                UIStyleKit.StyleNumberText(shieldBadgeText, 21, UIStyleKit.TextOnDark, TextAnchor.MiddleCenter, onDarkBg: true);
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
                if (shieldBadgeText != null) UIStyleKit.StyleNumberText(shieldBadgeText, 21, UIStyleKit.TextOnDark, TextAnchor.MiddleCenter, onDarkBg: true);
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
        }

        private void UpdateMagnetHUD()
        {
            PlayerController player = GetPlayer();
            if (player != null && player.IsMagnetActive)
            {
                if (magnetBadge == null)
                {
                    EnsureMagnetBadge();
                }

                if (magnetBadge != null && !magnetBadge.activeSelf)
                {
                    magnetBadge.SetActive(true);
                    lastDisplayedMagnetTenths = -1;
                }

                int currentTenths = Mathf.Max(0, Mathf.CeilToInt(player.MagnetRemainingTime * 10f));
                if (magnetBadgeText != null && currentTenths != lastDisplayedMagnetTenths)
                {
                    lastDisplayedMagnetTenths = currentTenths;
                    magnetBadgeText.text = $"MAGNET: {(currentTenths * 0.1f):F1}s";
                }

                if (player.MagnetRemainingTime < 2.0f)
                {
                    float pulse = 1f + Mathf.Sin(Time.unscaledTime * 14f) * 0.06f;
                    if (magnetBadge != null) magnetBadge.transform.localScale = new Vector3(pulse, pulse, 1f);
                    if (magnetBadgeText != null)
                    {
                        float a = Mathf.Lerp(0.45f, 1f, Mathf.PingPong(Time.unscaledTime * 8f, 1f));
                        magnetBadgeText.color = new Color(UIStyleKit.TextOnDark.r, UIStyleKit.TextOnDark.g, UIStyleKit.TextOnDark.b, a);
                    }
                }
                else
                {
                    if (magnetBadge != null && magnetBadge.transform.localScale != Vector3.one) magnetBadge.transform.localScale = Vector3.one;
                    if (magnetBadgeText != null) magnetBadgeText.color = UIStyleKit.TextOnDark;
                }
            }
            else
            {
                if (magnetBadge != null && magnetBadge.activeSelf)
                {
                    magnetBadge.transform.localScale = Vector3.one;
                    magnetBadge.SetActive(false);
                    lastDisplayedMagnetTenths = -1;
                }
            }

            if (player != null && player.IsShieldActive)
            {
                if (shieldBadge == null)
                {
                    EnsureShieldBadge();
                }

                if (shieldBadge != null && !shieldBadge.activeSelf)
                {
                    shieldBadge.SetActive(true);
                    lastDisplayedShieldTenths = -1;
                }

                int currentShieldTenths = Mathf.Max(0, Mathf.CeilToInt(player.ShieldRemainingTime * 10f));
                if (shieldBadgeText != null && currentShieldTenths != lastDisplayedShieldTenths)
                {
                    lastDisplayedShieldTenths = currentShieldTenths;
                    shieldBadgeText.text = $"SHIELD: {(currentShieldTenths * 0.1f):F1}s";
                }

                if (player.ShieldRemainingTime < 2.0f)
                {
                    float pulse = 1f + Mathf.Sin(Time.unscaledTime * 14f) * 0.06f;
                    if (shieldBadge != null) shieldBadge.transform.localScale = new Vector3(pulse, pulse, 1f);
                    if (shieldBadgeText != null)
                    {
                        float a = Mathf.Lerp(0.45f, 1f, Mathf.PingPong(Time.unscaledTime * 8f, 1f));
                        shieldBadgeText.color = new Color(UIStyleKit.TextOnDark.r, UIStyleKit.TextOnDark.g, UIStyleKit.TextOnDark.b, a);
                    }
                }
                else
                {
                    if (shieldBadge != null && shieldBadge.transform.localScale != Vector3.one) shieldBadge.transform.localScale = Vector3.one;
                    if (shieldBadgeText != null) shieldBadgeText.color = UIStyleKit.TextOnDark;
                }
            }
            else
            {
                if (shieldBadge != null && shieldBadge.activeSelf)
                {
                    shieldBadge.transform.localScale = Vector3.one;
                    shieldBadge.SetActive(false);
                    lastDisplayedShieldTenths = -1;
                }
            }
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
            lastDisplayedCoins = GameManager.Instance != null ? GameManager.Instance.SessionCoins : 0;

            EnsurePixelHUDLayout();
            UpdateScore(currentScore);
            UpdateHighScore(highScore);
            UpdateCoins(lastDisplayedCoins);
        }

        public void Hide()
        {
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
            if (highScoreText != null)
            {
                highScoreText.text = $"BEST: {bestMeters}m";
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
                coinText.text = $"FISH: {coins}";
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
                comboBadgeText.text = "2x COMBO";
                UIStyleKit.StyleNumberText(comboBadgeText, 22, UIStyleKit.TextDarkBrown, TextAnchor.MiddleCenter);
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
                if (comboBadgeText != null) UIStyleKit.StyleNumberText(comboBadgeText, 22, UIStyleKit.TextDarkBrown, TextAnchor.MiddleCenter);
            }
        }

        public void UpdateComboBadge(int combo)
        {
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
                <= 3 => $"{combo}x COMBO",
                <= 7 => $"{combo}x STREAK!",
                <= 11 => $"{combo}x ON FIRE!",
                _ => $"{combo}x UNSTOPPABLE!"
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
    }
}
