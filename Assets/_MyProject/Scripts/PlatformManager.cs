using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace MyProject
{
    public class PlatformManager : MonoBehaviour
    {
        [Header("Pool Settings")]
        [Tooltip("The platform prefab. If null, a default 2D platform will be generated automatically.")]
        [SerializeField] private GameObject platformPrefab;
        [SerializeField] private int poolSize = 20;

        [Header("Enemy Settings")]
        [Tooltip("The enemy sprite. Assigned programmatically by the scene builder.")]
        public Sprite enemySprite;
        [Tooltip("The target world scale for the enemy sprite (default is 0.5 to match the cat).")]
        [SerializeField] private float enemyScale = 0.5f;

        [Header("Collectible Settings")]
        [Tooltip("The fish treat sprite. Assigned programmatically by the scene builder.")]
        public Sprite fishTreatSprite;
        [Tooltip("The golden fish treat sprite (5x value on risky platforms).")]
        public Sprite fishTreatGoldSprite;
        [Tooltip("Spawn chance for fish treat on empty platforms.")]
        [SerializeField] private float fishTreatSpawnChance = 0.35f;
        [Tooltip("Probability for fish treat to become golden when placed on risky platforms.")]
        [SerializeField] private float goldenFishSpawnChance = 0.35f;
        public float EffectiveGoldenFishSpawnChance => PermanentUpgrades.GetGoldenFishChance(goldenFishSpawnChance);
        [Tooltip("The target world scale for the fish treat sprite.")]
        [SerializeField] private float fishTreatScale = 0.45f;

        [Header("Spring Pad Settings")]
        [Tooltip("The cushion bounce spring pad sprite.")]
        public Sprite springPadSprite;
        [Tooltip("Spawn chance for Spring Pad on eligible safe platforms.")]
        [SerializeField] private float springPadSpawnChance = 0.035f;
        [SerializeField] private float springPadScale = 0.55f;
        [Tooltip("Minimum altitude in meters before Spring Pads can begin spawning.")]
        [SerializeField] private float minSpringPadAltitude = 16.0f;
        [Tooltip("Minimum vertical gap between consecutive Spring Pads.")]
        [SerializeField] private float minSpringPadVerticalGap = 18.0f;
        private float lastSpringPadSpawnY = -999f;

        [Header("Power-up Settings")]
        [Tooltip("The magnet item sprite.")]
        public Sprite magnetItemSprite;
        [Tooltip("Spawn chance for magnet power-up.")]
        [SerializeField] private float magnetSpawnChance = 0.025f;
        [SerializeField] private float magnetItemScale = 0.5f;
        [Tooltip("The shield item sprite.")]
        public Sprite shieldItemSprite;
        [Tooltip("Spawn chance for Catnip Shield power-up.")]
        [SerializeField] private float shieldSpawnChance = 0.020f;
        [SerializeField] private float shieldItemScale = 0.5f;
        [Tooltip("Minimum vertical distance (in world units) required between any two power-up spawns.")]
        [SerializeField] private float minPowerupVerticalGap = 28f;
        private float lastPowerupSpawnY = -999f;

        [Tooltip("Spawn chance for fragile crumbling platforms.")]
        [SerializeField] private float fragilePlatformChance = 0.20f;

        [Header("Spawn Settings")]
        [SerializeField] private float minVerticalSpacing = 1.2f;
        [SerializeField] private float maxVerticalSpacing = 1.9f;
        [SerializeField] private float initialSpawnY = -3f;

        [Header("Recycle Settings")]
        [Tooltip("Distance below the camera Y position at which a platform is recycled.")]
        [SerializeField] private float recycleOffset = 6f;

        [Header("Moving Platform Settings")]
        [Tooltip("Altitude in meters required to unlock moving platforms.")]
        public int movingPlatformScoreThreshold = 20;
        [Tooltip("Chance for an eligible platform above the threshold to move vertically or horizontally.")]
        [SerializeField] private float movingPlatformChance = 0.35f;
        [Tooltip("Target horizontal move range (sweep half-distance) from center.")]
        [SerializeField] private float horizontalMoveRange = 0.9f;
        [Tooltip("Minimum allowable horizontal sweep (maxX - minX) for a horizontal mover.")]
        [SerializeField] private float minHorizontalSweep = 0.6f;

        private List<GameObject> platformPool = new List<GameObject>();
        public IReadOnlyList<GameObject> PlatformPool => platformPool;
        private float highestPlatformY;
        private Transform cameraTransform;
        private SpriteRenderer floorRenderer;

        [Header("Platform Sprites")]
        public Sprite groundSprite;
        public Sprite groundSquareSprite;
        public Sprite groundVerticalSprite;
        public Sprite groundHorizontalSprite;
        public Sprite groundDirtOnlySprite;
        public Sprite wallSquareSprite;

        private const int VARIANT_COUNT = 4;
        private readonly Sprite[] squareVariants = new Sprite[VARIANT_COUNT];
        private readonly Sprite[] verticalVariants = new Sprite[VARIANT_COUNT];
        private readonly Sprite[] horizontalVariants = new Sprite[VARIANT_COUNT];
        private Sprite fragileSquareSprite;
        private Sprite fragileSquareBreakSprite;
        private Sprite fragileVerticalSprite;
        private Sprite fragileVerticalBreakSprite;
        private Sprite fragileHorizontalSprite;
        private Sprite fragileHorizontalBreakSprite;
        private bool variantSpritesLoaded = false;
        private readonly Dictionary<GameObject, Vector2Int> platformVisualAssignments = new Dictionary<GameObject, Vector2Int>();
        private bool isHiddenForTitle = false;

        public static PlatformManager Instance { get; private set; }

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
            }

            // Clamp serialized scene values so legacy scene overrides cannot force excessive power-up rates
            magnetSpawnChance = Mathf.Clamp(magnetSpawnChance, 0f, 0.025f);
            shieldSpawnChance = Mathf.Clamp(shieldSpawnChance, 0f, 0.020f);
            minPowerupVerticalGap = Mathf.Max(28f, minPowerupVerticalGap);
            lastPowerupSpawnY = -999f;

            springPadSpawnChance = Mathf.Clamp(springPadSpawnChance, 0f, 0.045f);
            minSpringPadVerticalGap = Mathf.Max(16f, minSpringPadVerticalGap);
            lastSpringPadSpawnY = -999f;
        }

        private bool CanSpawnSpringPadAt(float platformY, GameObject excludePlatform)
        {
            if (platformY < minSpringPadAltitude)
            {
                return false;
            }

            if (platformY - lastSpringPadSpawnY < minSpringPadVerticalGap)
            {
                return false;
            }

            // Verify no active platform in the pool within minSpringPadVerticalGap already has an active SpringPad
            for (int i = 0; i < platformPool.Count; i++)
            {
                GameObject p = platformPool[i];
                if (p == null || p == excludePlatform || !p.activeInHierarchy) continue;

                if (Mathf.Abs(p.transform.position.y - platformY) < minSpringPadVerticalGap)
                {
                    Transform sp = p.transform.Find("SpringPad");
                    if (sp != null && sp.gameObject.activeSelf) return false;
                }
            }

            return true;
        }

        private bool CanSpawnPowerupAt(float platformY, GameObject excludePlatform, out bool canSpawnMagnet, out bool canSpawnShield)
        {
            canSpawnMagnet = false;
            canSpawnShield = false;

            if (platformY < 15f)
            {
                return false;
            }

            if (platformY - lastPowerupSpawnY < minPowerupVerticalGap)
            {
                return false;
            }

            // Also verify no active platform in the pool within minPowerupVerticalGap already carries a power-up
            for (int i = 0; i < platformPool.Count; i++)
            {
                GameObject p = platformPool[i];
                if (p == null || p == excludePlatform || !p.activeInHierarchy) continue;

                if (Mathf.Abs(p.transform.position.y - platformY) < minPowerupVerticalGap)
                {
                    Transform mag = p.transform.Find("MagnetItem");
                    if (mag != null && mag.gameObject.activeSelf) return false;

                    Transform shd = p.transform.Find("ShieldItem");
                    if (shd != null && shd.gameObject.activeSelf) return false;
                }
            }

            bool playerHasMagnet = PlayerController.Instance != null && PlayerController.Instance.IsMagnetActive;
            bool playerHasShield = PlayerController.Instance != null && PlayerController.Instance.IsShieldActive;

            canSpawnMagnet = !playerHasMagnet && (platformY >= 15f);
            canSpawnShield = !playerHasShield && (platformY >= 30f);
            return canSpawnMagnet || canSpawnShield;
        }

        private void OnDestroy()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnGameStateChanged -= HandleGameStateChanged;
            }
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void Start()
        {
            if (Camera.main != null)
            {
                cameraTransform = Camera.main.transform;
            }
            else
            {
                Debug.LogError("Main Camera not found in the scene! PlatformManager requires a Main Camera.");
            }

            // Cache sprites once on start (using UnityEditor.AssetDatabase fallback only in Editor builds)
            if (groundSprite == null)
            {
                groundSprite = Resources.Load<Sprite>("GroundSprite");
#if UNITY_EDITOR
                if (groundSprite == null)
                {
                    groundSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_MyProject/Sprites/GroundSprite.png");
                }
#endif
            }

            if (groundSquareSprite == null)
            {
                groundSquareSprite = Resources.Load<Sprite>("GroundSquare");
#if UNITY_EDITOR
                if (groundSquareSprite == null)
                {
                    groundSquareSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_MyProject/Sprites/GroundSquare.png");
                }
#endif
            }

            if (groundVerticalSprite == null)
            {
                groundVerticalSprite = Resources.Load<Sprite>("GroundVertical");
#if UNITY_EDITOR
                if (groundVerticalSprite == null)
                {
                    groundVerticalSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_MyProject/Sprites/GroundVertical.png");
                }
#endif
            }

            if (groundHorizontalSprite == null)
            {
                groundHorizontalSprite = Resources.Load<Sprite>("GroundHorizontal");
#if UNITY_EDITOR
                if (groundHorizontalSprite == null)
                {
                    groundHorizontalSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_MyProject/Sprites/GroundHorizontal.png");
                }
#endif
            }

            if (groundDirtOnlySprite == null)
            {
                groundDirtOnlySprite = Resources.Load<Sprite>("GroundDirtOnly");
#if UNITY_EDITOR
                if (groundDirtOnlySprite == null)
                {
                    groundDirtOnlySprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_MyProject/Sprites/GroundDirtOnly.png");
                }
#endif
            }

            if (wallSquareSprite == null)
            {
                wallSquareSprite = Resources.Load<Sprite>("WallSquare");
#if UNITY_EDITOR
                if (wallSquareSprite == null)
                {
                    wallSquareSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_MyProject/Sprites/WallSquare.png");
                }
#endif
            }

            if (fishTreatSprite == null)
            {
                fishTreatSprite = Resources.Load<Sprite>("FishTreat");
#if UNITY_EDITOR
                if (fishTreatSprite == null)
                {
                    fishTreatSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_MyProject/Sprites/FishTreat.png");
                }
#endif
            }

            if (fishTreatGoldSprite == null)
            {
                fishTreatGoldSprite = Resources.Load<Sprite>("FishTreat_Gold");
#if UNITY_EDITOR
                if (fishTreatGoldSprite == null)
                {
                    fishTreatGoldSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_MyProject/Sprites/FishTreat_Gold.png");
                }
#endif
            }

            if (springPadSprite == null)
            {
                springPadSprite = Resources.Load<Sprite>("BouncePad");
#if UNITY_EDITOR
                if (springPadSprite == null)
                {
                    springPadSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_MyProject/Sprites/BouncePad.png");
                }
#endif
            }

            if (magnetItemSprite == null)
            {
                magnetItemSprite = Resources.Load<Sprite>("MagnetItem");
#if UNITY_EDITOR
                if (magnetItemSprite == null)
                {
                    magnetItemSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_MyProject/Sprites/MagnetItem.png");
                }
#endif
            }

            if (shieldItemSprite == null)
            {
                shieldItemSprite = Resources.Load<Sprite>("ShieldItem");
#if UNITY_EDITOR
                if (shieldItemSprite == null)
                {
                    shieldItemSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_MyProject/Sprites/ShieldItem.png");
                }
#endif
                if (shieldItemSprite == null)
                {
                    shieldItemSprite = ShieldItem.GetOrCreateFallbackSprite();
                }
            }

            EnsurePlatformVariantSpritesLoaded();
            RefreshStartingFloorVisual();

            if (WallManager.Instance != null)
            {
                WallManager.Instance.EnsureInitialized();
            }

            InitializePool();

            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnGameStateChanged -= HandleGameStateChanged;
                GameManager.Instance.OnGameStateChanged += HandleGameStateChanged;
            }
            SetTitleScreenVisibility(GameManager.Instance != null && GameManager.Instance.CurrentState == GameState.MainMenu);
        }

        private void HandleGameStateChanged(GameState newState)
        {
            SetTitleScreenVisibility(newState == GameState.MainMenu);
        }

        public void SetTitleScreenVisibility(bool hideForTitle)
        {
            isHiddenForTitle = hideForTitle;
            ApplyTitleVisibilityToPool();
        }

        private void ApplyTitleVisibilityToPool()
        {
            bool visible = !isHiddenForTitle;
            for (int i = 0; i < platformPool.Count; i++)
            {
                GameObject p = platformPool[i];
                if (p == null) continue;

                SpriteRenderer[] renderers = p.GetComponentsInChildren<SpriteRenderer>(true);
                for (int r = 0; r < renderers.Length; r++)
                {
                    if (renderers[r] != null)
                    {
                        renderers[r].enabled = visible;
                    }
                }
            }
        }

        public void EnsurePlatformVariantSpritesLoaded()
        {
            if (variantSpritesLoaded && squareVariants[0] != null)
            {
                return;
            }

            if (groundSquareSprite == null) groundSquareSprite = LoadPlatformSpriteByName("GroundSquare");
            if (groundVerticalSprite == null) groundVerticalSprite = LoadPlatformSpriteByName("GroundVertical");
            if (groundHorizontalSprite == null) groundHorizontalSprite = LoadPlatformSpriteByName("GroundHorizontal");

            squareVariants[0] = groundSquareSprite;
            verticalVariants[0] = groundVerticalSprite;
            horizontalVariants[0] = groundHorizontalSprite;

            for (int v = 1; v < VARIANT_COUNT; v++)
            {
                squareVariants[v] = LoadPlatformSpriteByName($"GroundSquare_V{v}") ?? groundSquareSprite;
                verticalVariants[v] = LoadPlatformSpriteByName($"GroundVertical_V{v}") ?? groundVerticalSprite;
                horizontalVariants[v] = LoadPlatformSpriteByName($"GroundHorizontal_V{v}") ?? groundHorizontalSprite;
            }

            fragileSquareSprite = LoadPlatformSpriteByName("GroundSquare_Fragile") ?? groundSquareSprite;
            fragileSquareBreakSprite = LoadPlatformSpriteByName("GroundSquare_Fragile_Break") ?? fragileSquareSprite;
            fragileVerticalSprite = LoadPlatformSpriteByName("GroundVertical_Fragile") ?? groundVerticalSprite;
            fragileVerticalBreakSprite = LoadPlatformSpriteByName("GroundVertical_Fragile_Break") ?? fragileVerticalSprite;
            fragileHorizontalSprite = LoadPlatformSpriteByName("GroundHorizontal_Fragile") ?? groundHorizontalSprite;
            fragileHorizontalBreakSprite = LoadPlatformSpriteByName("GroundHorizontal_Fragile_Break") ?? fragileHorizontalSprite;

            variantSpritesLoaded = true;
        }

        private static Sprite LoadPlatformSpriteByName(string baseName)
        {
#if UNITY_EDITOR
            // Prefer reading the latest PNG directly from disk in Editor so updated sprites appear immediately without stale AssetDatabase caching
            string diskPath = Path.Combine(Application.dataPath, "_MyProject", "Sprites", $"{baseName}.png");
            if (File.Exists(diskPath))
            {
                byte[] bytes = File.ReadAllBytes(diskPath);
                Texture2D tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                if (ImageConversion.LoadImage(tex, bytes))
                {
                    tex.filterMode = FilterMode.Point;
                    tex.wrapMode = TextureWrapMode.Clamp;
                    tex.name = baseName;
                    Sprite runtimeSp = Sprite.Create(
                        tex,
                        new Rect(0f, 0f, tex.width, tex.height),
                        new Vector2(0.5f, 0.5f),
                        100f,
                        0,
                        SpriteMeshType.FullRect);
                    runtimeSp.name = baseName;
                    return runtimeSp;
                }
            }
#endif

            Sprite sp = Resources.Load<Sprite>(baseName);
            if (sp != null) return sp;

#if UNITY_EDITOR
            sp = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>($"Assets/_MyProject/Sprites/{baseName}.png");
            if (sp != null) return sp;
            sp = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>($"Assets/_MyProject/Resources/{baseName}.png");
            if (sp != null) return sp;
#endif

            return null;
        }

        public Sprite GetPlatformVariantSprite(int shapeChoice, int variantIndex)
        {
            EnsurePlatformVariantSpritesLoaded();
            int v = Mathf.Clamp(variantIndex, 0, VARIANT_COUNT - 1);

            if (shapeChoice == 0)
            {
                return squareVariants[v];
            }
            if (shapeChoice == 1)
            {
                return verticalVariants[v];
            }
            return horizontalVariants[v];
        }

        public void GetFragilePlatformSprites(int shapeChoice, out Sprite idleSprite, out Sprite breakSprite)
        {
            EnsurePlatformVariantSpritesLoaded();
            if (shapeChoice == 1)
            {
                idleSprite = fragileVerticalSprite;
                breakSprite = fragileVerticalBreakSprite;
            }
            else if (shapeChoice == 2)
            {
                idleSprite = fragileHorizontalSprite;
                breakSprite = fragileHorizontalBreakSprite;
            }
            else
            {
                idleSprite = fragileSquareSprite;
                breakSprite = fragileSquareBreakSprite;
            }
        }

        /// <summary>
        /// Refreshes the starting Floor visual sprite and biome tint.
        /// </summary>
        public void RefreshStartingFloorVisual()
        {
            Sprite latestGround = LoadPlatformSpriteByName("GroundSprite");
            if (latestGround != null)
            {
                groundSprite = latestGround;
            }

            if (floorRenderer == null)
            {
                GameObject floorGo = GameObject.Find("Floor");
                if (floorGo != null)
                {
                    floorRenderer = floorGo.GetComponent<SpriteRenderer>();
                }
            }

            if (floorRenderer != null)
            {
                if (groundSprite != null)
                {
                    floorRenderer.sprite = groundSprite;
                }
                floorRenderer.color = BiomeManager.Instance != null ? BiomeManager.Instance.CurrentPlatformTint : Color.white;
            }
        }

        /// <summary>
        /// Refreshes all active pooled platforms with their assigned block variant sprite and current altitude tint.
        /// </summary>
        public void RefreshAllPlatformsForSkyTheme()
        {
            EnsurePlatformVariantSpritesLoaded();
            RefreshStartingFloorVisual();
            Color biomePlatTint = BiomeManager.Instance != null ? BiomeManager.Instance.CurrentPlatformTint : Color.white;

            for (int i = 0; i < platformPool.Count; i++)
            {
                GameObject p = platformPool[i];
                if (p == null) continue;

                SpriteRenderer sr = p.GetComponent<SpriteRenderer>();
                if (sr == null) continue;

                if (!platformVisualAssignments.TryGetValue(p, out Vector2Int assign))
                {
                    // Infer shape from localScale if not yet recorded
                    float sx = p.transform.localScale.x;
                    int inferredShape = (sx < 0.65f) ? 1 : ((sx > 1.1f) ? 2 : 0);
                    assign = new Vector2Int(inferredShape, i % VARIANT_COUNT);
                    platformVisualAssignments[p] = assign;
                }

                Sprite nextSprite = GetPlatformVariantSprite(assign.x, assign.y);
                FragilePlatform fragile = p.GetComponent<FragilePlatform>();

                if (fragile != null && fragile.enabled)
                {
                    if (!fragile.IsTriggered)
                    {
                        GetFragilePlatformSprites(assign.x, out Sprite fIdle, out Sprite fBreak);
                        fragile.ConfigureFragile(true, biomePlatTint, nextSprite, fIdle, fBreak);
                    }
                }
                else
                {
                    if (nextSprite != null)
                    {
                        sr.sprite = nextSprite;
                    }
                    sr.color = biomePlatTint;
                    if (fragile != null)
                    {
                        GetFragilePlatformSprites(assign.x, out Sprite fIdle, out Sprite fBreak);
                        fragile.ConfigureFragile(false, biomePlatTint, nextSprite, fIdle, fBreak);
                    }
                }
            }

            if (isHiddenForTitle)
            {
                ApplyTitleVisibilityToPool();
            }
        }

        private Vector3 GetPlatformScale(int shapeChoice)
        {
            if (shapeChoice == 0) return new Vector3(0.8f, 0.8f, 1f);  // Square
            if (shapeChoice == 1) return new Vector3(0.5f, 1.5f, 1f);  // Vertical
            return new Vector3(1.5f, 0.3f, 1f);                       // Horizontal
        }

        private float GetPlatformWidthForChoice(int shapeChoice)
        {
            return GetPlatformScale(shapeChoice).x * 1.28f;
        }

        private Rect GetPlatformWorldRect(Vector3 platformPos, Vector3 platformScale)
        {
            float worldWidth = platformScale.x * 1.28f;
            float worldHeight = platformScale.y * 1.28f;
            return new Rect(platformPos.x - worldWidth / 2f, platformPos.y - worldHeight / 2f, worldWidth, worldHeight);
        }

        public Rect GetEffectivePlatformWorldRect(GameObject platform)
        {
            Vector3 pos = platform.transform.position;
            Vector3 scale = platform.transform.localScale;
            float worldWidth = scale.x * 1.28f;
            float worldHeight = scale.y * 1.28f;

            float minX = pos.x - worldWidth / 2f;
            float maxX = pos.x + worldWidth / 2f;
            float minY = pos.y - worldHeight / 2f;
            float maxY = pos.y + worldHeight / 2f;

            MovingPlatform mp = platform.GetComponent<MovingPlatform>();
            if (mp != null && mp.IsMoving)
            {
                if (mp.Axis == MoveAxis.Vertical)
                {
                    float centerY = mp.InitialY;
                    float totalHeight = worldHeight + mp.MoveRange * 2f;
                    minY = centerY - totalHeight / 2f;
                    maxY = centerY + totalHeight / 2f;
                }
                else if (mp.Axis == MoveAxis.Horizontal)
                {
                    minX = mp.HorizontalMinX - worldWidth / 2f;
                    maxX = mp.HorizontalMaxX + worldWidth / 2f;
                }
            }

            return new Rect(minX, minY, maxX - minX, maxY - minY);
        }

        public bool IsPlatformSolidAndActive(GameObject p)
        {
            if (p == null || !p.activeInHierarchy) return false;
            BoxCollider2D col = p.GetComponent<BoxCollider2D>();
            if (col != null && !col.enabled) return false;
            return true;
        }

        private Rect GetEnemyWorldRect(Vector3 platformPos, Vector3 platformScale, Vector3 enemyLocalPos)
        {
            float enemyWorldX = platformPos.x + enemyLocalPos.x * platformScale.x;
            float enemyWorldY = platformPos.y + enemyLocalPos.y * platformScale.y;
            return new Rect(enemyWorldX - enemyScale / 2f, enemyWorldY - enemyScale / 2f, enemyScale, enemyScale);
        }

        private bool RectsOverlap(Rect r1, Rect r2, float margin = 0.05f)
        {
            return (r1.xMin - margin < r2.xMax &&
                    r1.xMax + margin > r2.xMin &&
                    r1.yMin - margin < r2.yMax &&
                    r1.yMax + margin > r2.yMin);
        }

        private bool IsWallGapInvalid(Rect platformRect)
        {
            float leftWallGap = platformRect.xMin - WallLanes.LeftWallX;
            float rightWallGap = WallLanes.RightWallX - platformRect.xMax;

            // Either completely flush against the wall (gap ~ 0) or wide enough for the cat (>= WallLanes.MinPassableGap)
            if (!WallLanes.IsWallGapValid(leftWallGap) || !WallLanes.IsWallGapValid(rightWallGap))
            {
                return true;
            }

            return false;
        }

        private bool RectsOverlapOrNarrowGap(Rect r1, Rect r2)
        {
            return !WallLanes.ArePlatformRectsSeparatedEnough(r1, r2);
        }

        /// <summary>
        /// Returns the highest top Y coordinate of any active wall-lane blocker (either a wall-intruding platform
        /// or an active wall spike in WallManager) on the specified wall with bottom Y <= maxY.
        /// Defaults to initialSpawnY (-3f) if no blocker exists yet on that wall.
        /// </summary>
        public float GetHighestWallBlockerY(bool leftWall, float maxY = float.PositiveInfinity, GameObject ignorePlatform = null)
        {
            float highest = initialSpawnY;

            for (int i = 0; i < platformPool.Count; i++)
            {
                GameObject p = platformPool[i];
                if (p == null || p == ignorePlatform || !IsPlatformSolidAndActive(p))
                    continue;

                Rect r = GetEffectivePlatformWorldRect(p);
                if (r.yMin > maxY)
                    continue;

                bool intrudes = leftWall
                    ? WallLanes.IntrudesLeftLane(r)
                    : WallLanes.IntrudesRightLane(r);

                if (intrudes && r.yMax > highest)
                {
                    highest = r.yMax;
                }
            }

            WallManager wm = WallManager.Instance != null ? WallManager.Instance : GetComponent<WallManager>();
            if (wm != null)
            {
                float spikeTopY = wm.GetHighestActiveSpikeTopY(leftWall, maxY);
                if (spikeTopY > highest)
                {
                    highest = spikeTopY;
                }
            }

            return highest;
        }

        private bool TryPlaceFlushOnWall(
            GameObject platform,
            ref int shapeChoice,
            bool leftWall,
            float startTargetY,
            bool shouldSpawnEnemy,
            out Vector3 chosenPos,
            out Vector3 chosenEnemyLocalPos)
        {
            chosenPos = Vector3.zero;
            chosenEnemyLocalPos = Vector3.zero;

            // Try current shape first (unless it is a tall vertical pillar), then fallback to compact Square (0)
            int[] shapesToTry = (shapeChoice == 0)
                ? new int[] { 0 }
                : (shapeChoice == 1 ? new int[] { 0, 2 } : new int[] { shapeChoice, 0 });

            for (int s = 0; s < shapesToTry.Length; s++)
            {
                int candidateShape = shapesToTry[s];
                if (candidateShape != shapeChoice)
                {
                    shapeChoice = candidateShape;
                    ConfigurePlatformShape(platform, shapeChoice);
                }

                Vector3 platformScale = platform.transform.localScale;
                float worldWidth = platformScale.x * 1.28f;
                float maxX = Mathf.Max(0f, WallLanes.RightWallX - (worldWidth / 2f));
                float wallFlushX = leftWall ? -maxX : maxX;

                float candidateY = startTargetY;
                for (int yStep = 0; yStep < 16; yStep++)
                {
                    Vector3 candidatePos = new Vector3(wallFlushX, candidateY, 0f);
                    Vector3 candidateEnemyLocalPos = Vector3.zero;

                    if (shouldSpawnEnemy)
                    {
                        float maxWorldOffsetX = Mathf.Max(0f, (worldWidth / 2f) - (enemyScale / 2f));
                        float maxLocalX = maxWorldOffsetX / platformScale.x;
                        float randomLocalX = Random.Range(-maxLocalX, maxLocalX);
                        float localY = 0.64f + ((enemyScale / 2f) / platformScale.y);
                        candidateEnemyLocalPos = new Vector3(randomLocalX, localY, 0f);
                    }

                    if (IsValidPlacement(platform, candidatePos, platformScale, shouldSpawnEnemy, candidateEnemyLocalPos))
                    {
                        chosenPos = candidatePos;
                        chosenEnemyLocalPos = candidateEnemyLocalPos;
                        return true;
                    }

                    candidateY += 0.2f;
                }
            }

            return false;
        }

        public void SelectPlatformPlacement(
            GameObject platform,
            ref int shapeChoice,
            float startTargetY,
            bool shouldSpawnEnemy,
            out Vector3 chosenPos,
            out Vector3 chosenEnemyLocalPos)
        {
            chosenPos = Vector3.zero;
            chosenEnemyLocalPos = Vector3.zero;
            bool found = false;

            float maxEmptySpan = DifficultyDirector.Instance != null
                ? DifficultyDirector.Instance.GetMaxEmptyWallSpan(startTargetY)
                : 7.5f;

            // Measure uninterrupted empty vertical stretch on both walls (including any upcoming spike within +2.0u)
            float leftBlockerY = GetHighestWallBlockerY(true, startTargetY + 2.0f, platform);
            float rightBlockerY = GetHighestWallBlockerY(false, startTargetY + 2.0f, platform);
            float leftEmptySpan = startTargetY - leftBlockerY;
            float rightEmptySpan = startTargetY - rightBlockerY;

            // 1. Hard Drought Cap: if either wall has been empty for >= maxEmptySpan, actively place a wall-flush platform
            if (leftEmptySpan >= maxEmptySpan || rightEmptySpan >= maxEmptySpan)
            {
                bool firstLeft = leftEmptySpan >= rightEmptySpan;
                float firstSpan = firstLeft ? leftEmptySpan : rightEmptySpan;
                float secondSpan = firstLeft ? rightEmptySpan : leftEmptySpan;

                if (firstSpan >= maxEmptySpan &&
                    TryPlaceFlushOnWall(platform, ref shapeChoice, firstLeft, startTargetY, shouldSpawnEnemy, out chosenPos, out chosenEnemyLocalPos))
                {
                    return;
                }

                if (secondSpan >= maxEmptySpan &&
                    TryPlaceFlushOnWall(platform, ref shapeChoice, !firstLeft, startTargetY, shouldSpawnEnemy, out chosenPos, out chosenEnemyLocalPos))
                {
                    return;
                }
            }

            // 2. Soft Pity Ramp: boost wall-flush probability from 15% up to 48% as a wall's empty span approaches maxEmptySpan
            float leftWallProb = 0.15f;
            float rightWallProb = 0.15f;
            float rampStart = maxEmptySpan * 0.60f;
            if (leftEmptySpan > rampStart)
            {
                float t = Mathf.Clamp01((leftEmptySpan - rampStart) / Mathf.Max(0.5f, maxEmptySpan - rampStart));
                leftWallProb = Mathf.Lerp(0.15f, 0.48f, t);
            }
            if (rightEmptySpan > rampStart)
            {
                float t = Mathf.Clamp01((rightEmptySpan - rampStart) / Mathf.Max(0.5f, maxEmptySpan - rampStart));
                rightWallProb = Mathf.Lerp(0.15f, 0.48f, t);
            }

            Vector3 platformScale = platform.transform.localScale;
            float worldWidth = platformScale.x * 1.28f;
            float maxX = Mathf.Max(0f, WallLanes.RightWallX - (worldWidth / 2f));
            float airMaxX = Mathf.Max(0f, (WallLanes.RightWallX - WallLanes.MinPassableGap) - (worldWidth / 2f));

            float targetY = startTargetY;
            for (int yStep = 0; yStep < 30 && !found; yStep++)
            {
                for (int xStep = 0; xStep < 20; xStep++)
                {
                    float candidateX;
                    float randVal = Random.value;
                    if (randVal < leftWallProb)
                    {
                        candidateX = -maxX; // Flush against left wall
                    }
                    else if (randVal < leftWallProb + rightWallProb)
                    {
                        candidateX = maxX; // Flush against right wall
                    }
                    else
                    {
                        candidateX = Random.Range(-airMaxX, airMaxX); // Middle air zone
                    }

                    Vector3 candidatePos = new Vector3(candidateX, targetY, 0f);

                    Vector3 candidateEnemyLocalPos = Vector3.zero;
                    if (shouldSpawnEnemy)
                    {
                        float maxWorldOffsetX = Mathf.Max(0f, (worldWidth / 2f) - (enemyScale / 2f));
                        float maxLocalX = maxWorldOffsetX / platformScale.x;
                        float randomLocalX = Random.Range(-maxLocalX, maxLocalX);
                        float localY = 0.64f + ((enemyScale / 2f) / platformScale.y);
                        candidateEnemyLocalPos = new Vector3(randomLocalX, localY, 0f);
                    }

                    if (IsValidPlacement(platform, candidatePos, platformScale, shouldSpawnEnemy, candidateEnemyLocalPos))
                    {
                        chosenPos = candidatePos;
                        chosenEnemyLocalPos = candidateEnemyLocalPos;
                        found = true;
                        break;
                    }
                }
                if (!found)
                {
                    targetY += 0.2f;
                }
            }

            // Safe centered fallback: x = 0f never touches either wall lane (leaves >= 1.65u to both walls)
            if (!found)
            {
                if (shouldSpawnEnemy)
                {
                    float localY = 0.64f + ((enemyScale / 2f) / platformScale.y);
                    chosenEnemyLocalPos = new Vector3(0f, localY, 0f);
                }
                for (int fallbackStep = 0; fallbackStep < 40; fallbackStep++)
                {
                    Vector3 fallbackCandidate = new Vector3(0f, targetY, 0f);
                    if (IsValidPlacement(platform, fallbackCandidate, platformScale, shouldSpawnEnemy, chosenEnemyLocalPos))
                    {
                        chosenPos = fallbackCandidate;
                        found = true;
                        break;
                    }
                    targetY += 0.25f;
                }
                if (!found)
                {
                    chosenPos = new Vector3(0f, targetY, 0f);
                }
            }
        }

        /// <summary>
        /// Returns true if any active, solid platform on the specified wall lane conflicts vertically
        /// (within MinLaneStagger) with [bandMinY, bandMaxY]. Outputs the most inward edge X and lowest Y bound.
        /// </summary>
        public bool IsLaneBlockedByPlatform(bool leftLane, float bandMinY, float bandMaxY, GameObject ignore, out float mostInnerEdgeX, out float blockerMinY)
        {
            mostInnerEdgeX = leftLane ? WallLanes.LeftWallX : WallLanes.RightWallX;
            blockerMinY = float.MaxValue;
            bool found = false;

            for (int i = 0; i < platformPool.Count; i++)
            {
                GameObject p = platformPool[i];
                if (p == ignore || !IsPlatformSolidAndActive(p)) continue;

                Rect r = GetEffectivePlatformWorldRect(p);
                bool inLane = leftLane ? WallLanes.IntrudesLeftLane(r) : WallLanes.IntrudesRightLane(r);
                if (!inLane) continue;

                if (WallLanes.BandsConflict(bandMinY, bandMaxY, r.yMin, r.yMax))
                {
                    found = true;
                    if (leftLane)
                    {
                        if (r.xMax > mostInnerEdgeX) mostInnerEdgeX = r.xMax;
                    }
                    else
                    {
                        if (r.xMin < mostInnerEdgeX) mostInnerEdgeX = r.xMin;
                    }
                    if (r.yMin < blockerMinY)
                    {
                        blockerMinY = r.yMin;
                    }
                }
            }

            return found;
        }

        /// <summary>
        /// Option B check: returns true if the horizontal opening between two opposite-wall blockers is at least
        /// MinOpeningWidth wide AND there is a solid, non-fragile, non-moving, enemy-free middle platform sitting
        /// StepMinBelow..StepMaxBelow underneath the blockade and aligned under the opening.
        /// </summary>
        public bool HasSteppingStone(float blockadeBottomY, float openingMinX, float openingMaxX, GameObject ignore = null)
        {
            if (openingMaxX - openingMinX < WallLanes.MinOpeningWidth)
            {
                return false;
            }

            float minTopY = blockadeBottomY - WallLanes.StepMaxBelow;
            float maxTopY = blockadeBottomY - WallLanes.StepMinBelow;

            for (int i = 0; i < platformPool.Count; i++)
            {
                GameObject p = platformPool[i];
                if (p == ignore || !IsPlatformSolidAndActive(p)) continue;

                // Must not be fragile
                FragilePlatform fragile = p.GetComponent<FragilePlatform>();
                if (fragile != null && fragile.enabled) continue;

                // Must not be moving
                MovingPlatform mp = p.GetComponent<MovingPlatform>();
                if (mp != null && mp.IsMoving) continue;

                // Must not have an active enemy mouse
                Transform enemy = p.transform.Find("Enemy");
                if (enemy != null && enemy.gameObject.activeSelf) continue;

                Rect r = GetPlatformWorldRect(p.transform.position, p.transform.localScale);

                // Must be truly in the middle (not intruding into either wall lane)
                if (WallLanes.IntrudesLeftLane(r) || WallLanes.IntrudesRightLane(r)) continue;

                // Top surface must sit within the reachable jump window below the blockade
                if (r.yMax < minTopY || r.yMax > maxTopY) continue;

                // Center of the stepping stone must lie beneath the central opening
                if (r.center.x < openingMinX || r.center.x > openingMaxX) continue;

                // Must not have an active wall spike dangerously close
                if (WallManager.Instance != null && WallManager.Instance.IsSpikeNear(r.center.x, r.center.y, 1.35f)) continue;

                return true;
            }

            return false;
        }

        /// <summary>
        /// Checks if placing a wall-lane-intruding platform with candidateRect creates an unfair dual-wall blockade
        /// against any opposite-wall spike or opposite-wall platform.
        /// </summary>
        public bool IsBlockadeUnfair(Rect candidateRect, bool blockingLeft, GameObject ignore = null)
        {
            bool oppSpikeBlocked = false;
            float oppSpikeInnerX = 0f;
            float oppSpikeMinY = float.MaxValue;

            if (WallManager.Instance != null)
            {
                oppSpikeBlocked = WallManager.Instance.IsLaneBlockedBySpike(
                    !blockingLeft,
                    candidateRect.yMin,
                    candidateRect.yMax,
                    null,
                    out oppSpikeInnerX,
                    out oppSpikeMinY);
            }

            bool oppPlatBlocked = IsLaneBlockedByPlatform(
                !blockingLeft,
                candidateRect.yMin,
                candidateRect.yMax,
                ignore,
                out float oppPlatInnerX,
                out float oppPlatMinY);

            if (!oppSpikeBlocked && !oppPlatBlocked)
            {
                return false; // Opposite wall lane is open
            }

            float leftInnerX;
            float rightInnerX;
            if (blockingLeft)
            {
                leftInnerX = candidateRect.xMax;
                rightInnerX = float.MaxValue;
                if (oppSpikeBlocked) rightInnerX = Mathf.Min(rightInnerX, oppSpikeInnerX);
                if (oppPlatBlocked) rightInnerX = Mathf.Min(rightInnerX, oppPlatInnerX);
            }
            else
            {
                rightInnerX = candidateRect.xMin;
                leftInnerX = float.MinValue;
                if (oppSpikeBlocked) leftInnerX = Mathf.Max(leftInnerX, oppSpikeInnerX);
                if (oppPlatBlocked) leftInnerX = Mathf.Max(leftInnerX, oppPlatInnerX);
            }

            float blockadeBottomY = candidateRect.yMin;
            if (oppSpikeBlocked) blockadeBottomY = Mathf.Min(blockadeBottomY, oppSpikeMinY);
            if (oppPlatBlocked) blockadeBottomY = Mathf.Min(blockadeBottomY, oppPlatMinY);

            return !HasSteppingStone(blockadeBottomY, leftInnerX, rightInnerX, ignore);
        }

        private bool IsValidPlacement(
            GameObject currentPlatform,
            Vector3 candidatePos,
            Vector3 platformScale,
            bool hasEnemy,
            Vector3 enemyLocalPos,
            float verticalMoveExpand = 0f,
            float sweepMinX = float.NaN,
            float sweepMaxX = float.NaN)
        {
            Rect baseRect = GetPlatformWorldRect(candidatePos, platformScale);
            float xMin = baseRect.xMin;
            float xMax = baseRect.xMax;

            if (!float.IsNaN(sweepMinX) && !float.IsNaN(sweepMaxX))
            {
                float halfWidth = (platformScale.x * 1.28f) * 0.5f;
                xMin = sweepMinX - halfWidth;
                xMax = sweepMaxX + halfWidth;
            }

            Rect candidatePlatformRect = new Rect(
                xMin,
                baseRect.yMin - verticalMoveExpand,
                xMax - xMin,
                baseRect.height + verticalMoveExpand * 2f);

            // 1. Check Platform vs Wall Gap (Left Wall & Right Wall: either completely flush or >= MinPassableGap)
            if (IsWallGapInvalid(candidatePlatformRect))
            {
                return false;
            }

            // 2. Check Platform vs Active Same-Wall Spikes (must leave at least MinPassableGap vertically)
            if (WallManager.Instance != null)
            {
                float halfHeight = candidatePlatformRect.height * 0.5f;
                float spikeClearance = halfHeight + WallLanes.MinPassableGap;
                if (WallLanes.IntrudesLeftLane(candidatePlatformRect) && WallManager.Instance.IsSpikeNear(candidatePlatformRect.xMin, candidatePos.y, spikeClearance))
                {
                    return false;
                }
                if (WallLanes.IntrudesRightLane(candidatePlatformRect) && WallManager.Instance.IsSpikeNear(candidatePlatformRect.xMax, candidatePos.y, spikeClearance))
                {
                    return false;
                }
            }

            // 3. Check Opposite-Wall Blockade (spike or wall-flush platform on the opposite wall at same height)
            if (WallLanes.IntrudesLeftLane(candidatePlatformRect) && IsBlockadeUnfair(candidatePlatformRect, true, currentPlatform))
            {
                return false;
            }
            if (WallLanes.IntrudesRightLane(candidatePlatformRect) && IsBlockadeUnfair(candidatePlatformRect, false, currentPlatform))
            {
                return false;
            }

            Rect candidateEnemyRect = new Rect();
            if (hasEnemy)
            {
                float enemyWorldY = candidatePos.y + enemyLocalPos.y * platformScale.y;
                float enemyLocalWorldX = enemyLocalPos.x * platformScale.x;
                float enemyMinX = candidatePos.x + enemyLocalWorldX - enemyScale / 2f;
                float enemyMaxX = candidatePos.x + enemyLocalWorldX + enemyScale / 2f;

                if (!float.IsNaN(sweepMinX) && !float.IsNaN(sweepMaxX))
                {
                    enemyMinX = sweepMinX + enemyLocalWorldX - enemyScale / 2f;
                    enemyMaxX = sweepMaxX + enemyLocalWorldX + enemyScale / 2f;
                }

                candidateEnemyRect = new Rect(enemyMinX, enemyWorldY - enemyScale / 2f, enemyMaxX - enemyMinX, enemyScale);
            }

            for (int i = 0; i < platformPool.Count; i++)
            {
                GameObject other = platformPool[i];
                if (other == currentPlatform || !IsPlatformSolidAndActive(other))
                    continue;

                Rect otherPlatformRect = GetEffectivePlatformWorldRect(other);

                // 4. Check Platform vs Platform overlap & all directional gaps (left/right, top/bottom, diagonal >= MinPassableGap)
                if (RectsOverlapOrNarrowGap(candidatePlatformRect, otherPlatformRect))
                {
                    return false;
                }

                // 5. Check Platform vs Other Platform's active Enemy
                Transform otherEnemyTransform = other.transform.Find("Enemy");
                if (otherEnemyTransform != null && otherEnemyTransform.gameObject.activeSelf)
                {
                    Rect otherEnemyRect = new Rect(
                        otherEnemyTransform.position.x - enemyScale / 2f,
                        otherEnemyTransform.position.y - enemyScale / 2f,
                        enemyScale,
                        enemyScale
                    );

                    if (RectsOverlap(candidatePlatformRect, otherEnemyRect, 0.25f))
                    {
                        return false;
                    }

                    if (hasEnemy && RectsOverlap(candidateEnemyRect, otherEnemyRect, 0.25f))
                    {
                        return false;
                    }
                }

                // 6. Check Candidate Enemy vs Other Platform
                if (hasEnemy && RectsOverlap(candidateEnemyRect, otherPlatformRect, 0.25f))
                {
                    return false;
                }
            }

            return true;
        }

        public bool TryGetHorizontalSweep(float spawnX, float halfW, out float minX, out float maxX)
        {
            float airLimit = (WallLanes.RightWallX - WallLanes.LaneWidth) - halfW;
            if (airLimit <= 0.1f)
            {
                minX = 0f;
                maxX = 0f;
                return false;
            }

            // Must be spawned inside the air zone (wall-flush platforms cannot move horizontally)
            if (Mathf.Abs(spawnX) > airLimit + 0.001f)
            {
                minX = 0f;
                maxX = 0f;
                return false;
            }

            minX = Mathf.Max(-airLimit, spawnX - horizontalMoveRange);
            maxX = Mathf.Min(airLimit, spawnX + horizontalMoveRange);

            if ((maxX - minX) < minHorizontalSweep)
            {
                return false;
            }

            return true;
        }

        private void ConfigureMover(GameObject platform, int shapeChoice, Vector3 pos, Vector3 scale, bool hasEnemy, Vector3 enemyLocalPos)
        {
            MovingPlatform mp = platform.GetComponent<MovingPlatform>();
            if (mp == null) return;

            float moveChance = DifficultyDirector.Instance != null
                ? DifficultyDirector.Instance.GetMovingPlatformChance(pos.y)
                : ((pos.y >= movingPlatformScoreThreshold) ? movingPlatformChance : 0f);
            float speedMult = DifficultyDirector.Instance != null
                ? DifficultyDirector.Instance.GetMovingSpeedMultiplier(pos.y)
                : 1f;

            MoveAxis chosenAxis = MoveAxis.None;
            float sweepMinX = 0f;
            float sweepMaxX = 0f;

            // Only Square (0) or Horizontally Long (2) platforms can move (shapeChoice 1 is vertical pillar)
            if (shapeChoice != 1 && Random.value <= moveChance)
            {
                float halfW = (scale.x * 1.28f) * 0.5f;
                bool hOk = TryGetHorizontalSweep(pos.x, halfW, out sweepMinX, out sweepMaxX)
                    && IsValidPlacement(platform, pos, scale, hasEnemy, enemyLocalPos, 0f, sweepMinX, sweepMaxX);
                bool vOk = IsValidPlacement(platform, pos, scale, hasEnemy, enemyLocalPos, mp.MoveRange);

                float horizontalShare = DifficultyDirector.Instance != null
                    ? DifficultyDirector.Instance.GetHorizontalMoveShare(pos.y)
                    : 0.5f;

                bool preferHorizontal = Random.value < horizontalShare;
                if (preferHorizontal)
                {
                    chosenAxis = hOk ? MoveAxis.Horizontal : (vOk ? MoveAxis.Vertical : MoveAxis.None);
                }
                else
                {
                    chosenAxis = vOk ? MoveAxis.Vertical : (hOk ? MoveAxis.Horizontal : MoveAxis.None);
                }
            }

            mp.ConfigureMovement(shapeChoice, chosenAxis, speedMult, sweepMinX, sweepMaxX);
        }

        private void InitializePool()
        {
            GameObject template = platformPrefab;

            // If no prefab is assigned, programmatically create a default platform
            bool createdTemporaryTemplate = false;
            if (template == null)
            {
                template = CreateDefaultPlatformTemplate();
                createdTemporaryTemplate = true;
            }

            float currentSpawnY = initialSpawnY;

            for (int i = 0; i < poolSize; i++)
            {
                GameObject platformInstance = Instantiate(template, transform);
                platformPool.Add(platformInstance);

                // Pick a random shape choice (0 = Square, 1 = Vertical, 2 = Horizontal)
                int shapeChoice = Random.Range(0, 3);
                ConfigurePlatformShape(platformInstance, shapeChoice);

                float enemyChance = DifficultyDirector.Instance != null
                    ? DifficultyDirector.Instance.GetEnemyChance(currentSpawnY)
                    : 0.1f;
                bool shouldSpawnEnemy = Random.value <= enemyChance;

                SelectPlatformPlacement(
                    platformInstance,
                    ref shapeChoice,
                    currentSpawnY,
                    shouldSpawnEnemy,
                    out Vector3 chosenPos,
                    out Vector3 chosenEnemyLocalPos);

                Vector3 platformScale = platformInstance.transform.localScale;
                platformInstance.transform.position = chosenPos;
                platformInstance.SetActive(true);

                // Configure MovingPlatform (randomly selecting between horizontal and vertical if eligible)
                ConfigureMover(platformInstance, shapeChoice, chosenPos, platformScale, shouldSpawnEnemy, chosenEnemyLocalPos);

                // Attach FragilePlatform component
                FragilePlatform fragileComp = platformInstance.AddComponent<FragilePlatform>();

                // Configure Fragile Platform (all 3 shapes have dedicated wooden fragile skins when no enemy is present)
                if (!platformVisualAssignments.TryGetValue(platformInstance, out Vector2Int initAssign))
                {
                    initAssign = new Vector2Int(shapeChoice, 0);
                }
                int finalInitShape = initAssign.x;
                Sprite initNormalSp = GetPlatformVariantSprite(finalInitShape, initAssign.y);
                float effFragileChance = DifficultyDirector.Instance != null
                    ? DifficultyDirector.Instance.GetFragileChance(chosenPos.y)
                    : fragilePlatformChance;
                bool isFragile = !shouldSpawnEnemy && (Random.value <= effFragileChance);
                SpriteRenderer sr = platformInstance.GetComponent<SpriteRenderer>();
                Color baseCol = (BiomeManager.Instance != null) ? BiomeManager.Instance.CurrentPlatformTint : ((sr != null) ? sr.color : Color.white);
                GetFragilePlatformSprites(finalInitShape, out Sprite fIdle, out Sprite fBreak);
                fragileComp.ConfigureFragile(isFragile, baseCol, initNormalSp != null ? initNormalSp : (sr != null ? sr.sprite : null), fIdle, fBreak);

                // Determine mutually exclusive item spawns (enforcing minimum altitude and vertical spacing gap)
                CanSpawnPowerupAt(chosenPos.y, platformInstance, out bool allowMagnet, out bool allowShield);
                bool shouldSpawnMagnet = !shouldSpawnEnemy && allowMagnet && (Random.value <= magnetSpawnChance);
                bool shouldSpawnShield = !shouldSpawnEnemy && !shouldSpawnMagnet && allowShield && (Random.value <= shieldSpawnChance);
                bool allowSpringPad = !isFragile && !shouldSpawnEnemy && !shouldSpawnMagnet && !shouldSpawnShield && CanSpawnSpringPadAt(chosenPos.y, platformInstance);
                bool shouldSpawnSpringPad = allowSpringPad && (Random.value <= springPadSpawnChance);
                bool shouldSpawnFishTreat = !shouldSpawnEnemy && !shouldSpawnMagnet && !shouldSpawnShield && !shouldSpawnSpringPad && (Random.value <= fishTreatSpawnChance);

                // Ensure items never spawn on or dangerously near active wall spikes (accounting for moving platform travel range)
                if (WallManager.Instance != null && (shouldSpawnMagnet || shouldSpawnShield || shouldSpawnFishTreat || shouldSpawnSpringPad))
                {
                    float itemWorldY = chosenPos.y + 0.64f * platformScale.y + (fishTreatScale * 0.5f + 0.25f);
                    MovingPlatform movingComp = platformInstance.GetComponent<MovingPlatform>();
                    float moveExpand = (movingComp != null && movingComp.IsMoving) ? movingComp.VerticalTravel : 0f;
                    if (WallManager.Instance.IsSpikeNear(chosenPos.x, itemWorldY, 1.35f + moveExpand))
                    {
                        shouldSpawnMagnet = false;
                        shouldSpawnShield = false;
                        shouldSpawnFishTreat = false;
                        shouldSpawnSpringPad = false;
                    }
                }

                if (shouldSpawnMagnet || shouldSpawnShield)
                {
                    lastPowerupSpawnY = chosenPos.y;
                }
                if (shouldSpawnSpringPad)
                {
                    lastSpringPadSpawnY = chosenPos.y;
                }

                // Create and attach the pooled Enemy child GameObject
                CreateEnemyChild(platformInstance, shouldSpawnEnemy, chosenEnemyLocalPos);

                // Create and attach the pooled MagnetItem child GameObject
                Vector3 chosenMagnetLocalPos = Vector3.zero;
                if (shouldSpawnMagnet)
                {
                    float magnetLocalY = 0.64f + ((magnetItemScale / 2f + 0.3f) / platformScale.y);
                    chosenMagnetLocalPos = new Vector3(0f, magnetLocalY, 0f);
                }
                CreateMagnetChild(platformInstance, shouldSpawnMagnet, chosenMagnetLocalPos);

                // Create and attach the pooled ShieldItem child GameObject
                Vector3 chosenShieldLocalPos = Vector3.zero;
                if (shouldSpawnShield)
                {
                    float shieldLocalY = 0.64f + ((shieldItemScale / 2f + 0.3f) / platformScale.y);
                    chosenShieldLocalPos = new Vector3(0f, shieldLocalY, 0f);
                }
                CreateShieldChild(platformInstance, shouldSpawnShield, chosenShieldLocalPos);

                // Create and attach the pooled FishTreat child GameObject
                Vector3 chosenFishTreatLocalPos = Vector3.zero;
                if (shouldSpawnFishTreat)
                {
                    float localY = 0.64f + ((fishTreatScale / 2f + 0.25f) / platformScale.y);
                    chosenFishTreatLocalPos = new Vector3(0f, localY, 0f);
                }
                CreateFishTreatChild(platformInstance, shouldSpawnFishTreat, chosenFishTreatLocalPos);
                if (shouldSpawnFishTreat)
                {
                    MovingPlatform movingComp = platformInstance.GetComponent<MovingPlatform>();
                    bool isRisky = isFragile || (movingComp != null && movingComp.IsMoving);
                    bool isGolden = isRisky && (Random.value <= EffectiveGoldenFishSpawnChance);
                    FishTreat ft = platformInstance.GetComponentInChildren<FishTreat>(true);
                    if (ft != null)
                    {
                        ft.SetGolden(isGolden, fishTreatSprite, fishTreatGoldSprite);
                    }
                }

                // Create and attach the pooled SpringPad child GameObject
                Vector3 chosenSpringPadLocalPos = Vector3.zero;
                if (shouldSpawnSpringPad)
                {
                    float localY = 0.50f + ((springPadScale * 0.45f) / platformScale.y);
                    chosenSpringPadLocalPos = new Vector3(0f, localY, 0f);
                }
                CreateSpringPadChild(platformInstance, shouldSpawnSpringPad, chosenSpringPadLocalPos);

                highestPlatformY = Mathf.Max(highestPlatformY, chosenPos.y);
                float minSp = minVerticalSpacing;
                float maxSp = maxVerticalSpacing;
                if (DifficultyDirector.Instance != null)
                {
                    DifficultyDirector.Instance.GetPlatformSpacing(highestPlatformY, out minSp, out maxSp);
                }
                currentSpawnY = highestPlatformY + Random.Range(minSp, maxSp);
            }

            // Cleanup the temporary template if we created one
            if (createdTemporaryTemplate)
            {
                Destroy(template);
            }

            if (WallManager.Instance != null)
            {
                WallManager.Instance.ValidateSpikePositions();
            }

            Debug.Log($"Initialized platform pool with {poolSize} randomized platforms and pooled enemies.");
        }

        private void ConfigurePlatformShape(GameObject platform, int shapeChoice)
        {
            SpriteRenderer spriteRenderer = platform.GetComponent<SpriteRenderer>();
            BoxCollider2D collider = platform.GetComponent<BoxCollider2D>();
            // Platforms act as solid physical obstacles (player cannot pass through from below)
            PlatformEffector2D effector = platform.GetComponent<PlatformEffector2D>();
            if (effector != null)
            {
                effector.enabled = false;
            }

            if (collider != null)
            {
                collider.enabled = true;
                collider.usedByEffector = false;
            }

            // Always destroy any dynamic child rendering objects from previous recycles (cleanup fallback)
            Transform oldGrassCap = platform.transform.Find("GrassCap");
            if (oldGrassCap != null) Destroy(oldGrassCap.gameObject);
            Transform oldDirtBody = platform.transform.Find("DirtBody");
            if (oldDirtBody != null) Destroy(oldDirtBody.gameObject);

            // Re-enable main SpriteRenderer
            if (spriteRenderer != null)
            {
                spriteRenderer.enabled = true;
            }

            Vector3 scale = GetPlatformScale(shapeChoice);
            int variantIndex = Random.Range(0, VARIANT_COUNT);
            platformVisualAssignments[platform] = new Vector2Int(shapeChoice, variantIndex);

            Sprite variantSprite = GetPlatformVariantSprite(shapeChoice, variantIndex);

            Sprite spriteToUse = wallSquareSprite;
            Color colorToUse = new Color(0.3f, 0.75f, 0.65f, 1f); // Premium soft teal fallback for blocks

            if (variantSprite != null)
            {
                spriteToUse = variantSprite;
                colorToUse = Color.white;
            }
            else if (shapeChoice == 0 && groundSquareSprite != null)
            {
                spriteToUse = groundSquareSprite;
                colorToUse = Color.white;
            }
            else if (shapeChoice == 1 && groundVerticalSprite != null)
            {
                spriteToUse = groundVerticalSprite;
                colorToUse = Color.white;
            }
            else if (groundHorizontalSprite != null)
            {
                spriteToUse = groundHorizontalSprite;
                colorToUse = Color.white;
            }
            else if (groundSquareSprite != null)
            {
                spriteToUse = groundSquareSprite;
                colorToUse = Color.white;
            }
            else if (groundSprite != null)
            {
                spriteToUse = groundSprite;
                colorToUse = Color.white;
            }

            platform.transform.localScale = scale;

            Color biomePlatTint = (BiomeManager.Instance != null) ? BiomeManager.Instance.CurrentPlatformTint : Color.white;
            if (spriteRenderer != null)
            {
                spriteRenderer.sprite = spriteToUse;
                spriteRenderer.color = colorToUse * biomePlatTint;
            }

            // Set BoxCollider2D size to exact sprite boundaries
            if (collider != null)
            {
                if (spriteRenderer != null && spriteRenderer.sprite != null)
                {
                    collider.size = spriteRenderer.sprite.bounds.size;
                }
                else
                {
                    collider.size = new Vector2(1.28f, 1.28f);
                }
            }

            // Attach MovingPlatform component (configured after final chosenPos is determined)
            MovingPlatform movingComp = platform.GetComponent<MovingPlatform>();
            if (movingComp == null)
            {
                movingComp = platform.AddComponent<MovingPlatform>();
            }
        }

        private void CreateEnemyChild(GameObject platform, bool shouldSpawnEnemy, Vector3 enemyLocalPos)
        {
            GameObject enemyGo = new GameObject("Enemy");
            enemyGo.transform.SetParent(platform.transform);

            Vector3 platformScale = platform.transform.localScale;
            float px = platformScale.x;
            float py = platformScale.y;

            enemyGo.transform.localPosition = enemyLocalPos;

            // Compensate for parent platform scale to ensure enemy world scale matches enemyScale
            enemyGo.transform.localScale = new Vector3(enemyScale / px, enemyScale / py, 1f);

            // Add visual component
            SpriteRenderer enemyRenderer = enemyGo.AddComponent<SpriteRenderer>();
            if (enemySprite != null)
            {
                enemyRenderer.sprite = enemySprite;
            }
            enemyRenderer.color = Color.white; // Render actual sprite colors (e.g. mouse texture)
            enemyRenderer.sortingOrder = 5;

            // Add standard trigger collider matching the triangle shape
            PolygonCollider2D polygonCollider = enemyGo.AddComponent<PolygonCollider2D>();
            polygonCollider.isTrigger = true;

            // Assign to 'Enemy' layer for spatial query matching
            int enemyLayerIndex = LayerMask.NameToLayer("Enemy");
            if (enemyLayerIndex != -1)
            {
                enemyGo.layer = enemyLayerIndex;
            }

            // Attach the Enemy component to handle TakeDamage calls
            Enemy enemyComp = enemyGo.AddComponent<Enemy>();
            enemyComp.SetBaseTransform(enemyGo.transform.localPosition, enemyGo.transform.localScale);

            enemyGo.SetActive(shouldSpawnEnemy);
        }

        private void CreateFishTreatChild(GameObject platform, bool shouldSpawnTreat, Vector3 treatLocalPos)
        {
            GameObject treatGo = new GameObject("FishTreat");
            treatGo.transform.SetParent(platform.transform);

            Vector3 platformScale = platform.transform.localScale;
            float px = platformScale.x;
            float py = platformScale.y;

            treatGo.transform.localPosition = treatLocalPos;
            treatGo.transform.localScale = new Vector3(fishTreatScale / px, fishTreatScale / py, 1f);

            SpriteRenderer treatRenderer = treatGo.AddComponent<SpriteRenderer>();
            if (fishTreatSprite != null)
            {
                treatRenderer.sprite = fishTreatSprite;
            }
            treatRenderer.color = Color.white;
            treatRenderer.sortingOrder = 6;

            CircleCollider2D circleCol = treatGo.AddComponent<CircleCollider2D>();
            circleCol.radius = 0.45f;
            circleCol.isTrigger = true;

            FishTreat fishTreat = treatGo.AddComponent<FishTreat>();
            fishTreat.SetBasePosition(treatLocalPos);

            treatGo.SetActive(shouldSpawnTreat);
        }

        private void CreateMagnetChild(GameObject platform, bool shouldSpawnMagnet, Vector3 magnetLocalPos)
        {
            GameObject magnetGo = new GameObject("MagnetItem");
            magnetGo.transform.SetParent(platform.transform);

            Vector3 platformScale = platform.transform.localScale;
            float px = platformScale.x;
            float py = platformScale.y;

            magnetGo.transform.localPosition = magnetLocalPos;
            magnetGo.transform.localScale = new Vector3(magnetItemScale / px, magnetItemScale / py, 1f);

            SpriteRenderer magnetRenderer = magnetGo.AddComponent<SpriteRenderer>();
            if (magnetItemSprite != null)
            {
                magnetRenderer.sprite = magnetItemSprite;
            }
            magnetRenderer.color = Color.white;
            magnetRenderer.sortingOrder = 6;

            CircleCollider2D circleCol = magnetGo.AddComponent<CircleCollider2D>();
            circleCol.radius = 0.45f;
            circleCol.isTrigger = true;

            MagnetItem magnetComp = magnetGo.AddComponent<MagnetItem>();
            magnetComp.SetBasePosition(magnetLocalPos);

            magnetGo.SetActive(shouldSpawnMagnet);
        }

        private void CreateShieldChild(GameObject platform, bool shouldSpawnShield, Vector3 shieldLocalPos)
        {
            GameObject shieldGo = new GameObject("ShieldItem");
            shieldGo.transform.SetParent(platform.transform);

            Vector3 platformScale = platform.transform.localScale;
            float px = platformScale.x;
            float py = platformScale.y;

            shieldGo.transform.localPosition = shieldLocalPos;
            shieldGo.transform.localScale = new Vector3(shieldItemScale / px, shieldItemScale / py, 1f);

            SpriteRenderer shieldRenderer = shieldGo.AddComponent<SpriteRenderer>();
            shieldRenderer.sprite = shieldItemSprite != null ? shieldItemSprite : ShieldItem.GetOrCreateFallbackSprite();
            shieldRenderer.color = Color.white;
            shieldRenderer.sortingOrder = 6;

            CircleCollider2D circleCol = shieldGo.AddComponent<CircleCollider2D>();
            circleCol.radius = 0.45f;
            circleCol.isTrigger = true;

            ShieldItem shieldComp = shieldGo.AddComponent<ShieldItem>();
            shieldComp.SetBasePosition(shieldLocalPos);

            shieldGo.SetActive(shouldSpawnShield);
        }

        private void CreateSpringPadChild(GameObject platform, bool shouldSpawnSpringPad, Vector3 padLocalPos)
        {
            GameObject padGo = new GameObject("SpringPad");
            padGo.transform.SetParent(platform.transform);

            Vector3 platformScale = platform.transform.localScale;
            float px = platformScale.x;
            float py = platformScale.y;

            padGo.transform.localPosition = padLocalPos;
            padGo.transform.localScale = new Vector3(springPadScale / px, springPadScale / py, 1f);

            SpriteRenderer padRenderer = padGo.AddComponent<SpriteRenderer>();
            if (springPadSprite != null)
            {
                padRenderer.sprite = springPadSprite;
            }
            padRenderer.color = Color.white;
            padRenderer.sortingOrder = 6;

            BoxCollider2D boxCol = padGo.AddComponent<BoxCollider2D>();
            boxCol.size = new Vector2(0.9f, 0.45f);
            boxCol.offset = new Vector2(0f, 0.05f);
            boxCol.isTrigger = true;

            SpringPad springPad = padGo.AddComponent<SpringPad>();
            springPad.SetBaseScale(padGo.transform.localScale);

            padGo.SetActive(shouldSpawnSpringPad);
        }

        public float GetHighestPlatformY(GameObject excludePlatform = null)
        {
            float maxY = float.MinValue;
            for (int i = 0; i < platformPool.Count; i++)
            {
                GameObject p = platformPool[i];
                if (p == null || p == excludePlatform || !p.activeInHierarchy) continue;
                if (p.transform.position.y > maxY)
                {
                    maxY = p.transform.position.y;
                }
            }
            return (maxY == float.MinValue) ? initialSpawnY : maxY;
        }

        private void Update()
        {
            if (cameraTransform == null)
            {
                if (Camera.main != null)
                {
                    cameraTransform = Camera.main.transform;
                }
                else return;
            }

            // Calculate the recycle threshold based on camera height
            float recycleThresholdY = cameraTransform.position.y - recycleOffset;

            // Check if any platform has fallen below the camera viewport
            for (int i = 0; i < platformPool.Count; i++)
            {
                GameObject platform = platformPool[i];
                if (platform != null && platform.transform.position.y < recycleThresholdY)
                {
                    RecyclePlatform(platform);
                }
            }
        }

        private void RecyclePlatform(GameObject platform)
        {
            // Pick a random shape choice
            int shapeChoice = Random.Range(0, 3);
            ConfigurePlatformShape(platform, shapeChoice);

            // Dynamically anchor to the current highest active platform in the scene
            float baseTopY = GetHighestPlatformY(platform);
            if (cameraTransform != null)
            {
                float minTopThreshold = cameraTransform.position.y + 5.5f;
                if (baseTopY < minTopThreshold)
                {
                    baseTopY = minTopThreshold;
                }
            }

            float minSp = minVerticalSpacing;
            float maxSp = maxVerticalSpacing;
            if (DifficultyDirector.Instance != null)
            {
                DifficultyDirector.Instance.GetPlatformSpacing(baseTopY, out minSp, out maxSp);
            }
            float targetY = baseTopY + Random.Range(minSp, maxSp);

            float enemyChance = DifficultyDirector.Instance != null
                ? DifficultyDirector.Instance.GetEnemyChance(targetY)
                : 0.1f;
            bool shouldSpawnEnemy = Random.value <= enemyChance;

            SelectPlatformPlacement(
                platform,
                ref shapeChoice,
                targetY,
                shouldSpawnEnemy,
                out Vector3 chosenPos,
                out Vector3 chosenEnemyLocalPos);

            Vector3 platformScale = platform.transform.localScale;
            platform.transform.position = chosenPos;
            highestPlatformY = Mathf.Max(baseTopY, chosenPos.y);

            // Configure MovingPlatform after recycling (randomly selecting between horizontal and vertical if eligible)
            ConfigureMover(platform, shapeChoice, chosenPos, platformScale, shouldSpawnEnemy, chosenEnemyLocalPos);

            // Handle enemy recycling
            Transform enemyTransform = platform.transform.Find("Enemy");
            if (enemyTransform != null)
            {
                if (shouldSpawnEnemy)
                {
                    float px = platformScale.x;
                    float py = platformScale.y;

                    // Re-calculate scale compensation and sync Enemy base transform before enabling
                    Vector3 newEnemyScale = new Vector3(enemyScale / px, enemyScale / py, 1f);
                    Enemy enemyComp = enemyTransform.GetComponent<Enemy>();
                    if (enemyComp != null)
                    {
                        enemyComp.SetBaseTransform(chosenEnemyLocalPos, newEnemyScale);
                    }
                    else
                    {
                        enemyTransform.localScale = newEnemyScale;
                        enemyTransform.localPosition = chosenEnemyLocalPos;
                    }
                }
                enemyTransform.gameObject.SetActive(shouldSpawnEnemy);
            }

            // Configure Fragile Platform (all 3 shapes have dedicated wooden fragile skins when no enemy is present)
            FragilePlatform fragileComp = platform.GetComponent<FragilePlatform>();
            bool isFragile = false;
            if (fragileComp != null)
            {
                fragileComp.ResetFragile();
                if (!platformVisualAssignments.TryGetValue(platform, out Vector2Int recycleAssign))
                {
                    recycleAssign = new Vector2Int(shapeChoice, 0);
                }
                int finalRecycleShape = recycleAssign.x;
                Sprite recycleNormalSp = GetPlatformVariantSprite(finalRecycleShape, recycleAssign.y);
                float effFragileChance = DifficultyDirector.Instance != null
                    ? DifficultyDirector.Instance.GetFragileChance(chosenPos.y)
                    : fragilePlatformChance;
                isFragile = !shouldSpawnEnemy && (Random.value <= effFragileChance);
                SpriteRenderer sr = platform.GetComponent<SpriteRenderer>();
                Color baseCol = (BiomeManager.Instance != null) ? BiomeManager.Instance.CurrentPlatformTint : ((sr != null) ? sr.color : Color.white);
                GetFragilePlatformSprites(finalRecycleShape, out Sprite fIdle, out Sprite fBreak);
                fragileComp.ConfigureFragile(isFragile, baseCol, recycleNormalSp != null ? recycleNormalSp : (sr != null ? sr.sprite : null), fIdle, fBreak);
            }

            // Determine mutually exclusive item spawns (enforcing minimum altitude and vertical spacing gap)
            CanSpawnPowerupAt(chosenPos.y, platform, out bool allowMagnet, out bool allowShield);
            bool shouldSpawnMagnet = !shouldSpawnEnemy && allowMagnet && (Random.value <= magnetSpawnChance);
            bool shouldSpawnShield = !shouldSpawnEnemy && !shouldSpawnMagnet && allowShield && (Random.value <= shieldSpawnChance);
            bool allowSpringPad = !isFragile && !shouldSpawnEnemy && !shouldSpawnMagnet && !shouldSpawnShield && CanSpawnSpringPadAt(chosenPos.y, platform);
            bool shouldSpawnSpringPad = allowSpringPad && (Random.value <= springPadSpawnChance);
            bool shouldSpawnFishTreat = !shouldSpawnEnemy && !shouldSpawnMagnet && !shouldSpawnShield && !shouldSpawnSpringPad && (Random.value <= fishTreatSpawnChance);

            // Ensure items never spawn on or dangerously near active wall spikes (accounting for moving platform travel range)
            if (WallManager.Instance != null && (shouldSpawnMagnet || shouldSpawnShield || shouldSpawnFishTreat || shouldSpawnSpringPad))
            {
                float itemWorldY = chosenPos.y + 0.64f * platformScale.y + (fishTreatScale * 0.5f + 0.25f);
                MovingPlatform movingComp = platform.GetComponent<MovingPlatform>();
                float moveExpand = (movingComp != null && movingComp.IsMoving) ? movingComp.VerticalTravel : 0f;
                if (WallManager.Instance.IsSpikeNear(chosenPos.x, itemWorldY, 1.35f + moveExpand))
                {
                    shouldSpawnMagnet = false;
                    shouldSpawnShield = false;
                    shouldSpawnFishTreat = false;
                    shouldSpawnSpringPad = false;
                }
            }

            if (shouldSpawnMagnet || shouldSpawnShield)
            {
                lastPowerupSpawnY = chosenPos.y;
            }
            if (shouldSpawnSpringPad)
            {
                lastSpringPadSpawnY = chosenPos.y;
            }

            // Handle magnet power-up recycling
            Transform magnetTransform = platform.transform.Find("MagnetItem");
            if (magnetTransform != null)
            {
                magnetTransform.gameObject.SetActive(shouldSpawnMagnet);
                if (shouldSpawnMagnet)
                {
                    float px = platformScale.x;
                    float py = platformScale.y;

                    float localY = 0.64f + ((magnetItemScale / 2f + 0.3f) / py);
                    Vector3 chosenMagnetLocalPos = new Vector3(0f, localY, 0f);

                    magnetTransform.localScale = new Vector3(magnetItemScale / px, magnetItemScale / py, 1f);
                    MagnetItem magnet = magnetTransform.GetComponent<MagnetItem>();
                    if (magnet != null)
                    {
                        magnet.SetBasePosition(chosenMagnetLocalPos);
                    }
                    else
                    {
                        magnetTransform.localPosition = chosenMagnetLocalPos;
                    }
                }
            }

            // Handle shield power-up recycling
            Transform shieldTransform = platform.transform.Find("ShieldItem");
            if (shieldTransform == null)
            {
                CreateShieldChild(platform, false, Vector3.zero);
                shieldTransform = platform.transform.Find("ShieldItem");
            }
            if (shieldTransform != null)
            {
                shieldTransform.gameObject.SetActive(shouldSpawnShield);
                if (shouldSpawnShield)
                {
                    float px = platformScale.x;
                    float py = platformScale.y;

                    float localY = 0.64f + ((shieldItemScale / 2f + 0.3f) / py);
                    Vector3 chosenShieldLocalPos = new Vector3(0f, localY, 0f);

                    shieldTransform.localScale = new Vector3(shieldItemScale / px, shieldItemScale / py, 1f);
                    ShieldItem shield = shieldTransform.GetComponent<ShieldItem>();
                    if (shield != null)
                    {
                        shield.SetBasePosition(chosenShieldLocalPos);
                    }
                    else
                    {
                        shieldTransform.localPosition = chosenShieldLocalPos;
                    }
                }
            }

            // Handle fish treat recycling
            Transform treatTransform = platform.transform.Find("FishTreat");
            if (treatTransform != null)
            {
                treatTransform.gameObject.SetActive(shouldSpawnFishTreat);
                if (shouldSpawnFishTreat)
                {
                    float px = platformScale.x;
                    float py = platformScale.y;

                    float localY = 0.64f + ((fishTreatScale / 2f + 0.25f) / py);
                    Vector3 chosenFishTreatLocalPos = new Vector3(0f, localY, 0f);

                    treatTransform.localScale = new Vector3(fishTreatScale / px, fishTreatScale / py, 1f);
                    FishTreat fishTreat = treatTransform.GetComponent<FishTreat>();
                    if (fishTreat != null)
                    {
                        MovingPlatform movingComp = platform.GetComponent<MovingPlatform>();
                        bool isRisky = isFragile || (movingComp != null && movingComp.IsMoving);
                        bool isGolden = isRisky && (Random.value <= EffectiveGoldenFishSpawnChance);
                        fishTreat.SetGolden(isGolden, fishTreatSprite, fishTreatGoldSprite);
                        fishTreat.SetBasePosition(chosenFishTreatLocalPos);
                    }
                    else
                    {
                        treatTransform.localPosition = chosenFishTreatLocalPos;
                    }
                }
            }

            // Handle spring pad recycling
            Transform springTransform = platform.transform.Find("SpringPad");
            if (springTransform == null)
            {
                CreateSpringPadChild(platform, false, Vector3.zero);
                springTransform = platform.transform.Find("SpringPad");
            }
            if (springTransform != null)
            {
                springTransform.gameObject.SetActive(shouldSpawnSpringPad);
                if (shouldSpawnSpringPad)
                {
                    float px = platformScale.x;
                    float py = platformScale.y;

                    float localY = 0.50f + ((springPadScale * 0.45f) / py);
                    Vector3 chosenSpringPadLocalPos = new Vector3(0f, localY, 0f);
                    Vector3 padScale = new Vector3(springPadScale / px, springPadScale / py, 1f);

                    springTransform.localPosition = chosenSpringPadLocalPos;
                    SpringPad pad = springTransform.GetComponent<SpringPad>();
                    if (pad != null)
                    {
                        pad.SetBaseScale(padScale);
                        pad.ResetPad();
                    }
                    else
                    {
                        springTransform.localScale = padScale;
                    }
                }
            }
        }

        private GameObject CreateDefaultPlatformTemplate()
        {
            GameObject template = new GameObject("DefaultPlatformTemplate");
            template.SetActive(false);

            // Scale matches a standard 2D platform
            template.transform.localScale = new Vector3(1.2f, 0.2f, 1f);

            // Add SpriteRenderer and configure sorting order
            SpriteRenderer spriteRenderer = template.AddComponent<SpriteRenderer>();
            spriteRenderer.sortingOrder = 2;

            // Add standard solid BoxCollider2D (cat cannot pass through from any direction)
            BoxCollider2D collider = template.AddComponent<BoxCollider2D>();
            collider.usedByEffector = false;

            return template;
        }

        public bool HasMiddlePlatformNearY(float minY, float maxY)
        {
            for (int i = 0; i < platformPool.Count; i++)
            {
                GameObject p = platformPool[i];
                if (!IsPlatformSolidAndActive(p)) continue;

                FragilePlatform fragile = p.GetComponent<FragilePlatform>();
                if (fragile != null && fragile.enabled) continue;

                MovingPlatform mp = p.GetComponent<MovingPlatform>();
                if (mp != null && mp.IsMoving) continue;

                Rect r = GetPlatformWorldRect(p.transform.position, p.transform.localScale);
                if (WallLanes.IntrudesLeftLane(r) || WallLanes.IntrudesRightLane(r)) continue;

                if (r.yMax >= minY && r.yMax <= maxY)
                {
                    return true;
                }
            }
            return false;
        }

