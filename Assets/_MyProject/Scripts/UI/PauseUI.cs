using UnityEngine;
using UnityEngine.UI;

namespace MyProject.UI
{
    public class PauseUI : MonoBehaviour
    {
        [Header("UI References")]
        [SerializeField] private GameObject pausePanel;
        [SerializeField] private Text titleText;

        public bool IsOpen => pausePanel != null && pausePanel.activeSelf;
        [SerializeField] private Button continueButton;
        [SerializeField] private Button settingsButton;
        [SerializeField] private Button homeButton;

        private void Awake()
        {
            if (continueButton != null)
            {
                continueButton.onClick.AddListener(OnContinueClicked);
            }
            if (homeButton != null)
            {
                homeButton.onClick.AddListener(OnHomeClicked);
            }

            EnsureSettingsButton();
        }

        private void EnsureSettingsButton()
        {
            if (pausePanel == null) return;

            if (pausePanel.GetComponent<SafeAreaFitter>() == null)
            {
                pausePanel.AddComponent<SafeAreaFitter>();
            }

            Image overlayImg = pausePanel.GetComponent<Image>();
            if (overlayImg != null)
            {
                overlayImg.color = UIStyleKit.DimOverlayWarm;
            }

            Transform card = pausePanel.transform.Find("PauseCard");
            Transform parentTransform = card != null ? card : pausePanel.transform;

            if (card != null)
            {
                RectTransform cardRt = card.GetComponent<RectTransform>();
                if (cardRt != null)
                {
                    cardRt.sizeDelta = new Vector2(740f, 640f);
                }
                Image cardImg = card.GetComponent<Image>();
                if (cardImg != null)
                {
                    UIStyleKit.StyleCreamCard(cardImg, goldHighlight: true);
                }
            }

            if (titleText != null)
            {
                RectTransform titleRt = titleText.GetComponent<RectTransform>();
                if (titleRt != null)
                {
                    titleRt.anchorMin = new Vector2(0.5f, 0.84f);
                    titleRt.anchorMax = new Vector2(0.5f, 0.84f);
                }
                titleText.text = Loc.Get("pause_title");
                UIStyleKit.StyleHeaderText(titleText, 52, UIStyleKit.TextDarkBrown, TextAnchor.MiddleCenter, addShadow: false);
                ApplyBestFit(titleText, 28, 52);
            }

            Transform pauseSubTr = parentTransform.Find("PauseSub");
            if (pauseSubTr != null)
            {
                RectTransform subRt = pauseSubTr.GetComponent<RectTransform>();
                if (subRt != null)
                {
                    subRt.anchorMin = new Vector2(0.5f, 0.72f);
                    subRt.anchorMax = new Vector2(0.5f, 0.72f);
                }
                Text subTxt = pauseSubTr.GetComponent<Text>();
                if (subTxt != null)
                {
                    subTxt.text = Loc.Get("pause_sub");
                    UIStyleKit.StyleBodyText(subTxt, 24, UIStyleKit.TextMutedBrown, TextAnchor.MiddleCenter, FontStyle.Bold);
                    ApplyBestFit(subTxt, 16, 24);
                }
            }

            if (continueButton != null)
            {
                RectTransform contRt = continueButton.GetComponent<RectTransform>();
                if (contRt != null)
                {
                    contRt.anchorMin = new Vector2(0.5f, 0.54f);
                    contRt.anchorMax = new Vector2(0.5f, 0.54f);
                    contRt.sizeDelta = new Vector2(480f, 96f);
                }
                UIStyleKit.StyleButton(continueButton, UIStyleKit.AccentMint);
                Text contTxt = continueButton.GetComponentInChildren<Text>();
                if (contTxt != null)
                {
                    contTxt.text = Loc.Get("pause_continue");
                    UIStyleKit.StyleButtonText(contTxt, 32, UIStyleKit.TextOnDark, useDisplayFont: true, addOutline: true);
                    ApplyBestFit(contTxt, 18, 32);
                }
                UIStyleKit.EnsureIconChild(
                    continueButton.transform,
                    "PlayIcon",
                    UIStyleKit.GetPlayIcon(),
                    new Vector2(0.18f, 0.54f),
                    new Vector2(36f, 36f),
                    UIStyleKit.TextOnDark);
            }

            if (homeButton != null)
            {
                RectTransform homeRt = homeButton.GetComponent<RectTransform>();
                if (homeRt != null)
                {
                    homeRt.anchorMin = new Vector2(0.5f, 0.16f);
                    homeRt.anchorMax = new Vector2(0.5f, 0.16f);
                    homeRt.sizeDelta = new Vector2(420f, 82f);
                }
                UIStyleKit.StyleButton(homeButton, UIStyleKit.WoodFrameBase);
                Text homeTxt = homeButton.GetComponentInChildren<Text>();
                if (homeTxt != null)
                {
                    homeTxt.text = Loc.Get("pause_main_menu");
                    UIStyleKit.StyleButtonText(homeTxt, 26, UIStyleKit.TextOnDark, useDisplayFont: false, addOutline: true);
                    ApplyBestFit(homeTxt, 16, 26);
                }
            }

            if (settingsButton == null)
            {
                Transform existing = parentTransform.Find("PauseSettingsButton");
                if (existing != null)
                {
                    settingsButton = existing.GetComponent<Button>();
                }
                else
                {
                    GameObject btnGo = new GameObject("PauseSettingsButton", typeof(RectTransform), typeof(Image), typeof(Button), typeof(ButtonPressFeedback));
                    btnGo.transform.SetParent(parentTransform, false);
                    RectTransform rt = btnGo.GetComponent<RectTransform>();
                    rt.anchorMin = new Vector2(0.5f, 0.35f);
                    rt.anchorMax = new Vector2(0.5f, 0.35f);
                    rt.pivot = new Vector2(0.5f, 0.5f);
                    rt.sizeDelta = new Vector2(480f, 86f);

                    Image img = btnGo.GetComponent<Image>();
                    settingsButton = btnGo.GetComponent<Button>();
                    settingsButton.targetGraphic = img;

                    GameObject lblGo = new GameObject("Label", typeof(RectTransform), typeof(Text));
                    lblGo.transform.SetParent(btnGo.transform, false);
                    RectTransform lblRt = lblGo.GetComponent<RectTransform>();
                    lblRt.anchorMin = Vector2.zero;
                    lblRt.anchorMax = Vector2.one;
                    lblRt.sizeDelta = Vector2.zero;

                    Text txt = lblGo.GetComponent<Text>();
                    txt.text = Loc.Get("pause_settings");
                }
            }

            if (settingsButton != null)
            {
                UIStyleKit.StyleButton(settingsButton, UIStyleKit.AccentGold);
                Text setTxt = settingsButton.GetComponentInChildren<Text>();
                if (setTxt != null)
                {
                    setTxt.text = Loc.Get("pause_settings");
                    UIStyleKit.StyleButtonText(setTxt, 28, UIStyleKit.TextDarkBrown, useDisplayFont: false, addOutline: false);
                    ApplyBestFit(setTxt, 18, 28);
                }
                UIStyleKit.EnsureIconChild(
                    settingsButton.transform,
                    "GearIcon",
                    UIStyleKit.GetGearIcon(),
                    new Vector2(0.18f, 0.54f),
                    new Vector2(36f, 36f),
                    Color.white);
                settingsButton.onClick.RemoveListener(OnSettingsClicked);
                settingsButton.onClick.AddListener(OnSettingsClicked);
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

        public void RefreshLocalizedUI()
        {
            EnsureSettingsButton();
        }

        public void Show()
        {
            EnsureSettingsButton();
            if (pausePanel != null)
            {
                pausePanel.SetActive(true);
            }
        }

        public void Hide()
        {
            if (pausePanel != null)
            {
                pausePanel.SetActive(false);
            }
        }

        private void OnContinueClicked()
        {
            AudioManager.Instance?.PlayClick();
            Debug.Log("[PauseUI] Continue button clicked. Resuming game with countdown...");
            Hide();
            if (GameManager.Instance != null)
            {
                GameManager.Instance.ResumeWithCountdown();
            }
        }

        private void OnSettingsClicked()
        {
            AudioManager.Instance?.PlayClick();
            if (UIManager.Instance != null)
            {
                UIManager.Instance.ShowSettings();
            }
            else
            {
                SettingsUI.Instance?.Show();
            }
        }

        private void OnHomeClicked()
        {
            AudioManager.Instance?.PlayClick();
            Debug.Log("[PauseUI] Home button clicked. Returning to main menu...");
            if (GameManager.Instance != null)
            {
                GameManager.Instance.ReturnToMainMenu();
            }
        }
    }
}
