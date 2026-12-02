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

        public void RefreshUI()
        {
            bool musicOn = AudioManager.Instance != null ? AudioManager.Instance.IsMusicEnabled : (PlayerPrefs.GetInt("CatClimb_MusicEnabled", 1) == 1);
            bool sfxOn = AudioManager.Instance != null ? AudioManager.Instance.IsAudioEnabled : (PlayerPrefs.GetInt("CatClimb_AudioEnabled", 1) == 1);
            bool hapticsOn = Haptics.IsEnabled;
            ControlScheme activeScheme = SaveData.GetControlScheme();
            bool tutorialDone = PlayerPrefs.GetInt(TutorialUI.TUTORIAL_PREF_KEY, 0) == 1;

            ApplyToggleStyle(musicToggleBtn, musicToggleText, musicOn);
            ApplyToggleStyle(sfxToggleBtn, sfxToggleText, sfxOn);
            ApplyToggleStyle(hapticsToggleBtn, hapticsToggleText, hapticsOn);

            ApplyControlModeButtonStyle(ctrlJoystickBtn, ctrlJoystickText, activeScheme == ControlScheme.VirtualJoystick);
            ApplyControlModeButtonStyle(ctrlDragBtn, ctrlDragText, activeScheme == ControlScheme.TouchDrag);
            ApplyControlModeButtonStyle(ctrlTiltBtn, ctrlTiltText, activeScheme == ControlScheme.Tilt);

            if (replayTutorialText != null)
            {
                replayTutorialText.text = tutorialDone ? "REPLAY TUTORIAL" : "TUTORIAL QUEUED!";
                UIStyleKit.StyleButtonText(
                    replayTutorialText,
                    26,
                    tutorialDone ? UIStyleKit.TextDarkBrown : UIStyleKit.AccentMintDark,
                    useDisplayFont: false,
                    addOutline: false);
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
                txt.text = isOn ? "ON" : "OFF";
                UIStyleKit.StyleButtonText(
                    txt,
                    25,
                    isOn ? UIStyleKit.TextOnDark : UIStyleKit.CreamSecondaryBg,
                    useDisplayFont: false,
                    addOutline: true);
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
            }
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
            cardRect.sizeDelta = new Vector2(900f, 1080f);
            UIStyleKit.StyleCreamCard(cardGo.GetComponent<Image>(), goldHighlight: true);

            Text headerTitle = CreateLabel(cardGo.transform, "HeaderTitle", "SETTINGS", UIStyleKit.GetDisplayFont(), 50, FontStyle.Bold,
                UIStyleKit.TextDarkBrown, new Vector2(0.5f, 0.915f), new Vector2(760f, 70f));
            UIStyleKit.StyleHeaderText(headerTitle, 50, UIStyleKit.TextDarkBrown, TextAnchor.MiddleCenter, addShadow: false);

            CreateLabel(cardGo.transform, "HeaderSub", "AUDIO, CONTROLS & PREFERENCES", font, 21, FontStyle.Bold,
                UIStyleKit.TextMutedBrown, new Vector2(0.5f, 0.855f), new Vector2(760f, 40f));

            // Row 1: BGM Music ON/OFF
            CreateSettingRowSingle(cardGo.transform, font, "RowMusic", "BGM MUSIC", 0.755f,
                out musicToggleBtn, out musicToggleText);
            musicToggleBtn.onClick.AddListener(OnMusicToggleClicked);

            // Row 2: Sound FX ON/OFF
            CreateSettingRowSingle(cardGo.transform, font, "RowSFX", "SOUND FX", 0.635f,
                out sfxToggleBtn, out sfxToggleText);
            sfxToggleBtn.onClick.AddListener(OnSfxToggleClicked);

            // Row 3: Vibration / Haptics ON/OFF
            CreateSettingRowSingle(cardGo.transform, font, "RowHaptics", "VIBRATION / HAPTICS", 0.515f,
                out hapticsToggleBtn, out hapticsToggleText);
            hapticsToggleBtn.onClick.AddListener(OnHapticsToggleClicked);

            // Row 4: 3-Way Control Mode Selector (JOYSTICK / DRAG / TILT)
            CreateControlModeRow(cardGo.transform, font, 0.365f);

            // Replay Tutorial Button
            replayTutorialBtn = CreateActionBtn(cardGo.transform, font, "ReplayTutorialBtn", "REPLAY TUTORIAL",
                new Vector2(0.5f, 0.215f), new Vector2(790f, 84f), UIStyleKit.AccentGold, out replayTutorialText, darkText: true);
            replayTutorialBtn.onClick.AddListener(OnReplayTutorialClicked);

            // Credits text
            CreateLabel(cardGo.transform, "CreditsText", "CAT CLIMB v1.0  •  STUDIO PAWPRINT", font, 19, FontStyle.Bold,
                UIStyleKit.TextMutedBrown, new Vector2(0.5f, 0.140f), new Vector2(790f, 36f));

            // Close Button (Chunky Mint DONE CTA)
            closeBtn = CreateActionBtn(cardGo.transform, UIStyleKit.GetDisplayFont(), "CloseSettingsBtn", "DONE",
                new Vector2(0.5f, 0.068f), new Vector2(460f, 88f), UIStyleKit.AccentMint, out Text closeTxt, darkText: false);
            UIStyleKit.StyleButtonText(closeTxt, 32, UIStyleKit.TextOnDark, useDisplayFont: true, addOutline: true);
            closeBtn.onClick.AddListener(OnCloseClicked);

            settingsPanel.SetActive(false);
        }

        private void CreateControlModeRow(Transform parent, Font font, float anchorY)
        {
            GameObject rowGo = new GameObject("RowControlMode", typeof(RectTransform), typeof(Image));
            rowGo.transform.SetParent(parent, false);
            RectTransform rt = rowGo.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, anchorY);
            rt.anchorMax = new Vector2(0.5f, anchorY);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(790f, 152f);
            UIStyleKit.StyleInsetSlot(rowGo.GetComponent<Image>(), UIStyleKit.CreamSecondaryBg);

            Text label = CreateLabel(rowGo.transform, "Label", "CONTROL MODE", font, 23, FontStyle.Bold,
                UIStyleKit.TextDarkBrown, new Vector2(0.5f, 0.78f), new Vector2(740f, 40f));
            label.alignment = TextAnchor.MiddleCenter;

            ctrlJoystickBtn = CreateActionBtn(rowGo.transform, font, "CtrlJoystickBtn", "JOYSTICK",
                new Vector2(0.185f, 0.34f), new Vector2(236f, 74f), UIStyleKit.AccentMint, out ctrlJoystickText, darkText: false);
            ctrlJoystickText.fontSize = 23;
            ctrlJoystickBtn.onClick.AddListener(() => OnControlSchemeSelected(ControlScheme.VirtualJoystick));

            ctrlDragBtn = CreateActionBtn(rowGo.transform, font, "CtrlDragBtn", "DRAG",
                new Vector2(0.500f, 0.34f), new Vector2(236f, 74f), UIStyleKit.WoodFrameBase, out ctrlDragText, darkText: false);
            ctrlDragText.fontSize = 23;
            ctrlDragBtn.onClick.AddListener(() => OnControlSchemeSelected(ControlScheme.TouchDrag));

            ctrlTiltBtn = CreateActionBtn(rowGo.transform, font, "CtrlTiltBtn", "TILT",
                new Vector2(0.815f, 0.34f), new Vector2(236f, 74f), UIStyleKit.WoodFrameBase, out ctrlTiltText, darkText: false);
            ctrlTiltText.fontSize = 23;
            ctrlTiltBtn.onClick.AddListener(() => OnControlSchemeSelected(ControlScheme.Tilt));
        }

        private void CreateSettingRowSingle(Transform parent, Font font, string name, string title, float anchorY,
            out Button toggleBtn, out Text toggleTxt)
        {
            GameObject rowGo = new GameObject(name, typeof(RectTransform), typeof(Image));
            rowGo.transform.SetParent(parent, false);
            RectTransform rt = rowGo.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, anchorY);
            rt.anchorMax = new Vector2(0.5f, anchorY);
            rt.sizeDelta = new Vector2(790f, 102f);
            UIStyleKit.StyleInsetSlot(rowGo.GetComponent<Image>(), UIStyleKit.CreamSecondaryBg);

            Text label = CreateLabel(rowGo.transform, "Label", title, font, 26, FontStyle.Bold,
                UIStyleKit.TextDarkBrown, new Vector2(0.35f, 0.5f), new Vector2(480f, 60f));
            label.alignment = TextAnchor.MiddleLeft;

            toggleBtn = CreateActionBtn(rowGo.transform, font, "ToggleBtn", "ON",
                new Vector2(0.82f, 0.5f), new Vector2(220f, 72f), UIStyleKit.AccentMint, out toggleTxt, darkText: false);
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
