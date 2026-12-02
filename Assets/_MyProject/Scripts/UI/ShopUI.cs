using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

namespace MyProject.UI
{
    public enum CosmeticCategory
    {
        Skins = 0,
        Hats = 1,
        Trails = 2,
        Sky = 3
    }

    [System.Serializable]
    public class CatSkinItem
    {
        public string id;
        public string skinName;
        public Color tintColor;
        public int unlockScore;
        public int coinPrice;
        public string description;
        public CosmeticCategory category = CosmeticCategory.Skins;
    }

    public class ShopUI : MonoBehaviour
    {
        [Header("UI Panel References")]
        [SerializeField] private GameObject shopPanel;
        [SerializeField] private Text titleText;
        [SerializeField] private Text highScoreText;
        [SerializeField] private Text coinsText;
        [SerializeField] private Button backButton;

        private static readonly string[] LegacySkinCardIds = { "orange", "pink", "ninja", "gold", "cyan" };

        public static readonly List<CatSkinItem> AvailableSkins = new List<CatSkinItem>
        {
            new CatSkinItem { id = "orange", skinName = "Orange Tabby", tintColor = new Color(0.95f, 0.55f, 0.15f, 1f), unlockScore = 0, coinPrice = 0, description = "Classic ginger mackerel tabby with white socks.", category = CosmeticCategory.Skins },
            new CatSkinItem { id = "calico", skinName = "Calico Cat", tintColor = new Color(0.96f, 0.72f, 0.42f, 1f), unlockScore = 20, coinPrice = 30, description = "Lucky tri-color coat of snow white, orange & black.", category = CosmeticCategory.Skins },
            new CatSkinItem { id = "siamese", skinName = "Siamese Cat", tintColor = new Color(0.92f, 0.85f, 0.72f, 1f), unlockScore = 50, coinPrice = 60, description = "Regal cream coat with dark chocolate seal points.", category = CosmeticCategory.Skins },
            new CatSkinItem { id = "bengal", skinName = "Bengal Leopard", tintColor = new Color(0.12f, 0.85f, 0.45f, 1f), unlockScore = 75, coinPrice = 80, description = "Wild honey coat with dark rosettes & neon emerald eyes.", category = CosmeticCategory.Skins },
            new CatSkinItem { id = "russian_blue", skinName = "Russian Blue", tintColor = new Color(0.42f, 0.50f, 0.64f, 1f), unlockScore = 100, coinPrice = 120, description = "Plush silver-slate coat & vivid jade emerald eyes.", category = CosmeticCategory.Skins },
            new CatSkinItem { id = "persian", skinName = "Persian Snow", tintColor = new Color(0.94f, 0.94f, 0.96f, 1f), unlockScore = 130, coinPrice = 150, description = "Luxurious fluffy cloud fur with aristocratic copper eyes.", category = CosmeticCategory.Skins },
            new CatSkinItem { id = "maine_coon", skinName = "Maine Coon", tintColor = new Color(0.49f, 0.36f, 0.26f, 1f), unlockScore = 170, coinPrice = 190, description = "Giant lynx-tipped forest hunter built for soaring leaps.", category = CosmeticCategory.Skins },
            new CatSkinItem { id = "tuxedo", skinName = "Tuxedo Cat", tintColor = new Color(0.18f, 0.20f, 0.26f, 1f), unlockScore = 200, coinPrice = 200, description = "Dapper jet-black coat with a snowy white bib.", category = CosmeticCategory.Skins },
            new CatSkinItem { id = "lucky_cat", skinName = "Maneki-Neko", tintColor = new Color(0.92f, 0.18f, 0.22f, 1f), unlockScore = 250, coinPrice = 280, description = "Mythic 24K gold Maneki-Neko with scarlet bib & Koban coin.", category = CosmeticCategory.Skins }
        };

        public static readonly List<CatSkinItem> AvailableHats = new List<CatSkinItem>
        {
            new CatSkinItem { id = "none", skinName = "No Hat", tintColor = new Color(0.35f, 0.40f, 0.52f, 1f), unlockScore = 0, coinPrice = 0, description = "Natural feline ears in the wind.", category = CosmeticCategory.Hats },
            new CatSkinItem { id = "party", skinName = "Party Cone Hat", tintColor = new Color(0.96f, 0.35f, 0.70f, 1f), unlockScore = 25, coinPrice = 40, description = "Festive polka-dot celebration cone!", category = CosmeticCategory.Hats },
            new CatSkinItem { id = "chef", skinName = "Chef Toque", tintColor = new Color(0.96f, 0.96f, 0.98f, 1f), unlockScore = 40, coinPrice = 45, description = "Crisp white 5-star culinary toque for gourmet jump masters.", category = CosmeticCategory.Hats },
            new CatSkinItem { id = "ninja_band", skinName = "Shinobi Headband", tintColor = new Color(0.90f, 0.20f, 0.25f, 1f), unlockScore = 60, coinPrice = 75, description = "Flowing crimson headband of agility.", category = CosmeticCategory.Hats },
            new CatSkinItem { id = "wizard", skinName = "Wizard Star Hat", tintColor = new Color(0.36f, 0.25f, 0.63f, 1f), unlockScore = 90, coinPrice = 95, description = "Stitched midnight-violet cone woven with cosmic stardust.", category = CosmeticCategory.Hats },
            new CatSkinItem { id = "crown", skinName = "Royal Gold Crown", tintColor = new Color(1f, 0.84f, 0.16f, 1f), unlockScore = 120, coinPrice = 140, description = "Fit for the ruler of the rooftops!", category = CosmeticCategory.Hats },
            new CatSkinItem { id = "viking", skinName = "Viking Helmet", tintColor = new Color(0.63f, 0.47f, 0.25f, 1f), unlockScore = 160, coinPrice = 165, description = "Forged steel horned war cap of the fearless Nordic climber.", category = CosmeticCategory.Hats },
            new CatSkinItem { id = "pirate", skinName = "Pirate Captain Hat", tintColor = new Color(0.16f, 0.17f, 0.21f, 1f), unlockScore = 190, coinPrice = 200, description = "Golden-trimmed corsair bicorne with skull-and-crossbones.", category = CosmeticCategory.Hats },
            new CatSkinItem { id = "astro", skinName = "Space Cat Visor", tintColor = new Color(0.38f, 0.86f, 1f, 1f), unlockScore = 220, coinPrice = 220, description = "Pressurized bubble visor for orbit.", category = CosmeticCategory.Hats }
        };

        public static readonly List<CatSkinItem> AvailableTrails = new List<CatSkinItem>
        {
            new CatSkinItem { id = "none", skinName = "No Trail", tintColor = new Color(0.35f, 0.40f, 0.52f, 1f), unlockScore = 0, coinPrice = 0, description = "Stealthy steps with zero trace.", category = CosmeticCategory.Trails },
            new CatSkinItem { id = "mint", skinName = "Mint Breeze Trail", tintColor = new Color(0.31f, 0.89f, 0.63f, 1f), unlockScore = 20, coinPrice = 25, description = "Refreshing emerald breeze ribbon of crisp fresh herbs.", category = CosmeticCategory.Trails },
            new CatSkinItem { id = "sakura", skinName = "Sakura Petal Trail", tintColor = new Color(1f, 0.55f, 0.78f, 1f), unlockScore = 35, coinPrice = 50, description = "Soft pink blossom ribbon in flight.", category = CosmeticCategory.Trails },
            new CatSkinItem { id = "ember", skinName = "Ember Flame Trail", tintColor = new Color(1.0f, 0.38f, 0.12f, 1f), unlockScore = 60, coinPrice = 70, description = "Fierce volcanic flame jet burning behind each leap.", category = CosmeticCategory.Trails },
            new CatSkinItem { id = "starlight", skinName = "Golden Starlight", tintColor = new Color(1f, 0.84f, 0.15f, 1f), unlockScore = 90, coinPrice = 110, description = "Radiant golden comet tail.", category = CosmeticCategory.Trails },
            new CatSkinItem { id = "frost", skinName = "Frost Crystal Trail", tintColor = new Color(0.50f, 0.90f, 1.0f, 1f), unlockScore = 120, coinPrice = 130, description = "Sub-zero blizzard vortex leaving glittering ice crystals.", category = CosmeticCategory.Trails },
            new CatSkinItem { id = "cyber", skinName = "Cyber Neon Trail", tintColor = new Color(0.18f, 0.92f, 1f, 1f), unlockScore = 160, coinPrice = 180, description = "Electric cyan plasma stream.", category = CosmeticCategory.Trails },
            new CatSkinItem { id = "void", skinName = "Void Shadow Trail", tintColor = new Color(0.66f, 0.33f, 0.97f, 1f), unlockScore = 200, coinPrice = 210, description = "Abyssal singularity tear rippling with dark matter.", category = CosmeticCategory.Trails },
            new CatSkinItem { id = "rainbow", skinName = "Rainbow Nyan Trail", tintColor = new Color(1.0f, 0.40f, 0.70f, 1f), unlockScore = 260, coinPrice = 270, description = "Legendary technicolor candy comet ribbon.", category = CosmeticCategory.Trails }
        };

        public static readonly List<CatSkinItem> AvailableSkies = new List<CatSkinItem>
        {
            new CatSkinItem { id = "night", skinName = "Night Mode", tintColor = new Color(0.16f, 0.20f, 0.42f, 1f), unlockScore = 0, coinPrice = 0, description = "Cozy midnight alley, glowing neon windows & twilight aurora.", category = CosmeticCategory.Sky },
            new CatSkinItem { id = "day", skinName = "Day Mode", tintColor = new Color(0.24f, 0.68f, 0.98f, 1f), unlockScore = 40, coinPrice = 50, description = "Sunny morning alley, bright cerulean sky & fluffy white cloud sea.", category = CosmeticCategory.Sky },
            new CatSkinItem { id = "sunset", skinName = "Sunset Dusk Mode", tintColor = new Color(0.96f, 0.54f, 0.26f, 1f), unlockScore = 100, coinPrice = 100, description = "Warm golden hour dusk, glowing amber twilight and violet skyline.", category = CosmeticCategory.Sky }
        };

