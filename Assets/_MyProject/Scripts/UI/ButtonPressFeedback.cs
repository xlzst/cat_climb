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
        [SerializeField] private float pressedScale = 0.95f;
        [SerializeField] private float pressedYOffset = -3.5f;
        [SerializeField] private float transitionSpeed = 24f;

        private Button cachedButton;
        private Vector3 baseScale = Vector3.one;
        private float currentMultiplier = 1f;
        private bool isPressed = false;
        private bool isAnimating = false;

        private RectTransform[] childRects;
        private Vector2[] childBasePositions;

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
    /// Central 16-bit Pixel-Art UI Style Kit.
    /// Provides cached 9-sliced beveled button/panel/slot sprites, procedural pixel icons,
    /// bundled PixelifySans font loading, and one-call styling helpers for all UI screens.
    /// </summary>
    public static class UIStyleKit
    {
        private static Font cachedPixelFont;
        private static Sprite cachedButtonSprite;
        private static Sprite cachedPanelSprite;
        private static Sprite cachedHighlightCardSprite;
        private static Sprite cachedInsetSlotSprite;
        private static Sprite cachedTabActiveSprite;
        private static Sprite cachedTabInactiveSprite;
        private static Sprite cachedBarFillSprite;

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
        private static Sprite cachedTitleLogoSprite;

        private static readonly Dictionary<string, Sprite> cachedTrailIcons = new Dictionary<string, Sprite>();

        // Standard UI Theme Colors
        public static readonly Color PanelBgDark = new Color(0.11f, 0.13f, 0.22f, 0.98f);
        public static readonly Color PanelBgLight = new Color(0.17f, 0.21f, 0.33f, 0.98f);
        public static readonly Color CardBgSlate = new Color(0.17f, 0.21f, 0.33f, 0.98f);
        public static readonly Color CardBgSelected = new Color(0.24f, 0.32f, 0.50f, 1.0f);
        public static readonly Color InsetBgDark = new Color(0.07f, 0.09f, 0.15f, 0.95f);
        public static readonly Color SlotBgInset = new Color(0.07f, 0.09f, 0.15f, 0.95f);

        public static readonly Color TextPrimary = new Color(0.98f, 0.99f, 1.0f, 1f);
        public static readonly Color TextSecondary = new Color(0.76f, 0.82f, 0.94f, 1f);
        public static readonly Color AccentGold = new Color(1.0f, 0.86f, 0.28f, 1f);
        public static readonly Color AccentCyan = new Color(0.32f, 0.94f, 0.92f, 1f);

        public static readonly Color BtnGreen = new Color(0.20f, 0.82f, 0.48f, 1f);
        public static readonly Color BtnOrange = new Color(0.95f, 0.52f, 0.22f, 1f);
        public static readonly Color BtnBlue = new Color(0.24f, 0.62f, 0.95f, 1f);
        public static readonly Color BtnPurple = new Color(0.64f, 0.38f, 0.92f, 1f);
        public static readonly Color BtnRed = new Color(0.92f, 0.34f, 0.38f, 1f);
        public static readonly Color BtnGold = new Color(0.98f, 0.76f, 0.20f, 1f);
        public static readonly Color BtnSlate = new Color(0.28f, 0.34f, 0.48f, 1f);
        public static readonly Color BtnDisabled = new Color(0.24f, 0.27f, 0.36f, 0.92f);

        /// <summary>
        /// Loads and caches the bundled PixelifySans font from Resources, with safe Editor and OS fallbacks.
        /// </summary>
        public static Font GetFont()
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
        /// 9-sliced 3D beveled pixel button sprite (64x64 texture, 4x4 pixel blocks, PPU=100).
        /// Uses luminance shading so Image.color tints the face while preserving the dark outline,
        /// bright top highlight, and shaded 3D bottom bevel.
        /// </summary>
        public static Sprite GetButtonSprite()
        {
            if (cachedButtonSprite != null) return cachedButtonSprite;

            const int grid = 16;
            const int scale = 4;
            int size = grid * scale;
            Texture2D tex = CreatePixelTexture(size, size);

            Color clear = new Color(0f, 0f, 0f, 0f);
            Color shadow = new Color(0f, 0f, 0f, 0.40f);
            Color outline = new Color(0.10f, 0.11f, 0.16f, 1f);
            Color bevelDark = new Color(0.54f, 0.56f, 0.64f, 1f);
            Color bodyMain = new Color(0.90f, 0.91f, 0.94f, 1f);
            Color topHighlight = new Color(1.0f, 1.0f, 1.0f, 1f);

            for (int gy = 0; gy < grid; gy++)
            {
                for (int gx = 0; gx < grid; gx++)
                {
                    Color c;
                    // Row 0 is drop shadow beneath the button
                    if (gy == 0)
                    {
                        bool inShadowSpan = gx >= 2 && gx <= grid - 3;
                        c = inShadowSpan ? shadow : clear;
                    }
                    else
                    {
                        // Button body occupies gy = 1..15 (height 15 art pixels)
                        int by = gy - 1;
                        int bh = grid - 1; // 15
                        int distX = Mathf.Min(gx, grid - 1 - gx);
                        int distY = Mathf.Min(by, bh - 1 - by);

                        // Chamfered pixel corners
                        if ((distX == 0 && distY <= 1) || (distY == 0 && distX <= 1))
                        {
                            c = (gy == 1 && distX == 1) ? shadow : clear;
                        }
                        // Outer 1-art-pixel dark border (including diagonal corner pixel)
                        else if (distX == 0 || distY == 0 || (distX == 1 && distY == 1))
                        {
                            c = outline;
                        }
                        // Bottom 2-art-pixel 3D bevel (by == 1 or by == 2)
                        else if (by <= 2)
                        {
                            c = bevelDark;
                        }
                        // Top 1-art-pixel inner highlight (by == bh - 2)
                        else if (by == bh - 2)
                        {
                            c = topHighlight;
                        }
                        // Side inner rim
                        else if (distX == 1)
                        {
                            c = new Color(0.82f, 0.84f, 0.88f, 1f);
                        }
                        else
                        {
                            c = bodyMain;
                        }
                    }

                    FillBlock(tex, gx * scale, gy * scale, scale, scale, c);
                }
            }

            tex.Apply(false, false);
            cachedButtonSprite = Sprite.Create(
                tex,
                new Rect(0, 0, size, size),
                new Vector2(0.5f, 0.5f),
                100f,
                0,
                SpriteMeshType.FullRect,
                new Vector4(4 * scale, 5 * scale, 4 * scale, 4 * scale));
            return cachedButtonSprite;
        }

        /// <summary>
        /// 9-sliced pixel card / window panel sprite with double border and subtle inner trim.
        /// </summary>
        public static Sprite GetPanelSprite()
        {
            if (cachedPanelSprite != null) return cachedPanelSprite;
            cachedPanelSprite = BuildFramedCardSprite(
                outerBorder: new Color(0.06f, 0.07f, 0.12f, 1f),
                innerTrim: new Color(1.0f, 1.0f, 1.0f, 1f),
                bottomTrim: new Color(0.62f, 0.65f, 0.74f, 1f),
                centerFill: new Color(0.88f, 0.90f, 0.95f, 1f));
            return cachedPanelSprite;
        }

        /// <summary>
        /// 9-sliced pixel card sprite with a bright golden-cyan selection border (for selected Wardrobe tiles or player rank row).
        /// </summary>
        public static Sprite GetHighlightCardSprite()
        {
            if (cachedHighlightCardSprite != null) return cachedHighlightCardSprite;
            cachedHighlightCardSprite = BuildFramedCardSprite(
                outerBorder: new Color(1.0f, 0.86f, 0.28f, 1f),
                innerTrim: new Color(1.0f, 0.96f, 0.68f, 1f),
                bottomTrim: new Color(0.88f, 0.64f, 0.16f, 1f),
                centerFill: new Color(0.85f, 0.88f, 0.95f, 1f));
            return cachedHighlightCardSprite;
        }

        private static Sprite BuildFramedCardSprite(Color outerBorder, Color innerTrim, Color bottomTrim, Color centerFill)
        {
            const int grid = 16;
            const int scale = 4;
            int size = grid * scale;
            Texture2D tex = CreatePixelTexture(size, size);
            Color clear = new Color(0f, 0f, 0f, 0f);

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
                        c = outerBorder;
                    }
                    else if (gy == 1)
                    {
                        c = bottomTrim;
                    }
                    else if (gy == grid - 2 || distX == 1)
                    {
                        c = innerTrim;
                    }
                    else
                    {
                        c = centerFill;
                    }

                    FillBlock(tex, gx * scale, gy * scale, scale, scale, c);
                }
            }

            tex.Apply(false, false);
            return Sprite.Create(
                tex,
                new Rect(0, 0, size, size),
                new Vector2(0.5f, 0.5f),
                100f,
                0,
                SpriteMeshType.FullRect,
                new Vector4(4 * scale, 4 * scale, 4 * scale, 4 * scale));
        }

        /// <summary>
        /// 9-sliced recessed dark slot sprite for currency pills, icon boxes, and progress bar tracks.
        /// </summary>
        public static Sprite GetInsetSlotSprite()
        {
            if (cachedInsetSlotSprite != null) return cachedInsetSlotSprite;

            const int grid = 12;
            const int scale = 4;
            int size = grid * scale;
            Texture2D tex = CreatePixelTexture(size, size);
            Color clear = new Color(0f, 0f, 0f, 0f);
            Color outerRim = new Color(0.28f, 0.34f, 0.48f, 1f);
            Color topInnerShadow = new Color(0.55f, 0.58f, 0.66f, 1f);
            Color bottomInnerRim = new Color(1.0f, 1.0f, 1.0f, 1f);
            Color slotFill = new Color(0.86f, 0.88f, 0.92f, 1f);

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
                        c = gy == 0 ? bottomInnerRim : outerRim;
                    }
                    else if (gy == grid - 2)
                    {
                        c = topInnerShadow;
                    }
                    else
                    {
                        c = slotFill;
                    }

                    FillBlock(tex, gx * scale, gy * scale, scale, scale, c);
                }
            }

            tex.Apply(false, false);
            cachedInsetSlotSprite = Sprite.Create(
                tex,
                new Rect(0, 0, size, size),
                new Vector2(0.5f, 0.5f),
                100f,
                0,
                SpriteMeshType.FullRect,
                new Vector4(3 * scale, 3 * scale, 3 * scale, 3 * scale));
            return cachedInsetSlotSprite;
        }

        /// <summary>
        /// 9-sliced folder tab sprite for category bars.
        /// </summary>
        public static Sprite GetTabSprite(bool active)
        {
            if (active && cachedTabActiveSprite != null) return cachedTabActiveSprite;
            if (!active && cachedTabInactiveSprite != null) return cachedTabInactiveSprite;

            const int grid = 14;
            const int scale = 4;
            int size = grid * scale;
            Texture2D tex = CreatePixelTexture(size, size);
            Color clear = new Color(0f, 0f, 0f, 0f);
            Color border = active ? new Color(1.0f, 0.90f, 0.40f, 1f) : new Color(0.08f, 0.10f, 0.16f, 1f);
            Color topHi = new Color(1.0f, 1.0f, 1.0f, 1f);
            Color body = new Color(0.90f, 0.92f, 0.96f, 1f);
            Color bottomShade = new Color(0.65f, 0.68f, 0.76f, 1f);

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
                        c = border;
                    }
                    else if (gy == 0)
                    {
                        c = active ? body : border;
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
                        c = body;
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

            if (active) cachedTabActiveSprite = sp;
            else cachedTabInactiveSprite = sp;
            return sp;
        }

        /// <summary>
        /// 9-sliced progress bar inner fill sprite with a bright top highlight stripe.
        /// </summary>
        public static Sprite GetBarFillSprite()
        {
            if (cachedBarFillSprite != null) return cachedBarFillSprite;

            const int grid = 8;
            const int scale = 4;
            int size = grid * scale;
            Texture2D tex = CreatePixelTexture(size, size);

            for (int gy = 0; gy < grid; gy++)
            {
                for (int gx = 0; gx < grid; gx++)
                {
                    Color c;
                    if (gy == grid - 1) c = new Color(1f, 1f, 1f, 1f);
                    else if (gy <= 1) c = new Color(0.68f, 0.72f, 0.78f, 1f);
                    else c = new Color(0.90f, 0.92f, 0.95f, 1f);
                    FillBlock(tex, gx * scale, gy * scale, scale, scale, c);
                }
            }

            tex.Apply(false, false);
            cachedBarFillSprite = Sprite.Create(
                tex,
                new Rect(0, 0, size, size),
                new Vector2(0.5f, 0.5f),
                100f,
                0,
                SpriteMeshType.FullRect,
                new Vector4(2 * scale, 2 * scale, 2 * scale, 2 * scale));
            return cachedBarFillSprite;
        }

        // =====================================================================
        // One-Call UI Styling Helpers
        // =====================================================================

        public static void StyleButton(Button btn, Color baseColor, int fontSize = 0, Color? textColor = null)
        {
            if (btn == null) return;

            Image img = btn.GetComponent<Image>();
            if (img != null)
            {
                img.sprite = GetButtonSprite();
                img.type = Image.Type.Sliced;
                img.color = baseColor;
            }

            ColorBlock cb = btn.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(1.06f, 1.06f, 1.06f, 1f);
            cb.pressedColor = new Color(0.86f, 0.86f, 0.90f, 1f);
            cb.selectedColor = Color.white;
            cb.disabledColor = new Color(0.62f, 0.64f, 0.70f, 0.88f);
            cb.colorMultiplier = 1f;
            cb.fadeDuration = 0.06f;
            btn.colors = cb;

            if (btn.GetComponent<ButtonPressFeedback>() == null)
            {
                btn.gameObject.AddComponent<ButtonPressFeedback>();
            }

            Text label = btn.GetComponentInChildren<Text>(true);
            if (label != null)
            {
                StyleText(label, fontSize, textColor, addOutline: true, addShadow: true);
            }
        }

        public static void StylePanel(Image img, Color panelColor, bool highlighted = false)
        {
            if (img == null) return;
            img.sprite = highlighted ? GetHighlightCardSprite() : GetPanelSprite();
            img.type = Image.Type.Sliced;
            img.color = panelColor;
        }

        public static void StyleInsetSlot(Image img, Color slotColor)
        {
            if (img == null) return;
            img.sprite = GetInsetSlotSprite();
            img.type = Image.Type.Sliced;
            img.color = slotColor;
        }

        public static void StyleTabButton(Button tabBtn, bool isActive, Color? activeColor = null, Color? inactiveColor = null)
        {
            if (tabBtn == null) return;
            Color actCol = activeColor ?? BtnBlue;
            Color inactCol = inactiveColor ?? new Color(0.16f, 0.20f, 0.30f, 0.96f);
            Image img = tabBtn.GetComponent<Image>();
            if (img != null)
            {
                img.sprite = GetTabSprite(isActive);
                img.type = Image.Type.Sliced;
                img.color = isActive ? actCol : inactCol;
            }

            Text txt = tabBtn.GetComponentInChildren<Text>(true);
            if (txt != null)
            {
                StyleText(txt, 0, isActive ? Color.white : new Color(0.74f, 0.80f, 0.92f, 1f), addOutline: true, addShadow: true);
            }
        }

        public static void StyleText(Text txt, int fontSize, Color textColor, bool addOutline, TextAnchor alignment)
        {
            if (txt == null) return;
            txt.alignment = alignment;
            txt.fontStyle = FontStyle.Bold;
            txt.horizontalOverflow = HorizontalWrapMode.Overflow;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            StyleText(txt, fontSize, (Color?)textColor, addOutline, addShadow: fontSize >= 32);
        }

        public static void StyleText(Text txt, int fontSize = 0, Color? textColor = null, bool addOutline = true, bool addShadow = false)
        {
            if (txt == null) return;

            Font f = GetFont();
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
                Outline outline = txt.GetComponent<Outline>();
                if (outline == null)
                {
                    outline = txt.gameObject.AddComponent<Outline>();
                }
                outline.effectColor = new Color(0.04f, 0.05f, 0.10f, 0.94f);
                float stroke = (txt.fontSize >= 48) ? 2f : 1.5f;
                outline.effectDistance = new Vector2(stroke, -stroke);
            }

            if (addShadow)
            {
                Shadow shadow = txt.GetComponent<Shadow>();
                if (shadow == null)
                {
                    shadow = txt.gameObject.AddComponent<Shadow>();
                }
                shadow.effectColor = new Color(0.02f, 0.03f, 0.06f, 0.82f);
                float drop = (txt.fontSize >= 48) ? -4.5f : -3f;
                shadow.effectDistance = new Vector2(0f, drop);
            }
        }

        /// <summary>
        /// Procedurally renders a crisp 16-bit arcade pixel-art "CAT CLIMB" logo banner with wide-open 'C' block letters,
        /// cute pixel cat ears perched on the first 'C', golden-to-coral gradient face, dark outline, and 3D drop extrusion.
        /// </summary>
        public static Sprite GetMainMenuTitleLogoSprite()
        {
            if (cachedTitleLogoSprite != null) return cachedTitleLogoSprite;

            // Each glyph is 8 columns wide x 11 rows tall (top-to-bottom row strings)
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
            const int gridH = 22;
            const int scale = 4;
            bool[,] mask = new bool[gridW, gridH];

            int cursorX = 5;
            const int baseBottomY = 5; // glyph occupies gy = 5..15 (11 rows)
            for (int g = 0; g < wordGlyphs.Length; g++)
            {
                string[] glyph = wordGlyphs[g];
                if (glyph == null)
                {
                    cursorX += 5; // space between CAT and CLIMB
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
                cursorX += 9; // 8 cols + 1 col kerning
            }

            // Add cute pixel cat ears perched on top of the first 'C' (cursorX = 5..12, gy = 16..18)
            mask[6, 16] = true; mask[7, 16] = true; mask[6, 17] = true;
            mask[10, 16] = true; mask[11, 16] = true; mask[11, 17] = true;

            Texture2D tex = CreatePixelTexture(gridW * scale, gridH * scale);
            Color clear = new Color(0f, 0f, 0f, 0f);
            Color outlineCol = new Color(0.06f, 0.07f, 0.14f, 1f);
            Color extrusionCol = new Color(0.14f, 0.16f, 0.28f, 1f);
            Color shadowCol = new Color(0f, 0f, 0f, 0.42f);
            Color highlightCol = new Color(1.0f, 0.98f, 0.82f, 1f);
            Color topFaceCol = new Color(1.0f, 0.86f, 0.28f, 1f);
            Color bottomFaceCol = new Color(1.0f, 0.48f, 0.24f, 1f);
            Color earPinkCol = new Color(1.0f, 0.56f, 0.72f, 1f);

            for (int gy = 0; gy < gridH; gy++)
            {
                for (int gx = 0; gx < gridW; gx++)
                {
                    FillBlock(tex, gx * scale, gy * scale, scale, scale, clear);
                }
            }

            // Pass 1: Soft drop shadow (2 art pixels below extrusion)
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

            // Pass 2: 3D Extrusion + Dark Outline around letters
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

            // Pass 3: Letter Face with Top Highlight & Vertical Gradient
            for (int gy = 0; gy < gridH; gy++)
            {
                for (int gx = 0; gx < gridW; gx++)
                {
                    if (!mask[gx, gy]) continue;
                    bool isTopEdge = (gy + 1 >= gridH) || !mask[gx, gy + 1];
                    Color face;
                    if (gy >= 16 && (gx == 7 || gx == 10))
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
            if (root == null) return;
            Text[] texts = root.GetComponentsInChildren<Text>(true);
            for (int i = 0; i < texts.Length; i++)
            {
                Text t = texts[i];
                if (t == null) continue;
                bool isLargeHeader = t.fontSize >= 34;
                StyleText(t, 0, null, addOutline: true, addShadow: isLargeHeader);
            }
        }

        /// <summary>
        /// Attaches or updates a left-side or top-centered pixel icon inside a button or badge.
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
        /// inside the SafeArea panel so back buttons, titles, and right-side widgets match pixel-for-pixel.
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
                    backRt.anchoredPosition = new Vector2(74f, 0f);
                    backRt.sizeDelta = new Vector2(86f, 86f);
                }
                StyleButton(backBtn, BtnRed);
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

            if (titleTxt != null)
            {
                titleTxt.transform.SetParent(headerTr, false);
                RectTransform titleRt = titleTxt.GetComponent<RectTransform>();
                if (titleRt != null)
                {
                    float centerY = subTitleTxt != null ? 0.66f : 0.50f;
                    titleRt.anchorMin = new Vector2(0.16f, centerY);
                    titleRt.anchorMax = new Vector2(0.76f, centerY);
                    titleRt.pivot = new Vector2(0.5f, 0.5f);
                    titleRt.anchoredPosition = Vector2.zero;
                    titleRt.sizeDelta = new Vector2(0f, 56f);
                }
                titleTxt.text = titleStr;
                StyleText(titleTxt, 38, TextPrimary, true, TextAnchor.MiddleCenter);
            }

            if (subTitleTxt != null)
            {
                subTitleTxt.transform.SetParent(headerTr, false);
                RectTransform subRt = subTitleTxt.GetComponent<RectTransform>();
                if (subRt != null)
                {
                    subRt.anchorMin = new Vector2(0.16f, 0.18f);
                    subRt.anchorMax = new Vector2(0.76f, 0.18f);
                    subRt.pivot = new Vector2(0.5f, 0.5f);
                    subRt.anchoredPosition = Vector2.zero;
                    subRt.sizeDelta = new Vector2(0f, 30f);
                }
            }

            if (rightWidgetRt != null)
            {
                rightWidgetRt.SetParent(headerTr, false);
                rightWidgetRt.anchorMin = new Vector2(1f, 0.5f);
                rightWidgetRt.anchorMax = new Vector2(1f, 0.5f);
                rightWidgetRt.pivot = new Vector2(1f, 0.5f);
                rightWidgetRt.anchoredPosition = new Vector2(-30f, 0f);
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
            cachedPauseIcon = BuildIconFromAscii(pattern, Color.white, new Color(0.75f, 0.82f, 0.95f, 1f));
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
            cachedPlayIcon = BuildIconFromAscii(pattern, Color.white, new Color(0.80f, 0.95f, 0.85f, 1f));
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
            cachedBackArrowIcon = BuildIconFromAscii(pattern, Color.white, new Color(0.85f, 0.88f, 0.96f, 1f));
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
            cachedGearIcon = BuildIconFromAscii(pattern, new Color(0.92f, 0.96f, 1f, 1f), new Color(0.68f, 0.76f, 0.90f, 1f));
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
            cachedTrophyIcon = BuildIconFromAscii(pattern, new Color(1f, 0.96f, 0.72f, 1f), new Color(1f, 0.80f, 0.18f, 1f));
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
            cachedScrollIcon = BuildIconFromAscii(pattern, new Color(0.96f, 0.94f, 0.86f, 1f), new Color(0.94f, 0.74f, 0.32f, 1f));
            return cachedScrollIcon;
        }

        public static Sprite GetWardrobeIcon()
        {
            if (cachedWardrobeIcon != null) return cachedWardrobeIcon;
            // Cute cat silhouette with ears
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
            cachedWardrobeIcon = BuildIconFromAscii(pattern, Color.white, new Color(1f, 0.78f, 0.42f, 1f));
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
            cachedHatIcon = BuildIconFromAscii(pattern, Color.white, new Color(1f, 0.84f, 0.22f, 1f));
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
            cachedSparkleIcon = BuildIconFromAscii(pattern, Color.white, new Color(0.45f, 0.92f, 1f, 1f));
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
            cachedLockIcon = BuildIconFromAscii(pattern, new Color(1f, 0.86f, 0.32f, 1f), new Color(0.82f, 0.62f, 0.18f, 1f));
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
            cachedCheckIcon = BuildIconFromAscii(pattern, new Color(0.35f, 1f, 0.58f, 1f), new Color(0.20f, 0.85f, 0.45f, 1f));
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
                cachedFishIcon = BuildIconFromAscii(pattern, new Color(1f, 0.86f, 0.30f, 1f), new Color(0.95f, 0.55f, 0.18f, 1f));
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
                cachedShieldIcon = BuildIconFromAscii(pattern, new Color(0.82f, 1f, 1f, 1f), new Color(0.18f, 0.88f, 0.92f, 1f));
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
                cachedSpringIcon = BuildIconFromAscii(pattern, new Color(1f, 0.65f, 0.72f, 1f), new Color(0.95f, 0.25f, 0.36f, 1f));
            }
            return cachedSpringIcon;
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
                sp = BuildIconFromAscii(pattern, new Color(1f, 0.98f, 0.78f, 1f), new Color(1f, 0.82f, 0.16f, 1f));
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
                sp = BuildIconFromAscii(pattern, new Color(0.75f, 1f, 0.88f, 1f), new Color(0.24f, 0.88f, 0.55f, 1f));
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
                // "none" slash circle icon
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
                sp = BuildIconFromAscii(pattern, new Color(0.75f, 0.80f, 0.88f, 1f), new Color(0.45f, 0.52f, 0.66f, 1f));
            }

            cachedTrailIcons[key] = sp;
            return sp;
        }

        private static Sprite BuildIconFromAscii(string[] rows, Color highlightCol, Color mainCol)
        {
            const int grid = 16;
            const int scale = 2;
            int size = grid * scale;
            Texture2D tex = CreatePixelTexture(size, size);

            Color clear = new Color(0f, 0f, 0f, 0f);
            Color outline = new Color(0.06f, 0.08f, 0.14f, 1f);
            Color shade = new Color(mainCol.r * 0.72f, mainCol.g * 0.72f, mainCol.b * 0.76f, 1f);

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
