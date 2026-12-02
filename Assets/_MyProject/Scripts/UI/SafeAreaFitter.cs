using UnityEngine;
using UnityEngine.UI;

namespace MyProject.UI
{
    /// <summary>
    /// Adjusts RectTransform anchors to respect Screen.safeArea while extending any root panel
    /// background Image edge-to-edge behind notches, status bars, and bottom gesture indicators
    /// via 4 non-overlapping peripheral bleed strips (no alpha double-darkening inside the safe zone).
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public class SafeAreaFitter : MonoBehaviour
    {
        [SerializeField] private bool enableBackdropBleed = true;

        private RectTransform panelRectTransform;
        private Image rootImage;
        private readonly Image[] bleedStrips = new Image[4];
        private readonly RectTransform[] bleedRects = new RectTransform[4];
        private Color lastSyncedColor = new Color(-1f, -1f, -1f, -1f);
        private bool hasBleedColorOverride = false;
        private Color bleedColorOverride = Color.clear;
        private bool lastSyncedEnabled = false;
        private Vector2 lastAnchorMin = Vector2.zero;
        private Vector2 lastAnchorMax = Vector2.one;
        private bool lastBleedActive = false;

        private Rect lastSafeArea = Rect.zero;
        private Vector2Int lastScreenSize = Vector2Int.zero;
        private ScreenOrientation lastOrientation = (ScreenOrientation)(-1);

        private static readonly string[] StripNames =
        {
            "SafeBleed_Top",
            "SafeBleed_Bottom",
            "SafeBleed_Left",
            "SafeBleed_Right"
        };

        public void SetBackdropBleedEnabled(bool enabled)
        {
            enableBackdropBleed = enabled;
            SyncBleedAppearance(force: true);
        }

        public void SetBleedColorOverride(Color? overrideColor)
        {
            hasBleedColorOverride = overrideColor.HasValue;
            bleedColorOverride = overrideColor ?? Color.clear;
            SyncBleedAppearance(force: true);
        }

        private void Awake()
        {
            panelRectTransform = GetComponent<RectTransform>();
            rootImage = GetComponent<Image>();
            ApplySafeArea();
        }

        private void OnEnable()
        {
            ApplySafeArea();
        }

        private void Update()
        {
            if (lastSafeArea != Screen.safeArea ||
                lastScreenSize.x != Screen.width ||
                lastScreenSize.y != Screen.height ||
                lastOrientation != Screen.orientation)
            {
                ApplySafeArea();
            }
        }

        private void LateUpdate()
        {
            SyncBleedAppearance(force: false);
        }

        public void ApplySafeArea()
        {
            if (panelRectTransform == null)
            {
                panelRectTransform = GetComponent<RectTransform>();
            }
            if (rootImage == null)
            {
                rootImage = GetComponent<Image>();
            }

            Rect safeArea = Screen.safeArea;
            Vector2Int screenSize = new Vector2Int(Screen.width, Screen.height);

            if (screenSize.x <= 0 || screenSize.y <= 0) return;

            lastSafeArea = safeArea;
            lastScreenSize = screenSize;
            lastOrientation = Screen.orientation;

            // Convert safe area rectangle from absolute screen pixels to normalized [0, 1] anchor coordinates
            Vector2 anchorMin = safeArea.position;
            Vector2 anchorMax = safeArea.position + safeArea.size;

            anchorMin.x /= screenSize.x;
            anchorMin.y /= screenSize.y;
            anchorMax.x /= screenSize.x;
            anchorMax.y /= screenSize.y;

            lastAnchorMin = anchorMin;
            lastAnchorMax = anchorMax;

            panelRectTransform.anchorMin = anchorMin;
            panelRectTransform.anchorMax = anchorMax;
            panelRectTransform.offsetMin = Vector2.zero;
            panelRectTransform.offsetMax = Vector2.zero;

            UpdateBackdropBleedStrips(anchorMin, anchorMax);
        }

        private void UpdateBackdropBleedStrips(Vector2 anchorMin, Vector2 anchorMax)
        {
            float effectiveAlpha = hasBleedColorOverride ? bleedColorOverride.a : (rootImage != null ? rootImage.color.a : 0f);
            if (!enableBackdropBleed || rootImage == null || effectiveAlpha <= 0.005f)
            {
                lastBleedActive = false;
                for (int i = 0; i < bleedStrips.Length; i++)
                {
                    if (bleedStrips[i] != null && bleedStrips[i].gameObject.activeSelf)
                    {
                        bleedStrips[i].gameObject.SetActive(false);
                    }
                }
                return;
            }

            EnsureBleedStripsCreated();

            float safeW = Mathf.Max(0.0001f, anchorMax.x - anchorMin.x);
            float safeH = Mathf.Max(0.0001f, anchorMax.y - anchorMin.y);

            float leftB = -anchorMin.x / safeW;
            float rightB = (1f - anchorMin.x) / safeW;
            float bottomB = -anchorMin.y / safeH;
            float topB = (1f - anchorMin.y) / safeH;

            ConfigureStrip(0, topB > 1.0005f, new Vector2(leftB, 1f), new Vector2(rightB, topB));
            ConfigureStrip(1, bottomB < -0.0005f, new Vector2(leftB, bottomB), new Vector2(rightB, 0f));
            ConfigureStrip(2, leftB < -0.0005f, new Vector2(leftB, 0f), new Vector2(0f, 1f));
            ConfigureStrip(3, rightB > 1.0005f, new Vector2(1f, 0f), new Vector2(rightB, 1f));

            lastBleedActive = true;
            SyncBleedAppearance(force: true);
        }

        private void EnsureBleedStripsCreated()
        {
            for (int i = 0; i < bleedStrips.Length; i++)
            {
                if (bleedStrips[i] == null)
                {
                    Transform existing = transform.Find(StripNames[i]);
                    GameObject go;
                    if (existing != null)
                    {
                        go = existing.gameObject;
                    }
                    else
                    {
                        go = new GameObject(StripNames[i], typeof(RectTransform), typeof(Image));
                        go.transform.SetParent(transform, false);
                    }
                    bleedRects[i] = go.GetComponent<RectTransform>();
                    bleedStrips[i] = go.GetComponent<Image>();
                }
                if (bleedStrips[i].transform.GetSiblingIndex() != i)
                {
                    bleedStrips[i].transform.SetSiblingIndex(i);
                }
            }
        }

        private void ConfigureStrip(int index, bool shouldBeActive, Vector2 minAnchor, Vector2 maxAnchor)
        {
            Image strip = bleedStrips[index];
            RectTransform rt = bleedRects[index];
            if (strip == null || rt == null) return;

            if (strip.gameObject.activeSelf != shouldBeActive)
            {
                strip.gameObject.SetActive(shouldBeActive);
            }
            if (!shouldBeActive) return;

            rt.anchorMin = minAnchor;
            rt.anchorMax = maxAnchor;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private void SyncBleedAppearance(bool force)
        {
            if (rootImage == null) rootImage = GetComponent<Image>();
            if (rootImage == null) return;

            Color targetColor = hasBleedColorOverride ? bleedColorOverride : rootImage.color;
            if (!enableBackdropBleed || targetColor.a <= 0.005f)
            {
                lastBleedActive = false;
                for (int i = 0; i < bleedStrips.Length; i++)
                {
                    if (bleedStrips[i] != null && bleedStrips[i].gameObject.activeSelf)
                    {
                        bleedStrips[i].gameObject.SetActive(false);
                    }
                }
                return;
            }

            if (!lastBleedActive || bleedStrips[0] == null)
            {
                UpdateBackdropBleedStrips(lastAnchorMin, lastAnchorMax);
                return;
            }

            if (!force && lastSyncedEnabled == rootImage.enabled && lastSyncedColor == targetColor)
            {
                return;
            }

            lastSyncedEnabled = rootImage.enabled;
            lastSyncedColor = targetColor;

            for (int i = 0; i < bleedStrips.Length; i++)
            {
                Image strip = bleedStrips[i];
                if (strip == null) continue;
                strip.color = targetColor;
                strip.enabled = rootImage.enabled;
                strip.raycastTarget = rootImage.raycastTarget;
            }
        }
    }
}
