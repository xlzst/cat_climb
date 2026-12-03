using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace MyProject.UI
{
    public class UIManager : MonoBehaviour
    {
        public static UIManager Instance { get; private set; }

        [Header("UI Panels")]
        [SerializeField] private MainMenuUI mainMenuUI;
        [SerializeField] private GameplayHUDUI gameplayHUDUI;
        [SerializeField] private GameOverUI gameOverUI;
        [SerializeField] private PauseUI pauseUI;
        [SerializeField] private ShopUI shopUI;
        [SerializeField] private MissionUI missionUI;
        [SerializeField] private RankingUI rankingUI;
        [SerializeField] private ReviveUI reviveUI;
        [SerializeField] private CountdownUI countdownUI;

        // Android Back Key Exit Confirmation Modal
        private GameObject exitConfirmModalGo;
        private Text exitTitleText;
        private Text exitDescText;
        private Text exitStayText;
        private Text exitQuitText;

        public bool IsExitConfirmModalOpen => exitConfirmModalGo != null && exitConfirmModalGo.activeSelf;

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
            }
            else
            {
                Destroy(gameObject);
                return;
            }

            EnsureInputModule();
            EnsureReviveUI();
            EnsureTutorialUI();
            EnsureVirtualJoystickUI();
            EnsureDailyRewardUI();
            EnsureSettingsUI();
            EnsureCountdownUI();
            EnsureButtonPressFeedback();
            Loc.OnLanguageChanged += HandleLanguageChanged;
        }

        private void HandleLanguageChanged(GameLanguage lang)
        {
            UIStyleKit.RefreshFontsInHierarchy(transform);

            if (mainMenuUI != null) mainMenuUI.RefreshLocalizedUI();
            if (gameplayHUDUI != null) gameplayHUDUI.RefreshLocalizedUI();
            if (pauseUI != null) pauseUI.RefreshLocalizedUI();
            if (gameOverUI != null) gameOverUI.RefreshLocalizedUI();
            if (reviveUI != null) reviveUI.RefreshLocalizedUI();
            if (shopUI != null) shopUI.RefreshLocalizedUI();
            if (missionUI != null) missionUI.RefreshLocalizedUI();
            if (rankingUI != null) rankingUI.RefreshLocalizedUI();
            DailyRewardUI.Instance?.RefreshLocalizedUI();
            TutorialUI.Instance?.RefreshLocalizedUI();
            SettingsUI.Instance?.RefreshLocalizedUI();
            BestHeightMarker.Instance?.RefreshLocalizedLabel();
            RefreshExitConfirmModalLocalizedUI();
        }

        private void EnsureVirtualJoystickUI()
        {
            if (VirtualJoystickUI.Instance == null)
            {
                if (GetComponentInChildren<VirtualJoystickUI>(true) == null)
                {
                    GameObject vjGo = new GameObject("VirtualJoystickUI");
                    vjGo.transform.SetParent(transform, false);
                    vjGo.AddComponent<VirtualJoystickUI>();
                    Debug.Log("[UIManager] Dynamically ensured and instantiated VirtualJoystickUI on Canvas.");
                }
            }
        }

        private void EnsureSettingsUI()
        {
            if (SettingsUI.Instance == null)
            {
                if (GetComponentInChildren<SettingsUI>(true) == null)
                {
                    GameObject settingsGo = new GameObject("SettingsUI");
                    settingsGo.transform.SetParent(transform, false);
                    settingsGo.AddComponent<SettingsUI>();
                    Debug.Log("[UIManager] Dynamically ensured and instantiated SettingsUI on Canvas.");
                }
            }
        }

        private void EnsureCountdownUI()
        {
            if (countdownUI == null)
            {
                countdownUI = GetComponentInChildren<CountdownUI>(true);
            }
            if (countdownUI == null)
            {
                GameObject go = new GameObject("CountdownUI");
                go.transform.SetParent(transform, false);
                countdownUI = go.AddComponent<CountdownUI>();
                Debug.Log("[UIManager] Dynamically ensured CountdownUI on Canvas.");
            }
        }

        public void ShowResumeCountdown(System.Action onComplete)
        {
            EnsureCountdownUI();
            if (countdownUI != null)
            {
                countdownUI.StartCountdown(onComplete);
            }
            else
            {
                onComplete?.Invoke();
            }
        }

        public void CancelResumeCountdown()
        {
            if (countdownUI != null)
            {
                countdownUI.CancelCountdown();
            }
        }

        private void EnsureButtonPressFeedback()
        {
            UIStyleKit.ApplyFontAndOutlinesInHierarchy(transform);

            UnityEngine.UI.Button[] allButtons = GetComponentsInChildren<UnityEngine.UI.Button>(true);
            for (int i = 0; i < allButtons.Length; i++)
            {
                UnityEngine.UI.Button btn = allButtons[i];
                if (btn != null && btn.transition != UnityEngine.UI.Selectable.Transition.None && btn.GetComponent<ButtonPressFeedback>() == null)
                {
                    btn.gameObject.AddComponent<ButtonPressFeedback>();
                }
            }
        }

        private void EnsureDailyRewardUI()
        {
            if (DailyRewardUI.Instance == null)
            {
                if (GetComponentInChildren<DailyRewardUI>(true) == null)
                {
                    GameObject rewardGo = new GameObject("DailyRewardUI");
                    rewardGo.transform.SetParent(transform, false);
                    rewardGo.AddComponent<DailyRewardUI>();
                    Debug.Log("[UIManager] Dynamically ensured and instantiated DailyRewardUI on Canvas.");
                }
            }
        }

        private void EnsureReviveUI()
        {
            if (reviveUI == null)
            {
                reviveUI = GetComponentInChildren<ReviveUI>(true);
            }

            if (reviveUI == null)
            {
                // Programmatically construct RevivePanel hierarchy dynamically on Canvas
                GameObject reviveGo = CreateUIPanel(transform, "RevivePanel", UIStyleKit.DimOverlayWarm);
                reviveUI = reviveGo.AddComponent<ReviveUI>();

                GameObject reviveCardGo = CreateUIPanel(reviveGo.transform, "ReviveCard", UIStyleKit.CreamCardBg);
                RectTransform reviveCardRect = reviveCardGo.GetComponent<RectTransform>();
                reviveCardRect.anchorMin = new Vector2(0.5f, 0.5f);
                reviveCardRect.anchorMax = new Vector2(0.5f, 0.5f);
                reviveCardRect.pivot = new Vector2(0.5f, 0.5f);
                reviveCardRect.sizeDelta = new Vector2(760, 680);

                GameObject reviveTitleGo = CreateUIText(reviveCardGo.transform, "ReviveTitle", Loc.Get("revive_title"), 48, FontStyle.Bold, UIStyleKit.TextDarkBrown, TextAnchor.MiddleCenter);
                RectTransform reviveTitleRect = reviveTitleGo.GetComponent<RectTransform>();
                reviveTitleRect.anchorMin = new Vector2(0.5f, 0.84f);
                reviveTitleRect.anchorMax = new Vector2(0.5f, 0.84f);
                reviveTitleRect.sizeDelta = new Vector2(700, 70);

                GameObject countdownGo = CreateUIText(reviveCardGo.transform, "CountdownText", "5", 76, FontStyle.Bold, UIStyleKit.AccentCoral, TextAnchor.MiddleCenter);
                RectTransform cdRect = countdownGo.GetComponent<RectTransform>();
                cdRect.anchorMin = new Vector2(0.5f, 0.65f);
                cdRect.anchorMax = new Vector2(0.5f, 0.65f);
                cdRect.sizeDelta = new Vector2(200, 90);

                GameObject coinReviveBtnGo = CreateUIButton(reviveCardGo.transform, "CoinReviveButton", Loc.Format("revive_coin_btn", 20), 27, UIStyleKit.AccentMint, UIStyleKit.TextOnDark);
                RectTransform coinReviveBtnRect = coinReviveBtnGo.GetComponent<RectTransform>();
                coinReviveBtnRect.anchorMin = new Vector2(0.5f, 0.46f);
                coinReviveBtnRect.anchorMax = new Vector2(0.5f, 0.46f);
                coinReviveBtnRect.sizeDelta = new Vector2(520, 85);
                UnityEngine.UI.Button coinReviveBtn = coinReviveBtnGo.GetComponent<UnityEngine.UI.Button>();
                UnityEngine.UI.Text coinReviveBtnTxt = coinReviveBtnGo.GetComponentInChildren<UnityEngine.UI.Text>();

                GameObject adReviveBtnGo = CreateUIButton(reviveCardGo.transform, "AdReviveButton", Loc.Get("revive_ad_btn"), 25, UIStyleKit.AccentGold, UIStyleKit.TextDarkBrown);
                RectTransform adReviveBtnRect = adReviveBtnGo.GetComponent<RectTransform>();
                adReviveBtnRect.anchorMin = new Vector2(0.5f, 0.30f);
                adReviveBtnRect.anchorMax = new Vector2(0.5f, 0.30f);
                adReviveBtnRect.sizeDelta = new Vector2(520, 80);
                UnityEngine.UI.Button adReviveBtn = adReviveBtnGo.GetComponent<UnityEngine.UI.Button>();

                GameObject skipBtnGo = CreateUIButton(reviveCardGo.transform, "SkipButton", Loc.Get("revive_skip"), 24, UIStyleKit.WoodFrameBase, UIStyleKit.TextOnDark);
                RectTransform skipBtnRect = skipBtnGo.GetComponent<RectTransform>();
                skipBtnRect.anchorMin = new Vector2(0.5f, 0.14f);
                skipBtnRect.anchorMax = new Vector2(0.5f, 0.14f);
                skipBtnRect.sizeDelta = new Vector2(400, 65);
                UnityEngine.UI.Button skipBtn = skipBtnGo.GetComponent<UnityEngine.UI.Button>();

                reviveUI.Init(reviveGo, countdownGo.GetComponent<UnityEngine.UI.Text>(), coinReviveBtn, coinReviveBtnTxt, adReviveBtn, skipBtn);
                reviveGo.SetActive(false);
                Debug.Log("[UIManager] Dynamically ensured and instantiated ReviveUI on Canvas.");
            }
        }

        private void EnsureTutorialUI()
        {
            if (TutorialUI.Instance == null)
            {
                if (GetComponentInChildren<TutorialUI>(true) == null)
                {
                    GameObject tutGo = new GameObject("TutorialUI");
                    tutGo.transform.SetParent(transform, false);
                    tutGo.AddComponent<TutorialUI>();
                    Debug.Log("[UIManager] Dynamically ensured and instantiated TutorialUI on Canvas.");
                }
            }
        }

        private GameObject CreateUIPanel(Transform parent, string name, Color bgColor)
        {
            GameObject panel = new GameObject(name, typeof(RectTransform), typeof(UnityEngine.UI.Image));
            panel.transform.SetParent(parent, false);

            RectTransform rect = panel.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            UnityEngine.UI.Image img = panel.GetComponent<UnityEngine.UI.Image>();
            img.color = bgColor;
            if (bgColor.a <= 0.01f)
            {
                img.raycastTarget = false;
            }

            return panel;
        }

        private GameObject CreateUIText(Transform parent, string name, string text, int fontSize, FontStyle fontStyle, Color color, TextAnchor alignment)
        {
            GameObject textGo = new GameObject(name, typeof(RectTransform), typeof(UnityEngine.UI.Text));
            textGo.transform.SetParent(parent, false);

            UnityEngine.UI.Text txt = textGo.GetComponent<UnityEngine.UI.Text>();
            txt.text = text;
            UIStyleKit.StyleText(txt, fontSize, color, true, alignment);

            return textGo;
        }

        private GameObject CreateUIButton(Transform parent, string name, string labelText, int fontSize, Color btnColor, Color textColor)
        {
            GameObject btnGo = new GameObject(name, typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(UnityEngine.UI.Button));
            btnGo.transform.SetParent(parent, false);

            UnityEngine.UI.Button btn = btnGo.GetComponent<UnityEngine.UI.Button>();
            UIStyleKit.StyleButton(btn, btnColor);

            GameObject labelGo = CreateUIText(btnGo.transform, "Label", labelText, fontSize, FontStyle.Bold, textColor, TextAnchor.MiddleCenter);
            RectTransform labelRect = labelGo.GetComponent<RectTransform>();
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = Vector2.zero;
            labelRect.offsetMax = Vector2.zero;

            bool isDarkTxt = textColor.r < 0.45f && textColor.g < 0.35f;
            UIStyleKit.StyleButtonText(labelGo.GetComponent<UnityEngine.UI.Text>(), fontSize, textColor, useDisplayFont: false, addOutline: !isDarkTxt);

            return btnGo;
        }

        private void EnsureInputModule()
        {
            EventSystem eventSystem = EventSystem.current;
            if (eventSystem == null)
            {
                eventSystem = Object.FindFirstObjectByType<EventSystem>();
            }

            if (eventSystem != null)
            {
                var standaloneModule = eventSystem.GetComponent<StandaloneInputModule>();
                if (standaloneModule != null)
                {
                    DestroyImmediate(standaloneModule);
                }

                var inputSystemModule = eventSystem.GetComponent<InputSystemUIInputModule>();
                if (inputSystemModule == null)
                {
                    eventSystem.gameObject.AddComponent<InputSystemUIInputModule>();
                }
            }

            if (gameplayHUDUI != null)
            {
                var hudImg = gameplayHUDUI.GetComponent<UnityEngine.UI.Image>();
                if (hudImg != null && hudImg.color.a <= 0.01f)
                {
                    hudImg.raycastTarget = false;
                }
            }
        }

        private void Start()
        {
            // Subscribe to GameManager events
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnGameStateChanged += HandleGameStateChanged;
                GameManager.Instance.OnScoreChanged += HandleScoreChanged;
                GameManager.Instance.OnHighScoreChanged += HandleHighScoreChanged;
                GameManager.Instance.OnCoinsChanged += HandleCoinsChanged;

                // Sync UI with initial state
                HandleGameStateChanged(GameManager.Instance.CurrentState);
            }
            else
            {
                Debug.LogWarning("[UIManager] GameManager instance not found in scene.");
            }
            VirtualJoystickUI.Instance?.RefreshVisibility();
        }

        private void Update()
        {
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                HandleBackKeyPressed();
            }
        }

        /// <summary>
        /// Handles Android hardware Back button / Escape key with modal -> subscreen -> state priority.
        /// </summary>
        public void HandleBackKeyPressed()
        {
            if (IsExitConfirmModalOpen)
            {
                HideExitConfirmModal();
                AudioManager.Instance?.PlayClick();
                Haptics.Light();
                return;
            }

            if (SettingsUI.Instance != null && SettingsUI.Instance.IsOpen)
            {
                SettingsUI.Instance.Hide();
                AudioManager.Instance?.PlayClick();
                Haptics.Light();
                return;
            }

            if (DailyRewardUI.Instance != null && DailyRewardUI.Instance.IsOpen)
            {
                DailyRewardUI.Instance.Hide();
                AudioManager.Instance?.PlayClick();
                Haptics.Light();
                return;
            }

            if (shopUI != null && shopUI.IsOpen)
            {
                HideShop();
                AudioManager.Instance?.PlayClick();
                Haptics.Light();
                return;
            }

            if (missionUI != null && missionUI.IsOpen)
            {
                HideMissions();
                AudioManager.Instance?.PlayClick();
                Haptics.Light();
                return;
            }

            if (rankingUI != null && rankingUI.IsOpen)
            {
                if (rankingUI.IsNameModalOpen)
                {
                    rankingUI.CloseNameModal();
                }
                else
                {
                    HideRanking();
                }
                AudioManager.Instance?.PlayClick();
                Haptics.Light();
                return;
            }

            if (gameOverUI != null && gameOverUI.IsPosterModalOpen)
            {
                gameOverUI.ClosePosterModal();
                AudioManager.Instance?.PlayClick();
                Haptics.Light();
                return;
            }

            GameState state = GameManager.Instance != null ? GameManager.Instance.CurrentState : GameState.MainMenu;
            switch (state)
            {
                case GameState.Playing:
                    GameManager.Instance?.PauseGame();
                    break;
                case GameState.Paused:
                    GameManager.Instance?.ResumeGame();
                    break;
                case GameState.Revive:
                    // Ignore Back during active revive countdown so players do not forfeit revive accidentally.
                    return;
                case GameState.GameOver:
                    GameManager.Instance?.ReturnToMainMenu();
                    break;
                case GameState.MainMenu:
                default:
                    ShowExitConfirmModal();
                    AudioManager.Instance?.PlayClick();
                    Haptics.Light();
                    break;
            }
        }

        public void ShowExitConfirmModal()
        {
            EnsureExitConfirmModal();
            RefreshExitConfirmModalLocalizedUI();
            if (exitConfirmModalGo != null)
            {
                exitConfirmModalGo.SetActive(true);
                exitConfirmModalGo.transform.SetAsLastSibling();
            }
        }

        public void HideExitConfirmModal()
        {
            if (exitConfirmModalGo != null && exitConfirmModalGo.activeSelf)
            {
                exitConfirmModalGo.SetActive(false);
            }
        }

        private void OnConfirmExitClicked()
        {
            AudioManager.Instance?.PlayClick();
            Haptics.Light();
            SaveData.Flush();
            PlayerPrefs.Save();
            Application.Quit();
        }

        private void EnsureExitConfirmModal()
        {
            if (exitConfirmModalGo != null) return;

            Transform existing = transform.Find("ExitConfirmModal");
            if (existing != null)
            {
                exitConfirmModalGo = existing.gameObject;
                Transform cardTr = existing.Find("ExitConfirmCard");
                exitTitleText = cardTr?.Find("Title")?.GetComponent<Text>();
                exitDescText = cardTr?.Find("Description")?.GetComponent<Text>();
                exitStayText = cardTr?.Find("StayBtn")?.GetComponentInChildren<Text>(true);
                exitQuitText = cardTr?.Find("QuitBtn")?.GetComponentInChildren<Text>(true);
                return;
            }

            exitConfirmModalGo = new GameObject("ExitConfirmModal", typeof(RectTransform), typeof(Image), typeof(SafeAreaFitter));
            exitConfirmModalGo.transform.SetParent(transform, false);
            RectTransform overlayRt = exitConfirmModalGo.GetComponent<RectTransform>();
            overlayRt.anchorMin = Vector2.zero;
            overlayRt.anchorMax = Vector2.one;
            overlayRt.offsetMin = Vector2.zero;
            overlayRt.offsetMax = Vector2.zero;
            exitConfirmModalGo.GetComponent<Image>().color = UIStyleKit.DimOverlayWarm;

            GameObject cardGo = new GameObject("ExitConfirmCard", typeof(RectTransform), typeof(Image));
            cardGo.transform.SetParent(exitConfirmModalGo.transform, false);
            RectTransform cardRt = cardGo.GetComponent<RectTransform>();
            cardRt.anchorMin = new Vector2(0.5f, 0.5f);
            cardRt.anchorMax = new Vector2(0.5f, 0.5f);
            cardRt.pivot = new Vector2(0.5f, 0.5f);
            cardRt.sizeDelta = new Vector2(780f, 460f);
            UIStyleKit.StyleCreamCard(cardGo.GetComponent<Image>(), goldHighlight: true);

            GameObject titleGo = new GameObject("Title", typeof(RectTransform), typeof(Text));
            titleGo.transform.SetParent(cardGo.transform, false);
            RectTransform titleRt = titleGo.GetComponent<RectTransform>();
            titleRt.anchorMin = new Vector2(0.5f, 0.78f);
            titleRt.anchorMax = new Vector2(0.5f, 0.78f);
            titleRt.pivot = new Vector2(0.5f, 0.5f);
            titleRt.sizeDelta = new Vector2(680f, 70f);
            exitTitleText = titleGo.GetComponent<Text>();

            GameObject descGo = new GameObject("Description", typeof(RectTransform), typeof(Text));
            descGo.transform.SetParent(cardGo.transform, false);
            RectTransform descRt = descGo.GetComponent<RectTransform>();
            descRt.anchorMin = new Vector2(0.5f, 0.52f);
            descRt.anchorMax = new Vector2(0.5f, 0.52f);
            descRt.pivot = new Vector2(0.5f, 0.5f);
            descRt.sizeDelta = new Vector2(680f, 110f);
            exitDescText = descGo.GetComponent<Text>();

            Button stayBtn = CreateExitModalButton(
                cardGo.transform,
                "StayBtn",
                new Vector2(0.295f, 0.21f),
                new Vector2(300f, 92f),
                UIStyleKit.AccentMint,
                out exitStayText);
            stayBtn.onClick.AddListener(() =>
            {
                AudioManager.Instance?.PlayClick();
                Haptics.Light();
                HideExitConfirmModal();
            });

            Button quitBtn = CreateExitModalButton(
                cardGo.transform,
                "QuitBtn",
                new Vector2(0.705f, 0.21f),
                new Vector2(300f, 92f),
                UIStyleKit.AccentCoral,
                out exitQuitText);
            quitBtn.onClick.AddListener(OnConfirmExitClicked);

            RefreshExitConfirmModalLocalizedUI();
            exitConfirmModalGo.SetActive(false);
        }

        private static Button CreateExitModalButton(Transform parent, string name, Vector2 anchor, Vector2 size, Color bgColor, out Text labelText)
        {
            GameObject btnGo = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button), typeof(ButtonPressFeedback));
            btnGo.transform.SetParent(parent, false);
            RectTransform rt = btnGo.GetComponent<RectTransform>();
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = size;

            Button btn = btnGo.GetComponent<Button>();
            UIStyleKit.StyleButton(btn, bgColor);

            GameObject lblGo = new GameObject("Label", typeof(RectTransform), typeof(Text));
            lblGo.transform.SetParent(btnGo.transform, false);
            RectTransform lblRt = lblGo.GetComponent<RectTransform>();
            lblRt.anchorMin = Vector2.zero;
            lblRt.anchorMax = Vector2.one;
            lblRt.offsetMin = new Vector2(14f, 4f);
            lblRt.offsetMax = new Vector2(-14f, -4f);
            labelText = lblGo.GetComponent<Text>();
            return btn;
        }

        private void RefreshExitConfirmModalLocalizedUI()
        {
            if (exitConfirmModalGo == null) return;

            if (exitTitleText != null)
            {
                exitTitleText.text = Loc.Get("exit_title");
                UIStyleKit.StyleHeaderText(exitTitleText, 44, UIStyleKit.TextDarkBrown, TextAnchor.MiddleCenter, addShadow: false);
                ApplyBestFit(exitTitleText, 24, 44);
            }
            if (exitDescText != null)
            {
                exitDescText.text = Loc.Get("exit_desc");
                UIStyleKit.StyleBodyText(exitDescText, 25, UIStyleKit.TextMutedBrown, TextAnchor.MiddleCenter, FontStyle.Bold);
                ApplyBestFit(exitDescText, 16, 25);
            }
            if (exitStayText != null)
            {
                exitStayText.text = Loc.Get("exit_stay");
                UIStyleKit.StyleButtonText(exitStayText, 28, UIStyleKit.TextOnDark, useDisplayFont: true, addOutline: true);
                ApplyBestFit(exitStayText, 16, 28);
            }
            if (exitQuitText != null)
            {
                exitQuitText.text = Loc.Get("exit_quit");
                UIStyleKit.StyleButtonText(exitQuitText, 28, UIStyleKit.TextOnDark, useDisplayFont: false, addOutline: true);
                ApplyBestFit(exitQuitText, 16, 28);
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

        private void OnDestroy()
        {
            Loc.OnLanguageChanged -= HandleLanguageChanged;
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnGameStateChanged -= HandleGameStateChanged;
                GameManager.Instance.OnScoreChanged -= HandleScoreChanged;
                GameManager.Instance.OnHighScoreChanged -= HandleHighScoreChanged;
                GameManager.Instance.OnCoinsChanged -= HandleCoinsChanged;
            }
        }

        private void HandleGameStateChanged(GameState newState)
        {
            if (newState != GameState.MainMenu)
            {
                HideExitConfirmModal();
            }

            int currentScore = GameManager.Instance != null ? GameManager.Instance.CurrentScore : 0;
            int highScore = GameManager.Instance != null ? GameManager.Instance.HighScore : 0;

            switch (newState)
            {
                case GameState.MainMenu:
                    if (mainMenuUI != null) mainMenuUI.Show(highScore);
                    if (gameplayHUDUI != null) gameplayHUDUI.Hide();
                    if (gameOverUI != null) gameOverUI.Hide();
                    if (pauseUI != null) pauseUI.Hide();
                    if (shopUI != null) shopUI.Hide();
                    if (missionUI != null) missionUI.Hide();
                    if (rankingUI != null) rankingUI.Hide();
                    if (reviveUI != null) reviveUI.Hide();
                    EnsureDailyRewardUI();
                    DailyRewardUI.Instance?.CheckAndPromptIfAvailable();
                    break;

                case GameState.Playing:
                    if (mainMenuUI != null) mainMenuUI.Hide();
                    if (gameplayHUDUI != null) gameplayHUDUI.Show(currentScore, highScore);
                    if (gameOverUI != null) gameOverUI.Hide();
                    if (pauseUI != null) pauseUI.Hide();
                    if (shopUI != null) shopUI.Hide();
                    if (missionUI != null) missionUI.Hide();
                    if (rankingUI != null) rankingUI.Hide();
                    if (reviveUI != null) reviveUI.Hide();
                    break;

                case GameState.Revive:
                    if (mainMenuUI != null) mainMenuUI.Hide();
                    if (gameplayHUDUI != null) gameplayHUDUI.Hide();
                    if (gameOverUI != null) gameOverUI.Hide();
                    if (pauseUI != null) pauseUI.Hide();
                    if (shopUI != null) shopUI.Hide();
                    if (missionUI != null) missionUI.Hide();
                    if (rankingUI != null) rankingUI.Hide();
                    if (reviveUI == null) EnsureReviveUI();
                    if (reviveUI != null)
                    {
                        reviveUI.Show();
                    }
                    else
                    {
                        Debug.LogWarning("[UIManager] ReviveUI missing in scene during Revive state -> Falling back to GameOver.");
                        if (GameManager.Instance != null)
                        {
                            GameManager.Instance.ConfirmGameOver();
                        }
                    }
                    break;

                case GameState.GameOver:
                    if (mainMenuUI != null) mainMenuUI.Hide();
                    if (gameplayHUDUI != null) gameplayHUDUI.Hide();
                    if (gameOverUI != null) gameOverUI.Show(currentScore, highScore);
                    if (pauseUI != null) pauseUI.Hide();
                    if (shopUI != null) shopUI.Hide();
                    if (missionUI != null) missionUI.Hide();
                    if (rankingUI != null) rankingUI.Hide();
                    if (reviveUI != null) reviveUI.Hide();
                    break;

                case GameState.Paused:
                    if (pauseUI != null)
                    {
                        pauseUI.Show();
                        AnimatePanelOpen(pauseUI);
                    }
                    break;
            }

            VirtualJoystickUI.Instance?.RefreshVisibility();
        }

        public void ShowSettings()
        {
            EnsureSettingsUI();
            SettingsUI.Instance?.Show();
        }

        public void HideSettings()
        {
            SettingsUI.Instance?.Hide();
        }

        public void ShowShop()
        {
            if (mainMenuUI != null) mainMenuUI.Hide();
            if (missionUI != null) missionUI.Hide();
            if (rankingUI != null) rankingUI.Hide();
            if (shopUI != null)
            {
                shopUI.Show();
                AnimatePanelOpen(shopUI);
            }
        }

        public void ShowShopCategory(CosmeticCategory category)
        {
            ShowShop();
            if (shopUI != null)
            {
                shopUI.SwitchCategory(category);
            }
        }

        public void HideShop()
        {
            if (shopUI != null) shopUI.Hide();
            if (mainMenuUI != null) mainMenuUI.Show(GameManager.Instance != null ? GameManager.Instance.HighScore : 0);
        }

        public void ShowMissions()
        {
            if (mainMenuUI != null) mainMenuUI.Hide();
            if (shopUI != null) shopUI.Hide();
            if (rankingUI != null) rankingUI.Hide();
            if (missionUI != null)
            {
                missionUI.Show();
                AnimatePanelOpen(missionUI);
            }
        }

        public void HideMissions()
        {
            if (missionUI != null) missionUI.Hide();
            if (mainMenuUI != null) mainMenuUI.Show(GameManager.Instance != null ? GameManager.Instance.HighScore : 0);
        }

        public void ShowRanking()
        {
            if (mainMenuUI != null) mainMenuUI.Hide();
            if (shopUI != null) shopUI.Hide();
            if (missionUI != null) missionUI.Hide();
            if (rankingUI != null)
            {
                rankingUI.Show();
                AnimatePanelOpen(rankingUI);
            }
        }

        public void HideRanking()
        {
            if (rankingUI != null) rankingUI.Hide();
            if (mainMenuUI != null) mainMenuUI.Show(GameManager.Instance != null ? GameManager.Instance.HighScore : 0);
        }

        private void AnimatePanelOpen(Component panelComp)
        {
            if (panelComp == null || !gameObject.activeInHierarchy) return;
            StartCoroutine(PanelScaleInRoutine(panelComp.transform));
        }

        private System.Collections.IEnumerator PanelScaleInRoutine(Transform target)
        {
            if (target == null) yield break;
            float duration = 0.15f;
            float elapsed = 0f;
            target.localScale = new Vector3(0.92f, 0.92f, 1f);

            while (elapsed < duration && target != null)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float easeOut = 1f - Mathf.Pow(1f - t, 3f);
                float s = Mathf.Lerp(0.92f, 1.0f, easeOut);
                target.localScale = new Vector3(s, s, 1f);
                yield return null;
            }

            if (target != null)
            {
                target.localScale = Vector3.one;
            }
        }

        private void HandleScoreChanged(int newScore)
        {
            if (gameplayHUDUI != null)
            {
                gameplayHUDUI.UpdateScore(newScore);
            }
        }

        private void HandleHighScoreChanged(int newHighScore)
        {
            if (mainMenuUI != null)
            {
                mainMenuUI.UpdateHighScore(newHighScore);
            }
            if (gameplayHUDUI != null)
            {
                gameplayHUDUI.UpdateHighScore(newHighScore);
            }
            if (shopUI != null)
            {
                shopUI.RefreshUI();
            }
            if (missionUI != null)
            {
                missionUI.RefreshUI();
            }
            if (rankingUI != null)
            {
                rankingUI.RefreshUI();
            }
        }

        private void HandleCoinsChanged(int totalCoins)
        {
            if (mainMenuUI != null)
            {
                mainMenuUI.RefreshCoinPill();
            }
            if (gameplayHUDUI != null)
            {
                gameplayHUDUI.UpdateCoins(GameManager.Instance != null ? GameManager.Instance.SessionCoins : 0);
            }
            if (shopUI != null)
            {
                shopUI.RefreshUI();
            }
        }

        public void ShowToast(string message, Color? color = null)
        {
            if (gameplayHUDUI != null)
            {
                gameplayHUDUI.ShowToast(message, color);
            }
            else if (GameplayHUDUI.Instance != null)
            {
                GameplayHUDUI.Instance.ShowToast(message, color);
            }
        }

        public void SetReferences(MainMenuUI mainMenu, GameplayHUDUI hud, GameOverUI gameOver, ShopUI shop = null, MissionUI mission = null, RankingUI ranking = null, PauseUI pause = null, ReviveUI revive = null)
        {
            mainMenuUI = mainMenu;
            gameplayHUDUI = hud;
            gameOverUI = gameOver;
            shopUI = shop;
            missionUI = mission;
            rankingUI = ranking;
            pauseUI = pause;
            reviveUI = revive;
        }
    }
}
