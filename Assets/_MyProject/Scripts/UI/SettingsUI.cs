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

        // 2-way Language Switcher buttons & localized labels
        private Button langEnBtn;
        private Text langEnText;
        private Button langKoBtn;
        private Text langKoText;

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
            bool isKorean = Loc.IsKorean;

            if (headerTitleText != null)
            {
                headerTitleText.text = Loc.Get("settings_title");
                UIStyleKit.StyleHeaderText(headerTitleText, 50, UIStyleKit.TextDarkBrown, TextAnchor.MiddleCenter, addShadow: false);
            }
            if (headerSubText != null)
            {
                headerSubText.text = Loc.Get("settings_subtitle");
                UIStyleKit.StyleBodyText(headerSubText, 21, UIStyleKit.TextMutedBrown, TextAnchor.MiddleCenter, FontStyle.Bold);
            }
            if (musicRowLabel != null)
            {
                musicRowLabel.text = Loc.Get("settings_music");
                UIStyleKit.StyleBodyText(musicRowLabel, 26, UIStyleKit.TextDarkBrown, TextAnchor.MiddleLeft, FontStyle.Bold);
            }
            if (sfxRowLabel != null)
            {
                sfxRowLabel.text = Loc.Get("settings_sfx");
                UIStyleKit.StyleBodyText(sfxRowLabel, 26, UIStyleKit.TextDarkBrown, TextAnchor.MiddleLeft, FontStyle.Bold);
            }
            if (hapticsRowLabel != null)
            {
                hapticsRowLabel.text = Loc.Get("settings_haptics");
                UIStyleKit.StyleBodyText(hapticsRowLabel, 26, UIStyleKit.TextDarkBrown, TextAnchor.MiddleLeft, FontStyle.Bold);
            }
            if (languageRowLabel != null)
            {
                languageRowLabel.text = Loc.Get("settings_language");
                UIStyleKit.StyleBodyText(languageRowLabel, 26, UIStyleKit.TextDarkBrown, TextAnchor.MiddleLeft, FontStyle.Bold);
            }
            if (controlModeLabel != null)
            {
                controlModeLabel.text = Loc.Get("settings_control_mode");
                UIStyleKit.StyleBodyText(controlModeLabel, 23, UIStyleKit.TextDarkBrown, TextAnchor.MiddleCenter, FontStyle.Bold);
            }

            ApplyToggleStyle(musicToggleBtn, musicToggleText, musicOn);
            ApplyToggleStyle(sfxToggleBtn, sfxToggleText, sfxOn);
            ApplyToggleStyle(hapticsToggleBtn, hapticsToggleText, hapticsOn);

            if (langEnText != null) langEnText.text = Loc.Get("lang_en");
            ApplyLanguageButtonStyle(langEnBtn, langEnText, !isKorean, forceKoreanFont: false);

            if (langKoText != null) langKoText.text = Loc.Get("lang_ko");
            ApplyLanguageButtonStyle(langKoBtn, langKoText, isKorean, forceKoreanFont: true);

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
                    26,
                    tutorialDone ? UIStyleKit.TextDarkBrown : UIStyleKit.AccentMintDark,
                    useDisplayFont: false,
                    addOutline: false);
                replayTutorialText.resizeTextForBestFit = true;
                replayTutorialText.resizeTextMinSize = 18;
                replayTutorialText.resizeTextMaxSize = 26;
            }

            if (creditsText != null)
            {
                creditsText.text = Loc.Get("settings_credits");
                UIStyleKit.StyleBodyText(creditsText, 19, UIStyleKit.TextMutedBrown, TextAnchor.MiddleCenter, FontStyle.Bold);
            }

            if (closeBtnText != null)
            {
                closeBtnText.text = Loc.Get("done");
                UIStyleKit.StyleButtonText(closeBtnText, 32, UIStyleKit.TextOnDark, useDisplayFont: true, addOutline: true);
            }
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
            }
        }

        private void ApplyLanguageButtonStyle(Button btn, Text txt, bool selected, bool forceKoreanFont)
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
                if (forceKoreanFont)
                {
                    txt.font = UIStyleKit.GetKoreanFont();
                }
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
                txt.resizeTextForBestFit = true;
                txt.resizeTextMinSize = 16;
                txt.resizeTextMaxSize = 23;
            }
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

            // Row 4: Language Switcher (ENGLISH / 한국어)
            CreateLanguageRow(cardGo.transform, font, 0.510f);

            // Row 5: 3-Way Control Mode Selector (JOYSTICK / DRAG / TILT)
            CreateControlModeRow(cardGo.transform, font, 0.372f);

            // Replay Tutorial Button
            replayTutorialBtn = CreateActionBtn(cardGo.transform, font, "ReplayTutorialBtn", Loc.Get("settings_replay_tutorial"),
                new Vector2(0.5f, 0.228f), new Vector2(790f, 80f), UIStyleKit.AccentGold, out replayTutorialText, darkText: true);
            replayTutorialBtn.onClick.AddListener(OnReplayTutorialClicked);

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
                UIStyleKit.TextDarkBrown, new Vector2(0.20f, 0.5f), new Vector2(260f, 56f));
            languageRowLabel.alignment = TextAnchor.MiddleLeft;

            langEnBtn = CreateActionBtn(rowGo.transform, font, "LangEnBtn", Loc.Get("lang_en"),
                new Vector2(0.58f, 0.5f), new Vector2(210f, 72f), UIStyleKit.AccentMint, out langEnText, darkText: false);
            langEnText.fontSize = 23;
            langEnBtn.onClick.AddListener(() => SelectLanguage(GameLanguage.English));

            langKoBtn = CreateActionBtn(rowGo.transform, UIStyleKit.GetKoreanFont(), "LangKoBtn", Loc.Get("lang_ko"),
                new Vector2(0.85f, 0.5f), new Vector2(210f, 72f), UIStyleKit.WoodFrameBase, out langKoText, darkText: false);
            langKoText.gameObject.name = UIStyleKit.ALWAYS_KOREAN_FONT_TAG;
            langKoText.fontSize = 23;
            langKoText.font = UIStyleKit.GetKoreanFont();
            langKoBtn.onClick.AddListener(() => SelectLanguage(GameLanguage.Korean));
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

            btnText = CreateLabel(btnGo.transform, "Label", label, font, 26, FontStyle.Bold, darkText ? UIStyleKit.TextDarkBrown : UIStyleKit.TextOnDark, new Vector2(0.5f, 0.54f), size);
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