        private class CardView
        {
            public GameObject root;
            public Image cardBg;
            public Image iconSlotBg;
            public Image previewIcon;
            public Image cornerBadge;
            public Text nameText;
            public Text descText;
            public Button equipButton;
            public Text statusText;
        }

        private readonly List<Button> skinEquipButtons = new List<Button>();
        private readonly List<Text> skinStatusTexts = new List<Text>();
        private readonly List<CardView> cardViews = new List<CardView>();

        private CosmeticCategory activeCategory = CosmeticCategory.Skins;
        private int selectedSlotIndex = 0;

        private string previewOverrideSkinId;
        private string previewOverrideHatId;
        private string previewOverrideTrailId;
        private string previewOverrideSkyId;

        private Transform wardrobeCabinetTr;
        private Transform cabinetInnerTrayTr;
        private ScrollRect wardrobeScrollRect;
        private RectTransform gridContentRt;
        private GridLayoutGroup gridLayoutGroup;
        private ResponsiveGridSizer gridSizer;

        private Button tabSkinsBtn;
        private Button tabHatsBtn;
        private Button tabTrailsBtn;
        private Button tabSkyBtn;

        private Text headerCoinPillText;
        private RectTransform stageCatRoot;
        private Image stageSkyBackdropImg;
        private Image stageTrailPreviewImg;
        private Image stageCatBreedImg;
        private Image stageCatHatImg;
        private GameObject stageLockedOverlayGo;
        private Text stageLockedReqText;
        private Text stageCategoryTagText;
        private Text stageItemTitleText;
        private Text stageItemDescText;
        private Text loadoutSummaryText;

        private Button primaryActionButton;
        private Text primaryActionText;
        private Coroutine stageBounceCoroutine;

        private void Awake()
        {
            if (backButton != null)
            {
                backButton.onClick.AddListener(OnBackClicked);
            }
        }

        private void Update()
        {
            if (shopPanel != null && shopPanel.activeInHierarchy && stageCatRoot != null)
            {
                float bobY = Mathf.Sin(Time.unscaledTime * 3.4f) * 5.5f;
                stageCatRoot.anchoredPosition = new Vector2(0f, bobY);
            }
        }

        public void Show()
        {
            if (shopPanel != null)
            {
                shopPanel.SetActive(true);
            }

            previewOverrideSkinId = null;
            previewOverrideHatId = null;
            previewOverrideTrailId = null;
            previewOverrideSkyId = null;

            EnsureCosmeticTabsAndCards();
            SyncSelectedSlotToEquipped();
            RefreshUI();
            if (wardrobeScrollRect != null)
            {
                wardrobeScrollRect.verticalNormalizedPosition = 1f;
            }
        }

        public void Hide()
        {
            if (stageBounceCoroutine != null)
            {
                StopCoroutine(stageBounceCoroutine);
                stageBounceCoroutine = null;
            }
            if (stageCatRoot != null)
            {
                stageCatRoot.localScale = Vector3.one;
            }
            if (shopPanel != null)
            {
                shopPanel.SetActive(false);
            }
        }

        private void TriggerStageCatBounce()
        {
            if (stageCatRoot == null || !gameObject.activeInHierarchy) return;
            if (stageBounceCoroutine != null) StopCoroutine(stageBounceCoroutine);
            stageBounceCoroutine = StartCoroutine(StageCatBounceRoutine());
        }

        private System.Collections.IEnumerator StageCatBounceRoutine()
        {
            float elapsed = 0f;
            float p1 = 0.08f;
            float p2 = 0.14f;
            Vector3 squash = new Vector3(1.20f, 0.84f, 1f);
            Vector3 stretch = new Vector3(0.92f, 1.12f, 1f);

            while (elapsed < p1 && stageCatRoot != null)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / p1);
                stageCatRoot.localScale = Vector3.Lerp(squash, stretch, t);
                yield return null;
            }

