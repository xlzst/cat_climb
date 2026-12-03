using UnityEngine;
using UnityEngine.UI;

namespace MyProject.UI
{
    /// <summary>
    /// Full Settings Modal for Music (BGM ON/OFF), Sound FX (ON/OFF), Haptics (Vibration),
    /// Control Mode selector (Joystick / Drag / Tilt), Tutorial Replay, and Game Credits.
    /// Volume sliders were removed per player feedback for fast one-tap toggling.
    /// </summary>
    public class SettingsUI : MonoBehaviour
    {
        public static SettingsUI Instance { get; private set; }

        public const string PRIVACY_POLICY_URL = "https://catclimb.app/privacy";

        public bool IsOpen => settingsPanel != null && settingsPanel.activeSelf;

        [Header("UI References")]
        [SerializeField] private GameObject settingsPanel;
        [SerializeField] private RectTransform cardRect;
        [SerializeField] private Button musicToggleBtn;
        [SerializeField] private Text musicToggleText;
        [SerializeField] private Button sfxToggleBtn;
        [SerializeField] private Text sfxToggleText;
        [SerializeField] private Button hapticsToggleBtn;
        [SerializeField] private Text hapticsToggleText;
        [SerializeField] private Button replayTutorialBtn;
        [SerializeField] private Text replayTutorialText;
        [SerializeField] private Button closeBtn;

        // 3-way Control Mode buttons
        private Button ctrlJoystickBtn;
        private Text ctrlJoystickText;
        private Button ctrlDragBtn;
        private Text ctrlDragText;
        private Button ctrlTiltBtn;
        private Text ctrlTiltText;

        // 6-way Language Stepper (< LANGUAGE >) & Privacy Policy CTA
        private Button langPrevBtn;
        private Text langPrevText;
        private Button langValueBtn;
        private Text langValueText;
        private Button langNextBtn;
        private Text langNextText;
        private Button privacyPolicyBtn;
        private Text privacyPolicyText;

        private Text headerTitleText;
        private Text headerSubText;
        private Text musicRowLabel;
        private Text sfxRowLabel;
        private Text hapticsRowLabel;
        private Text languageRowLabel;
        private Text controlModeLabel;
        private Text creditsText;
        private Text closeBtnText;