#if UNITY_EDITOR
        private void OnDrawGizmos()
        {
            if (platformPool == null) return;
            for (int i = 0; i < platformPool.Count; i++)
            {
                GameObject p = platformPool[i];
                if (!IsPlatformSolidAndActive(p)) continue;

                Rect r = GetEffectivePlatformWorldRect(p);
                bool blocksLane = WallLanes.IntrudesLeftLane(r) || WallLanes.IntrudesRightLane(r);
                if (blocksLane)
                {
                    Gizmos.color = new Color(1f, 0.25f, 0.2f, 0.35f);
                    Gizmos.DrawCube(new Vector3(r.center.x, r.center.y, 0f), new Vector3(r.width, r.height, 0.1f));
                }
                else
                {
                    FragilePlatform fragile = p.GetComponent<FragilePlatform>();
                    MovingPlatform mp = p.GetComponent<MovingPlatform>();
                    Transform enemy = p.transform.Find("Enemy");
                    bool qualifiesAsSteppingStone = (fragile == null || !fragile.enabled)
                        && (mp == null || !mp.IsMoving)
                        && (enemy == null || !enemy.gameObject.activeSelf);
                    if (qualifiesAsSteppingStone)
                    {
                        Gizmos.color = new Color(0.2f, 0.95f, 0.35f, 0.85f);
                        Gizmos.DrawWireCube(new Vector3(r.center.x, r.center.y, 0f), new Vector3(r.width, r.height, 0.1f));
                    }
                }
            }
        }