            elapsed = 0f;
            while (elapsed < p2 && stageCatRoot != null)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / p2);
                stageCatRoot.localScale = Vector3.Lerp(stretch, Vector3.one, Mathf.Sin(t * Mathf.PI * 0.5f));
                yield return null;
            }

            if (stageCatRoot != null) stageCatRoot.localScale = Vector3.one;
            stageBounceCoroutine = null;
        }

        private void SyncSelectedSlotToEquipped()
        {
            List<CatSkinItem> items = GetActiveItemList();
            string equippedId = GetSelectedId(activeCategory);
            int idx = items.FindIndex(it => it.id == equippedId);
            selectedSlotIndex = idx >= 0 ? idx : 0;
        }

        private void EnsureCosmeticTabsAndCards()
        {
            if (shopPanel == null) return;

            // 0. Cozy Warm Wood Plank Cabin Backdrop & SafeArea Bleed
            UIStyleKit.ApplyWoodScreenBackdrop(shopPanel);

            // 1. Top Header Bar (Coral Back Button, Wooden Signboard Title, Golden Wood Fish Pill)
            EnsureHeaderBar();

            // 2. Live Cat Preview Stage at top of Wardrobe (Cream card + Wooden Viewport)
            EnsurePreviewStage();

            // 3. Central Wood-Framed Wardrobe Cabinet Box, Recessed Tray & ScrollRect
            EnsureWardrobeCabinet();

            // 4. Pastel Folder Tabs attached to top rim of WardrobeCabinet
            EnsureCategoryTabsBar();

            // 5. Responsive 3-Column Scrollable Grid Cards inside GridContent
            EnsureWardrobeGridCards();

            // 6. Bottom Chunky Mint/Gold Primary Action Button
            EnsurePrimaryActionButton();
        }

        private void EnsureWardrobeCabinet()
        {
            if (wardrobeCabinetTr == null)
            {
                Transform existing = shopPanel.transform.Find("WardrobeCabinet");
                if (existing == null)
                {
                    GameObject cabGo = new GameObject("WardrobeCabinet", typeof(RectTransform), typeof(Image));
                    cabGo.transform.SetParent(shopPanel.transform, false);
                    existing = cabGo.transform;
                }
                wardrobeCabinetTr = existing;
            }

            RectTransform cabRt = wardrobeCabinetTr.GetComponent<RectTransform>();
            cabRt.anchorMin = new Vector2(0.04f, 0f);
            cabRt.anchorMax = new Vector2(0.96f, 1f);
            cabRt.pivot = new Vector2(0.5f, 0.5f);
            cabRt.offsetMin = new Vector2(0f, 166f);
            cabRt.offsetMax = new Vector2(0f, -492f);

            Image cabImg = wardrobeCabinetTr.GetComponent<Image>();
            UIStyleKit.StyleWoodFrame(cabImg);
            cabImg.raycastTarget = false;

            // Remove/hide any legacy pagination bar from earlier layouts
            Transform legacyPageBar = wardrobeCabinetTr.Find("CabinetPageBar");
            if (legacyPageBar != null)
            {
                legacyPageBar.gameObject.SetActive(false);
            }

            // Recessed Inner Wood Tray filling the entire cabinet (no pagination footer needed!)
            Transform trayTr = wardrobeCabinetTr.Find("CabinetInnerTray");
            if (trayTr == null)
            {
                GameObject trayGo = new GameObject("CabinetInnerTray", typeof(RectTransform), typeof(Image));
                trayGo.transform.SetParent(wardrobeCabinetTr, false);
                trayTr = trayGo.transform;
            }
            cabinetInnerTrayTr = trayTr;

            RectTransform trayRt = trayTr.GetComponent<RectTransform>();
            trayRt.anchorMin = Vector2.zero;
            trayRt.anchorMax = Vector2.one;
            trayRt.pivot = new Vector2(0.5f, 0.5f);
            trayRt.offsetMin = new Vector2(14f, 14f);
            trayRt.offsetMax = new Vector2(-14f, -14f);

            Image trayImg = trayTr.GetComponent<Image>();
            UIStyleKit.StyleWoodTray(trayImg);
            trayImg.raycastTarget = false;

            EnsureWardrobeScrollView();
        }

        private void EnsureWardrobeScrollView()
        {
            if (cabinetInnerTrayTr == null) return;

            Transform scrollTr = cabinetInnerTrayTr.Find("WardrobeScrollView");
            if (scrollTr == null)
            {
                GameObject scrollGo = new GameObject("WardrobeScrollView", typeof(RectTransform), typeof(ScrollRect));
                scrollGo.transform.SetParent(cabinetInnerTrayTr, false);
                scrollTr = scrollGo.transform;
            }

            RectTransform scrollRt = scrollTr.GetComponent<RectTransform>();
            scrollRt.anchorMin = Vector2.zero;
            scrollRt.anchorMax = Vector2.one;
            scrollRt.offsetMin = new Vector2(6f, 6f);
            scrollRt.offsetMax = new Vector2(-6f, -6f);

            wardrobeScrollRect = scrollTr.GetComponent<ScrollRect>();
            wardrobeScrollRect.horizontal = false;
            wardrobeScrollRect.vertical = true;
            wardrobeScrollRect.movementType = ScrollRect.MovementType.Elastic;
            wardrobeScrollRect.elasticity = 0.1f;
            wardrobeScrollRect.inertia = true;
            wardrobeScrollRect.decelerationRate = 0.135f;
            wardrobeScrollRect.scrollSensitivity = 35f;

            Transform viewportTr = scrollTr.Find("Viewport");
            if (viewportTr == null)
            {
                GameObject vpGo = new GameObject("Viewport", typeof(RectTransform), typeof(Image), typeof(RectMask2D));
                vpGo.transform.SetParent(scrollTr, false);
                viewportTr = vpGo.transform;
            }
            RectTransform vpRt = viewportTr.GetComponent<RectTransform>();
            vpRt.anchorMin = Vector2.zero;
            vpRt.anchorMax = Vector2.one;
            vpRt.offsetMin = Vector2.zero;
            vpRt.offsetMax = Vector2.zero;

            Image vpImg = viewportTr.GetComponent<Image>();
            vpImg.sprite = null;
            vpImg.color = Color.clear;
            vpImg.raycastTarget = true;

            if (viewportTr.GetComponent<RectMask2D>() == null)
            {
                viewportTr.gameObject.AddComponent<RectMask2D>();
            }

            Transform contentTr = viewportTr.Find("GridContent");
            if (contentTr == null)
            {
                GameObject contentGo = new GameObject("GridContent", typeof(RectTransform), typeof(GridLayoutGroup), typeof(ContentSizeFitter), typeof(ResponsiveGridSizer));
                contentGo.transform.SetParent(viewportTr, false);
                contentTr = contentGo.transform;
            }

            gridContentRt = contentTr.GetComponent<RectTransform>();
            gridContentRt.anchorMin = new Vector2(0f, 1f);
            gridContentRt.anchorMax = new Vector2(1f, 1f);
            gridContentRt.pivot = new Vector2(0.5f, 1f);
            gridContentRt.anchoredPosition = Vector2.zero;
            gridContentRt.sizeDelta = Vector2.zero;

            gridLayoutGroup = contentTr.GetComponent<GridLayoutGroup>() ?? contentTr.gameObject.AddComponent<GridLayoutGroup>();
            gridLayoutGroup.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            gridLayoutGroup.constraintCount = 3;
            gridLayoutGroup.padding = new RectOffset(10, 10, 10, 14);
            gridLayoutGroup.spacing = new Vector2(14f, 14f);
            gridLayoutGroup.startCorner = GridLayoutGroup.Corner.UpperLeft;
            gridLayoutGroup.startAxis = GridLayoutGroup.Axis.Horizontal;
            gridLayoutGroup.childAlignment = TextAnchor.UpperCenter;

            ContentSizeFitter fitter = contentTr.GetComponent<ContentSizeFitter>() ?? contentTr.gameObject.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            gridSizer = contentTr.GetComponent<ResponsiveGridSizer>() ?? contentTr.gameObject.AddComponent<ResponsiveGridSizer>();
            gridSizer.Configure(vpRt, gridLayoutGroup, 3, 1.18f);

            wardrobeScrollRect.viewport = vpRt;
            wardrobeScrollRect.content = gridContentRt;
        }

        private void EnsureHeaderBar()
        {
            if (highScoreText != null)
            {
                highScoreText.gameObject.SetActive(false);
            }
            if (coinsText != null)
            {
                coinsText.gameObject.SetActive(false);
            }

            Transform coinPillTr = shopPanel.transform.Find("ShopCoinPill")
                ?? shopPanel.transform.Find("SubscreenHeaderBar/ShopCoinPill");
            if (coinPillTr == null)
            {
                GameObject pillGo = new GameObject("ShopCoinPill", typeof(RectTransform), typeof(Image));
                pillGo.transform.SetParent(shopPanel.transform, false);
                coinPillTr = pillGo.transform;

                GameObject txtGo = new GameObject("CoinValue", typeof(RectTransform), typeof(Text));
                txtGo.transform.SetParent(coinPillTr, false);
                RectTransform txtRt = txtGo.GetComponent<RectTransform>();
                txtRt.anchorMin = new Vector2(0.36f, 0f);
                txtRt.anchorMax = new Vector2(0.95f, 1f);
                txtRt.offsetMin = Vector2.zero;
                txtRt.offsetMax = Vector2.zero;

                headerCoinPillText = txtGo.GetComponent<Text>();
            }
            else if (headerCoinPillText == null)
            {
                headerCoinPillText = coinPillTr.Find("CoinValue")?.GetComponent<Text>();
            }

            Image pillImg = coinPillTr.GetComponent<Image>();
            UIStyleKit.StyleWoodCoinPill(pillImg);
            pillImg.raycastTarget = false;

            UIStyleKit.EnsureIconChild(
                coinPillTr,
                "FishIcon",
                UIStyleKit.GetFishIcon(),
                new Vector2(0.20f, 0.54f),
                new Vector2(36f, 36f),
                Color.white);

            if (headerCoinPillText != null)
            {
                UIStyleKit.StyleNumberText(headerCoinPillText, 28, UIStyleKit.TextOnDark, TextAnchor.MiddleLeft, onDarkBg: true);
            }

            RectTransform pillRt = coinPillTr.GetComponent<RectTransform>();
            pillRt.sizeDelta = new Vector2(236f, 68f);
            UIStyleKit.ConfigureSubscreenHeader(shopPanel.transform, backButton, titleText, "CAT WARDROBE", pillRt);
        }

        private void EnsurePreviewStage()
        {
            Transform stageTr = shopPanel.transform.Find("PreviewStage");
            if (stageTr == null)
            {
                GameObject stageGo = new GameObject("PreviewStage", typeof(RectTransform), typeof(Image));
                stageGo.transform.SetParent(shopPanel.transform, false);
                stageTr = stageGo.transform;
            }

            RectTransform stageRt = stageTr.GetComponent<RectTransform>();
            stageRt.anchorMin = new Vector2(0.04f, 1f);
            stageRt.anchorMax = new Vector2(0.96f, 1f);
            stageRt.pivot = new Vector2(0.5f, 1f);
            stageRt.anchoredPosition = new Vector2(0f, -130f);
            stageRt.sizeDelta = new Vector2(0f, 282f);

            Image stageImg = stageTr.GetComponent<Image>();
            UIStyleKit.StyleCreamCard(stageImg, goldHighlight: false);
            stageImg.raycastTarget = false;

            if (stageCatBreedImg != null && stageLockedOverlayGo != null)
            {
                return;
            }

            // Left Wooden Picture Frame Viewport
            Transform viewportTr = stageTr.Find("StageViewport");
            if (viewportTr == null)
            {
                GameObject vpGo = new GameObject("StageViewport", typeof(RectTransform), typeof(Image));
                vpGo.transform.SetParent(stageTr, false);
                viewportTr = vpGo.transform;
            }
            RectTransform vpRt = viewportTr.GetComponent<RectTransform>();
            vpRt.anchorMin = new Vector2(0.025f, 0.07f);
            vpRt.anchorMax = new Vector2(0.375f, 0.93f);
            vpRt.pivot = new Vector2(0.5f, 0.5f);
            vpRt.offsetMin = Vector2.zero;
            vpRt.offsetMax = Vector2.zero;

            Image vpImg = viewportTr.GetComponent<Image>();
            UIStyleKit.StyleWoodCubby(vpImg);

            // Sky Backdrop framed inside the wooden viewport border
            stageSkyBackdropImg = UIStyleKit.EnsureIconChild(
                viewportTr,
                "SkyBackdrop",
                BiomeManager.GetOrCreateSkyPreviewSprite("night"),
                new Vector2(0.5f, 0.5f),
                Vector2.zero,
                Color.white);
            RectTransform skyRt = stageSkyBackdropImg.rectTransform;
            skyRt.anchorMin = new Vector2(0.055f, 0.055f);
            skyRt.anchorMax = new Vector2(0.945f, 0.945f);
            skyRt.offsetMin = Vector2.zero;
            skyRt.offsetMax = Vector2.zero;
            stageSkyBackdropImg.preserveAspect = false;

            // Trail Aura Preview behind Cat
            stageTrailPreviewImg = UIStyleKit.EnsureIconChild(
                viewportTr,
                "TrailAura",
                UIStyleKit.GetTrailPreviewIcon("none"),
                new Vector2(0.27f, 0.45f),
                new Vector2(88f, 88f),
                Color.white);

            // Cat Composite Root (Breed + Hat)
            Transform catRootTr = viewportTr.Find("CatPreviewRoot");
            if (catRootTr == null)
            {
                GameObject catRootGo = new GameObject("CatPreviewRoot", typeof(RectTransform));
                catRootGo.transform.SetParent(viewportTr, false);
                catRootTr = catRootGo.transform;
            }
            stageCatRoot = catRootTr.GetComponent<RectTransform>();
            stageCatRoot.anchorMin = new Vector2(0.54f, 0.46f);
            stageCatRoot.anchorMax = new Vector2(0.54f, 0.46f);
            stageCatRoot.pivot = new Vector2(0.5f, 0.5f);
            stageCatRoot.sizeDelta = new Vector2(148f, 148f);

            stageCatBreedImg = UIStyleKit.EnsureIconChild(
                stageCatRoot,
                "CatBreedImg",
                PlayerController.GetOrCreateRuntimeBreedPreviewSprite("orange"),
                new Vector2(0.5f, 0.5f),
                new Vector2(144f, 144f),
                Color.white);

            Transform legacyHatTr = stageCatRoot.Find("CatHatImg");
            if (legacyHatTr != null)
            {
                legacyHatTr.SetParent(stageCatBreedImg.transform, false);
            }

            PlayerController.GetIdleHatPreviewPlacement("crown", out Vector2 initHatAnchor, out float initHatScale);
            float initHatSize = 144f * initHatScale;
            stageCatHatImg = UIStyleKit.EnsureIconChild(
                stageCatBreedImg.transform,
                "CatHatImg",
                PlayerController.GetOrCreateRuntimeHatSprite("crown"),
                initHatAnchor,
                new Vector2(initHatSize, initHatSize),
                Color.white);

            // Empty Locked Overlay inside StageViewport
            Transform lockOverlayTr = viewportTr.Find("StageLockedOverlay");
            if (lockOverlayTr == null)
            {
                GameObject lockGo = new GameObject("StageLockedOverlay", typeof(RectTransform), typeof(Image));
                lockGo.transform.SetParent(viewportTr, false);
                lockOverlayTr = lockGo.transform;

                RectTransform lRt = lockGo.GetComponent<RectTransform>();
                lRt.anchorMin = new Vector2(0.055f, 0.055f);
                lRt.anchorMax = new Vector2(0.945f, 0.945f);
                lRt.offsetMin = Vector2.zero;
                lRt.offsetMax = Vector2.zero;

                Image lBg = lockGo.GetComponent<Image>();
                UIStyleKit.StyleInsetSlot(lBg, new Color(0.28f, 0.17f, 0.10f, 0.96f));
                lBg.raycastTarget = false;

                UIStyleKit.EnsureIconChild(
                    lockOverlayTr,
                    "LockedPadlockIcon",
                    UIStyleKit.GetLockIcon(),
                    new Vector2(0.5f, 0.65f),
                    new Vector2(68f, 68f),
                    Color.white);

                GameObject lockTitleGo = new GameObject("LockedTitle", typeof(RectTransform), typeof(Text));
                lockTitleGo.transform.SetParent(lockOverlayTr, false);
                RectTransform ltRt = lockTitleGo.GetComponent<RectTransform>();
                ltRt.anchorMin = new Vector2(0.06f, 0.25f);
                ltRt.anchorMax = new Vector2(0.94f, 0.45f);
                ltRt.offsetMin = Vector2.zero;
                ltRt.offsetMax = Vector2.zero;
                Text ltTxt = lockTitleGo.GetComponent<Text>();
                ltTxt.text = "LOCKED";
                UIStyleKit.StyleHeaderText(ltTxt, 24, UIStyleKit.AccentGold, TextAnchor.MiddleCenter, addShadow: false);

                GameObject lockReqGo = new GameObject("LockedReqText", typeof(RectTransform), typeof(Text));
                lockReqGo.transform.SetParent(lockOverlayTr, false);
                RectTransform lrRt = lockReqGo.GetComponent<RectTransform>();
                lrRt.anchorMin = new Vector2(0.06f, 0.07f);
                lrRt.anchorMax = new Vector2(0.94f, 0.27f);
                lrRt.offsetMin = Vector2.zero;
                lrRt.offsetMax = Vector2.zero;
                stageLockedReqText = lockReqGo.GetComponent<Text>();
                UIStyleKit.StyleNumberText(stageLockedReqText, 17, UIStyleKit.TextOnDark, TextAnchor.MiddleCenter, onDarkBg: false);
            }
            else
            {
                stageLockedReqText = lockOverlayTr.Find("LockedReqText")?.GetComponent<Text>();
            }
            stageLockedOverlayGo = lockOverlayTr.gameObject;
            stageLockedOverlayGo.SetActive(false);

            // Right Info Column inside Cream PreviewStage (crisp dark brown readable text, zero harsh outlines!)
            stageCategoryTagText = EnsureStageText(stageTr, "CategoryTag", new Vector2(0.405f, 0.78f), new Vector2(0.975f, 0.92f), 18, UIStyleKit.TextMutedBrown, TextAnchor.MiddleLeft, FontStyle.Bold);
            stageItemTitleText = EnsureStageText(stageTr, "ItemTitle", new Vector2(0.405f, 0.56f), new Vector2(0.975f, 0.76f), 32, UIStyleKit.TextDarkBrown, TextAnchor.MiddleLeft, FontStyle.Bold);
            stageItemTitleText.resizeTextForBestFit = true;
            stageItemTitleText.resizeTextMinSize = 22;
            stageItemTitleText.resizeTextMaxSize = 34;

            stageItemDescText = EnsureStageText(stageTr, "ItemDesc", new Vector2(0.405f, 0.26f), new Vector2(0.975f, 0.55f), 20, UIStyleKit.TextDarkBrown, TextAnchor.MiddleLeft, FontStyle.Normal);
            stageItemDescText.horizontalOverflow = HorizontalWrapMode.Wrap;
            stageItemDescText.verticalOverflow = VerticalWrapMode.Truncate;

            loadoutSummaryText = EnsureStageText(stageTr, "LoadoutSummaryText", new Vector2(0.405f, 0.06f), new Vector2(0.975f, 0.24f), 17, UIStyleKit.TextMutedBrown, TextAnchor.MiddleLeft, FontStyle.Bold);
            loadoutSummaryText.resizeTextForBestFit = true;
            loadoutSummaryText.resizeTextMinSize = 13;
            loadoutSummaryText.resizeTextMaxSize = 17;
        }

        private Text EnsureStageText(Transform parent, string name, Vector2 minAnchor, Vector2 maxAnchor, int fontSize, Color color, TextAnchor align, FontStyle style)
        {
            Transform tr = parent.Find(name);
            if (tr == null)
            {
                GameObject go = new GameObject(name, typeof(RectTransform), typeof(Text));
                go.transform.SetParent(parent, false);
                tr = go.transform;
            }
            RectTransform rt = tr.GetComponent<RectTransform>();
            rt.anchorMin = minAnchor;
            rt.anchorMax = maxAnchor;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            Text txt = tr.GetComponent<Text>();
            UIStyleKit.StyleBodyText(txt, fontSize, color, align, style);
            return txt;
        }

        private void EnsureCategoryTabsBar()
        {
            if (wardrobeCabinetTr == null) return;

            Transform existingTabs = wardrobeCabinetTr.Find("CosmeticTabsBar");
            if (existingTabs == null)
            {
                Transform legacyTabs = shopPanel.transform.Find("CosmeticTabsBar");
                if (legacyTabs != null)
                {
                    Destroy(legacyTabs.gameObject);
                }

                GameObject tabsBar = new GameObject("CosmeticTabsBar", typeof(RectTransform));
                tabsBar.transform.SetParent(wardrobeCabinetTr, false);
                existingTabs = tabsBar.transform;
            }

            RectTransform barRt = existingTabs.GetComponent<RectTransform>();
            barRt.anchorMin = new Vector2(0f, 1f);
            barRt.anchorMax = new Vector2(1f, 1f);
            barRt.pivot = new Vector2(0.5f, 0f);
            barRt.anchoredPosition = new Vector2(0f, -6f);
            barRt.sizeDelta = new Vector2(0f, 74f);

            if (tabSkinsBtn == null)
            {
                Font font = UIStyleKit.GetReadableFont();
                tabSkinsBtn = CreateTabButton(existingTabs, font, "TabSkins", "BREEDS", UIStyleKit.GetWardrobeIcon(), 0, UIStyleKit.TabSkyBlue);
                tabHatsBtn = CreateTabButton(existingTabs, font, "TabHats", "HATS", UIStyleKit.GetHatIcon(), 1, UIStyleKit.TabHoneyGold);
                tabTrailsBtn = CreateTabButton(existingTabs, font, "TabTrails", "TRAILS", UIStyleKit.GetSparkleIcon(), 2, UIStyleKit.TabPeriwinkle);
                tabSkyBtn = CreateTabButton(existingTabs, font, "TabSky", "SKY", BiomeManager.GetOrCreateSkyPreviewSprite("day"), 3, UIStyleKit.TabCerulean);

                tabSkinsBtn.onClick.AddListener(() => SwitchCategory(CosmeticCategory.Skins));
                tabHatsBtn.onClick.AddListener(() => SwitchCategory(CosmeticCategory.Hats));
                tabTrailsBtn.onClick.AddListener(() => SwitchCategory(CosmeticCategory.Trails));
                tabSkyBtn.onClick.AddListener(() => SwitchCategory(CosmeticCategory.Sky));
            }
        }

        private Button CreateTabButton(Transform parent, Font font, string name, string label, Sprite iconSprite, int tabIndex, Color tabColor)
        {
            Transform existing = parent.Find(name);
            GameObject go = existing != null
                ? existing.gameObject
                : new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button), typeof(ButtonPressFeedback));
            go.transform.SetParent(parent, false);

            RectTransform rt = go.GetComponent<RectTransform>();
            float minX = tabIndex * 0.25f;
            float maxX = (tabIndex + 1) * 0.25f;
            rt.anchorMin = new Vector2(minX, 0f);
            rt.anchorMax = new Vector2(maxX, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.offsetMin = new Vector2(4f, 0f);
            rt.offsetMax = new Vector2(-4f, 0f);
            rt.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, 68f);

            Image img = go.GetComponent<Image>();
            Button btn = go.GetComponent<Button>();
            btn.targetGraphic = img;

            UIStyleKit.EnsureIconChild(
                go.transform,
                "TabIcon",
                iconSprite,
                new Vector2(0.20f, 0.52f),
                new Vector2(32f, 32f),
                Color.white);

            Transform lblTr = go.transform.Find("Label");
            GameObject txtGo = lblTr != null ? lblTr.gameObject : new GameObject("Label", typeof(RectTransform), typeof(Text));
            txtGo.transform.SetParent(go.transform, false);
            RectTransform txtRt = txtGo.GetComponent<RectTransform>();
            txtRt.anchorMin = new Vector2(0.35f, 0.10f);
            txtRt.anchorMax = new Vector2(0.95f, 0.92f);
            txtRt.offsetMin = Vector2.zero;
            txtRt.offsetMax = Vector2.zero;

            Text txt = txtGo.GetComponent<Text>();
            txt.font = font;
            txt.text = label;
            UIStyleKit.StyleButtonText(txt, 21, UIStyleKit.TextDarkBrown, useDisplayFont: false, addOutline: false);
            txt.alignment = TextAnchor.MiddleLeft;

            UIStyleKit.StyleTabButton(btn, false, tabColor);
            return btn;
        }

        private void EnsureWardrobeGridCards()
        {
            if (wardrobeCabinetTr == null) return;
            Transform cardContainer = gridContentRt != null
                ? (Transform)gridContentRt
                : (cabinetInnerTrayTr != null ? cabinetInnerTrayTr : wardrobeCabinetTr);

            if (cardViews.Count == 0)
            {
                List<Transform> existingCards = new List<Transform>();
                for (int i = 0; i < AvailableSkins.Count; i++)
                {
                    Transform cardTr = cardContainer.Find($"SkinCard_{AvailableSkins[i].id}")
                        ?? (cabinetInnerTrayTr != null ? cabinetInnerTrayTr.Find($"SkinCard_{AvailableSkins[i].id}") : null)
                        ?? wardrobeCabinetTr.Find($"SkinCard_{AvailableSkins[i].id}")
                        ?? shopPanel.transform.Find($"SkinCard_{AvailableSkins[i].id}");
                    if (cardTr == null && i < LegacySkinCardIds.Length)
                    {
                        cardTr = cardContainer.Find($"SkinCard_{LegacySkinCardIds[i]}")
                            ?? (cabinetInnerTrayTr != null ? cabinetInnerTrayTr.Find($"SkinCard_{LegacySkinCardIds[i]}") : null)
                            ?? wardrobeCabinetTr.Find($"SkinCard_{LegacySkinCardIds[i]}")
                            ?? shopPanel.transform.Find($"SkinCard_{LegacySkinCardIds[i]}");
                    }
                    if (cardTr != null)
                    {
                        existingCards.Add(cardTr);
                    }
                }

                for (int i = 0; i < existingCards.Count; i++)
                {
                    CardView cv = BuildOrUpgradeGridCard(existingCards[i], cardViews.Count);
                    cardViews.Add(cv);
                }

                if (cardViews.Count == 0)
                {
                    GameObject fallbackCard = CreateFallbackCardObject(cardContainer, 0);
                    cardViews.Add(BuildOrUpgradeGridCard(fallbackCard.transform, 0));
                }
            }

            EnsureWardrobeCardPoolCount(AvailableSkins.Count);
        }

        private void EnsureWardrobeCardPoolCount(int neededCount)
        {
            if (cardViews.Count == 0) return;
            Transform cardContainer = gridContentRt != null
                ? (Transform)gridContentRt
                : (cabinetInnerTrayTr != null ? cabinetInnerTrayTr : wardrobeCabinetTr);

            while (cardViews.Count < neededCount)
            {
                GameObject clonedGo = Instantiate(cardViews[0].root, cardContainer);
                clonedGo.name = $"SkinCard_Slot_{cardViews.Count}";
                CardView clonedCv = BuildOrUpgradeGridCard(clonedGo.transform, cardViews.Count);
                cardViews.Add(clonedCv);
            }
        }

        private static GameObject CreateFallbackCardObject(Transform parent, int index)
        {
            GameObject cardGo = new GameObject($"SkinCard_Slot_{index}", typeof(RectTransform), typeof(Image));
            cardGo.transform.SetParent(parent, false);

            GameObject colorGo = new GameObject("ColorPreview", typeof(RectTransform), typeof(Image));
            colorGo.transform.SetParent(cardGo.transform, false);

            GameObject nameGo = new GameObject("SkinName", typeof(RectTransform), typeof(Text));
            nameGo.transform.SetParent(cardGo.transform, false);

            GameObject descGo = new GameObject("SkinDesc", typeof(RectTransform), typeof(Text));
            descGo.transform.SetParent(cardGo.transform, false);

            GameObject eqBtnGo = new GameObject("EquipButton", typeof(RectTransform), typeof(Image), typeof(Button));
            eqBtnGo.transform.SetParent(cardGo.transform, false);
            GameObject eqTxtGo = new GameObject("Label", typeof(RectTransform), typeof(Text));
            eqTxtGo.transform.SetParent(eqBtnGo.transform, false);
            RectTransform eqTxtRt = eqTxtGo.GetComponent<RectTransform>();
            eqTxtRt.anchorMin = Vector2.zero;
            eqTxtRt.anchorMax = Vector2.one;
            eqTxtRt.offsetMin = Vector2.zero;
            eqTxtRt.offsetMax = Vector2.zero;

            return cardGo;
        }

        private CardView BuildOrUpgradeGridCard(Transform cardTr, int itemIndex)
        {
            Transform cardContainer = gridContentRt != null
                ? (Transform)gridContentRt
                : (cabinetInnerTrayTr != null ? cabinetInnerTrayTr : wardrobeCabinetTr);
            if (cardContainer != null && cardTr.parent != cardContainer)
            {
                cardTr.SetParent(cardContainer, false);
            }

            CardView cv = new CardView
            {
                root = cardTr.gameObject,
                cardBg = cardTr.GetComponent<Image>(),
                previewIcon = cardTr.Find("ColorPreview")?.GetComponent<Image>(),
                nameText = cardTr.Find("SkinName")?.GetComponent<Text>(),
                descText = cardTr.Find("SkinDesc")?.GetComponent<Text>(),
                equipButton = cardTr.Find("EquipButton")?.GetComponent<Button>(),
                statusText = cardTr.Find("EquipButton")?.GetComponentInChildren<Text>(true)
            };

            Button rootBtn = cardTr.GetComponent<Button>();
            if (rootBtn == null)
            {
                rootBtn = cardTr.gameObject.AddComponent<Button>();
                rootBtn.targetGraphic = cv.cardBg;
            }
            if (cardTr.GetComponent<ButtonPressFeedback>() == null)
            {
                cardTr.gameObject.AddComponent<ButtonPressFeedback>();
            }
            rootBtn.onClick.RemoveAllListeners();
            int capturedIndex = itemIndex;
            rootBtn.onClick.AddListener(() => OnCardTileSelected(capturedIndex));

            Transform slotTr = cardTr.Find("IconSlot");
            if (slotTr == null)
            {
                GameObject slotGo = new GameObject("IconSlot", typeof(RectTransform), typeof(Image));
                slotGo.transform.SetParent(cardTr, false);
                slotTr = slotGo.transform;
                if (cv.previewIcon != null)
                {
                    slotTr.SetSiblingIndex(cv.previewIcon.transform.GetSiblingIndex());
                }
            }
            cv.iconSlotBg = slotTr.GetComponent<Image>();
            UIStyleKit.StyleWoodCubby(cv.iconSlotBg);
            cv.iconSlotBg.raycastTarget = false;

            cv.cornerBadge = UIStyleKit.EnsureIconChild(
                cardTr,
                "CornerBadge",
                UIStyleKit.GetCheckIcon(),
                new Vector2(0.87f, 0.86f),
                new Vector2(32f, 32f),
                Color.white);

            if (cv.equipButton != null)
            {
                cv.equipButton.onClick.RemoveAllListeners();
                cv.equipButton.enabled = false;
                ButtonPressFeedback bpf = cv.equipButton.GetComponent<ButtonPressFeedback>();
                if (bpf != null) bpf.enabled = false;
                Image btnBg = cv.equipButton.GetComponent<Image>();
                if (btnBg != null) btnBg.enabled = false;
            }

            ConfigureGridCardChildren(cv);
            return cv;
        }

        private void ConfigureGridCardChildren(CardView cv)
        {
            if (cv == null || cv.root == null) return;
            Transform cardContainer = gridContentRt != null
                ? (Transform)gridContentRt
                : (cabinetInnerTrayTr != null ? cabinetInnerTrayTr : wardrobeCabinetTr);
            if (cardContainer != null && cv.root.transform.parent != cardContainer)
            {
                cv.root.transform.SetParent(cardContainer, false);
            }

            RectTransform rt = cv.root.GetComponent<RectTransform>();
            if (rt != null)
            {
                rt.localScale = Vector3.one;
            }

            if (cv.nameText != null)
            {
                RectTransform nameRt = cv.nameText.GetComponent<RectTransform>();
                if (nameRt != null)
                {
                    nameRt.anchorMin = new Vector2(0.06f, 0.77f);
                    nameRt.anchorMax = new Vector2(0.82f, 0.95f);
                    nameRt.pivot = new Vector2(0.5f, 0.5f);
                    nameRt.offsetMin = Vector2.zero;
                    nameRt.offsetMax = Vector2.zero;
                }
                UIStyleKit.StyleBodyText(cv.nameText, 20, UIStyleKit.TextDarkBrown, TextAnchor.MiddleCenter, FontStyle.Bold);
                cv.nameText.resizeTextForBestFit = true;
                cv.nameText.resizeTextMinSize = 13;
                cv.nameText.resizeTextMaxSize = 20;
            }

            if (cv.descText != null)
            {
                cv.descText.gameObject.SetActive(false);
            }

            if (cv.iconSlotBg != null)
            {
                RectTransform slotRt = cv.iconSlotBg.GetComponent<RectTransform>();
                slotRt.anchorMin = new Vector2(0.13f, 0.21f);
                slotRt.anchorMax = new Vector2(0.87f, 0.75f);
                slotRt.pivot = new Vector2(0.5f, 0.5f);
                slotRt.offsetMin = Vector2.zero;
                slotRt.offsetMax = Vector2.zero;
            }

            if (cv.previewIcon != null)
            {
                RectTransform iconRt = cv.previewIcon.GetComponent<RectTransform>();
                if (iconRt != null)
                {
                    iconRt.anchorMin = new Vector2(0.19f, 0.25f);
                    iconRt.anchorMax = new Vector2(0.81f, 0.71f);
                    iconRt.pivot = new Vector2(0.5f, 0.5f);
                    iconRt.offsetMin = Vector2.zero;
                    iconRt.offsetMax = Vector2.zero;
                }
                cv.previewIcon.preserveAspect = true;
                cv.previewIcon.raycastTarget = false;
            }

            if (cv.equipButton != null)
            {
                RectTransform btnRt = cv.equipButton.GetComponent<RectTransform>();
                if (btnRt != null)
                {
                    btnRt.anchorMin = new Vector2(0.05f, 0.04f);
                    btnRt.anchorMax = new Vector2(0.95f, 0.19f);
                    btnRt.pivot = new Vector2(0.5f, 0.5f);
                    btnRt.offsetMin = Vector2.zero;
                    btnRt.offsetMax = Vector2.zero;
                }
                Image btnImg = cv.equipButton.GetComponent<Image>();
                if (btnImg != null) btnImg.enabled = false;
                cv.equipButton.enabled = false;
            }

            if (cv.statusText != null)
            {
                RectTransform stRt = cv.statusText.GetComponent<RectTransform>();
                if (stRt != null)
                {
                    stRt.anchorMin = Vector2.zero;
                    stRt.anchorMax = Vector2.one;
                    stRt.offsetMin = Vector2.zero;
                    stRt.offsetMax = Vector2.zero;
                }
                UIStyleKit.StyleNumberText(cv.statusText, 16, UIStyleKit.TextDarkBrown, TextAnchor.MiddleCenter);
                cv.statusText.horizontalOverflow = HorizontalWrapMode.Wrap;
                cv.statusText.resizeTextForBestFit = true;
                cv.statusText.resizeTextMinSize = 11;
                cv.statusText.resizeTextMaxSize = 17;
            }
        }

        private void EnsurePrimaryActionButton()
        {
            Transform actionTr = shopPanel.transform.Find("PrimaryActionButton");
            if (actionTr == null)
            {
                GameObject go = new GameObject("PrimaryActionButton", typeof(RectTransform), typeof(Image), typeof(Button), typeof(ButtonPressFeedback));
                go.transform.SetParent(shopPanel.transform, false);
                actionTr = go.transform;

                GameObject txtGo = new GameObject("Label", typeof(RectTransform), typeof(Text));
                txtGo.transform.SetParent(actionTr, false);
                RectTransform txtRt = txtGo.GetComponent<RectTransform>();
                txtRt.anchorMin = Vector2.zero;
                txtRt.anchorMax = Vector2.one;
                txtRt.sizeDelta = Vector2.zero;
            }

            RectTransform rt = actionTr.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.04f, 0f);
            rt.anchorMax = new Vector2(0.96f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = new Vector2(0f, 56f);
            rt.sizeDelta = new Vector2(0f, 92f);

            primaryActionButton = actionTr.GetComponent<Button>();
            primaryActionText = actionTr.GetComponentInChildren<Text>(true);
            if (primaryActionText != null)
            {
                UIStyleKit.StyleButtonText(primaryActionText, 30, UIStyleKit.TextOnDark, useDisplayFont: true, addOutline: true);
                primaryActionText.resizeTextForBestFit = true;
                primaryActionText.resizeTextMinSize = 18;
                primaryActionText.resizeTextMaxSize = 34;
            }

            primaryActionButton.onClick.RemoveAllListeners();
            primaryActionButton.onClick.AddListener(OnPrimaryActionClicked);
        }

        public void SwitchCategory(CosmeticCategory category)
        {
            activeCategory = category;
            SyncSelectedSlotToEquipped();
            AudioManager.Instance?.PlayClick();
            Haptics.Light();
            RefreshUI();
            if (wardrobeScrollRect != null)
            {
                wardrobeScrollRect.verticalNormalizedPosition = 1f;
            }
            if (stageCatBreedImg != null && stageCatBreedImg.gameObject.activeSelf)
            {
                TriggerStageCatBounce();
            }
        }

        private List<CatSkinItem> GetActiveItemList()
        {
            switch (activeCategory)
            {
                case CosmeticCategory.Hats: return AvailableHats;
                case CosmeticCategory.Trails: return AvailableTrails;
                case CosmeticCategory.Sky: return AvailableSkies;
                case CosmeticCategory.Skins:
                default: return AvailableSkins;
            }
        }

        private string GetSelectedId(CosmeticCategory category)
        {
            switch (category)
            {
                case CosmeticCategory.Hats:
                    return PlayerPrefs.GetString(PlayerController.SELECTED_HAT_KEY, "none");
                case CosmeticCategory.Trails:
                    return PlayerPrefs.GetString(PlayerController.SELECTED_TRAIL_KEY, "none");
                case CosmeticCategory.Sky:
                    return PlayerPrefs.GetString(BiomeManager.SELECTED_SKY_KEY, "night");
                case CosmeticCategory.Skins:
                default:
                    return PlayerController.NormalizeSkinId(PlayerPrefs.GetString(PlayerController.SELECTED_SKIN_KEY, "orange"));
            }
        }

        private static string GetLegacySkinId(string id)
        {
            switch (id)
            {
                case "calico": return "pink";
                case "siamese": return "ninja";
                case "russian_blue": return "gold";
                case "tuxedo": return "cyan";
                default: return id;
            }
        }

        private string GetUnlockPrefKey(CosmeticCategory category, string id)
        {
            switch (category)
            {
                case CosmeticCategory.Hats: return "CatClimb_HatUnlocked_" + id;
                case CosmeticCategory.Trails: return "CatClimb_TrailUnlocked_" + id;
                case CosmeticCategory.Sky: return "CatClimb_SkyUnlocked_" + id;
                case CosmeticCategory.Skins:
                default: return "CatClimb_SkinUnlocked_" + id;
            }
        }

        private bool IsItemUnlocked(CosmeticCategory category, CatSkinItem item, int currentHighScore)
        {
            if (item == null) return false;
            string unlockKey = GetUnlockPrefKey(category, item.id);
            string legacyId = GetLegacySkinId(item.id);
            string legacyUnlockKey = GetUnlockPrefKey(category, legacyId);
            bool savedUnlock = false;
            var save = SaveData.Current;
            if (category == CosmeticCategory.Hats) savedUnlock = save.unlockedHats != null && save.unlockedHats.Contains(item.id);
            else if (category == CosmeticCategory.Trails) savedUnlock = save.unlockedTrails != null && save.unlockedTrails.Contains(item.id);
            else if (category == CosmeticCategory.Sky) savedUnlock = save.unlockedSkies != null && save.unlockedSkies.Contains(item.id);
            else savedUnlock = save.unlockedSkins != null && (save.unlockedSkins.Contains(item.id) || save.unlockedSkins.Contains(legacyId));

            return (item.unlockScore == 0 && item.coinPrice == 0)
                || (item.unlockScore > 0 && currentHighScore >= item.unlockScore)
                || (PlayerPrefs.GetInt(unlockKey, 0) == 1)
                || (PlayerPrefs.GetInt(legacyUnlockKey, 0) == 1)
                || savedUnlock;
        }

        public void RefreshUI()
        {
            EnsureCosmeticTabsAndCards();

            int currentHighScore = GameManager.Instance != null ? GameManager.Instance.BestMeters : PlayerPrefs.GetInt(GameManager.BEST_METERS_KEY, 0);
            int totalCoins = GameManager.Instance != null ? GameManager.Instance.TotalCoins : PlayerPrefs.GetInt(GameManager.COINS_KEY, 0);

            if (highScoreText != null)
            {
                highScoreText.text = $"BEST: {currentHighScore}m   •   FISH COINS: {totalCoins}";
            }

            if (coinsText != null)
            {
                coinsText.text = $"FISH COINS: {totalCoins}";
            }

            if (headerCoinPillText != null)
            {
                headerCoinPillText.text = $"{totalCoins}";
            }

            UpdateTabHighlight(tabSkinsBtn, activeCategory == CosmeticCategory.Skins, UIStyleKit.TabSkyBlue);
            UpdateTabHighlight(tabHatsBtn, activeCategory == CosmeticCategory.Hats, UIStyleKit.TabHoneyGold);
            UpdateTabHighlight(tabTrailsBtn, activeCategory == CosmeticCategory.Trails, UIStyleKit.TabPeriwinkle);
            UpdateTabHighlight(tabSkyBtn, activeCategory == CosmeticCategory.Sky, UIStyleKit.TabCerulean);

            List<CatSkinItem> items = GetActiveItemList();
            EnsureWardrobeCardPoolCount(items.Count);

            if (selectedSlotIndex < 0 || selectedSlotIndex >= items.Count)
            {
                selectedSlotIndex = 0;
            }

            string equippedId = GetSelectedId(activeCategory);

            for (int i = 0; i < cardViews.Count; i++)
            {
                CardView cv = cardViews[i];
                if (cv == null || cv.root == null) continue;

                if (i >= items.Count)
                {
                    cv.root.SetActive(false);
                    continue;
                }

                cv.root.SetActive(true);
                CatSkinItem item = items[i];

                if (cv.nameText != null) cv.nameText.text = item.skinName;
                if (cv.descText != null) cv.descText.text = item.description;

                bool isUnlocked = IsItemUnlocked(activeCategory, item, currentHighScore);
                bool isEquipped = equippedId == item.id;
                bool isSelected = i == selectedSlotIndex;

                if (cv.previewIcon != null)
                {
                    cv.previewIcon.preserveAspect = true;
                    cv.previewIcon.raycastTarget = false;

                    if (activeCategory == CosmeticCategory.Skins)
                    {
                        Sprite skinSp = PlayerController.GetOrCreateRuntimeBreedPreviewSprite(item.id);
                        cv.previewIcon.sprite = skinSp;
                        cv.previewIcon.color = isUnlocked
                            ? (skinSp != null ? Color.white : item.tintColor)
                            : new Color(0.56f, 0.50f, 0.44f, 0.86f);
                    }
                    else if (activeCategory == CosmeticCategory.Hats)
                    {
                        if (item.id != "none")
                        {
                            Sprite hatSp = PlayerController.GetOrCreateRuntimeHatSprite(item.id);
                            cv.previewIcon.sprite = hatSp;
                            cv.previewIcon.color = isUnlocked
                                ? (hatSp != null ? Color.white : item.tintColor)
                                : new Color(0.56f, 0.50f, 0.44f, 0.86f);
                        }
                        else
                        {
                            cv.previewIcon.sprite = UIStyleKit.GetHatIcon();
                            cv.previewIcon.color = new Color(0.70f, 0.62f, 0.54f, 0.72f);
                        }
                    }
                    else if (activeCategory == CosmeticCategory.Sky)
                    {
                        Sprite skySp = BiomeManager.GetOrCreateSkyPreviewSprite(item.id);
                        cv.previewIcon.sprite = skySp;
                        cv.previewIcon.color = isUnlocked
                            ? (skySp != null ? Color.white : item.tintColor)
                            : new Color(0.56f, 0.50f, 0.44f, 0.86f);
                    }
                    else
                    {
                        cv.previewIcon.sprite = UIStyleKit.GetTrailPreviewIcon(item.id);
                        cv.previewIcon.color = isUnlocked
                            ? Color.white
                            : new Color(0.56f, 0.50f, 0.44f, 0.86f);
                    }
                }

                if (cv.cardBg != null)
                {
                    if (isEquipped)
                    {
                        cv.cardBg.sprite = UIStyleKit.GetGoldCreamCardSprite();
                    }
                    else if (isSelected)
                    {
                        cv.cardBg.sprite = UIStyleKit.GetSelectedCreamCardSprite();
                    }
                    else
                    {
                        cv.cardBg.sprite = UIStyleKit.GetCreamCardSprite();
                    }
                    cv.cardBg.type = Image.Type.Sliced;
                    cv.cardBg.color = Color.white;
                }

                if (cv.cornerBadge != null)
                {
                    if (isEquipped)
                    {
                        cv.cornerBadge.gameObject.SetActive(true);
                        cv.cornerBadge.sprite = UIStyleKit.GetCheckIcon();
                        cv.cornerBadge.color = Color.white;
                    }
                    else if (!isUnlocked)
                    {
                        cv.cornerBadge.gameObject.SetActive(true);
                        cv.cornerBadge.sprite = UIStyleKit.GetLockIcon();
                        cv.cornerBadge.color = Color.white;
                    }
                    else
                    {
                        cv.cornerBadge.gameObject.SetActive(false);
                    }
                }

                if (cv.statusText != null)
                {
                    if (isEquipped)
                    {
                        cv.statusText.text = "EQUIPPED";
                        cv.statusText.color = UIStyleKit.AccentMintDark;
                    }
                    else if (isUnlocked)
                    {
                        cv.statusText.text = "OWNED";
                        cv.statusText.color = UIStyleKit.TextDarkBrown;
                    }
                    else if (totalCoins >= item.coinPrice)
                    {
                        cv.statusText.text = $"{item.coinPrice} FISH • {item.unlockScore}m";
                        cv.statusText.color = UIStyleKit.AccentGoldDark;
                    }
                    else
                    {
                        cv.statusText.text = $"{item.coinPrice} FISH • {item.unlockScore}m";
                        cv.statusText.color = UIStyleKit.TextMutedBrown;
                    }
                }

                if (cv.equipButton != null)
                {
                    cv.equipButton.enabled = false;
                    Image btnImg = cv.equipButton.GetComponent<Image>();
                    if (btnImg != null) btnImg.enabled = false;
                }
            }

            gridSizer?.RefreshCellSize();
            if (gridContentRt != null)
            {
                LayoutRebuilder.ForceRebuildLayoutImmediate(gridContentRt);
            }

            UpdatePreviewStageAndPrimaryAction(items, currentHighScore, totalCoins);
        }

        private void UpdatePreviewStageAndPrimaryAction(List<CatSkinItem> items, int currentHighScore, int totalCoins)
        {
            if (items == null || items.Count == 0) return;

            CatSkinItem focusedItem = items[Mathf.Clamp(selectedSlotIndex, 0, items.Count - 1)];
            bool isUnlocked = IsItemUnlocked(activeCategory, focusedItem, currentHighScore);
            bool isEquipped = GetSelectedId(activeCategory) == focusedItem.id;

            if (!isUnlocked)
            {
                if (stageSkyBackdropImg != null) stageSkyBackdropImg.gameObject.SetActive(false);
                if (stageTrailPreviewImg != null) stageTrailPreviewImg.gameObject.SetActive(false);
                if (stageCatBreedImg != null) stageCatBreedImg.gameObject.SetActive(false);
                if (stageCatHatImg != null) stageCatHatImg.gameObject.SetActive(false);

                if (stageLockedOverlayGo != null)
                {
                    stageLockedOverlayGo.SetActive(true);
                }
                if (stageLockedReqText != null)
                {
                    stageLockedReqText.text = focusedItem.unlockScore > 0
                        ? $"{focusedItem.coinPrice} FISH  OR  {focusedItem.unlockScore}m"
                        : $"{focusedItem.coinPrice} FISH";
                }
                if (loadoutSummaryText != null)
                {
                    loadoutSummaryText.text = "UNLOCK THIS ITEM TO PREVIEW & EQUIP";
                }
            }
            else
            {
                if (stageLockedOverlayGo != null)
                {
                    stageLockedOverlayGo.SetActive(false);
                }

                string equippedSkin = GetSelectedId(CosmeticCategory.Skins);
                string equippedHat = GetSelectedId(CosmeticCategory.Hats);
                string equippedTrail = GetSelectedId(CosmeticCategory.Trails);
                string equippedSky = GetSelectedId(CosmeticCategory.Sky);

                string showSkin = activeCategory == CosmeticCategory.Skins ? focusedItem.id : equippedSkin;
                string showHat = activeCategory == CosmeticCategory.Hats ? focusedItem.id : equippedHat;
                string showTrail = activeCategory == CosmeticCategory.Trails ? focusedItem.id : equippedTrail;
                string showSky = activeCategory == CosmeticCategory.Sky ? focusedItem.id : equippedSky;

                if (stageSkyBackdropImg != null)
                {
                    stageSkyBackdropImg.gameObject.SetActive(true);
                    stageSkyBackdropImg.sprite = BiomeManager.GetOrCreateSkyPreviewSprite(showSky);
                    stageSkyBackdropImg.color = Color.white;
                }

                if (stageTrailPreviewImg != null)
                {
                    stageTrailPreviewImg.gameObject.SetActive(showTrail != "none");
                    stageTrailPreviewImg.sprite = UIStyleKit.GetTrailPreviewIcon(showTrail);
                }

                if (stageCatBreedImg != null)
                {
                    stageCatBreedImg.gameObject.SetActive(true);
                    stageCatBreedImg.sprite = PlayerController.GetOrCreateRuntimeBreedPreviewSprite(showSkin);
                    stageCatBreedImg.color = Color.white;
                    stageCatBreedImg.preserveAspect = true;
                    stageCatBreedImg.rectTransform.sizeDelta = new Vector2(144f, 144f);
                }

                if (stageCatHatImg != null)
                {
                    bool hasHat = showHat != "none";
                    stageCatHatImg.gameObject.SetActive(hasHat);
                    if (hasHat)
                    {
                        Sprite hatSp = (PlayerController.Instance != null)
                            ? PlayerController.Instance.GetHatSprite(showHat)
                            : PlayerController.GetOrCreateRuntimeHatSprite(showHat);
                        stageCatHatImg.sprite = hatSp;
                        stageCatHatImg.color = Color.white;

                        PlayerController.GetIdleHatPreviewPlacement(showHat, out Vector2 hatAnchor, out float hatRelScale);
                        RectTransform hatRt = stageCatHatImg.rectTransform;
                        if (hatRt != null)
                        {
                            float catCanvasSize = (stageCatBreedImg != null && stageCatBreedImg.rectTransform.sizeDelta.x > 0f)
                                ? stageCatBreedImg.rectTransform.sizeDelta.x
                                : 144f;
                            float hatPixelSize = catCanvasSize * hatRelScale;
                            hatRt.anchorMin = hatAnchor;
                            hatRt.anchorMax = hatAnchor;
                            hatRt.pivot = new Vector2(0.5f, 0.5f);
                            hatRt.anchoredPosition = Vector2.zero;
                            hatRt.sizeDelta = new Vector2(hatPixelSize, hatPixelSize);
                        }
                    }
                }

                if (loadoutSummaryText != null)
                {
                    string skinTitle = AvailableSkins.Find(s => s.id == showSkin)?.skinName ?? "Orange Tabby";
                    string hatTitle = AvailableHats.Find(h => h.id == showHat)?.skinName ?? "No Hat";
                    string trailTitle = AvailableTrails.Find(t => t.id == showTrail)?.skinName ?? "No Trail";
                    string skyTitle = AvailableSkies.Find(k => k.id == showSky)?.skinName ?? "Night Mode";
                    loadoutSummaryText.text = $"STAGE: {skinTitle}  •  {hatTitle}  •  {trailTitle}  •  {skyTitle}";
                }
            }

            if (stageCategoryTagText != null)
            {
                string statusBadge = isEquipped
                    ? "EQUIPPED"
                    : (isUnlocked ? "UNLOCKED" : "LOCKED");
                stageCategoryTagText.text = $"{activeCategory.ToString().ToUpperInvariant()}  •  {statusBadge}  •  BEST: {currentHighScore}m";
            }

            if (stageItemTitleText != null)
            {
                stageItemTitleText.text = focusedItem.skinName.ToUpperInvariant();
            }

            if (stageItemDescText != null)
            {
                stageItemDescText.text = focusedItem.description;
            }

            if (primaryActionButton != null && primaryActionText != null)
            {
                if (isEquipped)
                {
                    UIStyleKit.StyleButton(primaryActionButton, UIStyleKit.AccentMint);
                    ColorBlock cb = primaryActionButton.colors;
                    cb.disabledColor = Color.white;
                    primaryActionButton.colors = cb;
                    primaryActionText.text = "EQUIPPED";
                    UIStyleKit.StyleButtonText(primaryActionText, 34, UIStyleKit.TextOnDark, useDisplayFont: true, addOutline: true);
                    primaryActionButton.interactable = false;
                }
                else if (isUnlocked)
                {
                    UIStyleKit.StyleButton(primaryActionButton, UIStyleKit.AccentMint);
                    primaryActionText.text = "EQUIP";
                    UIStyleKit.StyleButtonText(primaryActionText, 34, UIStyleKit.TextOnDark, useDisplayFont: true, addOutline: true);
                    primaryActionButton.interactable = true;
                }
                else if (totalCoins >= focusedItem.coinPrice)
                {
                    UIStyleKit.StyleButton(primaryActionButton, UIStyleKit.AccentGold);
                    primaryActionText.text = $"BUY & EQUIP  •  {focusedItem.coinPrice} FISH";
                    UIStyleKit.StyleButtonText(primaryActionText, 28, UIStyleKit.TextDarkBrown, useDisplayFont: false, addOutline: false);
                    primaryActionButton.interactable = true;
                }
                else
                {
                    UIStyleKit.StyleButton(primaryActionButton, UIStyleKit.BtnDisabled);
                    primaryActionText.text = $"UNLOCK AT {focusedItem.unlockScore}m OR {focusedItem.coinPrice} FISH";
                    UIStyleKit.StyleButtonText(primaryActionText, 22, UIStyleKit.TextOnDark, useDisplayFont: false, addOutline: true);
                    primaryActionButton.interactable = false;
                }
            }
        }

        private void UpdateTabHighlight(Button tabBtn, bool isActive, Color activeColor)
        {
            if (tabBtn == null) return;
            UIStyleKit.StyleTabButton(tabBtn, isActive, activeColor);

            RectTransform rt = tabBtn.GetComponent<RectTransform>();
            if (rt != null)
            {
                rt.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, isActive ? 74f : 64f);
            }
        }

        private void ApplyPreviewOverride(CosmeticCategory category, string itemId)
        {
            switch (category)
            {
                case CosmeticCategory.Skins: previewOverrideSkinId = itemId; break;
                case CosmeticCategory.Hats: previewOverrideHatId = itemId; break;
                case CosmeticCategory.Trails: previewOverrideTrailId = itemId; break;
                case CosmeticCategory.Sky: previewOverrideSkyId = itemId; break;
            }
        }

        private void OnCardTileSelected(int itemIndex)
        {
            List<CatSkinItem> items = GetActiveItemList();
            if (itemIndex < 0 || itemIndex >= items.Count) return;

            selectedSlotIndex = itemIndex;
            CatSkinItem item = items[itemIndex];
            ApplyPreviewOverride(activeCategory, item.id);

            AudioManager.Instance?.PlayClick();
            Haptics.Light();
            RefreshUI();
            if (stageCatBreedImg != null && stageCatBreedImg.gameObject.activeSelf)
            {
                TriggerStageCatBounce();
            }
        }

        private void OnPrimaryActionClicked()
        {
            List<CatSkinItem> items = GetActiveItemList();
            if (selectedSlotIndex < 0 || selectedSlotIndex >= items.Count) return;
            OnCosmeticItemClicked(items[selectedSlotIndex]);
        }

        private void OnCardSlotClicked(int itemIndex)
        {
            List<CatSkinItem> items = GetActiveItemList();
            if (itemIndex < 0 || itemIndex >= items.Count) return;

            selectedSlotIndex = itemIndex;
            CatSkinItem item = items[itemIndex];
            ApplyPreviewOverride(activeCategory, item.id);
            OnCosmeticItemClicked(item);
        }

        private void OnCosmeticItemClicked(CatSkinItem item)
        {
            int currentHighScore = GameManager.Instance != null ? GameManager.Instance.BestMeters : PlayerPrefs.GetInt(GameManager.BEST_METERS_KEY, 0);
            string unlockKey = GetUnlockPrefKey(item.category, item.id);
            var save = SaveData.Current;
            bool isUnlocked = IsItemUnlocked(item.category, item, currentHighScore);

            if (isUnlocked)
            {
                Haptics.Light();
                EquipItem(item.category, item.id, playEquipSound: true);
            }
            else if (GameManager.Instance != null && GameManager.Instance.TrySpendCoins(item.coinPrice))
            {
                PlayerPrefs.SetInt(unlockKey, 1);
                if (item.category == CosmeticCategory.Hats)
                {
                    if (!save.unlockedHats.Contains(item.id)) save.unlockedHats.Add(item.id);
                }
                else if (item.category == CosmeticCategory.Trails)
                {
                    if (!save.unlockedTrails.Contains(item.id)) save.unlockedTrails.Add(item.id);
                }
                else if (item.category == CosmeticCategory.Sky)
                {
                    if (!save.unlockedSkies.Contains(item.id)) save.unlockedSkies.Add(item.id);
                }
                else
                {
                    if (!save.unlockedSkins.Contains(item.id)) save.unlockedSkins.Add(item.id);
                }
                SaveData.MarkDirty();
                SaveData.Flush();
                AudioManager.Instance?.PlayPurchase();
                Haptics.DoublePulse();
                EquipItem(item.category, item.id, playEquipSound: false);
            }
            else
            {
                AudioManager.Instance?.PlayError();
                Haptics.Warning();
                ApplyPreviewOverride(item.category, item.id);
                RefreshUI();
            }
        }

        public void OnSkinCardClicked(string skinId, int coinPrice, int unlockScore)
        {
            string normalized = PlayerController.NormalizeSkinId(skinId);
            CatSkinItem item = AvailableSkins.Find(s => s.id == normalized);
            if (item != null)
            {
                OnCosmeticItemClicked(item);
            }
        }

        private void EquipItem(CosmeticCategory category, string itemId, bool playEquipSound = true)
        {
            var save = SaveData.Current;
            switch (category)
            {
                case CosmeticCategory.Hats:
                    PlayerPrefs.SetString(PlayerController.SELECTED_HAT_KEY, itemId);
                    save.selectedHat = itemId;
                    previewOverrideHatId = itemId;
                    break;
                case CosmeticCategory.Trails:
                    PlayerPrefs.SetString(PlayerController.SELECTED_TRAIL_KEY, itemId);
                    save.selectedTrail = itemId;
                    previewOverrideTrailId = itemId;
                    break;
                case CosmeticCategory.Sky:
                    PlayerPrefs.SetString(BiomeManager.SELECTED_SKY_KEY, itemId);
                    save.selectedSky = itemId;
                    previewOverrideSkyId = itemId;
                    break;
                case CosmeticCategory.Skins:
                default:
                    PlayerPrefs.SetString(PlayerController.SELECTED_SKIN_KEY, itemId);
                    save.selectedSkin = itemId;
                    previewOverrideSkinId = itemId;
                    break;
            }
            SaveData.MarkDirty();
            SaveData.Flush();

            if (category == CosmeticCategory.Sky)
            {
                if (BiomeManager.Instance != null)
                {
                    BiomeManager.Instance.ApplySelectedSkyTheme();
                }
                else
                {
                    BiomeManager bm = Object.FindFirstObjectByType<BiomeManager>();
                    if (bm != null) bm.ApplySelectedSkyTheme();
                }
            }
            else if (PlayerController.Instance != null)
            {
                PlayerController.Instance.ApplySelectedSkin();
            }
            else
            {
                PlayerController player = Object.FindFirstObjectByType<PlayerController>();
                if (player != null)
                {
                    player.ApplySelectedSkin();
                }
            }

            if (playEquipSound)
            {
                AudioManager.Instance?.PlayEquip();
            }

            RefreshUI();
            TriggerStageCatBounce();
        }

        public void SelectSkin(string skinId)
        {
            EquipItem(CosmeticCategory.Skins, skinId);
        }

        private void OnBackClicked()
        {
            AudioManager.Instance?.PlayClick();
            Hide();
            if (UIManager.Instance != null)
            {
                UIManager.Instance.HideShop();
            }
        }

        public void RegisterSkinCard(Button equipBtn, Text statusTxt, string skinId)
        {
            skinEquipButtons.Add(equipBtn);
            skinStatusTexts.Add(statusTxt);

            int slotIndex = skinEquipButtons.Count - 1;
            if (equipBtn != null)
            {
                equipBtn.onClick.RemoveAllListeners();
                equipBtn.onClick.AddListener(() => OnCardSlotClicked(slotIndex));
            }
        }
    }
}
