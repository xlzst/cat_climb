using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MyProject.UI
{
    /// <summary>
    /// Universal tactile press-down scale + 3D pixel bevel depression feedback and light haptic pulse for UI buttons.
    /// Operates in unscaled time so it works seamlessly during Pause, Revive, and Modal screens.
    /// </summary>
    [DisallowMultipleComponent]
    public class ButtonPressFeedback : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        [SerializeField] private float pressedScale = 0.97f;
        [SerializeField] private float pressedYOffset = -3.0f;
        [SerializeField] private float transitionSpeed = 24f;
        [SerializeField] private bool suppressFeedback = false;

        private Button cachedButton;
        private Vector3 baseScale = Vector3.one;
        private float currentMultiplier = 1f;
        private bool isPressed = false;
        private bool isAnimating = false;

        private RectTransform[] childRects;
        private Vector2[] childBasePositions;

        public void SetSuppressed(bool suppressed)
        {
            suppressFeedback = suppressed;
            if (suppressed && (isPressed || isAnimating))
            {
                isPressed = false;
                isAnimating = false;
                currentMultiplier = 1f;
                transform.localScale = baseScale;
                ApplyChildOffset(0f);
            }
        }

        private void Awake()
        {
            cachedButton = GetComponent<Button>();
            baseScale = transform.localScale;
            if (baseScale.sqrMagnitude < 0.001f)
            {
                baseScale = Vector3.one;
            }
            CacheChildRects();
        }

        private void CacheChildRects()
        {
            int count = transform.childCount;
            childRects = new RectTransform[count];
            childBasePositions = new Vector2[count];
            for (int i = 0; i < count; i++)
            {
                RectTransform rt = transform.GetChild(i) as RectTransform;
                childRects[i] = rt;
                if (rt != null)
                {
                    childBasePositions[i] = rt.anchoredPosition;
                }
            }
        }

        private void OnDisable()
        {
            if (isPressed || isAnimating)
            {
                isPressed = false;
                isAnimating = false;
                currentMultiplier = 1f;
                transform.localScale = baseScale;
                ApplyChildOffset(0f);
            }
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (suppressFeedback) return;
            if (cachedButton != null && !cachedButton.interactable) return;

            if (!isPressed && !isAnimating)
            {
                baseScale = transform.localScale;
                CacheChildRects();
            }

            isPressed = true;
            isAnimating = true;
            Haptics.Light();
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            isPressed = false;
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            isPressed = false;
        }

        private void Update()
        {
            if (!isAnimating) return;

            float target = isPressed ? pressedScale : 1f;
            currentMultiplier = Mathf.MoveTowards(currentMultiplier, target, Time.unscaledDeltaTime * transitionSpeed);
            transform.localScale = baseScale * currentMultiplier;

            float tPress = Mathf.InverseLerp(1f, pressedScale, currentMultiplier);
            ApplyChildOffset(tPress * pressedYOffset);

            if (!isPressed && Mathf.Approximately(currentMultiplier, 1f))
            {
                currentMultiplier = 1f;
                transform.localScale = baseScale;
                ApplyChildOffset(0f);
                isAnimating = false;
            }
        }

        private void ApplyChildOffset(float yOffset)
        {
            if (childRects == null) return;
            for (int i = 0; i < childRects.Length; i++)
            {
                RectTransform rt = childRects[i];
                if (rt != null)
                {
                    rt.anchoredPosition = new Vector2(childBasePositions[i].x, childBasePositions[i].y + yOffset);
                }
            }
        }
    }

    /// <summary>
    /// Dynamically computes GridLayoutGroup cell sizes inside a ScrollRect viewport
    /// so fixed-column portrait grids scale cleanly across any mobile aspect ratio.
    /// </summary>
    [DisallowMultipleComponent]
    public class ResponsiveGridSizer : MonoBehaviour
    {
        [SerializeField] private RectTransform viewportRect;
        [SerializeField] private GridLayoutGroup grid;
        [SerializeField] private int columns = 3;
        [SerializeField] private float heightAspect = 1.18f;
        [SerializeField] private float minCellWidth = 140f;

        private float lastWidth = -1f;

        public void Configure(RectTransform viewport, GridLayoutGroup targetGrid, int colCount = 3, float aspect = 1.18f)
        {
            viewportRect = viewport;
            grid = targetGrid;
            columns = Mathf.Max(1, colCount);
            heightAspect = Mathf.Max(0.4f, aspect);
            lastWidth = -1f;
            RefreshCellSize();
        }

        private void OnEnable()
        {
            RefreshCellSize();
        }

        private void OnRectTransformDimensionsChange()
        {
            RefreshCellSize();
        }

        private void LateUpdate()
        {
            if (viewportRect != null && Mathf.Abs(viewportRect.rect.width - lastWidth) > 0.5f)
            {
                RefreshCellSize();
            }
        }

        public void RefreshCellSize()
        {
            if (grid == null)
            {
                grid = GetComponent<GridLayoutGroup>();
            }
            if (grid == null) return;

            float width = (viewportRect != null && viewportRect.rect.width > 10f)
                ? viewportRect.rect.width
                : 940f;
            lastWidth = width;

            float avail = width - grid.padding.left - grid.padding.right - grid.spacing.x * Mathf.Max(0, columns - 1);
            float cellW = Mathf.Max(minCellWidth, Mathf.Floor(avail / columns));
            float cellH = Mathf.Round(cellW * heightAspect);

            if (grid.cellSize.x != cellW || grid.cellSize.y != cellH)
            {
                grid.cellSize = new Vector2(cellW, cellH);
            }
        }
    }

    /// <summary>
    /// Central Cozy Warm Pixel-Art UI Style Kit (Stardew Valley & Cats & Soup inspired).
    /// Provides cached 9-sliced warm wood & cream frames, 3D beveled buttons, dual-font typography,
    /// procedural pixel icons, and one-call styling helpers for all UI screens.
    /// </summary>
    public static class UIStyleKit
    {
        private static Font cachedPixelFont;
        private static Font cachedReadableFont;
        private static Font cachedKoreanFont;
        private static Font cachedCjkFont;

        public const string ALWAYS_KOREAN_FONT_TAG = "LangKoLabel";
        public const string LANG_VALUE_FONT_TAG = "LangValueLabel";

        private static Sprite cachedWoodFrameSprite;
        private static Sprite cachedWoodPlankBackdropSprite;
        private static Sprite cachedWoodSignBannerSprite;
        private static Sprite cachedWoodCubbySprite;
        private static Sprite cachedWoodRecessedTraySprite;
        private static Sprite cachedCreamPillSprite;
        private static Sprite cachedWoodCoinPillSprite;
        private static Sprite cachedProgressTrackSprite;
        private static Sprite cachedCornerRibbonSprite;
        private static Sprite cachedVineCornerSprite;

        private static readonly Dictionary<string, Sprite> cachedButtonSprites = new Dictionary<string, Sprite>();
        private static readonly Dictionary<string, Sprite> cachedCreamCardSprites = new Dictionary<string, Sprite>();
        private static readonly Dictionary<string, Sprite> cachedTabSprites = new Dictionary<string, Sprite>();
        private static readonly Dictionary<string, Sprite> cachedBarFillSprites = new Dictionary<string, Sprite>();

        private static Sprite cachedPauseIcon;
        private static Sprite cachedPlayIcon;
        private static Sprite cachedGearIcon;
        private static Sprite cachedBackArrowIcon;
        private static Sprite cachedTrophyIcon;
        private static Sprite cachedScrollIcon;
        private static Sprite cachedWardrobeIcon;
        private static Sprite cachedHatIcon;
        private static Sprite cachedSparkleIcon;
        private static Sprite cachedLockIcon;
        private static Sprite cachedCheckIcon;
        private static Sprite cachedFishIcon;
        private static Sprite cachedShieldIcon;
        private static Sprite cachedSpringIcon;
        private static Sprite cachedMagnetIcon;
        private static Sprite cachedGoldenFishIcon;
        private static Sprite cachedFeverIcon;
        private static Sprite cachedUpgradeIcon;
        private static Sprite cachedShareIcon;
        private static Sprite cachedTitleLogoSprite;

        private static readonly Dictionary<string, Sprite> cachedTrailIcons = new Dictionary<string, Sprite>();

        private static Color Hex(int r, int g, int b, float a = 1f)
        {
            return new Color(r / 255f, g / 255f, b / 255f, a);
        }

        // =====================================================================
        // Unified Warm Cozy Pixel Art Palette
        // =====================================================================

        // Wood Frame & Cabinet Tones
        public static readonly Color WoodFrameBase = Hex(122, 75, 42);     // #7A4B2A
        public static readonly Color WoodHighlight = Hex(166, 109, 63);    // #A66D3F
        public static readonly Color WoodShadow = Hex(78, 46, 24);         // #4E2E18
        public static readonly Color WoodWallBg = Hex(110, 66, 36);        // #6E4224
        public static readonly Color WoodTrayInset = Hex(84, 48, 24);      // #543018
        public static readonly Color WoodCubbyBg = Hex(105, 61, 32);       // #693D20
        public static readonly Color DimOverlayWarm = new Color(0.14f, 0.08f, 0.04f, 0.78f);

        // Warm Cream Panels & Cards
        public static readonly Color CreamCardBg = Hex(255, 246, 224);     // #FFF6E0
        public static readonly Color CreamSecondaryBg = Hex(243, 226, 192);// #F3E2C0
        public static readonly Color CreamClaimedBg = Hex(232, 222, 200);  // #E8DEC8
        public static readonly Color ProgressTrackBg = Hex(229, 210, 174); // #E5D2AE

        // Pixel Outline & Typography
        public static readonly Color PixelOutline = Hex(59, 35, 20);       // #3B2314
        public static readonly Color TextDarkBrown = Hex(59, 35, 20);      // #3B2314
        public static readonly Color TextMutedBrown = Hex(110, 78, 55);    // #6E4E37
        public static readonly Color TextOnDark = Hex(255, 246, 224);      // #FFF6E0

        // Accents & Status Highlights
        public static readonly Color AccentGold = Hex(244, 180, 26);       // #F4B41A
        public static readonly Color AccentGoldDark = Hex(168, 104, 8);    // #A86808
        public static readonly Color AccentMint = Hex(84, 199, 155);       // #54C79B
        public static readonly Color AccentMintDark = Hex(40, 128, 93);    // #28805D
        public static readonly Color AccentCoral = Hex(232, 106, 88);      // #E86A58
        public static readonly Color AccentSilver = Hex(214, 220, 229);    // #D6DCE5
        public static readonly Color AccentBronze = Hex(212, 138, 84);     // #D48A54

        // Cozy Pastel Category Tabs
        public static readonly Color TabSkyBlue = Hex(125, 168, 218);      // #7DA8DA
        public static readonly Color TabHoneyGold = Hex(232, 171, 80);     // #E8AB50
        public static readonly Color TabPeriwinkle = Hex(141, 155, 217);   // #8D9BD9
        public static readonly Color TabCerulean = Hex(122, 196, 236);     // #7AC4EC
        public static readonly Color TabMintGreen = Hex(112, 198, 158);    // #70C69E

        // Legacy Palette Aliases (mapped cleanly to Warm Cozy Palette so no cold navy leaks)
        public static readonly Color PanelBgDark = WoodFrameBase;
        public static readonly Color PanelBgLight = CreamCardBg;
        public static readonly Color CardBgSlate = CreamCardBg;
        public static readonly Color CardBgSelected = CreamSecondaryBg;
        public static readonly Color InsetBgDark = CreamSecondaryBg;
        public static readonly Color SlotBgInset = CreamCardBg;

        public static readonly Color TextPrimary = TextDarkBrown;
        public static readonly Color TextSecondary = TextMutedBrown;
        public static readonly Color AccentCyan = AccentMintDark;

        public static readonly Color BtnGreen = AccentMint;
        public static readonly Color BtnOrange = WoodFrameBase;
        public static readonly Color BtnBlue = new Color(0.42f, 0.64f, 0.85f, 1f);
        public static readonly Color BtnPurple = TabPeriwinkle;
        public static readonly Color BtnRed = AccentCoral;
        public static readonly Color BtnGold = AccentGold;
        public static readonly Color BtnSlate = WoodFrameBase;
        public static readonly Color BtnDisabled = new Color(0.66f, 0.57f, 0.48f, 0.94f);

        // =====================================================================
        // Multi-Script Font System (Latin Pixel, Readable Digits, Korean, CJK)
        // =====================================================================

        /// <summary>
        /// Loads and caches the bundled NeoDunggeunmo Korean pixel font for crisp Hangul rendering.
        /// </summary>
        public static Font GetKoreanFont()
        {
            if (cachedKoreanFont != null)
            {
                return cachedKoreanFont;
            }

            cachedKoreanFont = Resources.Load<Font>("NeoDunggeunmo");
#if UNITY_EDITOR
            if (cachedKoreanFont == null)
            {
                cachedKoreanFont = UnityEditor.AssetDatabase.LoadAssetAtPath<Font>("Assets/_MyProject/Resources/NeoDunggeunmo.ttf");
            }
#endif
            if (cachedKoreanFont == null)
            {
                cachedKoreanFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf")
                    ?? Font.CreateDynamicFontFromOSFont("Arial", 24);
            }

            return cachedKoreanFont;
        }

        /// <summary>
        /// Loads and caches the bundled Cubic 11 CJK pixel font for crisp Japanese and Traditional Chinese rendering.
        /// </summary>
        public static Font GetCjkFont()
        {
            if (cachedCjkFont != null)
            {
                return cachedCjkFont;
            }

            cachedCjkFont = Resources.Load<Font>("Cubic11");
#if UNITY_EDITOR
            if (cachedCjkFont == null)
            {
                cachedCjkFont = UnityEditor.AssetDatabase.LoadAssetAtPath<Font>("Assets/_MyProject/Resources/Cubic11.ttf");
            }
#endif
            if (cachedCjkFont == null)
            {
                cachedCjkFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf")
                    ?? Font.CreateDynamicFontFromOSFont("Arial", 24);
            }

            return cachedCjkFont;
        }

        /// <summary>
        /// Loads and caches the bundled PixelifySans pixel font used for Latin languages (EN/ES/PT).
        /// </summary>
        public static Font GetEnglishDisplayFont()
        {
            if (cachedPixelFont != null)
            {
                return cachedPixelFont;
            }

            cachedPixelFont = Resources.Load<Font>("PixelifySans");
#if UNITY_EDITOR
            if (cachedPixelFont == null)
            {
                cachedPixelFont = UnityEditor.AssetDatabase.LoadAssetAtPath<Font>("Assets/_MyProject/Resources/PixelifySans.ttf");
            }
#endif
            if (cachedPixelFont == null)
            {
                cachedPixelFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf")
                    ?? Font.CreateDynamicFontFromOSFont("Arial", 24);
            }

            return cachedPixelFont;
        }

        /// <summary>
        /// Loads and caches the clean high-legibility font used for small Latin numbers and body copy.
        /// </summary>
        public static Font GetEnglishReadableFont()
        {
            if (cachedReadableFont != null)
            {
                return cachedReadableFont;
            }

            cachedReadableFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (cachedReadableFont == null)
            {
                cachedReadableFont = Font.CreateDynamicFontFromOSFont("Arial", 24);
            }
            if (cachedReadableFont == null)
            {
                cachedReadableFont = GetEnglishDisplayFont();
            }

            return cachedReadableFont;
        }

        /// <summary>
        /// Returns the appropriate display or readable font for any supported language.
        /// </summary>
        public static Font GetFontForLanguage(GameLanguage lang, bool display = true)
        {
            switch (lang)
            {
                case GameLanguage.Korean:
                    return GetKoreanFont();
                case GameLanguage.Japanese:
                case GameLanguage.TraditionalChinese:
                    return GetCjkFont();
                default:
                    return display ? GetEnglishDisplayFont() : GetEnglishReadableFont();
            }
        }

        /// <summary>
        /// Loads and caches the active display font for headers and expressive titles.
        /// Routes automatically between Latin Pixel, Korean, and CJK pixel fonts.
        /// </summary>
        public static Font GetFont()
        {
            return GetDisplayFont();
        }

        public static Font GetDisplayFont()
        {
            return GetFontForLanguage(Loc.CurrentLanguage, display: true);
        }

        /// <summary>
        /// Clean high-legibility font for small numbers (181m, 88, prices), subtitles, and card descriptions
        /// so digits like 8, 9, 0, 6 never blur together on mobile viewports.
        /// Routes automatically for Korean and CJK languages.
        /// </summary>
        public static Font GetReadableFont()
        {
            return GetFontForLanguage(Loc.CurrentLanguage, display: false);
        }

        private static bool IsNonLatinOverrideFont(Font f)
        {
            return (cachedKoreanFont != null && f == cachedKoreanFont) ||
                   (cachedCjkFont != null && f == cachedCjkFont);
        }

        // =====================================================================
        // Pre-Colored 9-Sliced Cozy Pixel Sprites (FilterMode.Point)
        // =====================================================================

        public static Sprite GetButtonSprite()
        {
            return GetColoredButtonSprite(WoodFrameBase, WoodHighlight, WoodShadow);
        }

        /// <summary>
        /// 9-sliced chunky 3D beveled pixel button sprite with crisp #3B2314 outline,
        /// top highlight, and a ~6px darker bottom bevel shadow layer.
        /// Render with Image.color = Color.white.
        /// </summary>
        public static Sprite GetColoredButtonSprite(Color faceColor, Color? highlightOverride = null, Color? bevelOverride = null)
        {
            Color hiCol = highlightOverride ?? Color.Lerp(faceColor, Color.white, 0.28f);
            Color bevCol = bevelOverride ?? Color.Lerp(faceColor, PixelOutline, 0.42f);
            hiCol.a = faceColor.a;
            bevCol.a = faceColor.a;

            Color32 fc = faceColor;
            Color32 hc = hiCol;
            Color32 bc = bevCol;
            string key = $"{fc.r}_{fc.g}_{fc.b}_{fc.a}_{hc.r}_{hc.g}_{hc.b}_{bc.r}_{bc.g}_{bc.b}";
            if (cachedButtonSprites.TryGetValue(key, out Sprite existing) && existing != null)
            {
                return existing;
            }

            const int grid = 18;
            const int scale = 4;
            int size = grid * scale;
            Texture2D tex = CreatePixelTexture(size, size);

            Color clear = new Color(0f, 0f, 0f, 0f);
            Color dropShadow = new Color(0.10f, 0.05f, 0.02f, 0.36f);
            Color sideShade = Color.Lerp(faceColor, bevCol, 0.25f);
            sideShade.a = faceColor.a;

            for (int gy = 0; gy < grid; gy++)
            {
                for (int gx = 0; gx < grid; gx++)
                {
                    Color c;
                    if (gy == 0)
                    {
                        bool inShadow = gx >= 2 && gx <= grid - 3;
                        c = inShadow ? dropShadow : clear;
                    }
                    else
                    {
                        int by = gy - 1;
                        int bh = grid - 1; // 17
                        int distX = Mathf.Min(gx, grid - 1 - gx);
                        int distY = Mathf.Min(by, bh - 1 - by);

                        if ((distX == 0 && distY <= 1) || (distY == 0 && distX <= 1))
                        {
                            c = (gy == 1 && distX == 1) ? dropShadow : clear;
                        }
                        else if (distX == 0 || distY == 0 || (distX == 1 && distY == 1))
                        {
                            c = PixelOutline;
                        }
                        else if (by <= 2)
                        {
                            // Chunky bottom 3D bevel (2 art pixels = 8 texture px)
                            c = bevCol;
                        }
                        else if (by == bh - 2)
                        {
                            c = hiCol;
                        }
                        else if (distX == 1)
                        {
                            c = sideShade;
                        }
                        else
                        {
                            c = faceColor;
                        }
                    }

                    FillBlock(tex, gx * scale, gy * scale, scale, scale, c);
                }
            }

            tex.Apply(false, false);
            Sprite sp = Sprite.Create(
                tex,
                new Rect(0, 0, size, size),
                new Vector2(0.5f, 0.5f),
                100f,
                0,
                SpriteMeshType.FullRect,
                new Vector4(4 * scale, 5 * scale, 4 * scale, 4 * scale));
            cachedButtonSprites[key] = sp;
            return sp;
        }

        public static Sprite GetWoodFramePanelSprite()
        {
            if (cachedWoodFrameSprite != null) return cachedWoodFrameSprite;

            const int grid = 18;
            const int scale = 4;
            int size = grid * scale;
            Texture2D tex = CreatePixelTexture(size, size);
            Color clear = new Color(0f, 0f, 0f, 0f);
            Color midWood = Color.Lerp(WoodFrameBase, WoodWallBg, 0.35f);

            for (int gy = 0; gy < grid; gy++)
            {
                for (int gx = 0; gx < grid; gx++)
                {
                    int distX = Mathf.Min(gx, grid - 1 - gx);
                    int distY = Mathf.Min(gy, grid - 1 - gy);

                    Color c;
                    if ((distX == 0 && distY <= 1) || (distY == 0 && distX <= 1))
                    {
                        c = clear;
                    }
                    else if (distX == 0 || distY == 0 || (distX == 1 && distY == 1))
                    {
                        c = PixelOutline;
                    }
                    else if (gy == 1)
                    {
                        c = WoodShadow;
                    }
                    else if (gy == grid - 2 || distX == 1)
                    {
                        c = WoodHighlight;
                    }
                    else
                    {
                        c = ((gx + gy * 2) % 7 == 0) ? midWood : WoodFrameBase;
                    }

                    FillBlock(tex, gx * scale, gy * scale, scale, scale, c);
                }
            }

            tex.Apply(false, false);
            cachedWoodFrameSprite = Sprite.Create(
                tex,
                new Rect(0, 0, size, size),
                new Vector2(0.5f, 0.5f),
                100f,
                0,
                SpriteMeshType.FullRect,
                new Vector4(4 * scale, 4 * scale, 4 * scale, 4 * scale));
            return cachedWoodFrameSprite;
        }

        public static Sprite GetWoodPlankBackdropSprite()
        {
            if (cachedWoodPlankBackdropSprite != null) return cachedWoodPlankBackdropSprite;

            const int grid = 24;
            const int scale = 4;
            int size = grid * scale;
            Texture2D tex = CreatePixelTexture(size, size);
            Color plankLight = Hex(128, 79, 45);
            Color plankMid = WoodWallBg;
            Color plankSeam = Hex(82, 46, 24);

            for (int gy = 0; gy < grid; gy++)
            {
                for (int gx = 0; gx < grid; gx++)
                {
                    int distX = Mathf.Min(gx, grid - 1 - gx);
                    int distY = Mathf.Min(gy, grid - 1 - gy);

                    Color c;
                    if (distX == 0 || distY == 0)
                    {
                        c = PixelOutline;
                    }
                    else if (distX == 1 || gy == grid - 2)
                    {
                        c = WoodHighlight;
                    }
                    else if (gy == 1 || distX == 2)
                    {
                        c = WoodShadow;
                    }
                    else if (distX == 3 || distY == 2)
                    {
                        c = PixelOutline;
                    }
                    else
                    {
                        // Subtle vertical wood plank grain
                        int plankMod = (gx - 4) % 5;
                        if (plankMod == 0) c = plankSeam;
                        else if (plankMod == 1) c = plankLight;
                        else c = plankMid;
                    }

                    FillBlock(tex, gx * scale, gy * scale, scale, scale, c);
                }
            }

            tex.Apply(false, false);
            cachedWoodPlankBackdropSprite = Sprite.Create(
                tex,
                new Rect(0, 0, size, size),
                new Vector2(0.5f, 0.5f),
                100f,
                0,
                SpriteMeshType.FullRect,
                new Vector4(5 * scale, 5 * scale, 5 * scale, 5 * scale));
            return cachedWoodPlankBackdropSprite;
        }

        public static Sprite GetWoodSignBannerSprite()
        {
            if (cachedWoodSignBannerSprite != null) return cachedWoodSignBannerSprite;

            const int gridW = 24;
            const int gridH = 16;
            const int scale = 4;
            Texture2D tex = CreatePixelTexture(gridW * scale, gridH * scale);
            Color clear = new Color(0f, 0f, 0f, 0f);
            Color nailCol = Hex(214, 178, 128);

            for (int gy = 0; gy < gridH; gy++)
            {
                for (int gx = 0; gx < gridW; gx++)
                {
                    int distX = Mathf.Min(gx, gridW - 1 - gx);
                    int distY = Mathf.Min(gy, gridH - 1 - gy);

                    Color c;
                    if ((distX == 0 && distY <= 1) || (distY == 0 && distX <= 1))
                    {
                        c = clear;
                    }
                    else if (distX == 0 || distY == 0 || (distX == 1 && distY == 1))
                    {
                        c = PixelOutline;
                    }
                    else if (gy <= 2)
                    {
                        c = WoodShadow;
                    }
                    else if (gy == gridH - 2)
                    {
                        c = WoodHighlight;
                    }
                    else if ((gx == 2 || gx == gridW - 3) && (gy == 4 || gy == gridH - 4))
                    {
                        c = nailCol;
                    }
                    else if (gy == 7 && gx > 3 && gx < gridW - 4 && gx % 4 != 0)
                    {
                        c = Color.Lerp(WoodFrameBase, WoodWallBg, 0.45f);
                    }
                    else
                    {
                        c = WoodFrameBase;
                    }

                    FillBlock(tex, gx * scale, gy * scale, scale, scale, c);
                }
            }

            tex.Apply(false, false);
            cachedWoodSignBannerSprite = Sprite.Create(
                tex,
                new Rect(0, 0, gridW * scale, gridH * scale),
                new Vector2(0.5f, 0.5f),
                100f,
                0,
                SpriteMeshType.FullRect,
                new Vector4(5 * scale, 4 * scale, 5 * scale, 4 * scale));
            return cachedWoodSignBannerSprite;
        }

        public static Sprite GetGoldCreamCardSprite()
        {
            return GetCreamCardSprite(AccentGold, CreamCardBg, cornerAccents: true);
        }

        public static Sprite GetSelectedCreamCardSprite()
        {
            return GetCreamCardSprite(AccentCoral, CreamCardBg, cornerAccents: true);
        }

        public static Sprite GetClaimedCreamCardSprite()
        {
            return GetCreamCardSprite(null, CreamClaimedBg, cornerAccents: false);
        }

        public static Sprite GetCreamCardSprite(Color? borderAccent = null, Color? fillOverride = null, bool cornerAccents = true)
        {
            Color fill = fillOverride ?? CreamCardBg;
            bool hasAccent = borderAccent.HasValue;
            Color accent = borderAccent ?? CreamSecondaryBg;
            Color32 fc = fill;
            Color32 ac = accent;
            string key = $"{fc.r}_{fc.g}_{fc.b}_{(hasAccent ? 1 : 0)}_{ac.r}_{ac.g}_{ac.b}_{(cornerAccents ? 1 : 0)}";

            if (cachedCreamCardSprites.TryGetValue(key, out Sprite existing) && existing != null)
            {
                return existing;
            }

            const int grid = 18;
            const int scale = 4;
            int size = grid * scale;
            Texture2D tex = CreatePixelTexture(size, size);

            Color clear = new Color(0f, 0f, 0f, 0f);
            Color topHi = Color.Lerp(fill, Color.white, 0.55f);
            Color bottomShade = Color.Lerp(fill, CreamSecondaryBg, 0.85f);
            Color accentHi = hasAccent ? Color.Lerp(accent, Color.white, 0.35f) : topHi;
            Color accentDark = hasAccent ? Color.Lerp(accent, PixelOutline, 0.25f) : bottomShade;
            Color cornerStar = Hex(244, 180, 26);

            for (int gy = 0; gy < grid; gy++)
            {
                for (int gx = 0; gx < grid; gx++)
                {
                    int distX = Mathf.Min(gx, grid - 1 - gx);
                    int distY = Mathf.Min(gy, grid - 1 - gy);

                    Color c;
                    if ((distX == 0 && distY <= 1) || (distY == 0 && distX <= 1))
                    {
                        c = clear;
                    }
                    else if (distX == 0 || distY == 0 || (distX == 1 && distY == 1))
                    {
                        c = PixelOutline;
                    }
                    else if (hasAccent && (distX == 1 || distY == 1))
                    {
                        c = (gy == grid - 2) ? accentHi : (gy == 1 ? accentDark : accent);
                    }
                    else if (hasAccent && (distX == 2 && distY == 2))
                    {
                        c = accentDark;
                    }
                    else if (gy == (hasAccent ? 2 : 1))
                    {
                        c = bottomShade;
                    }
                    else if (gy == (hasAccent ? grid - 3 : grid - 2) || distX == (hasAccent ? 2 : 1))
                    {
                        c = topHi;
                    }
                    else
                    {
                        c = fill;
                    }

                    // Subtle cozy corner pixel notch highlight
                    if (cornerAccents && !hasAccent && ((gx == 2 && gy == grid - 3) || (gx == grid - 3 && gy == grid - 3) || (gx == 2 && gy == 2)))
                    {
                        c = cornerStar;
                    }

                    FillBlock(tex, gx * scale, gy * scale, scale, scale, c);
                }
            }

            tex.Apply(false, false);
            Sprite sp = Sprite.Create(
                tex,
                new Rect(0, 0, size, size),
                new Vector2(0.5f, 0.5f),
                100f,
                0,
                SpriteMeshType.FullRect,
                new Vector4(4 * scale, 4 * scale, 4 * scale, 4 * scale));
            cachedCreamCardSprites[key] = sp;
            return sp;
        }

        public static Sprite GetCreamPillSprite()
        {
            if (cachedCreamPillSprite != null) return cachedCreamPillSprite;

            const int grid = 14;
            const int scale = 4;
            int size = grid * scale;
            Texture2D tex = CreatePixelTexture(size, size);
            Color clear = new Color(0f, 0f, 0f, 0f);
            Color dropShadow = new Color(0.10f, 0.05f, 0.02f, 0.28f);
            Color topHi = Color.white;

            for (int gy = 0; gy < grid; gy++)
            {
                for (int gx = 0; gx < grid; gx++)
                {
                    if (gy == 0)
                    {
                        FillBlock(tex, gx * scale, gy * scale, scale, scale, (gx >= 2 && gx <= grid - 3) ? dropShadow : clear);
                        continue;
                    }

                    int by = gy - 1;
                    int bh = grid - 1;
                    int distX = Mathf.Min(gx, grid - 1 - gx);
                    int distY = Mathf.Min(by, bh - 1 - by);

                    Color c;
                    if ((distX == 0 && distY <= 1) || (distY == 0 && distX <= 1))
                    {
                        c = clear;
                    }
                    else if (distX == 0 || distY == 0 || (distX == 1 && distY == 1))
                    {
                        c = PixelOutline;
                    }
                    else if (by == 1)
                    {
                        c = CreamSecondaryBg;
                    }
                    else if (by == bh - 2)
                    {
                        c = topHi;
                    }
                    else
                    {
                        c = CreamCardBg;
                    }

                    FillBlock(tex, gx * scale, gy * scale, scale, scale, c);
                }
            }

            tex.Apply(false, false);
            cachedCreamPillSprite = Sprite.Create(
                tex,
                new Rect(0, 0, size, size),
                new Vector2(0.5f, 0.5f),
                100f,
                0,
                SpriteMeshType.FullRect,
                new Vector4(4 * scale, 4 * scale, 4 * scale, 4 * scale));
            return cachedCreamPillSprite;
        }

        public static Sprite GetWoodCoinPillSprite()
        {
            if (cachedWoodCoinPillSprite != null) return cachedWoodCoinPillSprite;
            cachedWoodCoinPillSprite = GetColoredButtonSprite(
                Hex(217, 154, 56),
                Hex(244, 199, 104),
                Hex(138, 86, 24));
            return cachedWoodCoinPillSprite;
        }

        public static Sprite GetWoodCubbySprite()
        {
            if (cachedWoodCubbySprite != null) return cachedWoodCubbySprite;

            const int grid = 16;
            const int scale = 4;
            int size = grid * scale;
            Texture2D tex = CreatePixelTexture(size, size);
            Color innerShadow = Hex(60, 32, 16);
            Color bottomLip = WoodHighlight;

            for (int gy = 0; gy < grid; gy++)
            {
                for (int gx = 0; gx < grid; gx++)
                {
                    int distX = Mathf.Min(gx, grid - 1 - gx);
                    int distY = Mathf.Min(gy, grid - 1 - gy);

                    Color c;
                    if (distX == 0 || distY == 0)
                    {
                        c = PixelOutline;
                    }
                    else if (distX == 1 || gy == grid - 2)
                    {
                        c = WoodFrameBase;
                    }
                    else if (gy == 1)
                    {
                        c = bottomLip;
                    }
                    else if (gy == grid - 3 || gx == 2)
                    {
                        c = innerShadow;
                    }
                    else
                    {
                        c = WoodCubbyBg;
                    }

                    FillBlock(tex, gx * scale, gy * scale, scale, scale, c);
                }
            }

            tex.Apply(false, false);
            cachedWoodCubbySprite = Sprite.Create(
                tex,
                new Rect(0, 0, size, size),
                new Vector2(0.5f, 0.5f),
                100f,
                0,
                SpriteMeshType.FullRect,
                new Vector4(4 * scale, 4 * scale, 4 * scale, 4 * scale));
            return cachedWoodCubbySprite;
        }

        public static Sprite GetWoodRecessedTraySprite()
        {
            if (cachedWoodRecessedTraySprite != null) return cachedWoodRecessedTraySprite;

            const int grid = 14;
            const int scale = 4;
            int size = grid * scale;
            Texture2D tex = CreatePixelTexture(size, size);

            for (int gy = 0; gy < grid; gy++)
            {
                for (int gx = 0; gx < grid; gx++)
                {
                    int distX = Mathf.Min(gx, grid - 1 - gx);
                    int distY = Mathf.Min(gy, grid - 1 - gy);

                    Color c;
                    if (distX == 0 || distY == 0)
                    {
                        c = PixelOutline;
                    }
                    else if (gy == grid - 2 || distX == 1)
                    {
                        c = WoodShadow;
                    }
                    else if (gy == 1)
                    {
                        c = WoodWallBg;
                    }
                    else
                    {
                        c = WoodTrayInset;
                    }

                    FillBlock(tex, gx * scale, gy * scale, scale, scale, c);
                }
            }

            tex.Apply(false, false);
            cachedWoodRecessedTraySprite = Sprite.Create(
                tex,
                new Rect(0, 0, size, size),
                new Vector2(0.5f, 0.5f),
                100f,
                0,
                SpriteMeshType.FullRect,
                new Vector4(3 * scale, 3 * scale, 3 * scale, 3 * scale));
            return cachedWoodRecessedTraySprite;
        }

        public static Sprite GetProgressTrackSprite()
        {
            if (cachedProgressTrackSprite != null) return cachedProgressTrackSprite;

            const int grid = 10;
            const int scale = 4;
            int size = grid * scale;
            Texture2D tex = CreatePixelTexture(size, size);
            Color clear = new Color(0f, 0f, 0f, 0f);
            Color topShade = Color.Lerp(ProgressTrackBg, WoodShadow, 0.22f);

            for (int gy = 0; gy < grid; gy++)
            {
                for (int gx = 0; gx < grid; gx++)
                {
                    int distX = Mathf.Min(gx, grid - 1 - gx);
                    int distY = Mathf.Min(gy, grid - 1 - gy);

                    Color c;
                    if (distX == 0 && distY == 0)
                    {
                        c = clear;
                    }
                    else if (distX == 0 || distY == 0)
                    {
                        c = PixelOutline;
                    }
                    else if (gy == grid - 2)
                    {
                        c = topShade;
                    }
                    else
                    {
                        c = ProgressTrackBg;
                    }

                    FillBlock(tex, gx * scale, gy * scale, scale, scale, c);
                }
            }

            tex.Apply(false, false);
            cachedProgressTrackSprite = Sprite.Create(
                tex,
                new Rect(0, 0, size, size),
                new Vector2(0.5f, 0.5f),
                100f,
                0,
                SpriteMeshType.FullRect,
                new Vector4(3 * scale, 3 * scale, 3 * scale, 3 * scale));
            return cachedProgressTrackSprite;
        }

        public static Sprite GetBevelBarFillSprite(Color fillCol)
        {
            Color32 fc = fillCol;
            string key = $"{fc.r}_{fc.g}_{fc.b}_{fc.a}";
            if (cachedBarFillSprites.TryGetValue(key, out Sprite existing) && existing != null)
            {
                return existing;
            }

            const int grid = 8;
            const int scale = 4;
            int size = grid * scale;
            Texture2D tex = CreatePixelTexture(size, size);

            Color hi = Color.Lerp(fillCol, Color.white, 0.40f);
            Color dark = Color.Lerp(fillCol, PixelOutline, 0.34f);

            for (int gy = 0; gy < grid; gy++)
            {
                for (int gx = 0; gx < grid; gx++)
                {
                    Color c;
                    if (gy == grid - 1) c = hi;
                    else if (gy <= 1) c = dark;
                    else c = fillCol;
                    FillBlock(tex, gx * scale, gy * scale, scale, scale, c);
                }
            }

            tex.Apply(false, false);
            Sprite sp = Sprite.Create(
                tex,
                new Rect(0, 0, size, size),
                new Vector2(0.5f, 0.5f),
                100f,
                0,
                SpriteMeshType.FullRect,
                new Vector4(2 * scale, 2 * scale, 2 * scale, 2 * scale));
            cachedBarFillSprites[key] = sp;
            return sp;
        }

        public static Sprite GetCornerRibbonSprite()
        {
            if (cachedCornerRibbonSprite != null) return cachedCornerRibbonSprite;

            const int grid = 16;
            const int scale = 2;
            int size = grid * scale;
            Texture2D tex = CreatePixelTexture(size, size);
            Color clear = new Color(0f, 0f, 0f, 0f);
            Color hi = new Color(1f, 1f, 1f, 1f);
            Color body = new Color(0.92f, 0.92f, 0.92f, 1f);

            // Diagonal corner ribbon in top-right quadrant (rows top-to-bottom: gy=grid-1 is top)
            for (int gy = 0; gy < grid; gy++)
            {
                for (int gx = 0; gx < grid; gx++)
                {
                    int diag = gx + gy; // top-right corner has highest diag = 30
                    Color c;
                    if (diag < 15 || diag > 28)
                    {
                        c = clear;
                    }
                    else if (diag == 15 || diag == 28 || gx == grid - 1 || gy == grid - 1)
                    {
                        c = PixelOutline;
                    }
                    else if (diag >= 24)
                    {
                        c = hi;
                    }
                    else
                    {
                        c = body;
                    }
                    FillBlock(tex, gx * scale, gy * scale, scale, scale, c);
                }
            }

            tex.Apply(false, false);
            cachedCornerRibbonSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            return cachedCornerRibbonSprite;
        }

        public static Sprite GetVineCornerSprite()
        {
            if (cachedVineCornerSprite != null) return cachedVineCornerSprite;

            string[] rows =
            {
                "OOOOOO.OOOO.OOOO",
                "OGLLGGOOGGGOOGGO",
                "OGLLGGGGLLGGGGGO",
                "OGGGGOOGGGGGOOOO",
                ".OOOO..OGGGO....",
                ".OGGO..OGLGGO...",
                "OGLGGO..OOOOO...",
                "OGGGGO..OGGGO...",
                ".OOOO...OGLGGO..",
                "..OGO....OOOO...",
                ".OGGGO..........",
                ".OGLGGO.........",
                "..OOOO..........",
                "................",
                "................",
                "................"
            };

            const int grid = 16;
            const int scale = 3;
            int size = grid * scale;
            Texture2D tex = CreatePixelTexture(size, size);
            Color clear = new Color(0f, 0f, 0f, 0f);
            Color leafMid = Hex(79, 143, 68);
            Color leafLight = Hex(119, 186, 86);

            for (int r = 0; r < grid; r++)
            {
                string line = rows[r];
                int gy = grid - 1 - r;
                for (int gx = 0; gx < grid; gx++)
                {
                    char ch = gx < line.Length ? line[gx] : '.';
                    Color c = ch switch
                    {
                        'O' => PixelOutline,
                        'G' => leafMid,
                        'L' => leafLight,
                        _ => clear
                    };
                    FillBlock(tex, gx * scale, gy * scale, scale, scale, c);
                }
            }

            tex.Apply(false, false);
            cachedVineCornerSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            return cachedVineCornerSprite;
        }

        public static Sprite GetColoredTabSprite(bool active, Color tabColor)
        {
            Color32 tc = tabColor;
            string key = $"{(active ? 1 : 0)}_{tc.r}_{tc.g}_{tc.b}";
            if (cachedTabSprites.TryGetValue(key, out Sprite existing) && existing != null)
            {
                return existing;
            }

            const int grid = 14;
            const int scale = 4;
            int size = grid * scale;
            Texture2D tex = CreatePixelTexture(size, size);
            Color clear = new Color(0f, 0f, 0f, 0f);
            Color topHi = Color.Lerp(tabColor, Color.white, 0.34f);
            Color bottomShade = Color.Lerp(tabColor, PixelOutline, 0.25f);

            for (int gy = 0; gy < grid; gy++)
            {
                for (int gx = 0; gx < grid; gx++)
                {
                    int distX = Mathf.Min(gx, grid - 1 - gx);
                    bool topCornerCut = (gy == grid - 1 && distX <= 1) || (gy == grid - 2 && distX == 0);

                    Color c;
                    if (topCornerCut)
                    {
                        c = clear;
                    }
                    else if (gy == grid - 1 || distX == 0 || (gy == grid - 2 && distX == 1))
                    {
                        c = PixelOutline;
                    }
                    else if (gy == 0)
                    {
                        c = active ? tabColor : PixelOutline;
                    }
                    else if (gy == grid - 2)
                    {
                        c = topHi;
                    }
                    else if (gy == 1 && !active)
                    {
                        c = bottomShade;
                    }
                    else
                    {
                        c = tabColor;
                    }

                    FillBlock(tex, gx * scale, gy * scale, scale, scale, c);
                }
            }

            tex.Apply(false, false);
            Sprite sp = Sprite.Create(
                tex,
                new Rect(0, 0, size, size),
                new Vector2(0.5f, 0.5f),
                100f,
                0,
                SpriteMeshType.FullRect,
                new Vector4(3 * scale, 2 * scale, 3 * scale, 3 * scale));
            cachedTabSprites[key] = sp;
            return sp;
        }

        // Legacy compatibility sprite getters mapped cleanly to the warm cozy system
        public static Sprite GetPanelSprite() => GetCreamCardSprite();
        public static Sprite GetHighlightCardSprite() => GetGoldCreamCardSprite();
        public static Sprite GetInsetSlotSprite() => GetCreamPillSprite();
        public static Sprite GetTabSprite(bool active) => GetColoredTabSprite(active, active ? TabSkyBlue : WoodHighlight);
        public static Sprite GetBarFillSprite() => GetBevelBarFillSprite(AccentMint);

        // =====================================================================
        // One-Call Cozy UI Styling Helpers
        // =====================================================================

        /// <summary>
        /// Styles a full sub-screen panel with warm wood plank cabin backdrop, subtle corner leaf vines,
        /// and warm wood SafeArea bleed strips behind notches.
        /// </summary>
        public static void ApplyWoodScreenBackdrop(GameObject panel)
        {
            if (panel == null) return;

            SafeAreaFitter fitter = panel.GetComponent<SafeAreaFitter>();
            if (fitter == null)
            {
                fitter = panel.AddComponent<SafeAreaFitter>();
            }
            fitter.SetBackdropBleedEnabled(true);
            fitter.SetBleedColorOverride(WoodFrameBase);

            Image rootImg = panel.GetComponent<Image>();
            if (rootImg != null)
            {
                rootImg.sprite = null;
                rootImg.color = WoodFrameBase;
            }

            Transform wallTr = panel.transform.Find("WoodWallBackdrop");
            if (wallTr == null)
            {
                GameObject wallGo = new GameObject("WoodWallBackdrop", typeof(RectTransform), typeof(Image));
                wallGo.transform.SetParent(panel.transform, false);
                wallTr = wallGo.transform;
            }

            // Place right after SafeBleed_* strips so it sits behind all screen cards and headers
            int insertIdx = 0;
            for (int i = 0; i < panel.transform.childCount; i++)
            {
                if (panel.transform.GetChild(i).name.StartsWith("SafeBleed_"))
                {
                    insertIdx = i + 1;
                }
            }
            wallTr.SetSiblingIndex(insertIdx);

            RectTransform wallRt = wallTr.GetComponent<RectTransform>();
            wallRt.anchorMin = Vector2.zero;
            wallRt.anchorMax = Vector2.one;
            wallRt.offsetMin = Vector2.zero;
            wallRt.offsetMax = Vector2.zero;

            Image wallImg = wallTr.GetComponent<Image>();
            wallImg.sprite = GetWoodPlankBackdropSprite();
            wallImg.type = Image.Type.Sliced;
            wallImg.color = Color.white;
            wallImg.raycastTarget = false;

            // Cozy pixel vines framing top-left and top-right corners
            Image leftVine = EnsureIconChild(panel.transform, "VineTopLeft", GetVineCornerSprite(), new Vector2(0f, 1f), new Vector2(128f, 128f), Color.white);
            if (leftVine != null)
            {
                leftVine.rectTransform.pivot = new Vector2(0f, 1f);
                leftVine.rectTransform.anchoredPosition = new Vector2(4f, -4f);
                leftVine.rectTransform.localScale = Vector3.one;
                leftVine.transform.SetSiblingIndex(insertIdx + 1);
            }

            Image rightVine = EnsureIconChild(panel.transform, "VineTopRight", GetVineCornerSprite(), new Vector2(1f, 1f), new Vector2(128f, 128f), Color.white);
            if (rightVine != null)
            {
                rightVine.rectTransform.pivot = new Vector2(0f, 1f);
                rightVine.rectTransform.anchoredPosition = new Vector2(-4f, -4f);
                rightVine.rectTransform.localScale = new Vector3(-1f, 1f, 1f);
                rightVine.transform.SetSiblingIndex(insertIdx + 2);
            }
        }

        public static void StyleCreamCard(Image img, bool goldHighlight = false)
        {
            if (img == null) return;
            img.sprite = goldHighlight ? GetGoldCreamCardSprite() : GetCreamCardSprite();
            img.type = Image.Type.Sliced;
            img.color = Color.white;
        }

        public static void StyleCreamPill(Image img)
        {
            if (img == null) return;
            img.sprite = GetCreamPillSprite();
            img.type = Image.Type.Sliced;
            img.color = Color.white;
        }

        public static void StyleWoodFrame(Image img)
        {
            if (img == null) return;
            img.sprite = GetWoodFramePanelSprite();
            img.type = Image.Type.Sliced;
            img.color = Color.white;
        }

        public static void StyleWoodTray(Image img)
        {
            if (img == null) return;
            img.sprite = GetWoodRecessedTraySprite();
            img.type = Image.Type.Sliced;
            img.color = Color.white;
        }

        public static void StyleWoodCubby(Image img)
        {
            if (img == null) return;
            img.sprite = GetWoodCubbySprite();
            img.type = Image.Type.Sliced;
            img.color = Color.white;
        }

        public static void StyleWoodCoinPill(Image img)
        {
            if (img == null) return;
            img.sprite = GetWoodCoinPillSprite();
            img.type = Image.Type.Sliced;
            img.color = Color.white;
        }

        public static void StyleButton(Button btn, Color baseColor, int fontSize = 0, Color? textColor = null)
        {
            if (btn == null) return;

            Image img = btn.GetComponent<Image>();
            if (img != null)
            {
                bool isWood = ApproxColor(baseColor, WoodFrameBase);
                img.sprite = isWood
                    ? GetColoredButtonSprite(WoodFrameBase, WoodHighlight, WoodShadow)
                    : GetColoredButtonSprite(baseColor);
                img.type = Image.Type.Sliced;
                img.color = Color.white;
            }

            ColorBlock cb = btn.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(1.05f, 1.04f, 1.02f, 1f);
            cb.pressedColor = new Color(0.90f, 0.87f, 0.82f, 1f);
            cb.selectedColor = Color.white;
            cb.disabledColor = new Color(0.88f, 0.85f, 0.80f, 0.90f);
            cb.colorMultiplier = 1f;
            cb.fadeDuration = 0.06f;
            btn.colors = cb;

            if (btn.transition != Selectable.Transition.None && btn.GetComponent<ButtonPressFeedback>() == null)
            {
                btn.gameObject.AddComponent<ButtonPressFeedback>();
            }

            Text label = btn.GetComponentInChildren<Text>(true);
            if (label != null)
            {
                if (fontSize > 0 || textColor.HasValue)
                {
                    Color tc = textColor ?? label.color;
                    bool isDarkTxt = tc.r < 0.45f && tc.g < 0.35f;
                    StyleButtonText(label, fontSize, tc, useDisplayFont: false, addOutline: !isDarkTxt);
                }
                else
                {
                    bool isDarkTxt = label.color.r < 0.45f && label.color.g < 0.35f;
                    if (isDarkTxt)
                    {
                        DisableTextEffects(label);
                    }
                    else
                    {
                        StyleText(label, 0, null, addOutline: true, addShadow: true);
                    }
                }
            }
        }

        public static void StylePanel(Image img, Color panelColor, bool highlighted = false)
        {
            if (img == null) return;
            if (ApproxColor(panelColor, WoodFrameBase))
            {
                StyleWoodFrame(img);
                return;
            }
            if (ApproxColor(panelColor, CreamCardBg))
            {
                StyleCreamCard(img, highlighted);
                return;
            }
            if (ApproxColor(panelColor, CreamSecondaryBg))
            {
                img.sprite = GetCreamCardSprite(highlighted ? AccentGold : (Color?)null, CreamSecondaryBg, cornerAccents: false);
                img.type = Image.Type.Sliced;
                img.color = Color.white;
                return;
            }
            if (ApproxColor(panelColor, CreamClaimedBg))
            {
                img.sprite = GetClaimedCreamCardSprite();
                img.type = Image.Type.Sliced;
                img.color = Color.white;
                return;
            }

            // Explicit color badges (e.g. Coral, Mint, Gold) use pre-colored beveled badge sprite cleanly
            img.sprite = highlighted
                ? GetCreamCardSprite(AccentGold, panelColor, cornerAccents: false)
                : GetCreamCardSprite(null, panelColor, cornerAccents: false);
            img.type = Image.Type.Sliced;
            img.color = Color.white;
        }

        public static void StyleInsetSlot(Image img, Color slotColor)
        {
            if (img == null) return;
            if (ApproxColor(slotColor, WoodCubbyBg))
            {
                StyleWoodCubby(img);
                return;
            }
            if (ApproxColor(slotColor, WoodTrayInset))
            {
                StyleWoodTray(img);
                return;
            }
            if (ApproxColor(slotColor, CreamCardBg))
            {
                StyleCreamPill(img);
                return;
            }

            img.sprite = GetCreamCardSprite(null, slotColor, cornerAccents: false);
            img.type = Image.Type.Sliced;
            img.color = Color.white;
        }

        public static void StyleTabButton(Button tabBtn, bool isActive, Color? activeColor = null, Color? inactiveColor = null)
        {
            if (tabBtn == null) return;
            Color actCol = activeColor ?? TabSkyBlue;
            Color inactCol = inactiveColor ?? Color.Lerp(WoodHighlight, CreamSecondaryBg, 0.28f);

            Image img = tabBtn.GetComponent<Image>();
            if (img != null)
            {
                img.sprite = GetColoredTabSprite(isActive, isActive ? actCol : inactCol);
                img.type = Image.Type.Sliced;
                img.color = Color.white;
            }

            Text txt = tabBtn.GetComponentInChildren<Text>(true);
            if (txt != null)
            {
                StyleButtonText(
                    txt,
                    0,
                    isActive ? TextOnDark : TextDarkBrown,
                    useDisplayFont: false,
                    addOutline: isActive);
            }
        }

        public static void StyleHeaderText(Text txt, int fontSize, Color? color = null, TextAnchor alignment = TextAnchor.MiddleCenter, bool addShadow = true)
        {
            if (txt == null) return;
            txt.alignment = alignment;
            txt.fontStyle = FontStyle.Bold;
            txt.font = GetDisplayFont();
            txt.horizontalOverflow = HorizontalWrapMode.Overflow;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            StyleText(txt, fontSize, color ?? TextOnDark, addOutline: true, addShadow: addShadow);
        }

        public static void StyleBodyText(Text txt, int fontSize, Color? color = null, TextAnchor alignment = TextAnchor.MiddleLeft, FontStyle fontStyle = FontStyle.Bold)
        {
            if (txt == null) return;
            txt.alignment = alignment;
            txt.fontStyle = fontStyle;
            txt.font = GetReadableFont();
            if (fontSize > 0) txt.fontSize = fontSize;
            txt.color = color ?? TextDarkBrown;
            DisableTextEffects(txt);
        }

        public static void StyleNumberText(Text txt, int fontSize, Color? color = null, TextAnchor alignment = TextAnchor.MiddleCenter, bool onDarkBg = false)
        {
            if (txt == null) return;
            txt.alignment = alignment;
            txt.fontStyle = FontStyle.Bold;
            txt.font = GetReadableFont();
            txt.horizontalOverflow = HorizontalWrapMode.Overflow;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            if (fontSize > 0) txt.fontSize = fontSize;
            txt.color = color ?? TextDarkBrown;

            if (onDarkBg)
            {
                ApplyWarmOutline(txt, 1.25f);
                DisableShadowOnly(txt);
            }
            else
            {
                DisableTextEffects(txt);
            }
        }

        public static void StyleButtonText(Text txt, int fontSize, Color? color = null, bool useDisplayFont = false, bool addOutline = true)
        {
            if (txt == null) return;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.fontStyle = FontStyle.Bold;
            txt.font = useDisplayFont ? GetDisplayFont() : GetReadableFont();
            if (fontSize > 0) txt.fontSize = fontSize;
            txt.color = color ?? TextOnDark;

            if (addOutline)
            {
                ApplyWarmOutline(txt, txt.fontSize >= 32 ? 1.8f : 1.35f);
                if (txt.fontSize >= 32)
                {
                    ApplyWarmShadow(txt, -3.0f);
                }
                else
                {
                    DisableShadowOnly(txt);
                }
            }
            else
            {
                DisableTextEffects(txt);
            }
        }

        public static void StyleText(Text txt, int fontSize, Color textColor, bool addOutline, TextAnchor alignment)
        {
            if (txt == null) return;
            txt.alignment = alignment;
            txt.fontStyle = FontStyle.Bold;
            txt.horizontalOverflow = HorizontalWrapMode.Overflow;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            StyleText(txt, fontSize, (Color?)textColor, addOutline, addShadow: addOutline && fontSize >= 32);
        }

        public static void StyleText(Text txt, int fontSize = 0, Color? textColor = null, bool addOutline = true, bool addShadow = false)
        {
            if (txt == null) return;

            Font f;
            if (txt.gameObject.name == ALWAYS_KOREAN_FONT_TAG)
            {
                f = GetKoreanFont();
            }
            else if (txt.gameObject.name == LANG_VALUE_FONT_TAG)
            {
                f = GetFontForLanguage(Loc.CurrentLanguage, display: false);
            }
            else if (Loc.IsKorean)
            {
                f = GetKoreanFont();
            }
            else if (Loc.UsesCjkFont)
            {
                f = GetCjkFont();
            }
            else if (txt.font == null || IsNonLatinOverrideFont(txt.font))
            {
                f = GetDisplayFont();
            }
            else
            {
                f = txt.font;
            }
            if (f != null)
            {
                txt.font = f;
            }

            if (fontSize > 0)
            {
                txt.fontSize = fontSize;
            }

            if (textColor.HasValue)
            {
                txt.color = textColor.Value;
            }

            if (addOutline)
            {
                float stroke = (txt.fontSize >= 48) ? 2.0f : 1.4f;
                ApplyWarmOutline(txt, stroke);
            }
            else
            {
                Outline existingOutline = txt.GetComponent<Outline>();
                if (existingOutline != null) existingOutline.enabled = false;
            }

            if (addShadow)
            {
                float drop = (txt.fontSize >= 48) ? -4.0f : -2.6f;
                ApplyWarmShadow(txt, drop);
            }
            else
            {
                DisableShadowOnly(txt);
            }
        }

        private static void ApplyWarmOutline(Text txt, float stroke)
        {
            Outline outline = txt.GetComponent<Outline>();
            if (outline == null)
            {
                outline = txt.gameObject.AddComponent<Outline>();
            }
            outline.enabled = true;
            outline.effectColor = new Color(PixelOutline.r, PixelOutline.g, PixelOutline.b, 0.96f);
            outline.effectDistance = new Vector2(stroke, -stroke);
        }

        private static void ApplyWarmShadow(Text txt, float dropY)
        {
            Shadow shadow = txt.GetComponent<Shadow>();
            if (shadow == null)
            {
                shadow = txt.gameObject.AddComponent<Shadow>();
            }
            shadow.enabled = true;
            shadow.effectColor = new Color(0.18f, 0.10f, 0.05f, 0.72f);
            shadow.effectDistance = new Vector2(0f, dropY);
        }

        private static void DisableShadowOnly(Text txt)
        {
            Shadow[] shadows = txt.GetComponents<Shadow>();
            for (int i = 0; i < shadows.Length; i++)
            {
                if (!(shadows[i] is Outline))
                {
                    shadows[i].enabled = false;
                }
            }
        }

        private static void DisableTextEffects(Text txt)
        {
            Outline outline = txt.GetComponent<Outline>();
            if (outline != null) outline.enabled = false;
            DisableShadowOnly(txt);
        }

        private static bool ApproxColor(Color a, Color b)
        {
            return Mathf.Abs(a.r - b.r) < 0.03f &&
                   Mathf.Abs(a.g - b.g) < 0.03f &&
                   Mathf.Abs(a.b - b.b) < 0.03f;
        }

        /// <summary>
        /// Procedurally renders a crisp 16-bit cozy pixel-art "CAT CLIMB" logo banner with wide-open 'C' block letters,
        /// cute pixel cat ears perched on the first 'C', warm golden-to-coral gradient face, #3B2314 brown outline,
        /// 3D drop extrusion, and charming pixel vines beneath.
        /// </summary>
        public static Sprite GetMainMenuTitleLogoSprite()
        {
            if (cachedTitleLogoSprite != null) return cachedTitleLogoSprite;

            string[] glyphC = {
                ".######.",
                "########",
                "###..###",
                "###.....",
                "###.....",
                "###.....",
                "###.....",
                "###.....",
                "###..###",
                "########",
                ".######."
            };
            string[] glyphA = {
                "..####..",
                ".######.",
                "###..###",
                "###..###",
                "###..###",
                "########",
                "########",
                "###..###",
                "###..###",
                "###..###",
                "###..###"
            };
            string[] glyphT = {
                "########",
                "########",
                "...##...",
                "...##...",
                "...##...",
                "...##...",
                "...##...",
                "...##...",
                "...##...",
                "...##...",
                "...##..."
            };
            string[] glyphL = {
                "###.....",
                "###.....",
                "###.....",
                "###.....",
                "###.....",
                "###.....",
                "###.....",
                "###.....",
                "###.....",
                "########",
                "########"
            };
            string[] glyphI = {
                "########",
                "########",
                "...##...",
                "...##...",
                "...##...",
                "...##...",
                "...##...",
                "...##...",
                "...##...",
                "########",
                "########"
            };
            string[] glyphM = {
                "##....##",
                "###..###",
                "########",
                "########",
                "##.##.##",
                "##.##.##",
                "##....##",
                "##....##",
                "##....##",
                "##....##",
                "##....##"
            };
            string[] glyphB = {
                "#######.",
                "########",
                "###..###",
                "###..###",
                "#######.",
                "#######.",
                "###..###",
                "###..###",
                "###..###",
                "########",
                "#######."
            };

            string[][] wordGlyphs = { glyphC, glyphA, glyphT, null, glyphC, glyphL, glyphI, glyphM, glyphB };

            const int gridW = 92;
            const int gridH = 24;
            const int scale = 4;
            bool[,] mask = new bool[gridW, gridH];

            int cursorX = 5;
            const int baseBottomY = 6; // glyph occupies gy = 6..16 (11 rows)
            for (int g = 0; g < wordGlyphs.Length; g++)
            {
                string[] glyph = wordGlyphs[g];
                if (glyph == null)
                {
                    cursorX += 5;
                    continue;
                }

                for (int row = 0; row < 11; row++)
                {
                    int gy = baseBottomY + (10 - row);
                    string line = glyph[row];
                    for (int col = 0; col < 8; col++)
                    {
                        if (line[col] == '#')
                        {
                            mask[cursorX + col, gy] = true;
                        }
                    }
                }
                cursorX += 9;
            }

            // Cute pixel cat ears perched on top of the first 'C' (cursorX = 5..12, gy = 17..18)
            mask[6, 17] = true; mask[7, 17] = true; mask[6, 18] = true;
            mask[10, 17] = true; mask[11, 17] = true; mask[11, 18] = true;

            Texture2D tex = CreatePixelTexture(gridW * scale, gridH * scale);
            Color clear = new Color(0f, 0f, 0f, 0f);
            Color outlineCol = PixelOutline;
            Color extrusionCol = Hex(92, 51, 26);
            Color shadowCol = new Color(0.14f, 0.08f, 0.04f, 0.42f);
            Color highlightCol = Hex(255, 250, 212);
            Color topFaceCol = AccentGold;
            Color bottomFaceCol = Hex(244, 126, 56);
            Color earPinkCol = Hex(245, 148, 168);

            for (int gy = 0; gy < gridH; gy++)
            {
                for (int gx = 0; gx < gridW; gx++)
                {
                    FillBlock(tex, gx * scale, gy * scale, scale, scale, clear);
                }
            }

            // Cozy pixel vine tendrils tucked behind bottom-left and bottom-right of CAT CLIMB
            int[,] vinePts =
            {
                { 8, 4 }, { 9, 4 }, { 10, 3 }, { 11, 3 }, { 12, 4 }, { 13, 3 }, { 15, 2 }, { 16, 2 }, { 18, 4 }, { 19, 3 },
                { 66, 4 }, { 67, 3 }, { 68, 3 }, { 70, 4 }, { 71, 2 }, { 72, 2 }, { 74, 3 }, { 75, 4 }, { 77, 3 }, { 79, 4 }, { 80, 3 }
            };
            Color vineLeaf = Hex(118, 174, 72);
            Color vineDark = Hex(68, 114, 46);
            for (int i = 0; i < vinePts.GetLength(0); i++)
            {
                int vx = vinePts[i, 0];
                int vy = vinePts[i, 1];
                for (int dy = -1; dy <= 1; dy++)
                {
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        int nx = vx + dx;
                        int ny = vy + dy;
                        if (nx >= 0 && nx < gridW && ny >= 0 && ny < gridH)
                        {
                            FillBlock(tex, nx * scale, ny * scale, scale, scale, PixelOutline);
                        }
                    }
                }
            }
            for (int i = 0; i < vinePts.GetLength(0); i++)
            {
                int vx = vinePts[i, 0];
                int vy = vinePts[i, 1];
                FillBlock(tex, vx * scale, vy * scale, scale, scale, (i % 2 == 0) ? vineLeaf : vineDark);
            }

            // Pass 1: Soft drop shadow (3 art pixels below letters)
            for (int gy = 0; gy < gridH; gy++)
            {
                for (int gx = 0; gx < gridW; gx++)
                {
                    if (!mask[gx, gy]) continue;
                    if (gy - 3 >= 0)
                    {
                        FillBlock(tex, gx * scale, (gy - 3) * scale, scale, scale, shadowCol);
                    }
                }
            }

            // Pass 2: 3D Extrusion + Warm Dark Brown Outline
            for (int gy = 0; gy < gridH; gy++)
            {
                for (int gx = 0; gx < gridW; gx++)
                {
                    if (!mask[gx, gy]) continue;
                    for (int dy = -2; dy <= 1; dy++)
                    {
                        for (int dx = -1; dx <= 1; dx++)
                        {
                            int nx = gx + dx;
                            int ny = gy + dy;
                            if (nx < 0 || nx >= gridW || ny < 0 || ny >= gridH) continue;
                            Color c = (dy == -2 && dx == 0) ? extrusionCol : outlineCol;
                            FillBlock(tex, nx * scale, ny * scale, scale, scale, c);
                        }
                    }
                }
            }

            // Pass 3: Letter Face with Top Highlight & Warm Golden-to-Coral Gradient
            for (int gy = 0; gy < gridH; gy++)
            {
                for (int gx = 0; gx < gridW; gx++)
                {
                    if (!mask[gx, gy]) continue;
                    bool isTopEdge = (gy + 1 >= gridH) || !mask[gx, gy + 1];
                    Color face;
                    if (gy >= 17 && (gx == 7 || gx == 10))
                    {
                        face = earPinkCol;
                    }
                    else if (isTopEdge)
                    {
                        face = highlightCol;
                    }
                    else
                    {
                        float t = Mathf.Clamp01((gy - baseBottomY) / 10f);
                        face = Color.Lerp(bottomFaceCol, topFaceCol, t);
                    }
                    FillBlock(tex, gx * scale, gy * scale, scale, scale, face);
                }
            }

            tex.Apply(false, false);
            cachedTitleLogoSprite = Sprite.Create(
                tex,
                new Rect(0, 0, gridW * scale, gridH * scale),
                new Vector2(0.5f, 0.5f),
                100f);
            return cachedTitleLogoSprite;
        }

        public static void ApplyFontAndOutlinesInHierarchy(Transform root)
        {
            RefreshFontsInHierarchy(root);
        }

        public static void RefreshFontsInHierarchy(Transform root)
        {
            if (root == null) return;
            Text[] texts = root.GetComponentsInChildren<Text>(true);
            for (int i = 0; i < texts.Length; i++)
            {
                Text t = texts[i];
                if (t == null) continue;
                if (t.gameObject.name == ALWAYS_KOREAN_FONT_TAG)
                {
                    t.font = GetKoreanFont();
                    continue;
                }
                if (t.gameObject.name == LANG_VALUE_FONT_TAG)
                {
                    t.font = GetFontForLanguage(Loc.CurrentLanguage, display: false);
                    continue;
                }

                if (Loc.IsKorean)
                {
                    t.font = GetKoreanFont();
                }
                else if (Loc.UsesCjkFont)
                {
                    t.font = GetCjkFont();
                }
                else if (t.font == null || IsNonLatinOverrideFont(t.font))
                {
                    bool useDisplay = t.fontSize >= 42 ||
                        t.gameObject.name.Contains("Title") ||
                        t.gameObject.name.Contains("Header");
                    t.font = useDisplay ? GetDisplayFont() : GetReadableFont();
                }
            }
        }

        /// <summary>
        /// Attaches or updates a pixel icon inside a button, card, or badge.
        /// </summary>
        public static Image EnsureIconChild(Transform parent, string name, Sprite iconSprite, Vector2 anchor, Vector2 size, Color? color = null)
        {
            if (parent == null) return null;
            Transform existing = parent.Find(name);
            GameObject go;
            if (existing != null)
            {
                go = existing.gameObject;
            }
            else
            {
                go = new GameObject(name, typeof(RectTransform), typeof(Image));
                go.transform.SetParent(parent, false);
            }

            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = size;

            Image img = go.GetComponent<Image>();
            img.sprite = iconSprite;
            img.type = Image.Type.Simple;
            img.preserveAspect = true;
            img.color = color ?? Color.white;
            img.raycastTarget = false;
            return img;
        }

        /// <summary>
        /// Standardizes subscreen top headers (Wardrobe, Missions, Ranking) on a consistent 104px bar
        /// with Coral Red back button, wooden signboard plaque for the title, and right-side widget.
        /// </summary>
        public static RectTransform ConfigureSubscreenHeader(
            Transform panelRoot,
            Button backBtn,
            Text titleTxt,
            string titleStr,
            RectTransform rightWidgetRt,
            Text subTitleTxt = null)
        {
            if (panelRoot == null) return null;

            Transform headerTr = panelRoot.Find("SubscreenHeaderBar");
            if (headerTr == null)
            {
                GameObject hGo = new GameObject("SubscreenHeaderBar", typeof(RectTransform));
                hGo.transform.SetParent(panelRoot, false);
                headerTr = hGo.transform;
            }
            headerTr.SetAsLastSibling();

            RectTransform hRt = headerTr.GetComponent<RectTransform>();
            hRt.anchorMin = new Vector2(0f, 1f);
            hRt.anchorMax = new Vector2(1f, 1f);
            hRt.pivot = new Vector2(0.5f, 1f);
            hRt.anchoredPosition = new Vector2(0f, -14f);
            hRt.sizeDelta = new Vector2(0f, 104f);

            if (backBtn != null)
            {
                backBtn.transform.SetParent(headerTr, false);
                RectTransform backRt = backBtn.GetComponent<RectTransform>();
                if (backRt != null)
                {
                    backRt.anchorMin = new Vector2(0f, 0.5f);
                    backRt.anchorMax = new Vector2(0f, 0.5f);
                    backRt.pivot = new Vector2(0.5f, 0.5f);
                    backRt.anchoredPosition = new Vector2(72f, 0f);
                    backRt.sizeDelta = new Vector2(86f, 86f);
                }
                StyleButton(backBtn, AccentCoral);
                Text backLabel = backBtn.GetComponentInChildren<Text>(true);
                if (backLabel != null) backLabel.text = "";
                EnsureIconChild(
                    backBtn.transform,
                    "BackArrowIcon",
                    GetBackArrowIcon(),
                    new Vector2(0.5f, 0.54f),
                    new Vector2(40f, 40f),
                    Color.white);
            }

            // Wooden Signboard Plaque centered behind the screen title
            Transform plaqueTr = headerTr.Find("HeaderSignPlaque");
            if (plaqueTr == null)
            {
                GameObject pGo = new GameObject("HeaderSignPlaque", typeof(RectTransform), typeof(Image));
                pGo.transform.SetParent(headerTr, false);
                plaqueTr = pGo.transform;
            }
            RectTransform plaqueRt = plaqueTr.GetComponent<RectTransform>();
            plaqueRt.anchorMin = new Vector2(0.45f, 0.50f);
            plaqueRt.anchorMax = new Vector2(0.45f, 0.50f);
            plaqueRt.pivot = new Vector2(0.5f, 0.5f);
            plaqueRt.anchoredPosition = Vector2.zero;
            plaqueRt.sizeDelta = new Vector2(490f, 80f);

            Image plaqueImg = plaqueTr.GetComponent<Image>();
            plaqueImg.sprite = GetWoodSignBannerSprite();
            plaqueImg.type = Image.Type.Sliced;
            plaqueImg.color = Color.white;
            plaqueImg.raycastTarget = false;

            if (titleTxt != null)
            {
                titleTxt.transform.SetParent(headerTr, false);
                titleTxt.transform.SetAsLastSibling();
                RectTransform titleRt = titleTxt.GetComponent<RectTransform>();
                if (titleRt != null)
                {
                    titleRt.anchorMin = new Vector2(0.45f, 0.51f);
                    titleRt.anchorMax = new Vector2(0.45f, 0.51f);
                    titleRt.pivot = new Vector2(0.5f, 0.5f);
                    titleRt.anchoredPosition = Vector2.zero;
                    titleRt.sizeDelta = new Vector2(460f, 64f);
                }
                titleTxt.text = titleStr;
                StyleHeaderText(titleTxt, 36, TextOnDark, TextAnchor.MiddleCenter, addShadow: true);
                titleTxt.resizeTextForBestFit = true;
                titleTxt.resizeTextMinSize = 24;
                titleTxt.resizeTextMaxSize = 38;
            }

            if (subTitleTxt != null)
            {
                subTitleTxt.transform.SetParent(headerTr, false);
                RectTransform subRt = subTitleTxt.GetComponent<RectTransform>();
                if (subRt != null)
                {
                    subRt.anchorMin = new Vector2(0.5f, 0.5f);
                    subRt.anchorMax = new Vector2(0.5f, 0.5f);
                    subRt.pivot = new Vector2(0.5f, 0.5f);
                    subRt.anchoredPosition = new Vector2(0f, -64f);
                    subRt.sizeDelta = new Vector2(880f, 34f);
                }
            }

            if (rightWidgetRt != null)
            {
                rightWidgetRt.SetParent(headerTr, false);
                rightWidgetRt.anchorMin = new Vector2(1f, 0.5f);
                rightWidgetRt.anchorMax = new Vector2(1f, 0.5f);
                rightWidgetRt.pivot = new Vector2(1f, 0.5f);
                rightWidgetRt.anchoredPosition = new Vector2(-28f, 0f);
            }

            return hRt;
        }

        // =====================================================================
        // Procedural 16x16 Pixel-Art Icons
        // =====================================================================

        public static Sprite GetPauseIcon()
        {
            if (cachedPauseIcon != null) return cachedPauseIcon;
            string[] pattern =
            {
                "................",
                "................",
                "...OOOO..OOOO...",
                "...OWWO..OWWO...",
                "...OWWO..OWWO...",
                "...OWWO..OWWO...",
                "...OWWO..OWWO...",
                "...OWWO..OWWO...",
                "...OWWO..OWWO...",
                "...OWWO..OWWO...",
                "...OWWO..OWWO...",
                "...OWWO..OWWO...",
                "...OSSO..OSSO...",
                "...OOOO..OOOO...",
                "................",
                "................"
            };
            cachedPauseIcon = BuildIconFromAscii(pattern, TextOnDark, CreamSecondaryBg);
            return cachedPauseIcon;
        }

        public static Sprite GetPlayIcon()
        {
            if (cachedPlayIcon != null) return cachedPlayIcon;
            string[] pattern =
            {
                "................",
                "...OO...........",
                "...OWOO.........",
                "...OWWWOO.......",
                "...OWWWWWOO.....",
                "...OWWWWWWWOO...",
                "...OWWWWWWWWWO..",
                "...OWWWWWWWWWWO.",
                "...OWWWWWWWWWO..",
                "...OWWWWWWWOO...",
                "...OWWWWWOO.....",
                "...OWWWOO.......",
                "...OWOO.........",
                "...OO...........",
                "................",
                "................"
            };
            cachedPlayIcon = BuildIconFromAscii(pattern, Color.white, CreamCardBg);
            return cachedPlayIcon;
        }

        public static Sprite GetBackArrowIcon()
        {
            if (cachedBackArrowIcon != null) return cachedBackArrowIcon;
            string[] pattern =
            {
                "................",
                "........OO......",
                ".......OWWO.....",
                "......OWWWO.....",
                ".....OWWWO......",
                "....OWWWOOOOOOO.",
                "...OWWWWWWWWWWO.",
                "..OWWWWWWWWWWWO.",
                "...OWWWWWWWWWWO.",
                "....OWWWOOOOOOO.",
                ".....OWWWO......",
                "......OWWWO.....",
                ".......OWWO.....",
                "........OO......",
                "................",
                "................"
            };
            cachedBackArrowIcon = BuildIconFromAscii(pattern, Color.white, CreamCardBg);
            return cachedBackArrowIcon;
        }

        public static Sprite GetGearIcon()
        {
            if (cachedGearIcon != null) return cachedGearIcon;
            string[] pattern =
            {
                "......OOOO......",
                "......OWWO......",
                "..OO..OWWO..OO..",
                ".OWWOOOWWOOOWWO.",
                ".OWWWWWWWWWWWWO.",
                "..OWWWOOOOOWWWO.",
                "OOOWWO....OWWOOO",
                "OWWWWO....OWWWWO",
                "OWWWWO....OWWWWO",
                "OOOWWO....OWWOOO",
                "..OWWWOOOOOWWWO.",
                ".OWWWWWWWWWWWWO.",
                ".OWWOOOWWOOOWWO.",
                "..OO..OWWO..OO..",
                "......OWWO......",
                "......OOOO......"
            };
            cachedGearIcon = BuildIconFromAscii(pattern, CreamCardBg, CreamSecondaryBg);
            return cachedGearIcon;
        }

        public static Sprite GetTrophyIcon()
        {
            if (cachedTrophyIcon != null) return cachedTrophyIcon;
            string[] pattern =
            {
                "................",
                "..OOOOOOOOOOOO..",
                ".OYYYYYYYYYYYYO.",
                "OOYWWYYYYYYYYYOO",
                "O.OYWWYYYYYYYO.O",
                "O.OYYYYYYYYYYO.O",
                "OO.OYYYYYYYYO.OO",
                "...OOYYYYYYOO...",
                ".....OYYYYO.....",
                "......OYYO......",
                "......OYYO......",
                "....OOYYYYOO....",
                "...OYYYYYYYYO...",
                "...OOOOOOOOOO...",
                "................",
                "................"
            };
            cachedTrophyIcon = BuildIconFromAscii(pattern, Hex(255, 244, 180), AccentGold);
            return cachedTrophyIcon;
        }

        public static Sprite GetScrollIcon()
        {
            if (cachedScrollIcon != null) return cachedScrollIcon;
            string[] pattern =
            {
                "................",
                "..OOOOOOOOOOOO..",
                ".OYYYYYYYYYYYYO.",
                "..OWWWWWWWWWWO..",
                "..OWWOOOOOOWWO..",
                "..OWWWWWWWWWWO..",
                "..OWWOOOOOOWWO..",
                "..OWWWWWWWWWWO..",
                "..OWWOOOOOOWWO..",
                "..OWWWWWWWWWWO..",
                "..OWWOOOOOOWWO..",
                "..OWWWWWWWWWWO..",
                ".OYYYYYYYYYYYYO.",
                "..OOOOOOOOOOOO..",
                "................",
                "................"
            };
            cachedScrollIcon = BuildIconFromAscii(pattern, CreamCardBg, AccentGold);
            return cachedScrollIcon;
        }

        public static Sprite GetWardrobeIcon()
        {
            if (cachedWardrobeIcon != null) return cachedWardrobeIcon;
            string[] pattern =
            {
                "................",
                "..OOO......OOO..",
                "..OWWO....OWWO..",
                "..OWWWO..OWWWO..",
                "..OWWWWOOUDWWO..",
                "..OWWWWWWWWWWO..",
                "..OWWOOWWOOvWO..",
                "..OWWWWWWWWWWO..",
                "..OWWWWYYWWWWO..",
                "...OWWWWWWWWO...",
                "....OWWWWWWO....",
                "...OWWWWWWWWO...",
                "..OWWWWWWWWWWO..",
                "..OOOOOOOOOOOO..",
                "................",
                "................"
            };
            cachedWardrobeIcon = BuildIconFromAscii(pattern, CreamCardBg, Hex(244, 178, 96));
            return cachedWardrobeIcon;
        }

        public static Sprite GetHatIcon()
        {
            if (cachedHatIcon != null) return cachedHatIcon;
            string[] pattern =
            {
                "................",
                "................",
                "..OO...OO...OO..",
                ".OYYO.OYYO.OYYO.",
                ".OYYYOYYYYOYYYO.",
                ".OYYYYYYYYYYYYO.",
                "..OYYWYYYYYYYO..",
                "..OYYYYYYYYYYO..",
                "..OYYYYYYYYYYO..",
                "..OSSSSSSSSSSO..",
                "..OOOOOOOOOOOO..",
                "................",
                "................",
                "................",
                "................",
                "................"
            };
            cachedHatIcon = BuildIconFromAscii(pattern, Color.white, AccentGold);
            return cachedHatIcon;
        }

        public static Sprite GetSparkleIcon()
        {
            if (cachedSparkleIcon != null) return cachedSparkleIcon;
            string[] pattern =
            {
                "................",
                ".......OO.......",
                "......OWWO......",
                "......OWWO......",
                ".....OYYYYO.....",
                "....OYYYYYYO....",
                ".OOOWYYYYYYWOOO.",
                "OWWWYYYYYYYYWWWO",
                "OWWWYYYYYYYYWWWO",
                ".OOOWYYYYYYWOOO.",
                "....OYYYYYYO....",
                ".....OYYYYO.....",
                "......OWWO......",
                "......OWWO......",
                ".......OO.......",
                "................"
            };
            cachedSparkleIcon = BuildIconFromAscii(pattern, Color.white, TabCerulean);
            return cachedSparkleIcon;
        }

        public static Sprite GetLockIcon()
        {
            if (cachedLockIcon != null) return cachedLockIcon;
            string[] pattern =
            {
                "................",
                ".....OOOOOO.....",
                "....OYYYYYYO....",
                "...OYYOOOOYYO...",
                "...OYO....OYO...",
                "...OYO....OYO...",
                "..OOOOOOOOOOOO..",
                ".OYYYYYYYYYYYYO.",
                ".OYYYYYOOYYYYYO.",
                ".OYYYYYOOYYYYYO.",
                ".OYYYYYYYYYYYYO.",
                ".OSSSSSSSSSSSSO.",
                "..OOOOOOOOOOOO..",
                "................",
                "................",
                "................"
            };
            cachedLockIcon = BuildIconFromAscii(pattern, Hex(255, 224, 108), AccentGold);
            return cachedLockIcon;
        }

        public static Sprite GetCheckIcon()
        {
            if (cachedCheckIcon != null) return cachedCheckIcon;
            string[] pattern =
            {
                "................",
                "................",
                "............OO..",
                "...........OWWO.",
                "..........OWWWO.",
                ".........OWWWO..",
                "..OO....OWWWO...",
                ".OWWO..OWWWO....",
                ".OWWWOOWWWO.....",
                "..OWWWWWWO......",
                "...OWWWWO.......",
                "....OWWO........",
                ".....OO.........",
                "................",
                "................",
                "................"
            };
            cachedCheckIcon = BuildIconFromAscii(pattern, Hex(146, 238, 198), AccentMint);
            return cachedCheckIcon;
        }

        public static Sprite GetFishIcon()
        {
            if (cachedFishIcon != null) return cachedFishIcon;

            cachedFishIcon = Resources.Load<Sprite>("FishTreat");
#if UNITY_EDITOR
            if (cachedFishIcon == null)
            {
                cachedFishIcon = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_MyProject/Sprites/FishTreat.png");
            }
#endif
            if (cachedFishIcon == null)
            {
                string[] pattern =
                {
                    "................",
                    "................",
                    ".....OOOOOO.....",
                    "...OOYYYYYYOO...",
                    "..OYYYYYYYYYYOOO",
                    ".OYYOYYYYYYYYWWO",
                    ".OYYYYYYYYYYWWWO",
                    ".OYYYYYYYYYYWWWO",
                    "..OYYYYYYYYYYOOO",
                    "...OOYYYYYYOO...",
                    ".....OOOOOO.....",
                    "................",
                    "................",
                    "................",
                    "................",
                    "................"
                };
                cachedFishIcon = BuildIconFromAscii(pattern, AccentGold, Hex(240, 140, 52));
            }
            return cachedFishIcon;
        }

        public static Sprite GetShieldIcon()
        {
            if (cachedShieldIcon != null) return cachedShieldIcon;

            cachedShieldIcon = Resources.Load<Sprite>("ShieldItem");
#if UNITY_EDITOR
            if (cachedShieldIcon == null)
            {
                cachedShieldIcon = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_MyProject/Sprites/ShieldItem.png");
            }
#endif
            if (cachedShieldIcon == null)
            {
                string[] pattern =
                {
                    "................",
                    "..OOOOOOOOOOOO..",
                    ".OYYYYYYYYYYYYO.",
                    ".OYWWYYYYYYYYYO.",
                    ".OYWYYYYYYYYYYO.",
                    ".OYYYYYYYYYYYYO.",
                    ".OYYYYYYYYYYYYO.",
                    "..OYYYYYYYYYYO..",
                    "..OYYYYYYYYYYO..",
                    "...OYYYYYYYYO...",
                    "...OYYYYYYYYO...",
                    "....OYYYYYYO....",
                    ".....OYYYYO.....",
                    "......OYYO......",
                    ".......OO.......",
                    "................"
                };
                cachedShieldIcon = BuildIconFromAscii(pattern, new Color(0.82f, 1f, 1f, 1f), AccentMint);
            }
            return cachedShieldIcon;
        }

        public static Sprite GetSpringIcon()
        {
            if (cachedSpringIcon != null) return cachedSpringIcon;

            Sprite[] all = Resources.LoadAll<Sprite>("BouncePad");
            if (all != null && all.Length > 0)
            {
                cachedSpringIcon = all[0];
            }
            if (cachedSpringIcon == null)
            {
                cachedSpringIcon = Resources.Load<Sprite>("BouncePad");
            }
#if UNITY_EDITOR
            if (cachedSpringIcon == null)
            {
                cachedSpringIcon = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_MyProject/Sprites/BouncePad.png");
            }
#endif
            if (cachedSpringIcon == null)
            {
                string[] pattern =
                {
                    "................",
                    "..OOOOOOOOOOOO..",
                    ".OWWWWWWWWWWWWO.",
                    ".OYYYYYYYYYYYYO.",
                    ".OSSSSSSSSSSSSO.",
                    "..OOOOOOOOOOOO..",
                    "....OYYYYYYO....",
                    "....OOOOOOOO....",
                    "....OYYYYYYO....",
                    "....OOOOOOOO....",
                    "....OYYYYYYO....",
                    "...OSSSSSSSSO...",
                    "...OOOOOOOOOO...",
                    "................",
                    "................",
                    "................"
                };
                cachedSpringIcon = BuildIconFromAscii(pattern, Hex(255, 178, 168), AccentCoral);
            }
            return cachedSpringIcon;
        }

        public static Sprite GetMagnetIcon()
        {
            if (cachedMagnetIcon != null) return cachedMagnetIcon;

            cachedMagnetIcon = Resources.Load<Sprite>("MagnetItem");
#if UNITY_EDITOR
            if (cachedMagnetIcon == null)
            {
                cachedMagnetIcon = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_MyProject/Sprites/MagnetItem.png");
            }
#endif
            if (cachedMagnetIcon == null)
            {
                string[] pattern =
                {
                    "................",
                    "..OOOO....OOOO..",
                    ".OWWWWO..OWWWWO.",
                    ".OWWWWO..OWWWWO.",
                    ".OSSSSO..OSSSSO.",
                    ".OYYYYO..OYYYYO.",
                    ".OYYYYO..OYYYYO.",
                    ".OYYYYO..OYYYYO.",
                    ".OYYYYOOOOYYYYO.",
                    ".OYYYYYYYYYYYYO.",
                    "..OYYYYYYYYYYO..",
                    "..OSSSSSSSSSSO..",
                    "...OSSSSSSSSO...",
                    ".....OOOOOO.....",
                    "................",
                    "................"
                };
                cachedMagnetIcon = BuildIconFromAscii(pattern, AccentSilver, AccentCoral);
            }
            return cachedMagnetIcon;
        }

        public static Sprite GetGoldenFishIcon()
        {
            if (cachedGoldenFishIcon != null) return cachedGoldenFishIcon;

            cachedGoldenFishIcon = Resources.Load<Sprite>("FishTreat_Gold");
#if UNITY_EDITOR
            if (cachedGoldenFishIcon == null)
            {
                cachedGoldenFishIcon = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_MyProject/Sprites/FishTreat_Gold.png");
            }
#endif
            if (cachedGoldenFishIcon == null)
            {
                string[] pattern =
                {
                    "................",
                    ".....W..........",
                    "....W.OOOOOO....",
                    "...OOYYYYYYOO...",
                    "..OYYYYYYYYYYOOO",
                    ".OYYOYYYYYYYYWWO",
                    ".OYYYYYYYYYYWWWO",
                    ".OYYYYYYYYYYWWWO",
                    "..OYYYYYYYYYYOOO",
                    "...OOYYYYYYOO...",
                    ".....OOOOOO..W..",
                    "................",
                    "................",
                    "................",
                    "................",
                    "................"
                };
                cachedGoldenFishIcon = BuildIconFromAscii(pattern, CreamCardBg, AccentGold);
            }
            return cachedGoldenFishIcon;
        }

        public static Sprite GetFeverIcon()
        {
            if (cachedFeverIcon != null) return cachedFeverIcon;
            string[] pattern =
            {
                ".......OO.......",
                "......OWWO......",
                ".....OYYYYO.....",
                "..O..OYYYYO..O..",
                ".OWOOYYYYYYOOWO.",
                ".OYYYYWWWWYYYYO.",
                "..OYYWWWWWWYYO..",
                "OOYYWWWWWWWWYYOO",
                "OWYWWWWWWWWWWYWO",
                "OOYYWWWWWWWWYYOO",
                "..OYYWWWWWWYYO..",
                ".OYYYYWWWWYYYYO.",
                ".OSSOYYYYYYOSSO.",
                "..O..OSSSSO..O..",
                ".....OSSSSO.....",
                ".......OO......."
            };
            cachedFeverIcon = BuildIconFromAscii(pattern, CreamCardBg, AccentGold);
            return cachedFeverIcon;
        }

        public static Sprite GetUpgradeIcon()
        {
            if (cachedUpgradeIcon != null) return cachedUpgradeIcon;
            string[] pattern =
            {
                ".......OO.......",
                "......OWWO......",
                ".....OWWWWO.....",
                "....OWWWWWWO....",
                "...OWWYYYYWWO...",
                "..OOYYYYYYYYOO..",
                "....OOYYYYOO....",
                ".....OYYYYO.....",
                "...OOOWWWWOOO...",
                "..OWWWWWWWWWWO..",
                "..OYYYYYYYYYYO..",
                "...OOOYYYYOOO...",
                ".....OYYYYO.....",
                ".....OSSSSO.....",
                ".....OOOOOO.....",
                "................"
            };
            cachedUpgradeIcon = BuildIconFromAscii(pattern, CreamCardBg, AccentGold);
            return cachedUpgradeIcon;
        }

        /// <summary>
        /// Generates custom 32x32 pixel-art preview sprites for each Trail item in the Cat Wardrobe.
        /// </summary>
        public static Sprite GetTrailPreviewIcon(string trailId)
        {
            string key = string.IsNullOrEmpty(trailId) ? "none" : trailId;
            if (cachedTrailIcons.TryGetValue(key, out Sprite cached) && cached != null)
            {
                return cached;
            }

            Sprite sp;
            if (key == "sakura")
            {
                string[] pattern =
                {
                    "................",
                    ".....OO..OO.....",
                    "....OWWOOYYO....",
                    "...OWWWYYYYYO...",
                    "..OWWWYYYYYYYO..",
                    "..OWWYYYYYYYYO..",
                    "..OYYYYWYYYYYO..",
                    "...OYYYYYYYYO...",
                    "....OYYYYYYO.OO.",
                    ".....OYYYYO.OYYO",
                    "..OO..OYYO..OYYO",
                    ".OYYO..OO....OO.",
                    ".OYYO...........",
                    "..OO............",
                    "................",
                    "................"
                };
                sp = BuildIconFromAscii(pattern, new Color(1f, 0.85f, 0.92f, 1f), new Color(1f, 0.52f, 0.76f, 1f));
            }
            else if (key == "starlight")
            {
                string[] pattern =
                {
                    ".......OO.......",
                    "......OWWO......",
                    "......OYYO......",
                    ".....OYYYYO.....",
                    ".OOOOYYYYYYOOOO.",
                    "OWWWYYYYYYYYWWWO",
                    ".OYYYYWWWWYYYYO.",
                    "..OYYYYWWYYYYO..",
                    "...OYYYYYYYYO...",
                    "..OYYYYOOYYYYO..",
                    ".OYYYO....OYYYO.",
                    ".OYYO......OYYO.",
                    "..OO........OO..",
                    "................",
                    "................",
                    "................"
                };
                sp = BuildIconFromAscii(pattern, new Color(1f, 0.98f, 0.78f, 1f), AccentGold);
            }
            else if (key == "cyber")
            {
                string[] pattern =
                {
                    "........OOOOOO..",
                    ".......OWWWWWWO.",
                    "......OWWYYYYO..",
                    ".....OWWYYYYO...",
                    "....OWWYYYYO....",
                    "...OWWYYYYOOOO..",
                    "..OWWWWWWWWWWWO.",
                    "...OOOOOYYYYWWO.",
                    "......OYYYYWWO..",
                    ".....OYYYYWWO...",
                    "....OYYYYWWO....",
                    "...OYYYYWWO.....",
                    "..OYYYYOO.......",
                    "..OOOO..........",
                    "................",
                    "................"
                };
                sp = BuildIconFromAscii(pattern, new Color(0.85f, 1f, 1f, 1f), new Color(0.15f, 0.90f, 1f, 1f));
            }
            else if (key == "mint")
            {
                string[] pattern =
                {
                    "..........OOOO..",
                    ".........OWWWWO.",
                    "........OWWYYYO.",
                    ".....OOOWYYYYYO.",
                    "....OWWWYYYYYO..",
                    "...OWWWYYYYYYO..",
                    "..OWWYYYYYYYYO..",
                    "..OWYYYYWWYYO...",
                    "..OWYYYWWYYO....",
                    "...OYYYYWYYO....",
                    "....OYYYYYYO....",
                    ".....OYYYYO.....",
                    "......OYYO......",
                    ".......OO.......",
                    "................",
                    "................"
                };
                sp = BuildIconFromAscii(pattern, new Color(0.75f, 1f, 0.88f, 1f), AccentMint);
            }
            else if (key == "ember")
            {
                string[] pattern =
                {
                    ".......OO.......",
                    "......OWWO......",
                    ".....OWWWO......",
                    ".....OWWYO..OO..",
                    "....OWWYYO.OWWO.",
                    "....OWYYYYOOWYO.",
                    "...OWWWYYYYYYYO.",
                    "...OWWYYYYYYYYO.",
                    "..OWWWYYYYYYYYO.",
                    "..OWWYYYYYYYYYO.",
                    "..OWYYYYYYYYYYO.",
                    "...OYYYYYYYYYO..",
                    "....OYYYYYYYO...",
                    ".....OOOOOOO....",
                    "................",
                    "................"
                };
                sp = BuildIconFromAscii(pattern, new Color(1f, 0.95f, 0.40f, 1f), new Color(1.0f, 0.35f, 0.12f, 1f));
            }
            else if (key == "frost")
            {
                string[] pattern =
                {
                    ".......OO.......",
                    "......OWWO......",
                    ".OO...OYYO...OO.",
                    "OWWO.OYYYYO.OWWO",
                    ".OYYOOYYYYOOYYO.",
                    "..OYYYYWWYYYYO..",
                    "..OWWWWWWWWWWO..",
                    "..OYYYYWWYYYYO..",
                    ".OYYOOYYYYOOYYO.",
                    "OWWO.OYYYYO.OWWO",
                    ".OO...OYYO...OO.",
                    "......OWWO......",
                    ".......OO.......",
                    "................",
                    "................",
                    "................"
                };
                sp = BuildIconFromAscii(pattern, new Color(0.90f, 0.98f, 1f, 1f), new Color(0.40f, 0.85f, 1f, 1f));
            }
            else if (key == "void")
            {
                string[] pattern =
                {
                    ".....OOOOOO.....",
                    "...OOWWWWWWOO...",
                    "..OWWYYYYYYWWO..",
                    ".OWYYYYYYYYYYWO.",
                    ".OWYYOOOOOOYYWO.",
                    "OWYYOWWWWWWOYYWO",
                    "OWYYOWYYYYWOYYWO",
                    "OWYYOWYYWWWOYYWO",
                    "OWYYOWWWYYWOYYWO",
                    "OWYYO..OWWWOYYWO",
                    ".OWYYOOOOOOYYWO.",
                    ".OWYYYYYYYYYYWO.",
                    "..OWWYYYYYYWWO..",
                    "...OOWWWWWWOO...",
                    ".....OOOOOO.....",
                    "................"
                };
                sp = BuildIconFromAscii(pattern, new Color(0.85f, 0.65f, 1f, 1f), new Color(0.65f, 0.25f, 0.95f, 1f));
            }
            else if (key == "rainbow")
            {
                string[] pattern =
                {
                    "................",
                    ".....OOOOOO.....",
                    "...OOWWWWWWOO...",
                    "..OWWWYYYYWWWO..",
                    ".OWWYYYYYYYYWWO.",
                    ".OWYYOOOOOOYYWO.",
                    "OWYYOWWWWWWOYYWO",
                    "OWYYOWYYYYWOYYWO",
                    "OWYYOWYYWWWOYYWO",
                    ".OWYYOOOOOOYYWO.",
                    ".OWWYYYYYYYYWWO.",
                    "..OWWWYYYYWWWO..",
                    "...OOWWWWWWOO...",
                    ".....OOOOOO.....",
                    "................",
                    "................"
                };
                sp = BuildIconFromAscii(pattern, new Color(1f, 0.95f, 0.65f, 1f), new Color(1.0f, 0.40f, 0.70f, 1f));
            }
            else
            {
                string[] pattern =
                {
                    "................",
                    ".....OOOOOO.....",
                    "...OOYYYYYYOO...",
                    "..OYYOOOOOOYYO..",
                    ".OYYO....OOYYYO.",
                    ".OYO....OYYOYYO.",
                    ".OYO...OYYO.OYO.",
                    ".OYO..OYYO..OYO.",
                    ".OYO.OYYO...OYO.",
                    ".OYYOYYO....OYO.",
                    ".OYYYOO....OYYO.",
                    "..OYYOOOOOOYYO..",
                    "...OOYYYYYYOO...",
                    ".....OOOOOO.....",
                    "................",
                    "................"
                };
                sp = BuildIconFromAscii(pattern, CreamCardBg, TextMutedBrown);
            }

            cachedTrailIcons[key] = sp;
            return sp;
        }

        /// <summary>
        /// Crisp 16x16 cozy pixel icon showing an upward share arrow rising from a tray.
        /// </summary>
        public static Sprite GetShareIcon()
        {
            if (cachedShareIcon != null) return cachedShareIcon;
            string[] pattern =
            {
                ".......OO.......",
                "......OWWO......",
                ".....OWYYWO.....",
                "....OWYYYYWO....",
                "...OOOOWWOOOO...",
                "......OWYO......",
                "......OWYO......",
                "..OOOOOWYOOOOO..",
                ".OWWWOOYYOOWWWO.",
                ".OYYO.OOOO.OYYO.",
                ".OYYO......OYYO.",
                ".OYYO......OYYO.",
                ".OYYOOOOOOOOYYO.",
                ".OYYYYYYYYYYYYO.",
                "..OOOOOOOOOOOO..",
                "................"
            };
            cachedShareIcon = BuildIconFromAscii(pattern, new Color(1f, 0.98f, 0.88f, 1f), TextOnDark);
            return cachedShareIcon;
        }

        private static Sprite BuildIconFromAscii(string[] rows, Color highlightCol, Color mainCol)
        {
            const int grid = 16;
            const int scale = 2;
            int size = grid * scale;
            Texture2D tex = CreatePixelTexture(size, size);

            Color clear = new Color(0f, 0f, 0f, 0f);
            Color outline = PixelOutline;
            Color shade = new Color(mainCol.r * 0.74f, mainCol.g * 0.72f, mainCol.b * 0.72f, 1f);

            for (int rowIdx = 0; rowIdx < grid; rowIdx++)
            {
                string line = rowIdx < rows.Length ? rows[rowIdx] : "................";
                int gy = grid - 1 - rowIdx;
                for (int gx = 0; gx < grid; gx++)
                {
                    char ch = gx < line.Length ? line[gx] : '.';
                    Color c = ch switch
                    {
                        'O' => outline,
                        'W' => highlightCol,
                        'Y' => mainCol,
                        'S' => shade,
                        _ => clear
                    };
                    FillBlock(tex, gx * scale, gy * scale, scale, scale, c);
                }
            }

            tex.Apply(false, false);
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        private static Texture2D CreatePixelTexture(int width, int height)
        {
            Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
            return tex;
        }

        private static void FillBlock(Texture2D tex, int startX, int startY, int w, int h, Color col)
        {
            for (int y = startY; y < startY + h; y++)
            {
                for (int x = startX; x < startX + w; x++)
                {
                    tex.SetPixel(x, y, col);
                }
            }
        }
    }
}