#endif

        public bool IsPlatform(GameObject go)
        {
            if (go == null) return false;
            for (int i = 0; i < platformPool.Count; i++)
            {
                GameObject p = platformPool[i];
                if (p == null) continue;
                if (p == go || (go.transform.parent != null && (p == go.transform.parent.gameObject || go.transform.IsChildOf(p.transform))))
                {
                    return true;
                }
            }
            if (go.GetComponent<MovingPlatform>() != null || go.GetComponent<FragilePlatform>() != null)
            {
                return true;
            }
            if (go.GetComponentInParent<MovingPlatform>() != null || go.GetComponentInParent<FragilePlatform>() != null)
            {
                return true;
            }
            return go.name.Contains("Platform");
        }

        /// <summary>
        /// Locates an active, non-fragile, spike-free platform within the requested vertical band to place a revived player safely.
        /// </summary>
        public bool TryGetSafeRespawnPoint(float minY, float maxY, out Vector3 respawnPos)
        {
            float targetCenterY = (minY + maxY) * 0.5f;
            GameObject bestPlatform = null;
            float bestDistToCenter = float.MaxValue;

            for (int i = 0; i < platformPool.Count; i++)
            {
                GameObject p = platformPool[i];
                if (p == null || !p.activeInHierarchy) continue;

                float py = p.transform.position.y;
                if (py < minY || py > maxY) continue;

                // Avoid fragile crumbling platforms for respawn
                FragilePlatform fragile = p.GetComponent<FragilePlatform>();
                if (fragile != null && fragile.enabled) continue;

                // Avoid moving platforms for respawn
                MovingPlatform mp = p.GetComponent<MovingPlatform>();
                if (mp != null && mp.IsMoving) continue;

                // Avoid platforms with an active enemy mouse
                Transform enemy = p.transform.Find("Enemy");
                if (enemy != null && enemy.gameObject.activeSelf) continue;

                // Avoid platforms adjacent to active wall spikes
                if (WallManager.Instance != null && WallManager.Instance.IsSpikeNear(p.transform.position.x, py, 1.35f)) continue;

                float dist = Mathf.Abs(py - targetCenterY);
                if (dist < bestDistToCenter)
                {
                    bestDistToCenter = dist;
                    bestPlatform = p;
                }
            }

            if (bestPlatform != null)
            {
                float halfHeight = bestPlatform.transform.localScale.y * 1.28f * 0.5f;
                respawnPos = new Vector3(bestPlatform.transform.position.x, bestPlatform.transform.position.y + halfHeight + 0.35f, 0f);
                return true;
            }

            respawnPos = new Vector3(0f, targetCenterY, 0f);
            return false;
        }
    }
}

