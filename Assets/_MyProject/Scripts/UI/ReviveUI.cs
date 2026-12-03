using UnityEngine;
using UnityEngine.UI;
using System.Collections;

namespace MyProject.UI
{
    public class ReviveUI : MonoBehaviour
    {
        [Header("UI References")]
        [SerializeField] private GameObject revivePanel;
        [SerializeField] private Text countdownText;
        [SerializeField] private Button coinReviveButton;
        [SerializeField] private Text coinReviveButtonText;
        [SerializeField] private Button adReviveButton;
        [SerializeField] private Button skipButton;

        [Header("Settings")]
        [SerializeField] private int reviveCoinCost = 20;
        [SerializeField] private float countdownDuration = 5f;

        private Coroutine countdownCoroutine;
        private Coroutine cardPopCoroutine;
        private Transform reviveCardTransform;

        private void Awake()
        {
            BindButtonListeners();
            EnsurePixelReviveStyle();
        }

        private void BindButtonListeners()
        {
            if (coinReviveButton != null)
            {
                coinReviveButton.onClick.RemoveListener(OnCoinReviveClicked);
                coinReviveButton.onClick.AddListener(OnCoinReviveClicked);
            }
            if (adReviveButton != null)
            {
                adReviveButton.onClick.RemoveListener(OnAdReviveClicked);
                adReviveButton.onClick.AddListener(OnAdReviveClicked);
            }
            if (skipButton != null)
            {
                skipButton.onClick.RemoveListener(OnSkipClicked);
                skipButton.onClick.AddListener(OnSkipClicked);
            }
        }

        private void EnsurePixelReviveStyle()
        {
            GameObject root = revivePanel != null ? revivePanel : gameObject;
            if (root.GetComponent<SafeAreaFitter>() == null)
            {
                root.AddComponent<SafeAreaFitter>();
            }
            Image overlayImg = root.GetComponent<Image>();
            if (overlayImg != null && root != gameObject)
            {
                overlayImg.color = UIStyleKit.DimOverlayWarm;
            }
            Transform cardTr = root.transform.Find("ReviveCard");
            reviveCardTransform = cardTr != null ? cardTr : root.transform;
            if (cardTr != null)
            {
                Image cardImg = cardTr.GetComponent<Image>();
                if (cardImg != null)
                {
                    UIStyleKit.StyleCreamCard(cardImg, goldHighlight: true);
                }
                Text titleTxt = cardTr.Find("ReviveTitle")?.GetComponent<Text>();
                if (titleTxt != null)
                {
                    titleTxt.text = Loc.Get("revive_title");
                    UIStyleKit.StyleHeaderText(titleTxt, 48, UIStyleKit.TextDarkBrown, TextAnchor.MiddleCenter, addShadow: false);
                    titleTxt.resizeTextForBestFit = true;
                    titleTxt.resizeTextMinSize = 28;
                    titleTxt.resizeTextMaxSize = 48;
                }
            }

            if (countdownText != null)
            {
                UIStyleKit.StyleNumberText(countdownText, 76, UIStyleKit.AccentCoral, TextAnchor.MiddleCenter);
            }

            if (coinReviveButton != null)
            {
                UIStyleKit.StyleButton(coinReviveButton, UIStyleKit.AccentMint);
                UIStyleKit.EnsureIconChild(
                    coinReviveButton.transform,
                    "FishIcon",
                    UIStyleKit.GetFishIcon(),
                    new Vector2(0.14f, 0.54f),
                    new Vector2(36f, 36f),
                    Color.white);
                if (coinReviveButtonText != null)
                {
                    coinReviveButtonText.text = Loc.Format("revive_coin_btn", reviveCoinCost);
                    UIStyleKit.StyleButtonText(coinReviveButtonText, 27, UIStyleKit.TextOnDark, useDisplayFont: false, addOutline: true);
                    coinReviveButtonText.resizeTextForBestFit = true;
                    coinReviveButtonText.resizeTextMinSize = 18;
                    coinReviveButtonText.resizeTextMaxSize = 27;
                }
            }

            if (adReviveButton != null)
            {
                UIStyleKit.StyleButton(adReviveButton, UIStyleKit.AccentGold);
                UIStyleKit.EnsureIconChild(
                    adReviveButton.transform,
                    "PlayIcon",
                    UIStyleKit.GetPlayIcon(),
                    new Vector2(0.14f, 0.54f),
                    new Vector2(34f, 34f),
                    Color.white);
                Text adTxt = adReviveButton.GetComponentInChildren<Text>();
                if (adTxt != null)
                {
                    adTxt.text = Loc.Get("revive_ad_btn");
                    UIStyleKit.StyleButtonText(adTxt, 25, UIStyleKit.TextDarkBrown, useDisplayFont: false, addOutline: false);
                    adTxt.resizeTextForBestFit = true;
                    adTxt.resizeTextMinSize = 18;
                    adTxt.resizeTextMaxSize = 25;
                }
            }

            if (skipButton != null)
            {
                UIStyleKit.StyleButton(skipButton, UIStyleKit.WoodFrameBase);
                Text skipTxt = skipButton.GetComponentInChildren<Text>();
                if (skipTxt != null)
                {
                    skipTxt.text = Loc.Get("revive_skip");
                    UIStyleKit.StyleButtonText(skipTxt, 24, UIStyleKit.TextOnDark, useDisplayFont: false, addOutline: true);
                }
            }
        }

