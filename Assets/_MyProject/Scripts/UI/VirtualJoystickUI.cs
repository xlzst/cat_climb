using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MyProject.UI
{
    /// <summary>
    /// Multi-touch Virtual Joystick + 1-Button Jump/Kick HUD overlay for mobile play.
    /// Left zone controls horizontal movement & pushing into/up walls to climb.
    /// Right button triggers immediate Jump, Wall-Kick, or Mid-Air Claw Attack on pointer down.
    /// </summary>
    public class VirtualJoystickUI : MonoBehaviour
    {
        public static VirtualJoystickUI Instance { get; private set; }

        private const float JOYSTICK_MAX_RADIUS = 74f;
        private const float JOYSTICK_DEADZONE = 0.12f;

        private GameObject rootPanel;
        private RectTransform ringRect;
        private RectTransform knobRect;
        private SafeAreaFitter safeAreaFitter;

        private readonly Vector2 defaultRingPos = new Vector2(0f, 195f);
        private Vector2 rawDirection = Vector2.zero;
        private bool isThumbHeld = false;

        private static Sprite cachedRingSprite;
        private static Sprite cachedKnobSprite;

        public Vector2 Direction => rawDirection;
        public bool IsThumbHeld => isThumbHeld;

        public bool IsPullingAwayFromWall(bool onLeftWall, bool onRightWall)
        {
            if (!isThumbHeld) return false;
            if (onLeftWall && rawDirection.x > 0.35f) return true;
            if (onRightWall && rawDirection.x < -0.35f) return true;
            return false;
        }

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
            RefreshVisibility();
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void OnDisable()
        {
            ResetJoystickState();
        }

        public void RefreshVisibility()
        {
            EnsureUIHierarchy();
            if (rootPanel == null) return;

            bool isPlaying = GameManager.Instance != null && GameManager.Instance.CurrentState == GameState.Playing;
            bool isJoystickScheme = SaveData.GetControlScheme() == ControlScheme.VirtualJoystick;
            bool shouldShow = isPlaying && isJoystickScheme;

            if (rootPanel.activeSelf != shouldShow)
            {
                rootPanel.SetActive(shouldShow);
                if (!shouldShow)
                {
                    ResetJoystickState();
                }
            }
        }

        internal void SetJoystickVector(Vector2 normalizedDir, bool held)
        {
            isThumbHeld = held;
            float mag = normalizedDir.magnitude;
            if (!held || mag < JOYSTICK_DEADZONE)
            {
                rawDirection = Vector2.zero;
            }
            else
            {
                float remapped = Mathf.Clamp01((mag - JOYSTICK_DEADZONE) / (1f - JOYSTICK_DEADZONE));
                rawDirection = normalizedDir.normalized * remapped;
            }
        }

        internal void ResetJoystickState()
        {
            rawDirection = Vector2.zero;
            isThumbHeld = false;
            if (ringRect != null)
            {
                ringRect.anchoredPosition = defaultRingPos;
            }
            if (knobRect != null)
            {
                knobRect.anchoredPosition = Vector2.zero;
            }
        }

        internal void UpdateRingAndKnobVisuals(Vector2 ringLocalPos, Vector2 knobOffset)
        {
            if (ringRect != null)
            {
                ringRect.anchoredPosition = ringLocalPos;
            }
            if (knobRect != null)
            {
                knobRect.anchoredPosition = knobOffset;
            }
        }

        internal Vector2 DefaultRingPosition => defaultRingPos;
        internal float MaxRadius => JOYSTICK_MAX_RADIUS;

        private void EnsureUIHierarchy()
        {
            if (rootPanel != null) return;

            Canvas canvas = GetComponentInParent<Canvas>();
            if (canvas == null) canvas = FindFirstObjectByType<Canvas>();
            if (canvas == null) return;

            rootPanel = new GameObject("VirtualJoystickRoot", typeof(RectTransform));
            rootPanel.transform.SetParent(canvas.transform, false);
            RectTransform rootRt = rootPanel.GetComponent<RectTransform>();
            rootRt.anchorMin = Vector2.zero;
            rootRt.anchorMax = Vector2.one;
            rootRt.offsetMin = Vector2.zero;
            rootRt.offsetMax = Vector2.zero;

            safeAreaFitter = rootPanel.AddComponent<SafeAreaFitter>();
            safeAreaFitter.SetBackdropBleedEnabled(false);

            // Render right after GameplayHUDPanel so pause/settings/revive/gameover modals still cover it cleanly
            Transform hudTr = canvas.transform.Find("GameplayHUDPanel");
            if (hudTr != null)
            {
                rootPanel.transform.SetSiblingIndex(hudTr.GetSiblingIndex() + 1);
            }

            // Full-width bottom One-Hand Joystick Touch Zone (Move, Hold to Climb, Tap to Jump / Wall-Kick / Attack)
            GameObject zoneGo = new GameObject("JoystickTouchZone", typeof(RectTransform), typeof(Image), typeof(JoystickTouchZone));
            zoneGo.transform.SetParent(rootPanel.transform, false);
            RectTransform zoneRt = zoneGo.GetComponent<RectTransform>();
            zoneRt.anchorMin = new Vector2(0.02f, 0f);
            zoneRt.anchorMax = new Vector2(0.98f, 0.48f);
            zoneRt.offsetMin = Vector2.zero;
            zoneRt.offsetMax = Vector2.zero;

            Image zoneImg = zoneGo.GetComponent<Image>();
            zoneImg.color = new Color(0f, 0f, 0f, 0f);
            zoneImg.raycastTarget = true;

            JoystickTouchZone stickHandler = zoneGo.GetComponent<JoystickTouchZone>();
            stickHandler.Init(this, zoneRt);

            // Base Ring centered at the bottom middle of the play screen
            GameObject ringGo = new GameObject("JoystickBaseRing", typeof(RectTransform), typeof(Image));
            ringGo.transform.SetParent(zoneGo.transform, false);
            ringRect = ringGo.GetComponent<RectTransform>();
            ringRect.anchorMin = new Vector2(0.5f, 0f);
            ringRect.anchorMax = new Vector2(0.5f, 0f);
            ringRect.pivot = new Vector2(0.5f, 0.5f);
            ringRect.anchoredPosition = defaultRingPos;
            ringRect.sizeDelta = new Vector2(212f, 212f);

            Image ringImg = ringGo.GetComponent<Image>();
            ringImg.sprite = GetRingSprite();
            ringImg.preserveAspect = true;
            ringImg.color = new Color(1f, 1f, 1f, 0.78f);
            ringImg.raycastTarget = false;

            // Thumb Knob inside Base Ring
            GameObject knobGo = new GameObject("JoystickThumbKnob", typeof(RectTransform), typeof(Image));
            knobGo.transform.SetParent(ringGo.transform, false);
            knobRect = knobGo.GetComponent<RectTransform>();
            knobRect.anchorMin = new Vector2(0.5f, 0.5f);
            knobRect.anchorMax = new Vector2(0.5f, 0.5f);
            knobRect.pivot = new Vector2(0.5f, 0.5f);
            knobRect.anchoredPosition = Vector2.zero;
            knobRect.sizeDelta = new Vector2(94f, 94f);

            Image knobImg = knobGo.GetComponent<Image>();
            knobImg.sprite = GetKnobSprite();
            knobImg.preserveAspect = true;
            knobImg.color = Color.white;
            knobImg.raycastTarget = false;

            rootPanel.SetActive(false);
        }

        private static Sprite GetRingSprite()
        {
            if (cachedRingSprite != null) return cachedRingSprite;

            const int size = 64;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };

            float center = (size - 1) * 0.5f;
            float outerR = 30.5f;
            float rimInner = 27.5f;
            Color clear = new Color(0f, 0f, 0f, 0f);
            Color outline = new Color(UIStyleKit.PixelOutline.r, UIStyleKit.PixelOutline.g, UIStyleKit.PixelOutline.b, 0.92f);
            Color rim = new Color(UIStyleKit.AccentGold.r, UIStyleKit.AccentGold.g, UIStyleKit.AccentGold.b, 0.90f);
            Color fill = new Color(0.24f, 0.14f, 0.08f, 0.48f);
            Color tick = new Color(UIStyleKit.CreamCardBg.r, UIStyleKit.CreamCardBg.g, UIStyleKit.CreamCardBg.b, 0.72f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x - center;
                    float dy = y - center;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    Color c;
                    if (dist > outerR)
                    {
                        c = clear;
                    }
                    else if (dist >= rimInner + 1.4f)
                    {
                        c = outline;
                    }
                    else if (dist >= rimInner)
                    {
                        c = rim;
                    }
                    else
                    {
                        bool isCardinalTick =
                            (Mathf.Abs(dx) <= 1.2f && Mathf.Abs(dy) >= 18f && Mathf.Abs(dy) <= 24f) ||
                            (Mathf.Abs(dy) <= 1.2f && Mathf.Abs(dx) >= 18f && Mathf.Abs(dx) <= 24f);
                        c = isCardinalTick ? tick : fill;
                    }
                    tex.SetPixel(x, y, c);
                }
            }

            tex.Apply(false, false);
            cachedRingSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            return cachedRingSprite;
        }

        private static Sprite GetKnobSprite()
        {
            if (cachedKnobSprite != null) return cachedKnobSprite;

            const int size = 32;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };

            float center = (size - 1) * 0.5f;
            float outerR = 14.5f;
            Color clear = new Color(0f, 0f, 0f, 0f);
            Color outline = UIStyleKit.PixelOutline;
            Color hi = UIStyleKit.CreamCardBg;
            Color mid = UIStyleKit.AccentGold;
            Color dark = UIStyleKit.WoodHighlight;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x - center;
                    float dy = y - center;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    Color c;
                    if (dist > outerR) c = clear;
                    else if (dist >= outerR - 1.8f) c = outline;
                    else if (dy > 4.5f) c = hi;
                    else if (dy < -5.5f) c = dark;
                    else c = mid;
                    tex.SetPixel(x, y, c);
                }
            }

            tex.Apply(false, false);
            cachedKnobSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            return cachedKnobSprite;
        }

        private class JoystickTouchZone : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler, IPointerExitHandler
        {
            private const float TAP_MAX_DURATION = 0.25f;
            private const float TAP_MAX_DRAG_PX = 38f;

            private VirtualJoystickUI owner;
            private RectTransform zoneRt;
            private int activePointerId = -999;
            private Vector2 centerLocalPos;
            private float pointerDownTime;
            private float maxDragDistance;

            public void Init(VirtualJoystickUI parentOwner, RectTransform rectTransform)
            {
                owner = parentOwner;
                zoneRt = rectTransform;
            }

            public void OnPointerDown(PointerEventData eventData)
            {
                if (owner == null || zoneRt == null) return;
                if (activePointerId != -999 && activePointerId != eventData.pointerId) return;

                activePointerId = eventData.pointerId;
                pointerDownTime = Time.unscaledTime;
                maxDragDistance = 0f;

                if (RectTransformUtility.ScreenPointToLocalPointInRectangle(zoneRt, eventData.position, eventData.pressEventCamera, out Vector2 localPt))
                {
                    // RectTransformUtility returns coordinates relative to pivot (0.5, 0.5); convert to bottom-center anchored coordinates (0.5, 0)
                    Vector2 bottomCenterPt = new Vector2(localPt.x, localPt.y + zoneRt.rect.height * 0.5f);
                    float radius = owner.MaxRadius;
                    float halfMaxX = Mathf.Max(120f, zoneRt.rect.width * 0.36f);
                    float minY = radius + 24f;
                    float maxY = Mathf.Max(minY, zoneRt.rect.height - radius - 16f);
                    bottomCenterPt.x = Mathf.Clamp(bottomCenterPt.x, -halfMaxX, halfMaxX);
                    bottomCenterPt.y = Mathf.Clamp(bottomCenterPt.y, minY, maxY);
                    centerLocalPos = bottomCenterPt;
                    owner.UpdateRingAndKnobVisuals(centerLocalPos, Vector2.zero);
                    owner.SetJoystickVector(Vector2.zero, true);
                }
            }

            public void OnDrag(PointerEventData eventData)
            {
                if (owner == null || zoneRt == null || eventData.pointerId != activePointerId) return;
                if (RectTransformUtility.ScreenPointToLocalPointInRectangle(zoneRt, eventData.position, eventData.pressEventCamera, out Vector2 localPt))
                {
                    Vector2 bottomCenterPt = new Vector2(localPt.x, localPt.y + zoneRt.rect.height * 0.5f);
                    Vector2 delta = bottomCenterPt - centerLocalPos;
                    maxDragDistance = Mathf.Max(maxDragDistance, delta.magnitude);
                    float maxR = owner.MaxRadius;
                    Vector2 clampedDelta = Vector2.ClampMagnitude(delta, maxR);
                    owner.UpdateRingAndKnobVisuals(centerLocalPos, clampedDelta);
                    owner.SetJoystickVector(clampedDelta / maxR, true);
                }
            }

            public void OnPointerUp(PointerEventData eventData)
            {
                if (eventData.pointerId != activePointerId) return;
                bool wasTap = (Time.unscaledTime - pointerDownTime) <= TAP_MAX_DURATION && maxDragDistance <= TAP_MAX_DRAG_PX;
                activePointerId = -999;
                owner?.ResetJoystickState();
                if (wasTap)
                {
                    PlayerController.Instance?.TriggerVirtualJumpAction();
                }
            }

            public void OnPointerExit(PointerEventData eventData)
            {
                // Keep tracking drag while finger moves outside zone until OnPointerUp fires
            }

            private void OnDisable()
            {
                activePointerId = -999;
            }
        }
    }
}