        private float popAnimTimer = 0f;

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
            }
            else if (Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            EnsureUIHierarchy();
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void Update()
        {
            if (settingsPanel != null && settingsPanel.activeSelf && cardRect != null && popAnimTimer < 0.16f)
            {
                popAnimTimer += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(popAnimTimer / 0.16f);
                float easeOutBack = 1f + 1.8f * Mathf.Pow(t - 1f, 3f) + 0.8f * Mathf.Pow(t - 1f, 2f);
                float scale = Mathf.LerpUnclamped(0.88f, 1.0f, easeOutBack);
                cardRect.localScale = new Vector3(scale, scale, 1f);
            }
        }

        public void Show()
        {
            EnsureUIHierarchy();
            if (settingsPanel != null)
            {
                settingsPanel.SetActive(true);
                settingsPanel.transform.SetAsLastSibling();
            }

            if (cardRect != null)
            {
                popAnimTimer = 0f;
                cardRect.localScale = new Vector3(0.88f, 0.88f, 1f);
            }

            RefreshUI();
        }

        public void Hide()
        {
            if (settingsPanel != null)
            {
                settingsPanel.SetActive(false);
            }
        }

        public void RefreshLocalizedUI()
        {
            RefreshUI();
        }

        public void RefreshUI()
        {
            EnsureUIHierarchy();

            bool musicOn = AudioManager.Instance != null ? AudioManager.Instance.IsMusicEnabled : (PlayerPrefs.GetInt("CatClimb_MusicEnabled", 1) == 1);
            bool sfxOn = AudioManager.Instance != null ? AudioManager.Instance.IsAudioEnabled : (PlayerPrefs.GetInt("CatClimb_AudioEnabled", 1) == 1);
            bool hapticsOn = Haptics.IsEnabled;
            ControlScheme activeScheme = SaveData.GetControlScheme();
            bool tutorialDone = PlayerPrefs.GetInt(TutorialUI.TUTORIAL_PREF_KEY, 0) == 1;

            if (headerTitleText != null)
            {
                headerTitleText.text = Loc.Get("settings_title");
                UIStyleKit.StyleHeaderText(headerTitleText, 50, UIStyleKit.TextDarkBrown, TextAnchor.MiddleCenter, addShadow: false);
                ApplyBestFit(headerTitleText, 26, 50);
            }
            if (headerSubText != null)
            {
                headerSubText.text = Loc.Get("settings_subtitle");
                UIStyleKit.StyleBodyText(headerSubText, 21, UIStyleKit.TextMutedBrown, TextAnchor.MiddleCenter, FontStyle.Bold);
                ApplyBestFit(headerSubText, 14, 21);
            }
            if (musicRowLabel != null)
            {
                musicRowLabel.text = Loc.Get("settings_music");
                UIStyleKit.StyleBodyText(musicRowLabel, 26, UIStyleKit.TextDarkBrown, TextAnchor.MiddleLeft, FontStyle.Bold);
                ApplyBestFit(musicRowLabel, 17, 26);
            }
            if (sfxRowLabel != null)
            {
                sfxRowLabel.text = Loc.Get("settings_sfx");
                UIStyleKit.StyleBodyText(sfxRowLabel, 26, UIStyleKit.TextDarkBrown, TextAnchor.MiddleLeft, FontStyle.Bold);
                ApplyBestFit(sfxRowLabel, 17, 26);
            }
            if (hapticsRowLabel != null)
            {
                hapticsRowLabel.text = Loc.Get("settings_haptics");
                UIStyleKit.StyleBodyText(hapticsRowLabel, 26, UIStyleKit.TextDarkBrown, TextAnchor.MiddleLeft, FontStyle.Bold);
                ApplyBestFit(hapticsRowLabel, 17, 26);
            }
            if (languageRowLabel != null)
            {
                languageRowLabel.text = Loc.Get("settings_language");
                UIStyleKit.StyleBodyText(languageRowLabel, 26, UIStyleKit.TextDarkBrown, TextAnchor.MiddleLeft, FontStyle.Bold);
                ApplyBestFit(languageRowLabel, 17, 26);
            }
            if (controlModeLabel != null)
            {
                controlModeLabel.text = Loc.Get("settings_control_mode");
                UIStyleKit.StyleBodyText(controlModeLabel, 23, UIStyleKit.TextDarkBrown, TextAnchor.MiddleCenter, FontStyle.Bold);
                ApplyBestFit(controlModeLabel, 16, 23);
            }

            ApplyToggleStyle(musicToggleBtn, musicToggleText, musicOn);
            ApplyToggleStyle(sfxToggleBtn, sfxToggleText, sfxOn);
            ApplyToggleStyle(hapticsToggleBtn, hapticsToggleText, hapticsOn);

            ApplyLanguageStepperStyle();

            if (ctrlJoystickText != null) ctrlJoystickText.text = Loc.Get("ctrl_joystick");
            if (ctrlDragText != null) ctrlDragText.text = Loc.Get("ctrl_drag");
            if (ctrlTiltText != null) ctrlTiltText.text = Loc.Get("ctrl_tilt");

            ApplyControlModeButtonStyle(ctrlJoystickBtn, ctrlJoystickText, activeScheme == ControlScheme.VirtualJoystick);
            ApplyControlModeButtonStyle(ctrlDragBtn, ctrlDragText, activeScheme == ControlScheme.TouchDrag);
            ApplyControlModeButtonStyle(ctrlTiltBtn, ctrlTiltText, activeScheme == ControlScheme.Tilt);

            if (replayTutorialText != null)
            {
                replayTutorialText.text = tutorialDone ? Loc.Get("settings_replay_tutorial") : Loc.Get("settings_tutorial_queued");
                UIStyleKit.StyleButtonText(
                    replayTutorialText,
                    23,
                    tutorialDone ? UIStyleKit.TextDarkBrown : UIStyleKit.AccentMintDark,
                    useDisplayFont: false,
                    addOutline: false);
                ApplyBestFit(replayTutorialText, 15, 23);
            }

            if (privacyPolicyText != null)
            {
                privacyPolicyText.text = Loc.Get("settings_privacy");
                UIStyleKit.StyleButtonText(
                    privacyPolicyText,
                    23,
                    UIStyleKit.TextOnDark,
                    useDisplayFont: false,
                    addOutline: true);
                ApplyBestFit(privacyPolicyText, 15, 23);
            }

            if (creditsText != null)
            {
                creditsText.text = Loc.Get("settings_credits");
                UIStyleKit.StyleBodyText(creditsText, 19, UIStyleKit.TextMutedBrown, TextAnchor.MiddleCenter, FontStyle.Bold);
                ApplyBestFit(creditsText, 13, 19);
            }

            if (closeBtnText != null)
            {
                closeBtnText.text = Loc.Get("done");
                UIStyleKit.StyleButtonText(closeBtnText, 32, UIStyleKit.TextOnDark, useDisplayFont: true, addOutline: true);
                ApplyBestFit(closeBtnText, 20, 32);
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

        private void ApplyToggleStyle(Button btn, Text txt, bool isOn)
        {
            if (btn != null)
            {
                UIStyleKit.StyleButton(btn, isOn ? UIStyleKit.AccentMint : UIStyleKit.WoodFrameBase);
            }
            if (txt != null)
            {
                txt.text = isOn ? Loc.Get("toggle_on") : Loc.Get("toggle_off");
                UIStyleKit.StyleButtonText(
                    txt,
                    25,
                    isOn ? UIStyleKit.TextOnDark : UIStyleKit.CreamSecondaryBg,
                    useDisplayFont: false,
                    addOutline: true);
                ApplyBestFit(txt, 17, 25);
            }
        }

        private void ApplyLanguageStepperStyle()
        {
            if (langPrevBtn != null)
            {
                UIStyleKit.StyleButton(langPrevBtn, UIStyleKit.WoodFrameBase);
            }
            if (langPrevText != null)
            {
                langPrevText.text = "<";
                UIStyleKit.StyleButtonText(langPrevText, 26, UIStyleKit.TextOnDark, useDisplayFont: false, addOutline: true);
            }

            if (langNextBtn != null)
            {
                UIStyleKit.StyleButton(langNextBtn, UIStyleKit.WoodFrameBase);
            }
            if (langNextText != null)
            {
                langNextText.text = ">";
                UIStyleKit.StyleButtonText(langNextText, 26, UIStyleKit.TextOnDark, useDisplayFont: false, addOutline: true);
            }

            if (langValueBtn != null)
            {
                UIStyleKit.StyleButton(langValueBtn, UIStyleKit.AccentMint);
            }
            if (langValueText != null)
            {
                GameLanguage cur = Loc.CurrentLanguage;
                langValueText.gameObject.name = UIStyleKit.LANG_VALUE_FONT_TAG;
                langValueText.text = Loc.GetNativeLanguageName(cur);
                UIStyleKit.StyleButtonText(
                    langValueText,
                    24,
                    UIStyleKit.TextOnDark,
                    useDisplayFont: false,
                    addOutline: true);
                langValueText.font = UIStyleKit.GetFontForLanguage(cur, display: false);
                ApplyBestFit(langValueText, 16, 24);
            }
        }

        private void ApplyControlModeButtonStyle(Button btn, Text txt, bool selected)
        {
            if (btn != null)
            {
                UIStyleKit.StyleButton(btn, selected ? UIStyleKit.AccentMint : UIStyleKit.WoodFrameBase);
            }
            if (txt != null)
            {
                UIStyleKit.StyleButtonText(
                    txt,
                    23,
                    selected ? UIStyleKit.TextOnDark : UIStyleKit.CreamSecondaryBg,
                    useDisplayFont: false,
                    addOutline: true);
                ApplyBestFit(txt, 15, 23);
            }
        }

        public void CycleLanguage(int delta)
        {
            GameLanguage[] supported = Loc.SupportedLanguages;
            if (supported == null || supported.Length == 0) return;

            int idx = System.Array.IndexOf(supported, Loc.CurrentLanguage);
            if (idx < 0) idx = 0;
            int nextIdx = ((idx + delta) % supported.Length + supported.Length) % supported.Length;
            SelectLanguage(supported[nextIdx]);
        }

        public void SelectLanguage(GameLanguage language)
        {
            Loc.SetLanguage(language);
            AudioManager.Instance?.PlayClick();
            Haptics.Light();
            RefreshUI();
        }

        private void OnMusicToggleClicked()
        {
            AudioManager.Instance?.ToggleMusic();
            AudioManager.Instance?.PlayClick();
            Haptics.Light();
            RefreshUI();
        }

        private void OnSfxToggleClicked()
        {
            AudioManager.Instance?.ToggleAudio();
            AudioManager.Instance?.PlayClick();
            Haptics.Light();
            RefreshUI();
        }

        private void OnHapticsToggleClicked()
        {
            Haptics.IsEnabled = !Haptics.IsEnabled;
            AudioManager.Instance?.PlayClick();
            if (Haptics.IsEnabled) Haptics.Medium();
            RefreshUI();
        }

        private void OnControlSchemeSelected(ControlScheme scheme)
        {
            if (PlayerController.Instance != null)
            {
                PlayerController.Instance.SetControlScheme(scheme);
            }
            else
            {
                SaveData.SetControlScheme(scheme);
            }

            AudioManager.Instance?.PlayClick();
            Haptics.Light();
            RefreshUI();
        }

        private void OnReplayTutorialClicked()
        {
            PlayerPrefs.SetInt(TutorialUI.TUTORIAL_PREF_KEY, 0);
            PlayerPrefs.Save();
            AudioManager.Instance?.PlayClick();
            Haptics.Light();
            RefreshUI();
        }

        private void OnPrivacyPolicyClicked()
        {
            AudioManager.Instance?.PlayClick();
            Haptics.Light();
            Application.OpenURL(PRIVACY_POLICY_URL);
            UIManager.Instance?.ShowToast(Loc.Get("toast_privacy_opened"), UIStyleKit.AccentMint);
        }

        private void OnCloseClicked()
        {
            AudioManager.Instance?.PlayClick();
            Haptics.Light();
            Hide();
        }

        private void EnsureUIHierarchy()
        {
            if (settingsPanel != null)
            {
                if (settingsPanel.GetComponent<SafeAreaFitter>() == null)
                {
                    settingsPanel.AddComponent<SafeAreaFitter>();
                }
                return;
            }

            Font font = UIStyleKit.GetReadableFont();

            settingsPanel = new GameObject("SettingsPanel", typeof(RectTransform), typeof(Image));
            settingsPanel.transform.SetParent(transform, false);
            RectTransform overlayRect = settingsPanel.GetComponent<RectTransform>();
            overlayRect.anchorMin = Vector2.zero;
            overlayRect.anchorMax = Vector2.one;
            overlayRect.offsetMin = Vector2.zero;
            overlayRect.offsetMax = Vector2.zero;
            settingsPanel.GetComponent<Image>().color = UIStyleKit.DimOverlayWarm;
            settingsPanel.AddComponent<SafeAreaFitter>();

            GameObject cardGo = new GameObject("SettingsCard", typeof(RectTransform), typeof(Image));
            cardGo.transform.SetParent(settingsPanel.transform, false);
            cardRect = cardGo.GetComponent<RectTransform>();
            cardRect.anchorMin = new Vector2(0.5f, 0.5f);
            cardRect.anchorMax = new Vector2(0.5f, 0.5f);
            cardRect.pivot = new Vector2(0.5f, 0.5f);
            cardRect.sizeDelta = new Vector2(900f, 1210f);
            UIStyleKit.StyleCreamCard(cardGo.GetComponent<Image>(), goldHighlight: true);

            headerTitleText = CreateLabel(cardGo.transform, "HeaderTitle", Loc.Get("settings_title"), UIStyleKit.GetDisplayFont(), 50, FontStyle.Bold,
                UIStyleKit.TextDarkBrown, new Vector2(0.5f, 0.928f), new Vector2(760f, 70f));
            UIStyleKit.StyleHeaderText(headerTitleText, 50, UIStyleKit.TextDarkBrown, TextAnchor.MiddleCenter, addShadow: false);

            headerSubText = CreateLabel(cardGo.transform, "HeaderSub", Loc.Get("settings_subtitle"), font, 21, FontStyle.Bold,
                UIStyleKit.TextMutedBrown, new Vector2(0.5f, 0.878f), new Vector2(760f, 38f));

            // Row 1: BGM Music ON/OFF
            CreateSettingRowSingle(cardGo.transform, font, "RowMusic", Loc.Get("settings_music"), 0.795f,
                out musicRowLabel, out musicToggleBtn, out musicToggleText);
            musicToggleBtn.onClick.AddListener(OnMusicToggleClicked);

            // Row 2: Sound FX ON/OFF
            CreateSettingRowSingle(cardGo.transform, font, "RowSFX", Loc.Get("settings_sfx"), 0.702f,
                out sfxRowLabel, out sfxToggleBtn, out sfxToggleText);
            sfxToggleBtn.onClick.AddListener(OnSfxToggleClicked);

            // Row 3: Vibration / Haptics ON/OFF
            CreateSettingRowSingle(cardGo.transform, font, "RowHaptics", Loc.Get("settings_haptics"), 0.609f,
                out hapticsRowLabel, out hapticsToggleBtn, out hapticsToggleText);
            hapticsToggleBtn.onClick.AddListener(OnHapticsToggleClicked);

            // Row 4: 6-Language Stepper (< ENGLISH / 한국어 / 日本語 / 繁體中文 / ESPAÑOL / PORTUGUÊS >)
            CreateLanguageRow(cardGo.transform, font, 0.510f);

            // Row 5: 3-Way Control Mode Selector (JOYSTICK / DRAG / TILT)
            CreateControlModeRow(cardGo.transform, font, 0.372f);

            // Replay Tutorial (Left) + Privacy Policy (Right)
            replayTutorialBtn = CreateActionBtn(cardGo.transform, font, "ReplayTutorialBtn", Loc.Get("settings_replay_tutorial"),
                new Vector2(0.275f, 0.228f), new Vector2(385f, 80f), UIStyleKit.AccentGold, out replayTutorialText, darkText: true);
            replayTutorialBtn.onClick.AddListener(OnReplayTutorialClicked);

            privacyPolicyBtn = CreateActionBtn(cardGo.transform, font, "PrivacyPolicyBtn", Loc.Get("settings_privacy"),
                new Vector2(0.725f, 0.228f), new Vector2(385f, 80f), UIStyleKit.BtnSlate, out privacyPolicyText, darkText: false);
            privacyPolicyBtn.onClick.AddListener(OnPrivacyPolicyClicked);

            // Credits text
            creditsText = CreateLabel(cardGo.transform, "CreditsText", Loc.Get("settings_credits"), font, 19, FontStyle.Bold,
                UIStyleKit.TextMutedBrown, new Vector2(0.5f, 0.156f), new Vector2(790f, 34f));

            // Close Button (Chunky Mint DONE CTA)
            closeBtn = CreateActionBtn(cardGo.transform, UIStyleKit.GetDisplayFont(), "CloseSettingsBtn", Loc.Get("done"),
                new Vector2(0.5f, 0.075f), new Vector2(460f, 86f), UIStyleKit.AccentMint, out closeBtnText, darkText: false);
            UIStyleKit.StyleButtonText(closeBtnText, 32, UIStyleKit.TextOnDark, useDisplayFont: true, addOutline: true);
            closeBtn.onClick.AddListener(OnCloseClicked);

            settingsPanel.SetActive(false);
        }

        private void CreateLanguageRow(Transform parent, Font font, float anchorY)
        {
            GameObject rowGo = new GameObject("RowLanguage", typeof(RectTransform), typeof(Image));
            rowGo.transform.SetParent(parent, false);
            RectTransform rt = rowGo.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, anchorY);
            rt.anchorMax = new Vector2(0.5f, anchorY);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(790f, 106f);
            UIStyleKit.StyleInsetSlot(rowGo.GetComponent<Image>(), UIStyleKit.CreamSecondaryBg);

            languageRowLabel = CreateLabel(rowGo.transform, "Label", Loc.Get("settings_language"), font, 26, FontStyle.Bold,
                UIStyleKit.TextDarkBrown, new Vector2(0.21f, 0.5f), new Vector2(250f, 56f));
            languageRowLabel.alignment = TextAnchor.MiddleLeft;

            langPrevBtn = CreateActionBtn(rowGo.transform, font, "LangPrevBtn", "<",
                new Vector2(0.44f, 0.5f), new Vector2(66f, 70f), UIStyleKit.WoodFrameBase, out langPrevText, darkText: false);
            langPrevBtn.onClick.AddListener(() => CycleLanguage(-1));

            langValueBtn = CreateActionBtn(rowGo.transform, font, "LangValueBtn", Loc.GetNativeLanguageName(Loc.CurrentLanguage),
                new Vector2(0.675f, 0.5f), new Vector2(284f, 70f), UIStyleKit.AccentMint, out langValueText, darkText: false);
            langValueText.gameObject.name = UIStyleKit.LANG_VALUE_FONT_TAG;
            langValueBtn.onClick.AddListener(() => CycleLanguage(1));

            langNextBtn = CreateActionBtn(rowGo.transform, font, "LangNextBtn", ">",
                new Vector2(0.91f, 0.5f), new Vector2(66f, 70f), UIStyleKit.WoodFrameBase, out langNextText, darkText: false);
            langNextBtn.onClick.AddListener(() => CycleLanguage(1));
        }

        private void CreateControlModeRow(Transform parent, Font font, float anchorY)
        {
            GameObject rowGo = new GameObject("RowControlMode", typeof(RectTransform), typeof(Image));
            rowGo.transform.SetParent(parent, false);
            RectTransform rt = rowGo.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, anchorY);
            rt.anchorMax = new Vector2(0.5f, anchorY);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(790f, 148f);
            UIStyleKit.StyleInsetSlot(rowGo.GetComponent<Image>(), UIStyleKit.CreamSecondaryBg);

            controlModeLabel = CreateLabel(rowGo.transform, "Label", Loc.Get("settings_control_mode"), font, 23, FontStyle.Bold,
                UIStyleKit.TextDarkBrown, new Vector2(0.5f, 0.78f), new Vector2(740f, 40f));
            controlModeLabel.alignment = TextAnchor.MiddleCenter;

            ctrlJoystickBtn = CreateActionBtn(rowGo.transform, font, "CtrlJoystickBtn", Loc.Get("ctrl_joystick"),
                new Vector2(0.185f, 0.34f), new Vector2(236f, 74f), UIStyleKit.AccentMint, out ctrlJoystickText, darkText: false);
            ctrlJoystickText.fontSize = 23;
            ctrlJoystickBtn.onClick.AddListener(() => OnControlSchemeSelected(ControlScheme.VirtualJoystick));

            ctrlDragBtn = CreateActionBtn(rowGo.transform, font, "CtrlDragBtn", Loc.Get("ctrl_drag"),
                new Vector2(0.500f, 0.34f), new Vector2(236f, 74f), UIStyleKit.WoodFrameBase, out ctrlDragText, darkText: false);
            ctrlDragText.fontSize = 23;
            ctrlDragBtn.onClick.AddListener(() => OnControlSchemeSelected(ControlScheme.TouchDrag));

            ctrlTiltBtn = CreateActionBtn(rowGo.transform, font, "CtrlTiltBtn", Loc.Get("ctrl_tilt"),
                new Vector2(0.815f, 0.34f), new Vector2(236f, 74f), UIStyleKit.WoodFrameBase, out ctrlTiltText, darkText: false);
            ctrlTiltText.fontSize = 23;
            ctrlTiltBtn.onClick.AddListener(() => OnControlSchemeSelected(ControlScheme.Tilt));
        }

        private void CreateSettingRowSingle(Transform parent, Font font, string name, string title, float anchorY,
            out Text rowLabel, out Button toggleBtn, out Text toggleTxt)
        {
            GameObject rowGo = new GameObject(name, typeof(RectTransform), typeof(Image));
            rowGo.transform.SetParent(parent, false);
            RectTransform rt = rowGo.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, anchorY);
            rt.anchorMax = new Vector2(0.5f, anchorY);
            rt.sizeDelta = new Vector2(790f, 94f);
            UIStyleKit.StyleInsetSlot(rowGo.GetComponent<Image>(), UIStyleKit.CreamSecondaryBg);

            rowLabel = CreateLabel(rowGo.transform, "Label", title, font, 26, FontStyle.Bold,
                UIStyleKit.TextDarkBrown, new Vector2(0.35f, 0.5f), new Vector2(480f, 60f));
            rowLabel.alignment = TextAnchor.MiddleLeft;

            toggleBtn = CreateActionBtn(rowGo.transform, font, "ToggleBtn", Loc.Get("toggle_on"),
                new Vector2(0.82f, 0.5f), new Vector2(220f, 70f), UIStyleKit.AccentMint, out toggleTxt, darkText: false);
            toggleTxt.fontSize = 25;
        }