        public void RefreshLocalizedUI()
        {
            EnsurePixelReviveStyle();
        }

        public void Init(GameObject panel, Text cdText, Button coinBtn, Text coinBtnTxt, Button adBtn, Button skipBtn)
        {
            revivePanel = panel;
            countdownText = cdText;
            coinReviveButton = coinBtn;
            coinReviveButtonText = coinBtnTxt;
            adReviveButton = adBtn;
            skipButton = skipBtn;

            BindButtonListeners();
            EnsurePixelReviveStyle();
        }

        public void Show()
        {
            if (revivePanel == null)
            {
                revivePanel = gameObject;
            }

            EnsurePixelReviveStyle();
            revivePanel.SetActive(true);

            int currentCoins = GameManager.Instance != null ? GameManager.Instance.TotalCoins : 0;
            if (coinReviveButtonText != null)
            {
                coinReviveButtonText.text = Loc.Format("revive_coin_btn", reviveCoinCost);
            }
            if (coinReviveButton != null)
            {
                coinReviveButton.interactable = currentCoins >= reviveCoinCost;
            }

            if (countdownCoroutine != null)
            {
                StopCoroutine(countdownCoroutine);
            }
            countdownCoroutine = StartCoroutine(CountdownRoutine());

            if (cardPopCoroutine != null) StopCoroutine(cardPopCoroutine);
            if (reviveCardTransform != null && gameObject.activeInHierarchy)
            {
                cardPopCoroutine = StartCoroutine(PopCardRoutine(reviveCardTransform));
            }
        }

        public void Hide()
        {
            if (countdownCoroutine != null)
            {
                StopCoroutine(countdownCoroutine);
                countdownCoroutine = null;
            }
            if (cardPopCoroutine != null)
            {
                StopCoroutine(cardPopCoroutine);
                cardPopCoroutine = null;
            }
            if (reviveCardTransform != null)
            {
                reviveCardTransform.localScale = Vector3.one;
            }
            if (countdownText != null)
            {
                countdownText.transform.localScale = Vector3.one;
            }

            if (revivePanel == null)
            {
                revivePanel = gameObject;
            }

            revivePanel.SetActive(false);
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

        private IEnumerator CountdownRoutine()
        {
            float remaining = countdownDuration;
            int lastWholeSecond = -1;
            float tickPopElapsed = 0f;

            while (remaining > 0f)
            {
                int wholeSec = Mathf.CeilToInt(remaining);
                if (wholeSec != lastWholeSecond)
                {
                    lastWholeSecond = wholeSec;
                    tickPopElapsed = 0f;
                    if (countdownText != null)
                    {
                        countdownText.text = wholeSec.ToString();
                        countdownText.color = (wholeSec <= 2)
                            ? new Color(0.84f, 0.24f, 0.20f, 1f)
                            : UIStyleKit.AccentCoral;
                    }
                    AudioManager.Instance?.PlayTick(wholeSec <= 2 ? 1.25f : 1.0f, 0.72f);
                    Haptics.Light();
                }

                if (countdownText != null)
                {
                    tickPopElapsed += Time.unscaledDeltaTime;
                    float popT = Mathf.Clamp01(tickPopElapsed / 0.24f);
                    float s = Mathf.Lerp(1.48f, 1.0f, Mathf.Sin(popT * Mathf.PI * 0.5f));
                    countdownText.transform.localScale = new Vector3(s, s, 1f);
                }

                yield return null;
                remaining -= Time.unscaledDeltaTime;
            }

            if (countdownText != null)
            {
                countdownText.transform.localScale = Vector3.one;
            }

            // Time expired without revive -> confirm game over
            OnSkipClicked();
        }

        private void OnCoinReviveClicked()
        {
            AudioManager.Instance?.PlayClick();
            if (GameManager.Instance != null && GameManager.Instance.TrySpendCoins(reviveCoinCost))
            {
                Hide();
                GameManager.Instance.RevivePlayer();
            }
        }

        private void OnAdReviveClicked()
        {
            AudioManager.Instance?.PlayClick();
            Debug.Log("[ReviveUI] Watched rewarded video ad -> Free revive granted!");
            Hide();
            if (GameManager.Instance != null)
            {
                GameManager.Instance.RevivePlayer();
            }
        }

        private void OnSkipClicked()
        {
            AudioManager.Instance?.PlayClick();
            Hide();
            if (GameManager.Instance != null)
            {
                GameManager.Instance.ConfirmGameOver();
            }
        }
    }
}
