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
        Sky = 3,
        Upgrades = 4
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

        public bool IsOpen => shopPanel != null && shopPanel.activeSelf;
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

        private class UpgradeRowView
        {
            public GameObject root;
            public Image cardBg;
            public Image iconImg;
            public Text titleText;
            public Text levelText;
            public Text statText;
            public Image[] pipImages;
            public Button buyButton;
            public Text buyBtnTopText;
            public Text buyBtnCostText;
            public Image buyBtnFishIcon;
            public Image buyBtnCheckIcon;
        }

        private const float UPGRADE_CARD_HEIGHT = 270f;

        private readonly List<Button> skinEquipButtons = new List<Button>();
        private readonly List<Text> skinStatusTexts = new List<Text>();
        private readonly List<CardView> cardViews = new List<CardView>();
        private readonly List<UpgradeRowView> upgradeRowViews = new List<UpgradeRowView>();

        private CosmeticCategory activeCategory = CosmeticCategory.Skins;
        private int selectedSlotIndex = 0;
        private int selectedUpgradeIndex = 0;

        private string previewOverrideSkinId;
        private string previewOverrideHatId;
        private string previewOverrideTrailId;
        private string previewOverrideSkyId;

        private Transform wardrobeCabinetTr;
        private Transform cabinetInnerTrayTr;
        private ScrollRect wardrobeScrollRect;
        private RectTransform gridContentRt;
        private RectTransform upgradesContentRt;
        private GridLayoutGroup gridLayoutGroup;
        private ResponsiveGridSizer gridSizer;

        private Button tabSkinsBtn;
        private Button tabHatsBtn;
        private Button tabTrailsBtn;
        private Button tabSkyBtn;
        private Button tabUpgradesBtn;
        private GameObject upgradeTabBadgeGo;
        private Text upgradeTabBadgeText;

        private Text headerCoinPillText;
        private RectTransform stageCatRoot;
        private Image stageSkyBackdropImg;
        private Image stageTrailPreviewImg;
        private Image stageCatBreedImg;
        private Image stageCatHatImg;
        private GameObject stageLockedOverlayGo;
        private Text stageLockedReqText;
        private GameObject stageUpgradeViewGo;
        private RectTransform stageUpgradeIconRt;
        private Image stageUpgradeIconImg;
        private Image stageUpgradeGlowImg;
        private Text stageUpgradeLevelText;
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
            if (shopPanel != null && shopPanel.activeInHierarchy)
            {
                float bobY = Mathf.Sin(Time.unscaledTime * 3.4f) * 5.5f;
                if (activeCategory == CosmeticCategory.Upgrades && stageUpgradeIconRt != null)
                {
                    stageUpgradeIconRt.anchoredPosition = new Vector2(0f, bobY);
                }
                else if (stageCatRoot != null)
                {
                    stageCatRoot.anchoredPosition = new Vector2(0f, bobY);
                }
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
            if (activeCategory != CosmeticCategory.Upgrades)
            {
                SyncSelectedSlotToEquipped();
            }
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
            if (stageUpgradeIconRt != null)
            {
                stageUpgradeIconRt.localScale = Vector3.one;
            }
            if (shopPanel != null)
            {
                shopPanel.SetActive(false);
            }
        }

        private RectTransform GetActiveStageBounceTarget()
        {
            return activeCategory == CosmeticCategory.Upgrades ? stageUpgradeIconRt : stageCatRoot;
        }

        private void TriggerStageCatBounce()
        {
            RectTransform target = GetActiveStageBounceTarget();
            if (target == null || !gameObject.activeInHierarchy) return;
            if (stageBounceCoroutine != null) StopCoroutine(stageBounceCoroutine);
            stageBounceCoroutine = StartCoroutine(StageCatBounceRoutine(target));
        }

        private System.Collections.IEnumerator StageCatBounceRoutine(RectTransform target)
        {
            float elapsed = 0f;
            float p1 = 0.08f;
            float p2 = 0.14f;
            Vector3 squash = new Vector3(1.20f, 0.84f, 1f);
            Vector3 stretch = new Vector3(0.92f, 1.12f, 1f);

            while (elapsed < p1 && target != null)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / p1);
                target.localScale = Vector3.Lerp(squash, stretch, t);
                yield return null;
            }

            elapsed = 0f;
            while (elapsed < p2 && target != null)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / p2);
                target.localScale = Vector3.Lerp(stretch, Vector3.one, Mathf.Sin(t * Mathf.PI * 0.5f));
                yield return null;
            }

            if (target != null) target.localScale = Vector3.one;
            stageBounceCoroutine = null;
        }

        private void SyncSelectedSlotToEquipped()
        {
            List<CatSkinItem> items = GetActiveItemList();
            string equippedId = GetSelectedId(activeCategory);
            int idx = items.FindIndex(it => it.id == equippedId);
            selectedSlotIndex = idx >= 0 ? idx : 0;
        }

        public void EnsureShopLayoutForTest(GameObject panelOverride = null)
        {
            if (shopPanel == null)
            {
                shopPanel = panelOverride != null ? panelOverride : gameObject;
            }
            EnsureCosmeticTabsAndCards();
            RefreshUI();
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

            EnsureCategoryTabsBar();

            // 5. Responsive 3-Column Scrollable Grid Cards inside GridContent
            EnsureWardrobeGridCards();

            // 6. Scrollable Permanent Power Upgrade Cards inside UpgradesContent
            EnsureUpgradeRows();

            // 7. Bottom Chunky Mint/Gold Primary Action Button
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

            Transform upgTr = viewportTr.Find("UpgradesContent");
            if (upgTr == null)
            {
                GameObject upgGo = new GameObject("UpgradesContent", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
                upgGo.transform.SetParent(viewportTr, false);
                upgTr = upgGo.transform;
            }

            upgradesContentRt = upgTr.GetComponent<RectTransform>();
            upgradesContentRt.anchorMin = new Vector2(0f, 1f);
            upgradesContentRt.anchorMax = new Vector2(1f, 1f);
            upgradesContentRt.pivot = new Vector2(0.5f, 1f);
            upgradesContentRt.anchoredPosition = Vector2.zero;
            upgradesContentRt.sizeDelta = Vector2.zero;

            VerticalLayoutGroup vlg = upgTr.GetComponent<VerticalLayoutGroup>() ?? upgTr.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(12, 12, 14, 18);
            vlg.spacing = 18f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;
            vlg.childAlignment = TextAnchor.UpperCenter;

            ContentSizeFitter upgFitter = upgTr.GetComponent<ContentSizeFitter>() ?? upgTr.gameObject.AddComponent<ContentSizeFitter>();
            upgFitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            upgFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            wardrobeScrollRect.viewport = vpRt;
            wardrobeScrollRect.content = activeCategory == CosmeticCategory.Upgrades ? upgradesContentRt : gridContentRt;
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
            string headerTitle = activeCategory == CosmeticCategory.Upgrades ? Loc.Get("shop_title_power") : Loc.Get("shop_title_wardrobe");
            UIStyleKit.ConfigureSubscreenHeader(shopPanel.transform, backButton, titleText, headerTitle, pillRt);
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

            if (stageCatBreedImg != null && stageLockedOverlayGo != null && stageUpgradeViewGo != null)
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

            if (stageCatBreedImg != null && stageLockedOverlayGo != null)
            {
                EnsureStageUpgradeView(viewportTr);
                return;
            }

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
                ltTxt.text = Loc.Get("shop_locked");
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

            EnsureStageUpgradeView(viewportTr);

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

        private void EnsureStageUpgradeView(Transform viewportTr)
        {
            if (viewportTr == null) return;

            Transform upgViewTr = viewportTr.Find("StageUpgradeView");
            if (upgViewTr == null)
            {
                GameObject upgViewGo = new GameObject("StageUpgradeView", typeof(RectTransform), typeof(Image));
                upgViewGo.transform.SetParent(viewportTr, false);
                upgViewTr = upgViewGo.transform;
            }
            stageUpgradeViewGo = upgViewTr.gameObject;

            RectTransform uvRt = upgViewTr.GetComponent<RectTransform>();
            uvRt.anchorMin = new Vector2(0.055f, 0.055f);
            uvRt.anchorMax = new Vector2(0.945f, 0.945f);
            uvRt.offsetMin = Vector2.zero;
            uvRt.offsetMax = Vector2.zero;

            Image uvBg = upgViewTr.GetComponent<Image>();
            UIStyleKit.StyleInsetSlot(uvBg, new Color(0.24f, 0.14f, 0.08f, 1f));
            uvBg.raycastTarget = false;

            Transform glowTr = upgViewTr.Find("StageUpgradeGlow");
            if (glowTr == null)
            {
                GameObject glowGo = new GameObject("StageUpgradeGlow", typeof(RectTransform), typeof(Image));
                glowGo.transform.SetParent(upgViewTr, false);
                glowTr = glowGo.transform;
            }
            RectTransform glowRt = glowTr.GetComponent<RectTransform>();
            glowRt.anchorMin = new Vector2(0.5f, 0.58f);
            glowRt.anchorMax = new Vector2(0.5f, 0.58f);
            glowRt.pivot = new Vector2(0.5f, 0.5f);
            glowRt.anchoredPosition = Vector2.zero;
            glowRt.sizeDelta = new Vector2(142f, 142f);

            stageUpgradeGlowImg = glowTr.GetComponent<Image>();
            stageUpgradeGlowImg.sprite = UIStyleKit.GetCreamPillSprite();
            stageUpgradeGlowImg.type = Image.Type.Sliced;
            stageUpgradeGlowImg.color = Color.Lerp(UIStyleKit.WoodCubbyBg, UIStyleKit.AccentGold, 0.35f);
            stageUpgradeGlowImg.raycastTarget = false;

            Transform iconAnchorTr = upgViewTr.Find("StageUpgradeIconAnchor");
            if (iconAnchorTr == null)
            {
                GameObject iaGo = new GameObject("StageUpgradeIconAnchor", typeof(RectTransform));
                iaGo.transform.SetParent(upgViewTr, false);
                iconAnchorTr = iaGo.transform;
            }
            RectTransform iaRt = iconAnchorTr.GetComponent<RectTransform>();
            iaRt.anchorMin = new Vector2(0.5f, 0.58f);
            iaRt.anchorMax = new Vector2(0.5f, 0.58f);
            iaRt.pivot = new Vector2(0.5f, 0.5f);
            iaRt.anchoredPosition = Vector2.zero;
            iaRt.sizeDelta = new Vector2(116f, 116f);

            stageUpgradeIconImg = UIStyleKit.EnsureIconChild(
                iconAnchorTr,
                "StageUpgradeIcon",
                UIStyleKit.GetUpgradeIcon(),
                new Vector2(0.5f, 0.5f),
                new Vector2(112f, 112f),
                Color.white);
            stageUpgradeIconRt = stageUpgradeIconImg != null ? stageUpgradeIconImg.rectTransform : null;

            Transform lvlPillTr = upgViewTr.Find("StageUpgradeLevelPill");
            if (lvlPillTr == null)
            {
                GameObject pillGo = new GameObject("StageUpgradeLevelPill", typeof(RectTransform), typeof(Image));
                pillGo.transform.SetParent(upgViewTr, false);
                lvlPillTr = pillGo.transform;

                GameObject lvlTxtGo = new GameObject("LevelText", typeof(RectTransform), typeof(Text));
                lvlTxtGo.transform.SetParent(lvlPillTr, false);
                RectTransform ltRt = lvlTxtGo.GetComponent<RectTransform>();
                ltRt.anchorMin = Vector2.zero;
                ltRt.anchorMax = Vector2.one;
                ltRt.offsetMin = new Vector2(6f, 0f);
                ltRt.offsetMax = new Vector2(-6f, 0f);
                stageUpgradeLevelText = lvlTxtGo.GetComponent<Text>();
            }
            else if (stageUpgradeLevelText == null)
            {
                stageUpgradeLevelText = lvlPillTr.Find("LevelText")?.GetComponent<Text>();
            }

            RectTransform lvlPillRt = lvlPillTr.GetComponent<RectTransform>();
            lvlPillRt.anchorMin = new Vector2(0.10f, 0.06f);
            lvlPillRt.anchorMax = new Vector2(0.90f, 0.25f);
            lvlPillRt.offsetMin = Vector2.zero;
            lvlPillRt.offsetMax = Vector2.zero;

            Image lvlPillImg = lvlPillTr.GetComponent<Image>();
            UIStyleKit.StyleCreamPill(lvlPillImg);
            lvlPillImg.raycastTarget = false;

            if (stageUpgradeLevelText != null)
            {
                UIStyleKit.StyleNumberText(stageUpgradeLevelText, 19, UIStyleKit.TextDarkBrown, TextAnchor.MiddleCenter);
                stageUpgradeLevelText.resizeTextForBestFit = true;
                stageUpgradeLevelText.resizeTextMinSize = 13;
                stageUpgradeLevelText.resizeTextMaxSize = 20;
            }

            stageUpgradeViewGo.SetActive(false);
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

            Font font = UIStyleKit.GetReadableFont();
            bool bindListeners = (tabSkinsBtn == null);
            tabSkinsBtn = CreateTabButton(existingTabs, font, "TabSkins", Loc.Get("shop_tab_skins"), UIStyleKit.GetWardrobeIcon(), 0, UIStyleKit.TabSkyBlue);
            tabHatsBtn = CreateTabButton(existingTabs, font, "TabHats", Loc.Get("shop_tab_hats"), UIStyleKit.GetHatIcon(), 1, UIStyleKit.TabHoneyGold);
            tabTrailsBtn = CreateTabButton(existingTabs, font, "TabTrails", Loc.Get("shop_tab_trails"), UIStyleKit.GetSparkleIcon(), 2, UIStyleKit.TabPeriwinkle);
            tabSkyBtn = CreateTabButton(existingTabs, font, "TabSky", Loc.Get("shop_tab_sky"), BiomeManager.GetOrCreateSkyPreviewSprite("day"), 3, UIStyleKit.TabCerulean);
            bool bindUpgradesListener = (tabUpgradesBtn == null);
            tabUpgradesBtn = CreateTabButton(existingTabs, font, "TabUpgrades", Loc.Get("shop_tab_power"), UIStyleKit.GetUpgradeIcon(), 4, UIStyleKit.TabMintGreen);

            if (bindListeners)
            {
                tabSkinsBtn.onClick.RemoveAllListeners();
                tabSkinsBtn.onClick.AddListener(() => SwitchCategory(CosmeticCategory.Skins));
                tabHatsBtn.onClick.RemoveAllListeners();
                tabHatsBtn.onClick.AddListener(() => SwitchCategory(CosmeticCategory.Hats));
                tabTrailsBtn.onClick.RemoveAllListeners();
                tabTrailsBtn.onClick.AddListener(() => SwitchCategory(CosmeticCategory.Trails));
                tabSkyBtn.onClick.RemoveAllListeners();
                tabSkyBtn.onClick.AddListener(() => SwitchCategory(CosmeticCategory.Sky));
            }
            if (bindUpgradesListener && tabUpgradesBtn != null)
            {
                tabUpgradesBtn.onClick.RemoveAllListeners();
                tabUpgradesBtn.onClick.AddListener(() => SwitchCategory(CosmeticCategory.Upgrades));
            }

            if (tabUpgradesBtn != null)
            {
                Transform badgeTr = tabUpgradesBtn.transform.Find("UpgradeTabBadge");
                if (badgeTr == null)
                {
                    GameObject bGo = new GameObject("UpgradeTabBadge", typeof(RectTransform), typeof(Image));
                    bGo.transform.SetParent(tabUpgradesBtn.transform, false);
                    badgeTr = bGo.transform;

                    GameObject bTxtGo = new GameObject("BadgeText", typeof(RectTransform), typeof(Text));
                    bTxtGo.transform.SetParent(badgeTr, false);
                    RectTransform btRt = bTxtGo.GetComponent<RectTransform>();
                    btRt.anchorMin = Vector2.zero;
                    btRt.anchorMax = Vector2.one;
                    btRt.offsetMin = Vector2.zero;
                    btRt.offsetMax = Vector2.zero;
                    upgradeTabBadgeText = bTxtGo.GetComponent<Text>();
                }
                else if (upgradeTabBadgeText == null)
                {
                    upgradeTabBadgeText = badgeTr.Find("BadgeText")?.GetComponent<Text>();
                }

                RectTransform brt = badgeTr.GetComponent<RectTransform>();
                brt.anchorMin = new Vector2(0.86f, 0.86f);
                brt.anchorMax = new Vector2(0.86f, 0.86f);
                brt.pivot = new Vector2(0.5f, 0.5f);
                brt.anchoredPosition = Vector2.zero;
                brt.sizeDelta = new Vector2(28f, 28f);

                Image bImg = badgeTr.GetComponent<Image>();
                bImg.sprite = UIStyleKit.GetColoredButtonSprite(UIStyleKit.AccentCoral);
                bImg.type = Image.Type.Sliced;
                bImg.color = Color.white;
                bImg.raycastTarget = false;

                if (upgradeTabBadgeText != null)
                {
                    upgradeTabBadgeText.text = "!";
                    upgradeTabBadgeText.raycastTarget = false;
                    UIStyleKit.StyleNumberText(upgradeTabBadgeText, 18, UIStyleKit.TextOnDark, TextAnchor.MiddleCenter, onDarkBg: true);
                }

                upgradeTabBadgeGo = badgeTr.gameObject;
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
            const float tabWidth = 0.20f;
            float minX = tabIndex * tabWidth;
            float maxX = (tabIndex + 1) * tabWidth;
            rt.anchorMin = new Vector2(minX, 0f);
            rt.anchorMax = new Vector2(maxX, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.offsetMin = new Vector2(3f, 0f);
            rt.offsetMax = new Vector2(-3f, 0f);
            rt.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, 68f);

            Image img = go.GetComponent<Image>();
            Button btn = go.GetComponent<Button>();
            btn.targetGraphic = img;

            UIStyleKit.EnsureIconChild(
                go.transform,
                "TabIcon",
                iconSprite,
                new Vector2(0.17f, 0.52f),
                new Vector2(26f, 26f),
                Color.white);

            Transform lblTr = go.transform.Find("Label");
            GameObject txtGo = lblTr != null ? lblTr.gameObject : new GameObject("Label", typeof(RectTransform), typeof(Text));
            txtGo.transform.SetParent(go.transform, false);
            RectTransform txtRt = txtGo.GetComponent<RectTransform>();
            txtRt.anchorMin = new Vector2(0.30f, 0.08f);
            txtRt.anchorMax = new Vector2(0.96f, 0.92f);
            txtRt.offsetMin = Vector2.zero;
            txtRt.offsetMax = Vector2.zero;

            Text txt = txtGo.GetComponent<Text>();
            txt.font = font;
            txt.text = label;
            UIStyleKit.StyleButtonText(txt, 18, UIStyleKit.TextDarkBrown, useDisplayFont: false, addOutline: false);
            txt.alignment = TextAnchor.MiddleLeft;
            txt.resizeTextForBestFit = true;
            txt.resizeTextMinSize = 12;
            txt.resizeTextMaxSize = 19;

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

        private void EnsureUpgradeRows()
        {
            if (upgradesContentRt == null) return;

            for (int i = 0; i < PermanentUpgrades.All.Length; i++)
            {
                UpgradeDefinition def = PermanentUpgrades.All[i];
                if (i < upgradeRowViews.Count && upgradeRowViews[i] != null && upgradeRowViews[i].root != null)
                {
                    if (upgradeRowViews[i].root.transform.parent != upgradesContentRt)
                    {
                        upgradeRowViews[i].root.transform.SetParent(upgradesContentRt, false);
                    }
                    continue;
                }

                Transform existing = upgradesContentRt.Find($"UpgradeCard_{def.id}");
                UpgradeRowView rowView = existing != null
                    ? BindExistingUpgradeRow(existing, i)
                    : CreateUpgradeRow(upgradesContentRt, def, i);

                if (i < upgradeRowViews.Count)
                {
                    upgradeRowViews[i] = rowView;
                }
                else
                {
                    upgradeRowViews.Add(rowView);
                }
            }
        }

        private UpgradeRowView BindExistingUpgradeRow(Transform cardTr, int rowIndex)
        {
            UpgradeRowView rv = new UpgradeRowView
            {
                root = cardTr.gameObject,
                cardBg = cardTr.GetComponent<Image>(),
                iconImg = cardTr.Find("IconCubby/UpgradeIcon")?.GetComponent<Image>(),
                titleText = cardTr.Find("UpgradeTitle")?.GetComponent<Text>(),
                levelText = cardTr.Find("UpgradeLevel")?.GetComponent<Text>(),
                statText = cardTr.Find("UpgradeStat")?.GetComponent<Text>(),
                pipImages = new Image[PermanentUpgrades.MAX_LEVEL],
                buyButton = cardTr.Find("BuyUpgradeBtn")?.GetComponent<Button>(),
                buyBtnTopText = cardTr.Find("BuyUpgradeBtn/TopLabel")?.GetComponent<Text>(),
                buyBtnCostText = cardTr.Find("BuyUpgradeBtn/CostLabel")?.GetComponent<Text>(),
                buyBtnFishIcon = cardTr.Find("BuyUpgradeBtn/FishIcon")?.GetComponent<Image>(),
                buyBtnCheckIcon = cardTr.Find("BuyUpgradeBtn/CheckIcon")?.GetComponent<Image>()
            };
            Transform pipsTr = cardTr.Find("LevelPipsBar");
            if (pipsTr != null)
            {
                for (int p = 0; p < PermanentUpgrades.MAX_LEVEL; p++)
                {
                    rv.pipImages[p] = pipsTr.Find($"Pip_{p}")?.GetComponent<Image>();
                }
            }

            Button rowBtn = cardTr.GetComponent<Button>();
            if (rowBtn != null)
            {
                int capturedIdx = rowIndex;
                rowBtn.onClick.RemoveAllListeners();
                rowBtn.onClick.AddListener(() => OnUpgradeRowSelected(capturedIdx));
            }
            if (rv.buyButton != null)
            {
                int capturedIdx = rowIndex;
                rv.buyButton.onClick.RemoveAllListeners();
                rv.buyButton.onClick.AddListener(() => TryPurchaseUpgradeAt(capturedIdx));
            }
            ApplyUpgradeRowLayout(rv);
            return rv;
        }

        private void ApplyUpgradeRowLayout(UpgradeRowView rv)
        {
            if (rv == null || rv.root == null) return;

            RectTransform cardRt = rv.root.GetComponent<RectTransform>();
            if (cardRt != null)
            {
                cardRt.sizeDelta = new Vector2(cardRt.sizeDelta.x, UPGRADE_CARD_HEIGHT);
            }

            LayoutElement le = rv.root.GetComponent<LayoutElement>() ?? rv.root.AddComponent<LayoutElement>();
            le.preferredHeight = UPGRADE_CARD_HEIGHT;
            le.minHeight = UPGRADE_CARD_HEIGHT;

            Transform cubbyTr = rv.root.transform.Find("IconCubby");
            if (cubbyTr != null)
            {
                RectTransform cubbyRt = cubbyTr.GetComponent<RectTransform>();
                if (cubbyRt != null)
                {
                    cubbyRt.anchorMin = new Vector2(0.025f, 0.12f);
                    cubbyRt.anchorMax = new Vector2(0.225f, 0.88f);
                    cubbyRt.offsetMin = Vector2.zero;
                    cubbyRt.offsetMax = Vector2.zero;
                }
            }

            if (rv.iconImg != null)
            {
                rv.iconImg.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
                rv.iconImg.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                rv.iconImg.rectTransform.anchoredPosition = Vector2.zero;
                rv.iconImg.rectTransform.sizeDelta = new Vector2(128f, 128f);
            }

            ConfigureUpgradeTextBox(rv.titleText, new Vector2(0.245f, 0.65f), new Vector2(0.565f, 0.90f), 20, 34);
            if (rv.titleText != null)
            {
                UIStyleKit.StyleBodyText(rv.titleText, 32, UIStyleKit.TextDarkBrown, TextAnchor.MiddleLeft, FontStyle.Bold);
            }

            ConfigureUpgradeTextBox(rv.levelText, new Vector2(0.565f, 0.65f), new Vector2(0.695f, 0.90f), 18, 28);
            if (rv.levelText != null)
            {
                UIStyleKit.StyleNumberText(rv.levelText, 27, UIStyleKit.TextMutedBrown, TextAnchor.MiddleRight);
            }

            ConfigureUpgradeTextBox(rv.statText, new Vector2(0.245f, 0.40f), new Vector2(0.695f, 0.63f), 17, 28);
            if (rv.statText != null)
            {
                UIStyleKit.StyleNumberText(rv.statText, 27, UIStyleKit.TextDarkBrown, TextAnchor.MiddleLeft);
            }

            Transform pipsTr = rv.root.transform.Find("LevelPipsBar");
            if (pipsTr != null)
            {
                RectTransform pipsRt = pipsTr.GetComponent<RectTransform>();
                if (pipsRt != null)
                {
                    pipsRt.anchorMin = new Vector2(0.245f, 0.12f);
                    pipsRt.anchorMax = new Vector2(0.695f, 0.35f);
                    pipsRt.offsetMin = Vector2.zero;
                    pipsRt.offsetMax = Vector2.zero;
                }
            }

            if (rv.buyButton != null)
            {
                RectTransform buyRt = rv.buyButton.GetComponent<RectTransform>();
                if (buyRt != null)
                {
                    buyRt.anchorMin = new Vector2(0.715f, 0.14f);
                    buyRt.anchorMax = new Vector2(0.975f, 0.86f);
                    buyRt.offsetMin = Vector2.zero;
                    buyRt.offsetMax = Vector2.zero;
                }
            }

            ConfigureUpgradeTextBox(rv.buyBtnTopText, new Vector2(0.06f, 0.54f), new Vector2(0.94f, 0.90f), 18, 29);
            if (rv.buyBtnTopText != null)
            {
                UIStyleKit.StyleButtonText(rv.buyBtnTopText, 27, UIStyleKit.TextOnDark, useDisplayFont: false, addOutline: true);
            }

            if (rv.buyBtnFishIcon != null)
            {
                rv.buyBtnFishIcon.rectTransform.anchorMin = new Vector2(0.26f, 0.30f);
                rv.buyBtnFishIcon.rectTransform.anchorMax = new Vector2(0.26f, 0.30f);
                rv.buyBtnFishIcon.rectTransform.anchoredPosition = Vector2.zero;
                rv.buyBtnFishIcon.rectTransform.sizeDelta = new Vector2(42f, 42f);
            }

            if (rv.buyBtnCheckIcon != null)
            {
                rv.buyBtnCheckIcon.rectTransform.anchorMin = new Vector2(0.50f, 0.68f);
                rv.buyBtnCheckIcon.rectTransform.anchorMax = new Vector2(0.50f, 0.68f);
                rv.buyBtnCheckIcon.rectTransform.anchoredPosition = Vector2.zero;
                rv.buyBtnCheckIcon.rectTransform.sizeDelta = new Vector2(48f, 48f);
            }

            ConfigureUpgradeTextBox(rv.buyBtnCostText, new Vector2(0.43f, 0.12f), new Vector2(0.93f, 0.48f), 20, 33);
            if (rv.buyBtnCostText != null)
            {
                UIStyleKit.StyleNumberText(rv.buyBtnCostText, 31, UIStyleKit.TextOnDark, TextAnchor.MiddleLeft, onDarkBg: true);
            }
        }

        private static void ConfigureUpgradeTextBox(Text txt, Vector2 minAnchor, Vector2 maxAnchor, int minSize, int maxSize)
        {
            if (txt == null) return;
            RectTransform rt = txt.rectTransform;
            rt.anchorMin = minAnchor;
            rt.anchorMax = maxAnchor;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            txt.resizeTextForBestFit = true;
            txt.resizeTextMinSize = minSize;
            txt.resizeTextMaxSize = maxSize;
        }

        private UpgradeRowView CreateUpgradeRow(Transform parent, UpgradeDefinition def, int rowIndex)
        {
            GameObject cardGo = new GameObject(
                $"UpgradeCard_{def.id}",
                typeof(RectTransform),
                typeof(Image),
                typeof(Button),
                typeof(ButtonPressFeedback),
                typeof(LayoutElement));
            cardGo.transform.SetParent(parent, false);

            LayoutElement le = cardGo.GetComponent<LayoutElement>();
            le.preferredHeight = UPGRADE_CARD_HEIGHT;
            le.minHeight = UPGRADE_CARD_HEIGHT;

            Image cardBg = cardGo.GetComponent<Image>();
            UIStyleKit.StyleCreamCard(cardBg, goldHighlight: false);

            Button rowBtn = cardGo.GetComponent<Button>();
            rowBtn.targetGraphic = cardBg;
            int capturedIdx = rowIndex;
            rowBtn.onClick.AddListener(() => OnUpgradeRowSelected(capturedIdx));

            // Left Wooden Cubby + Icon
            GameObject cubbyGo = new GameObject("IconCubby", typeof(RectTransform), typeof(Image));
            cubbyGo.transform.SetParent(cardGo.transform, false);
            Image cubbyImg = cubbyGo.GetComponent<Image>();
            UIStyleKit.StyleWoodCubby(cubbyImg);
            cubbyImg.raycastTarget = false;

            Image iconImg = UIStyleKit.EnsureIconChild(
                cubbyGo.transform,
                "UpgradeIcon",
                GetUpgradeIconSprite(def.type),
                new Vector2(0.5f, 0.5f),
                new Vector2(128f, 128f),
                Color.white);

            // Title & Level Text
            Text titleTxt = EnsureStageText(
                cardGo.transform,
                "UpgradeTitle",
                new Vector2(0.245f, 0.65f),
                new Vector2(0.565f, 0.90f),
                32,
                UIStyleKit.TextDarkBrown,
                TextAnchor.MiddleLeft,
                FontStyle.Bold);
            titleTxt.raycastTarget = false;

            Text levelTxt = EnsureStageText(
                cardGo.transform,
                "UpgradeLevel",
                new Vector2(0.565f, 0.65f),
                new Vector2(0.695f, 0.90f),
                27,
                UIStyleKit.TextMutedBrown,
                TextAnchor.MiddleRight,
                FontStyle.Bold);
            levelTxt.raycastTarget = false;

            // Stat Progression Line
            Text statTxt = EnsureStageText(
                cardGo.transform,
                "UpgradeStat",
                new Vector2(0.245f, 0.40f),
                new Vector2(0.695f, 0.63f),
                27,
                UIStyleKit.TextDarkBrown,
                TextAnchor.MiddleLeft,
                FontStyle.Bold);
            statTxt.raycastTarget = false;

            // 5-Pip Level Progress Bar
            GameObject pipsGo = new GameObject("LevelPipsBar", typeof(RectTransform));
            pipsGo.transform.SetParent(cardGo.transform, false);

            Image[] pipImages = new Image[PermanentUpgrades.MAX_LEVEL];
            for (int p = 0; p < PermanentUpgrades.MAX_LEVEL; p++)
            {
                GameObject pipGo = new GameObject($"Pip_{p}", typeof(RectTransform), typeof(Image));
                pipGo.transform.SetParent(pipsGo.transform, false);
                RectTransform pipRt = pipGo.GetComponent<RectTransform>();
                pipRt.anchorMin = new Vector2(p * 0.20f + 0.008f, 0f);
                pipRt.anchorMax = new Vector2((p + 1) * 0.20f - 0.008f, 1f);
                pipRt.offsetMin = Vector2.zero;
                pipRt.offsetMax = Vector2.zero;
                Image pipImg = pipGo.GetComponent<Image>();
                pipImg.sprite = UIStyleKit.GetProgressTrackSprite();
                pipImg.type = Image.Type.Sliced;
                pipImg.color = Color.white;
                pipImg.raycastTarget = false;
                pipImages[p] = pipImg;
            }

            // Right Inline Upgrade CTA Button
            GameObject buyGo = new GameObject("BuyUpgradeBtn", typeof(RectTransform), typeof(Image), typeof(Button), typeof(ButtonPressFeedback));
            buyGo.transform.SetParent(cardGo.transform, false);

            Button buyBtn = buyGo.GetComponent<Button>();
            Image buyBg = buyGo.GetComponent<Image>();
            buyBtn.targetGraphic = buyBg;
            UIStyleKit.StyleButton(buyBtn, UIStyleKit.AccentMint);
            buyBtn.onClick.AddListener(() => TryPurchaseUpgradeAt(capturedIdx));

            Text topLbl = EnsureStageText(
                buyGo.transform,
                "TopLabel",
                new Vector2(0.06f, 0.54f),
                new Vector2(0.94f, 0.90f),
                27,
                UIStyleKit.TextOnDark,
                TextAnchor.MiddleCenter,
                FontStyle.Bold);
            topLbl.raycastTarget = false;

            Image fishImg = UIStyleKit.EnsureIconChild(
                buyGo.transform,
                "FishIcon",
                UIStyleKit.GetFishIcon(),
                new Vector2(0.26f, 0.30f),
                new Vector2(42f, 42f),
                Color.white);

            Image checkImg = UIStyleKit.EnsureIconChild(
                buyGo.transform,
                "CheckIcon",
                UIStyleKit.GetCheckIcon(),
                new Vector2(0.50f, 0.68f),
                new Vector2(48f, 48f),
                Color.white);
            if (checkImg != null) checkImg.gameObject.SetActive(false);

            Text costLbl = EnsureStageText(
                buyGo.transform,
                "CostLabel",
                new Vector2(0.43f, 0.12f),
                new Vector2(0.93f, 0.48f),
                31,
                UIStyleKit.TextOnDark,
                TextAnchor.MiddleLeft,
                FontStyle.Bold);
            costLbl.raycastTarget = false;

            UpgradeRowView rv = new UpgradeRowView
            {
                root = cardGo,
                cardBg = cardBg,
                iconImg = iconImg,
                titleText = titleTxt,
                levelText = levelTxt,
                statText = statTxt,
                pipImages = pipImages,
                buyButton = buyBtn,
                buyBtnTopText = topLbl,
                buyBtnCostText = costLbl,
                buyBtnFishIcon = fishImg,
                buyBtnCheckIcon = checkImg
            };
            ApplyUpgradeRowLayout(rv);
            return rv;
        }

        private static Sprite GetUpgradeIconSprite(UpgradeType type)
        {
            switch (type)
            {
                case UpgradeType.Magnet: return UIStyleKit.GetMagnetIcon();
                case UpgradeType.Shield: return UIStyleKit.GetShieldIcon();
                case UpgradeType.GoldenFish: return UIStyleKit.GetGoldenFishIcon();
                case UpgradeType.Fever: return UIStyleKit.GetFeverIcon();
                default: return UIStyleKit.GetUpgradeIcon();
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
            if (category == CosmeticCategory.Upgrades)
            {
                int totalCoins = GameManager.Instance != null ? GameManager.Instance.TotalCoins : SaveData.Current.totalCoins;
                int firstAffordable = -1;
                for (int i = 0; i < PermanentUpgrades.All.Length; i++)
                {
                    int cost = PermanentUpgrades.GetNextCost(PermanentUpgrades.All[i].type);
                    if (cost > 0 && totalCoins >= cost)
                    {
                        firstAffordable = i;
                        break;
                    }
                }
                if (firstAffordable >= 0)
                {
                    selectedUpgradeIndex = firstAffordable;
                }
                else
                {
                    selectedUpgradeIndex = Mathf.Clamp(selectedUpgradeIndex, 0, PermanentUpgrades.All.Length - 1);
                }
            }
            else
            {
                SyncSelectedSlotToEquipped();
            }

            AudioManager.Instance?.PlayClick();
            Haptics.Light();
            RefreshUI();
            if (wardrobeScrollRect != null)
            {
                wardrobeScrollRect.verticalNormalizedPosition = 1f;
            }
            RectTransform bounceTarget = GetActiveStageBounceTarget();
            if (bounceTarget != null && bounceTarget.gameObject.activeInHierarchy)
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

        private static string GetLocalizedCategoryName(CosmeticCategory category)
        {
            return category switch
            {
                CosmeticCategory.Skins => Loc.Get("shop_cat_skins"),
                CosmeticCategory.Hats => Loc.Get("shop_cat_hats"),
                CosmeticCategory.Trails => Loc.Get("shop_cat_trails"),
                CosmeticCategory.Sky => Loc.Get("shop_cat_sky"),
                _ => Loc.Get("shop_tab_power")
            };
        }

        private static string GetLocalizedItemName(CosmeticCategory category, CatSkinItem item)
        {
            if (item == null) return "";
            return category switch
            {
                CosmeticCategory.Skins => Loc.GetSkinName(item.id, item.skinName),
                CosmeticCategory.Hats => Loc.GetHatName(item.id, item.skinName),
                CosmeticCategory.Trails => Loc.GetTrailName(item.id, item.skinName),
                CosmeticCategory.Sky => Loc.GetSkyName(item.id, item.skinName),
                _ => item.skinName
            };
        }

        private static string GetLocalizedItemDesc(CosmeticCategory category, CatSkinItem item)
        {
            if (item == null) return "";
            return category switch
            {
                CosmeticCategory.Skins => Loc.GetSkinDesc(item.id, item.description),
                CosmeticCategory.Hats => Loc.GetHatDesc(item.id, item.description),
                CosmeticCategory.Trails => Loc.GetTrailDesc(item.id, item.description),
                CosmeticCategory.Sky => Loc.GetSkyDesc(item.id, item.description),
                _ => item.description
            };
        }

        public void RefreshLocalizedUI()
        {
            if (shopPanel == null) return;

            if (titleText != null)
            {
                UIStyleKit.StyleHeaderText(titleText, 36, UIStyleKit.TextOnDark, TextAnchor.MiddleCenter, addShadow: true);
            }
            if (headerCoinPillText != null)
            {
                UIStyleKit.StyleNumberText(headerCoinPillText, 28, UIStyleKit.TextOnDark, TextAnchor.MiddleLeft, onDarkBg: true);
            }

            UpdateTabLabel(tabSkinsBtn, Loc.Get("shop_tab_skins"));
            UpdateTabLabel(tabHatsBtn, Loc.Get("shop_tab_hats"));
            UpdateTabLabel(tabTrailsBtn, Loc.Get("shop_tab_trails"));
            UpdateTabLabel(tabSkyBtn, Loc.Get("shop_tab_sky"));
            UpdateTabLabel(tabUpgradesBtn, Loc.Get("shop_tab_power"));

            if (stageLockedOverlayGo != null)
            {
                Text lockTitle = stageLockedOverlayGo.transform.Find("LockedTitle")?.GetComponent<Text>();
                if (lockTitle != null)
                {
                    lockTitle.text = Loc.Get("shop_locked");
                    UIStyleKit.StyleHeaderText(lockTitle, 24, UIStyleKit.AccentGold, TextAnchor.MiddleCenter, addShadow: false);
                }
            }
            if (stageLockedReqText != null)
            {
                UIStyleKit.StyleNumberText(stageLockedReqText, 17, UIStyleKit.TextOnDark, TextAnchor.MiddleCenter, onDarkBg: false);
            }
            if (stageCategoryTagText != null)
            {
                UIStyleKit.StyleBodyText(stageCategoryTagText, 18, UIStyleKit.TextMutedBrown, TextAnchor.MiddleLeft, FontStyle.Bold);
            }
            if (stageItemTitleText != null)
            {
                UIStyleKit.StyleBodyText(stageItemTitleText, 32, UIStyleKit.TextDarkBrown, TextAnchor.MiddleLeft, FontStyle.Bold);
            }
            if (stageItemDescText != null)
            {
                UIStyleKit.StyleBodyText(stageItemDescText, 20, UIStyleKit.TextDarkBrown, TextAnchor.MiddleLeft, FontStyle.Normal);
            }
            if (loadoutSummaryText != null)
            {
                UIStyleKit.StyleBodyText(loadoutSummaryText, 17, UIStyleKit.TextMutedBrown, TextAnchor.MiddleLeft, FontStyle.Bold);
            }
            if (stageUpgradeLevelText != null)
            {
                UIStyleKit.StyleNumberText(stageUpgradeLevelText, 19, stageUpgradeLevelText.color, TextAnchor.MiddleCenter);
            }

            for (int i = 0; i < cardViews.Count; i++)
            {
                CardView cv = cardViews[i];
                if (cv == null) continue;
                if (cv.nameText != null) UIStyleKit.StyleBodyText(cv.nameText, 20, UIStyleKit.TextDarkBrown, TextAnchor.MiddleCenter, FontStyle.Bold);
                if (cv.statusText != null) UIStyleKit.StyleNumberText(cv.statusText, 16, cv.statusText.color, TextAnchor.MiddleCenter);
            }

            for (int i = 0; i < upgradeRowViews.Count; i++)
            {
                UpgradeRowView rv = upgradeRowViews[i];
                if (rv == null) continue;
                if (rv.titleText != null) UIStyleKit.StyleBodyText(rv.titleText, 32, UIStyleKit.TextDarkBrown, TextAnchor.MiddleLeft, FontStyle.Bold);
                if (rv.levelText != null) UIStyleKit.StyleNumberText(rv.levelText, 27, rv.levelText.color, TextAnchor.MiddleRight);
                if (rv.statText != null) UIStyleKit.StyleNumberText(rv.statText, 27, rv.statText.color, TextAnchor.MiddleLeft);
            }

            RefreshUI();
        }

        private static void UpdateTabLabel(Button tabBtn, string label)
        {
            if (tabBtn == null) return;
            Text lbl = tabBtn.transform.Find("Label")?.GetComponent<Text>();
            if (lbl != null)
            {
                lbl.text = label;
            }
        }

        public void RefreshUI()
        {
            EnsureCosmeticTabsAndCards();

            int currentHighScore = GameManager.Instance != null ? GameManager.Instance.BestMeters : PlayerPrefs.GetInt(GameManager.BEST_METERS_KEY, 0);
            int totalCoins = GameManager.Instance != null ? GameManager.Instance.TotalCoins : PlayerPrefs.GetInt(GameManager.COINS_KEY, 0);

            if (highScoreText != null)
            {
                highScoreText.text = Loc.Format("shop_header_stats", currentHighScore, totalCoins);
            }

            if (coinsText != null)
            {
                coinsText.text = Loc.Format("shop_coins_line", totalCoins);
            }

            if (headerCoinPillText != null)
            {
                headerCoinPillText.text = $"{totalCoins}";
            }

            UpdateTabHighlight(tabSkinsBtn, activeCategory == CosmeticCategory.Skins, UIStyleKit.TabSkyBlue);
            UpdateTabHighlight(tabHatsBtn, activeCategory == CosmeticCategory.Hats, UIStyleKit.TabHoneyGold);
            UpdateTabHighlight(tabTrailsBtn, activeCategory == CosmeticCategory.Trails, UIStyleKit.TabPeriwinkle);
            UpdateTabHighlight(tabSkyBtn, activeCategory == CosmeticCategory.Sky, UIStyleKit.TabCerulean);
            UpdateTabHighlight(tabUpgradesBtn, activeCategory == CosmeticCategory.Upgrades, UIStyleKit.TabMintGreen);

            if (upgradeTabBadgeGo != null)
            {
                upgradeTabBadgeGo.SetActive(PermanentUpgrades.CanAffordAnyUpgrade(totalCoins));
            }

            bool isUpgrades = activeCategory == CosmeticCategory.Upgrades;
            if (gridContentRt != null)
            {
                gridContentRt.gameObject.SetActive(!isUpgrades);
            }
            if (upgradesContentRt != null)
            {
                upgradesContentRt.gameObject.SetActive(isUpgrades);
            }
            if (wardrobeScrollRect != null)
            {
                wardrobeScrollRect.content = isUpgrades ? upgradesContentRt : gridContentRt;
            }

            if (isUpgrades)
            {
                RefreshUpgradesUI(totalCoins);
                return;
            }

            if (stageUpgradeViewGo != null)
            {
                stageUpgradeViewGo.SetActive(false);
            }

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

                if (cv.nameText != null) cv.nameText.text = GetLocalizedItemName(activeCategory, item);
                if (cv.descText != null) cv.descText.text = GetLocalizedItemDesc(activeCategory, item);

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
                        cv.statusText.text = Loc.Get("shop_equipped");
                        cv.statusText.color = UIStyleKit.AccentMintDark;
                    }
                    else if (isUnlocked)
                    {
                        cv.statusText.text = Loc.Get("shop_owned");
                        cv.statusText.color = UIStyleKit.TextDarkBrown;
                    }
                    else if (totalCoins >= item.coinPrice)
                    {
                        cv.statusText.text = Loc.Format("shop_card_price_score", item.coinPrice, item.unlockScore);
                        cv.statusText.color = UIStyleKit.AccentGoldDark;
                    }
                    else
                    {
                        cv.statusText.text = Loc.Format("shop_card_price_score", item.coinPrice, item.unlockScore);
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
                        ? Loc.Format("shop_stage_price_score", focusedItem.coinPrice, focusedItem.unlockScore)
                        : Loc.Format("shop_stage_price_only", focusedItem.coinPrice);
                }
                if (loadoutSummaryText != null)
                {
                    loadoutSummaryText.text = Loc.Get("shop_unlock_preview_hint");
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
                    string skinTitle = Loc.GetSkinName(showSkin, AvailableSkins.Find(s => s.id == showSkin)?.skinName ?? "Orange Tabby");
                    string hatTitle = Loc.GetHatName(showHat, AvailableHats.Find(h => h.id == showHat)?.skinName ?? "No Hat");
                    string trailTitle = Loc.GetTrailName(showTrail, AvailableTrails.Find(t => t.id == showTrail)?.skinName ?? "No Trail");
                    string skyTitle = Loc.GetSkyName(showSky, AvailableSkies.Find(k => k.id == showSky)?.skinName ?? "Night Mode");
                    loadoutSummaryText.text = Loc.Format("shop_stage_loadout", skinTitle, hatTitle, trailTitle, skyTitle);
                }
            }

            if (stageCategoryTagText != null)
            {
                string statusBadge = isEquipped
                    ? Loc.Get("shop_equipped")
                    : (isUnlocked ? Loc.Get("shop_unlocked") : Loc.Get("shop_locked"));
                stageCategoryTagText.text = Loc.Format("shop_stage_tag", GetLocalizedCategoryName(activeCategory), statusBadge, currentHighScore);
            }

            if (stageItemTitleText != null)
            {
                stageItemTitleText.text = GetLocalizedItemName(activeCategory, focusedItem).ToUpperInvariant();
            }

            if (stageItemDescText != null)
            {
                stageItemDescText.text = GetLocalizedItemDesc(activeCategory, focusedItem);
            }

            if (primaryActionButton != null && primaryActionText != null)
            {
                if (isEquipped)
                {
                    UIStyleKit.StyleButton(primaryActionButton, UIStyleKit.AccentMint);
                    ColorBlock cb = primaryActionButton.colors;
                    cb.disabledColor = Color.white;
                    primaryActionButton.colors = cb;
                    primaryActionText.text = Loc.Get("shop_equipped");
                    UIStyleKit.StyleButtonText(primaryActionText, 34, UIStyleKit.TextOnDark, useDisplayFont: true, addOutline: true);
                    primaryActionButton.interactable = false;
                }
                else if (isUnlocked)
                {
                    UIStyleKit.StyleButton(primaryActionButton, UIStyleKit.AccentMint);
                    primaryActionText.text = Loc.Get("shop_equip");
                    UIStyleKit.StyleButtonText(primaryActionText, 34, UIStyleKit.TextOnDark, useDisplayFont: true, addOutline: true);
                    primaryActionButton.interactable = true;
                }
                else if (totalCoins >= focusedItem.coinPrice)
                {
                    UIStyleKit.StyleButton(primaryActionButton, UIStyleKit.AccentGold);
                    primaryActionText.text = Loc.Format("shop_buy_equip", focusedItem.coinPrice);
                    UIStyleKit.StyleButtonText(primaryActionText, 28, UIStyleKit.TextDarkBrown, useDisplayFont: false, addOutline: false);
                    primaryActionButton.interactable = true;
                }
                else
                {
                    UIStyleKit.StyleButton(primaryActionButton, UIStyleKit.BtnDisabled);
                    primaryActionText.text = Loc.Format("shop_unlock_at", focusedItem.unlockScore, focusedItem.coinPrice);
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

        private void RefreshUpgradesUI(int totalCoins)
        {
            if (stageSkyBackdropImg != null) stageSkyBackdropImg.gameObject.SetActive(false);
            if (stageTrailPreviewImg != null) stageTrailPreviewImg.gameObject.SetActive(false);
            if (stageCatBreedImg != null) stageCatBreedImg.gameObject.SetActive(false);
            if (stageCatHatImg != null) stageCatHatImg.gameObject.SetActive(false);
            if (stageLockedOverlayGo != null) stageLockedOverlayGo.SetActive(false);
            if (stageUpgradeViewGo != null) stageUpgradeViewGo.SetActive(true);

            selectedUpgradeIndex = Mathf.Clamp(selectedUpgradeIndex, 0, PermanentUpgrades.All.Length - 1);

            for (int i = 0; i < PermanentUpgrades.All.Length && i < upgradeRowViews.Count; i++)
            {
                UpgradeDefinition def = PermanentUpgrades.All[i];
                UpgradeRowView rv = upgradeRowViews[i];
                if (rv == null || rv.root == null) continue;

                int lvl = PermanentUpgrades.GetLevel(def.type);
                bool isMaxed = lvl >= PermanentUpgrades.MAX_LEVEL;
                int nextCost = PermanentUpgrades.GetNextCost(def.type);
                bool isSelected = i == selectedUpgradeIndex;
                string curVal = PermanentUpgrades.FormatValue(def.type, lvl);
                string nextVal = PermanentUpgrades.FormatValue(def.type, Mathf.Min(PermanentUpgrades.MAX_LEVEL, lvl + 1));
                string deltaStr = PermanentUpgrades.FormatDelta(def.type);

                if (rv.cardBg != null)
                {
                    if (isSelected)
                    {
                        rv.cardBg.sprite = UIStyleKit.GetSelectedCreamCardSprite();
                    }
                    else if (isMaxed)
                    {
                        rv.cardBg.sprite = UIStyleKit.GetGoldCreamCardSprite();
                    }
                    else
                    {
                        rv.cardBg.sprite = UIStyleKit.GetCreamCardSprite();
                    }
                    rv.cardBg.type = Image.Type.Sliced;
                    rv.cardBg.color = Color.white;
                }

                if (rv.iconImg != null)
                {
                    rv.iconImg.sprite = GetUpgradeIconSprite(def.type);
                }

                if (rv.titleText != null)
                {
                    rv.titleText.text = Loc.GetUpgradeName(def.type);
                }

                if (rv.levelText != null)
                {
                    rv.levelText.text = isMaxed ? Loc.Get("upg_max") : Loc.Format("upg_lv_progress", lvl, PermanentUpgrades.MAX_LEVEL);
                    rv.levelText.color = isMaxed ? UIStyleKit.AccentGoldDark : UIStyleKit.TextMutedBrown;
                }

                if (rv.statText != null)
                {
                    string statLabel = Loc.GetUpgradeStatLabel(def.type);
                    rv.statText.text = isMaxed
                        ? Loc.Format("upg_stat_max", statLabel, curVal)
                        : Loc.Format("upg_stat_step", curVal, nextVal, deltaStr);
                    rv.statText.color = isMaxed ? UIStyleKit.AccentMintDark : UIStyleKit.TextDarkBrown;
                }

                if (rv.pipImages != null)
                {
                    for (int p = 0; p < rv.pipImages.Length; p++)
                    {
                        Image pip = rv.pipImages[p];
                        if (pip == null) continue;
                        if (p < lvl)
                        {
                            pip.sprite = UIStyleKit.GetBevelBarFillSprite(isMaxed ? UIStyleKit.AccentGold : UIStyleKit.AccentMint);
                        }
                        else
                        {
                            pip.sprite = UIStyleKit.GetProgressTrackSprite();
                        }
                        pip.type = Image.Type.Sliced;
                        pip.color = Color.white;
                    }
                }

                if (rv.buyButton != null)
                {
                    if (isMaxed)
                    {
                        UIStyleKit.StyleButton(rv.buyButton, UIStyleKit.AccentGold);
                        ColorBlock cb = rv.buyButton.colors;
                        cb.disabledColor = Color.white;
                        rv.buyButton.colors = cb;
                        rv.buyButton.interactable = false;

                        if (rv.buyBtnCheckIcon != null) rv.buyBtnCheckIcon.gameObject.SetActive(true);
                        if (rv.buyBtnFishIcon != null) rv.buyBtnFishIcon.gameObject.SetActive(false);
                        if (rv.buyBtnTopText != null)
                        {
                            rv.buyBtnTopText.text = "";
                        }
                        if (rv.buyBtnCostText != null)
                        {
                            RectTransform crt = rv.buyBtnCostText.rectTransform;
                            crt.anchorMin = new Vector2(0.08f, 0.12f);
                            crt.anchorMax = new Vector2(0.92f, 0.46f);
                            rv.buyBtnCostText.text = Loc.Get("upg_maxed");
                            UIStyleKit.StyleNumberText(rv.buyBtnCostText, 29, UIStyleKit.TextDarkBrown, TextAnchor.MiddleCenter);
                            rv.buyBtnCostText.resizeTextForBestFit = true;
                            rv.buyBtnCostText.resizeTextMinSize = 18;
                            rv.buyBtnCostText.resizeTextMaxSize = 31;
                        }
                    }
                    else if (totalCoins >= nextCost)
                    {
                        UIStyleKit.StyleButton(rv.buyButton, UIStyleKit.AccentMint);
                        rv.buyButton.interactable = true;

                        if (rv.buyBtnCheckIcon != null) rv.buyBtnCheckIcon.gameObject.SetActive(false);
                        if (rv.buyBtnFishIcon != null) rv.buyBtnFishIcon.gameObject.SetActive(true);
                        if (rv.buyBtnTopText != null)
                        {
                            rv.buyBtnTopText.text = Loc.Get("upg_btn_upgrade");
                            UIStyleKit.StyleButtonText(rv.buyBtnTopText, 27, UIStyleKit.TextOnDark, useDisplayFont: false, addOutline: true);
                            rv.buyBtnTopText.resizeTextForBestFit = true;
                            rv.buyBtnTopText.resizeTextMinSize = 18;
                            rv.buyBtnTopText.resizeTextMaxSize = 29;
                        }
                        if (rv.buyBtnCostText != null)
                        {
                            RectTransform crt = rv.buyBtnCostText.rectTransform;
                            crt.anchorMin = new Vector2(0.43f, 0.12f);
                            crt.anchorMax = new Vector2(0.93f, 0.48f);
                            rv.buyBtnCostText.text = nextCost.ToString();
                            UIStyleKit.StyleNumberText(rv.buyBtnCostText, 31, UIStyleKit.TextOnDark, TextAnchor.MiddleLeft, onDarkBg: true);
                            rv.buyBtnCostText.resizeTextForBestFit = true;
                            rv.buyBtnCostText.resizeTextMinSize = 20;
                            rv.buyBtnCostText.resizeTextMaxSize = 33;
                        }
                    }
                    else
                    {
                        UIStyleKit.StyleButton(rv.buyButton, UIStyleKit.BtnDisabled);
                        ColorBlock cb = rv.buyButton.colors;
                        cb.disabledColor = new Color(0.85f, 0.85f, 0.85f, 1f);
                        rv.buyButton.colors = cb;
                        rv.buyButton.interactable = false;

                        if (rv.buyBtnCheckIcon != null) rv.buyBtnCheckIcon.gameObject.SetActive(false);
                        if (rv.buyBtnFishIcon != null) rv.buyBtnFishIcon.gameObject.SetActive(true);
                        if (rv.buyBtnTopText != null)
                        {
                            rv.buyBtnTopText.text = Loc.Get("upg_btn_need");
                            UIStyleKit.StyleButtonText(rv.buyBtnTopText, 27, UIStyleKit.TextOnDark, useDisplayFont: false, addOutline: true);
                            rv.buyBtnTopText.resizeTextForBestFit = true;
                            rv.buyBtnTopText.resizeTextMinSize = 18;
                            rv.buyBtnTopText.resizeTextMaxSize = 29;
                        }
                        if (rv.buyBtnCostText != null)
                        {
                            RectTransform crt = rv.buyBtnCostText.rectTransform;
                            crt.anchorMin = new Vector2(0.43f, 0.12f);
                            crt.anchorMax = new Vector2(0.93f, 0.48f);
                            rv.buyBtnCostText.text = nextCost.ToString();
                            UIStyleKit.StyleNumberText(rv.buyBtnCostText, 31, UIStyleKit.TextOnDark, TextAnchor.MiddleLeft, onDarkBg: true);
                            rv.buyBtnCostText.resizeTextForBestFit = true;
                            rv.buyBtnCostText.resizeTextMinSize = 20;
                            rv.buyBtnCostText.resizeTextMaxSize = 33;
                        }
                    }
                }
            }

            if (upgradesContentRt != null)
            {
                LayoutRebuilder.ForceRebuildLayoutImmediate(upgradesContentRt);
            }

            UpgradeDefinition focusedDef = PermanentUpgrades.All[selectedUpgradeIndex];
            int focusedLevel = PermanentUpgrades.GetLevel(focusedDef.type);
            bool focusedMaxed = focusedLevel >= PermanentUpgrades.MAX_LEVEL;
            int focusedCost = PermanentUpgrades.GetNextCost(focusedDef.type);
            string focusedCur = PermanentUpgrades.FormatValue(focusedDef.type, focusedLevel);
            string focusedNext = PermanentUpgrades.FormatValue(focusedDef.type, Mathf.Min(PermanentUpgrades.MAX_LEVEL, focusedLevel + 1));
            string focusedDelta = PermanentUpgrades.FormatDelta(focusedDef.type);

            if (stageUpgradeGlowImg != null)
            {
                stageUpgradeGlowImg.color = Color.Lerp(UIStyleKit.WoodCubbyBg, focusedDef.accentColor, 0.35f);
            }
            if (stageUpgradeIconImg != null)
            {
                stageUpgradeIconImg.sprite = GetUpgradeIconSprite(focusedDef.type);
                stageUpgradeIconImg.color = Color.white;
            }
            if (stageUpgradeLevelText != null)
            {
                stageUpgradeLevelText.text = focusedMaxed
                    ? Loc.Format("upg_max_lv", PermanentUpgrades.MAX_LEVEL)
                    : Loc.Format("upg_lv_spaced", focusedLevel, PermanentUpgrades.MAX_LEVEL);
                stageUpgradeLevelText.color = focusedMaxed ? UIStyleKit.AccentGoldDark : UIStyleKit.TextDarkBrown;
            }
            if (stageCategoryTagText != null)
            {
                stageCategoryTagText.text = Loc.Format("upg_stage_tag", focusedLevel, PermanentUpgrades.MAX_LEVEL);
            }
            if (stageItemTitleText != null)
            {
                stageItemTitleText.text = Loc.GetUpgradeName(focusedDef.type);
            }
            if (stageItemDescText != null)
            {
                stageItemDescText.text = Loc.GetUpgradeDesc(focusedDef.type);
            }
            if (loadoutSummaryText != null)
            {
                loadoutSummaryText.text = focusedMaxed
                    ? Loc.Format("upg_loadout_max", Loc.GetUpgradeStatLabel(focusedDef.type), focusedCur)
                    : Loc.Format("upg_loadout_next", focusedCur, focusedNext, focusedDelta);
            }

            if (primaryActionButton != null && primaryActionText != null)
            {
                if (focusedMaxed)
                {
                    UIStyleKit.StyleButton(primaryActionButton, UIStyleKit.AccentGold);
                    ColorBlock cb = primaryActionButton.colors;
                    cb.disabledColor = Color.white;
                    primaryActionButton.colors = cb;
                    primaryActionText.text = Loc.Get("upg_cta_max");
                    UIStyleKit.StyleButtonText(primaryActionText, 30, UIStyleKit.TextDarkBrown, useDisplayFont: false, addOutline: false);
                    primaryActionButton.interactable = false;
                }
                else if (totalCoins >= focusedCost)
                {
                    UIStyleKit.StyleButton(primaryActionButton, UIStyleKit.AccentMint);
                    primaryActionText.text = Loc.Format("upg_cta_buy", focusedLevel + 1, focusedCost);
                    UIStyleKit.StyleButtonText(primaryActionText, 28, UIStyleKit.TextOnDark, useDisplayFont: false, addOutline: true);
                    primaryActionButton.interactable = true;
                }
                else
                {
                    UIStyleKit.StyleButton(primaryActionButton, UIStyleKit.BtnDisabled);
                    primaryActionText.text = Loc.Format("upg_cta_need", focusedCost, focusedLevel + 1);
                    UIStyleKit.StyleButtonText(primaryActionText, 24, UIStyleKit.TextOnDark, useDisplayFont: false, addOutline: true);
                    primaryActionButton.interactable = false;
                }
            }
        }

        private void OnUpgradeRowSelected(int index)
        {
            if (index < 0 || index >= PermanentUpgrades.All.Length) return;
            selectedUpgradeIndex = index;
            AudioManager.Instance?.PlayClick();
            Haptics.Light();
            RefreshUI();
            TriggerStageCatBounce();
        }

        private void TryPurchaseUpgradeAt(int index)
        {
            if (index < 0 || index >= PermanentUpgrades.All.Length) return;
            selectedUpgradeIndex = index;
            UpgradeDefinition def = PermanentUpgrades.All[index];

            if (PermanentUpgrades.TryPurchaseUpgrade(def.type))
            {
                int newLevel = PermanentUpgrades.GetLevel(def.type);
                AudioManager.Instance?.PlayPurchase();
                Haptics.DoublePulse();
                UIManager.Instance?.ShowToast(Loc.Format("upg_toast_lvlup", Loc.GetUpgradeShortName(def.type), newLevel), UIStyleKit.AccentGold);
                RefreshUI();
                TriggerStageCatBounce();
            }
            else
            {
                AudioManager.Instance?.PlayError();
                Haptics.Warning();
                RefreshUI();
            }
        }

        private void OnPrimaryActionClicked()
        {
            if (activeCategory == CosmeticCategory.Upgrades)
            {
                TryPurchaseUpgradeAt(selectedUpgradeIndex);
                return;
            }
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