        private Button CreateActionBtn(Transform parent, Font font, string name, string label, Vector2 anchor, Vector2 size, Color bgColor, out Text btnText, bool darkText = false)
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

            btnText = CreateLabel(btnGo.transform, "Label", label, font, 26, FontStyle.Bold, darkText ? UIStyleKit.TextDarkBrown : UIStyleKit.TextOnDark,
                new Vector2(0.5f, 0.54f), new Vector2(Mathf.Max(20f, size.x - 16f), Mathf.Max(20f, size.y - 6f)));
            UIStyleKit.StyleButtonText(btnText, 26, darkText ? UIStyleKit.TextDarkBrown : UIStyleKit.TextOnDark, useDisplayFont: false, addOutline: !darkText);
            return btn;
        }

        private Text CreateLabel(Transform parent, string name, string content, Font font, int size, FontStyle style, Color color, Vector2 anchor, Vector2 dims)
        {
            GameObject txtGo = new GameObject(name, typeof(RectTransform), typeof(Text));
            txtGo.transform.SetParent(parent, false);
            RectTransform rt = txtGo.GetComponent<RectTransform>();
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = dims;

            Text txt = txtGo.GetComponent<Text>();
            txt.font = font;
            txt.text = content;
            UIStyleKit.StyleBodyText(txt, size, color, TextAnchor.MiddleCenter, style);
            return txt;
        }
    }
}
