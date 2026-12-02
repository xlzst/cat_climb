using System.IO;
using UnityEngine;

namespace MyProject
{
    public class BiomeManager : MonoBehaviour
    {
        public static BiomeManager Instance { get; private set; }

        public const string SELECTED_SKY_KEY = "CatClimb_SelectedSky";

        [System.Serializable]
        public struct BiomeTier
        {
            public string name;
            public float minAltitude;
            public Color skyColor;
            public Color wallTint;
            public Color platformTint;
            public Color ambientParticleColor;
            public string subtitle;
        }

        [Header("Biome Altitude Tiers (Night Defaults)")]
        [SerializeField]
        private BiomeTier[] biomes = new BiomeTier[]
        {
            new BiomeTier
            {
                name = "ALLEY DAWN",
                minAltitude = 0f,
                skyColor = new Color(0.10f, 0.12f, 0.17f, 1f),
                wallTint = Color.white,
                platformTint = Color.white,
                ambientParticleColor = new Color(1.0f, 0.92f, 0.55f, 0.48f),
                subtitle = "Starting Out"
            },
            new BiomeTier
            {
                name = "ROOFTOPS SUNSET",
                minAltitude = 50f,
                skyColor = new Color(0.24f, 0.13f, 0.22f, 1f),
                wallTint = new Color(1.0f, 0.82f, 0.76f, 1f),
                platformTint = new Color(1.0f, 0.88f, 0.78f, 1f),
                ambientParticleColor = new Color(1.0f, 0.64f, 0.38f, 0.55f),
                subtitle = "50m Altitude"
            },
            new BiomeTier
            {
                name = "STRATOSPHERE",
                minAltitude = 150f,
                skyColor = new Color(0.07f, 0.09f, 0.19f, 1f),
                wallTint = new Color(0.76f, 0.90f, 1.0f, 1f),
                platformTint = new Color(0.82f, 0.94f, 1.0f, 1f),
                ambientParticleColor = new Color(0.75f, 0.92f, 1.0f, 0.52f),
                subtitle = "150m Altitude"
            },
            new BiomeTier
            {
                name = "DEEP SPACE",
                minAltitude = 300f,
                skyColor = new Color(0.04f, 0.04f, 0.08f, 1f),
                wallTint = new Color(0.66f, 0.70f, 0.98f, 1f),
                platformTint = new Color(0.72f, 0.86f, 1.0f, 1f),
                ambientParticleColor = new Color(0.88f, 0.92f, 1.0f, 0.78f),
                subtitle = "300m Orbit"
            }
        };

        [Header("Night Mode Connected Vertical Panorama (6 Seamless Bands)")]
        public Sprite bgBand0AlleyGround;
        public Sprite bgBand1CityTower;
        public Sprite bgBand2RooftopSunset;
        public Sprite bgBand3SunsetClouds;
        public Sprite bgBand4Stratosphere;
        public Sprite bgBand5DeepSpace;

        [Header("Day Mode Connected Vertical Panorama (6 Seamless Bands)")]
        public Sprite bgDayBand0AlleyGround;
        public Sprite bgDayBand1CityTower;
        public Sprite bgDayBand2RooftopSunset;
        public Sprite bgDayBand3SunsetClouds;
        public Sprite bgDayBand4Stratosphere;
        public Sprite bgDayBand5DeepSpace;

        // Legacy fields preserved for scene compatibility
        [HideInInspector] public Sprite bgAlleySprite;
        [HideInInspector] public Sprite bgRooftopsSprite;
        [HideInInspector] public Sprite bgStratosphereSprite;
        [HideInInspector] public Sprite bgSpaceSprite;

        [Header("Transition & Parallax Settings")]
        [SerializeField] private float colorTransitionSpeed = 1.8f;
        [Tooltip("Vertical parallax ratio for the connected background stack (0.22 = scrolls through all 6 bands over ~240m of climbing).")]
        [SerializeField] private float parallaxFactor = 0.22f;
        [Tooltip("Midground prop parallax ratio (faster than backdrop to create multi-plane depth).")]
        [SerializeField] private float midgroundParallaxFactor = 0.42f;
        [Tooltip("Brightness/alpha tint applied to background artwork so foreground platforms and hazards stay crisp.")]
        [SerializeField] private Color backdropTint = new Color(0.56f, 0.60f, 0.72f, 0.94f);

        private Camera targetCamera;
        private int currentBiomeIndex = 0;
        private int highestReachedBiomeIndex = 0;
        private Color currentWallTint = Color.white;
        private Color currentPlatformTint = Color.white;
        private Color currentAmbientColor = new Color(1.0f, 0.92f, 0.55f, 0.48f);
        private ParticleSystem ambientParticles;

        private const int TOTAL_UNIQUE_BANDS = 6;
        private const int ACTIVE_BAND_SLOTS = 4;
        private readonly Sprite[] nightBandSprites = new Sprite[TOTAL_UNIQUE_BANDS];
        private readonly Sprite[] dayBandSprites = new Sprite[TOTAL_UNIQUE_BANDS];
        private readonly SpriteRenderer[] bandRenderers = new SpriteRenderer[ACTIVE_BAND_SLOTS];
        private float bandWorldHeight = 10.666667f;
        private bool isDayMode = false;
        private bool isSunsetMode = false;

        private struct MidgroundProp
        {
            public SpriteRenderer renderer;
            public float virtualY;
            public float xPos;
            public float driftSpeed;
            public int currentZone;
        }

        private const int MIDGROUND_PROP_COUNT = 6;
        private readonly MidgroundProp[] midgroundProps = new MidgroundProp[MIDGROUND_PROP_COUNT];
        private Sprite spriteSunsetCloudLarge;
        private Sprite spriteSunsetCloudSmall;
        private Sprite spriteDayCloudLarge;
        private Sprite spriteDayCloudSmall;
        private Sprite spriteStratosphereCloud;
        private Sprite spriteSpaceMoon;
        private Sprite spriteSpaceRingedPlanet;

        private static Sprite previewIconNight;
        private static Sprite previewIconDay;

        public Color CurrentWallTint => currentWallTint;
        public Color CurrentPlatformTint => currentPlatformTint;
        public int CurrentBiomeIndex => currentBiomeIndex;
        public bool IsDayMode => isDayMode;
        public bool IsSunsetMode => isSunsetMode;

        public const float CROW_MIN_ALTITUDE = 50.0f;
        public const float UPDRAFT_MIN_ALTITUDE = 150.0f;
        public const float LOW_GRAVITY_MIN_ALTITUDE = 300.0f;
        public const float UPDRAFT_CYCLE_COOLDOWN = 4.8f;
        public const float UPDRAFT_TELEGRAPH_DURATION = 1.1f;
        public const float UPDRAFT_ACTIVE_DURATION = 2.6f;
        private const int CROW_POOL_SIZE = 3;
        private const int UPDRAFT_STREAK_COUNT = 6;

        private enum UpdraftPhase
        {
            Calm,
            Telegraph,
            Active
        }

        private float currentAltitudeMeters = 0f;
        private UpdraftPhase updraftPhase = UpdraftPhase.Calm;
        private float updraftTimer = 0f;
        private readonly FlyingCrow[] crowPool = new FlyingCrow[CROW_POOL_SIZE];
        private float nextCrowSpawnWorldY = float.NegativeInfinity;
        private readonly SpriteRenderer[] updraftStreaks = new SpriteRenderer[UPDRAFT_STREAK_COUNT];
        private readonly float[] updraftStreakOffsets = new float[UPDRAFT_STREAK_COUNT];
        private static Sprite sharedWindStreakSprite;

        public float CurrentAltitudeMeters => currentAltitudeMeters;
        public bool IsCrowZoneActive => currentAltitudeMeters >= CROW_MIN_ALTITUDE;
        public bool IsUpdraftZoneActive => currentAltitudeMeters >= UPDRAFT_MIN_ALTITUDE && currentAltitudeMeters < LOW_GRAVITY_MIN_ALTITUDE;
        public bool IsUpdraftTelegraphing => IsUpdraftZoneActive && updraftPhase == UpdraftPhase.Telegraph;
        public bool IsUpdraftActive => IsUpdraftZoneActive && updraftPhase == UpdraftPhase.Active;
        public bool IsLowGravityActive => currentAltitudeMeters >= LOW_GRAVITY_MIN_ALTITUDE;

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
            EnsureBiomeTintsInitialized();
            targetCamera = Camera.main;

            string savedSky = SaveData.Current != null && !string.IsNullOrEmpty(SaveData.Current.selectedSky)
                ? SaveData.Current.selectedSky
                : PlayerPrefs.GetString(SELECTED_SKY_KEY, "night");
            isDayMode = (savedSky == "day");
            isSunsetMode = (savedSky == "sunset");

            EnsureAmbientParticleSystem();
            EnsureConnectedPanoramaStack();
            EnsureMidgroundParallaxProps();
            if (Application.isPlaying)
            {
                EnsureCrowPool();
                EnsureUpdraftVisuals();
            }
            ResetBiomeGimmicks();
            ApplySelectedSkyTheme();

            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnGameStateChanged += HandleGameStateChanged;
            }
        }

        public void ApplySelectedSkyTheme()
        {
            string savedSky = PlayerPrefs.GetString(SELECTED_SKY_KEY,
                SaveData.Current != null && !string.IsNullOrEmpty(SaveData.Current.selectedSky) ? SaveData.Current.selectedSky : "night");
            isDayMode = (savedSky == "day");
            isSunsetMode = (savedSky == "sunset");

            if (targetCamera == null) targetCamera = Camera.main;
            if (targetCamera != null && biomes.Length > 0)
            {
                int idx = Mathf.Clamp(currentBiomeIndex, 0, biomes.Length - 1);
                targetCamera.backgroundColor = GetTierSkyColor(idx);
                currentWallTint = GetTierWallTint(idx);
                currentPlatformTint = GetTierPlatformTint(idx);
                currentAmbientColor = GetTierAmbientColor(idx);
            }

            if (ambientParticles != null)
            {
                var main = ambientParticles.main;
                main.startColor = currentAmbientColor;
            }

            for (int i = 0; i < MIDGROUND_PROP_COUNT; i++)
            {
                if (midgroundProps[i].renderer != null)
                {
                    AssignMidgroundPropVisual(ref midgroundProps[i], i);
                }
            }

            float camY = targetCamera != null ? targetCamera.transform.position.y : 0f;
            UpdateParallaxBackground(camY);

            if (PlatformManager.Instance != null)
            {
                PlatformManager.Instance.RefreshAllPlatformsForSkyTheme();
            }
        }

        private Color GetTierSkyColor(int tierIdx)
        {
            if (isSunsetMode)
            {
                return tierIdx switch
                {
                    0 => new Color(0.96f, 0.54f, 0.26f, 1f), // Golden Amber Dusk Alley (#F58A42)
                    1 => new Color(0.82f, 0.34f, 0.49f, 1f), // Sunset Magenta Rooftops (#D1567C)
                    2 => new Color(0.46f, 0.20f, 0.48f, 1f), // Twilight Violet Stratosphere (#75347A)
                    _ => new Color(0.14f, 0.08f, 0.21f, 1f)  // Deep Cosmos Twilight (#231535)
                };
            }
            if (isDayMode)
            {
                return tierIdx switch
                {
                    0 => new Color(0.24f, 0.58f, 0.92f, 1f), // Sunny Morning Alley Sky
                    1 => new Color(0.18f, 0.54f, 0.94f, 1f), // Cerulean Rooftop Day Sky
                    2 => new Color(0.10f, 0.28f, 0.68f, 1f), // High-Altitude Cobalt Stratosphere
                    _ => new Color(0.04f, 0.04f, 0.08f, 1f)  // Deep Space
                };
            }

            return biomes[Mathf.Clamp(tierIdx, 0, biomes.Length - 1)].skyColor;
        }

        private Color GetTierWallTint(int tierIdx)
        {
            if (isSunsetMode)
            {
                return tierIdx switch
                {
                    0 => new Color(1.0f, 0.88f, 0.80f, 1f),
                    1 => new Color(0.98f, 0.80f, 0.86f, 1f),
                    2 => new Color(0.88f, 0.75f, 0.95f, 1f),
                    _ => new Color(0.72f, 0.62f, 0.85f, 1f)
                };
            }
            if (isDayMode)
            {
                return tierIdx switch
                {
                    0 => new Color(1.0f, 0.98f, 0.92f, 1f),
                    1 => new Color(0.95f, 0.98f, 1.0f, 1f),
                    2 => new Color(0.84f, 0.94f, 1.0f, 1f),
                    _ => new Color(0.66f, 0.70f, 0.98f, 1f)
                };
            }

            return biomes[Mathf.Clamp(tierIdx, 0, biomes.Length - 1)].wallTint;
        }

        private Color GetTierPlatformTint(int tierIdx)
        {
            if (isSunsetMode)
            {
                return tierIdx switch
                {
                    0 => new Color(1.0f, 0.94f, 0.90f, 1f),
                    1 => new Color(0.98f, 0.90f, 0.94f, 1f),
                    2 => new Color(0.92f, 0.86f, 0.98f, 1f),
                    _ => new Color(0.82f, 0.76f, 0.94f, 1f)
                };
            }
            if (isDayMode)
            {
                return tierIdx switch
                {
                    0 => Color.white,
                    1 => new Color(0.96f, 0.99f, 1.0f, 1f),
                    2 => new Color(0.86f, 0.96f, 1.0f, 1f),
                    _ => new Color(0.72f, 0.86f, 1.0f, 1f)
                };
            }

            return biomes[Mathf.Clamp(tierIdx, 0, biomes.Length - 1)].platformTint;
        }

        private Color GetTierAmbientColor(int tierIdx)
        {
            if (isSunsetMode)
            {
                return tierIdx switch
                {
                    0 => new Color(1.0f, 0.75f, 0.45f, 0.65f), // Warm amber motes
                    1 => new Color(0.98f, 0.55f, 0.68f, 0.60f), // Sunset rose motes
                    2 => new Color(0.85f, 0.65f, 0.95f, 0.60f), // Twilight lavender motes
                    _ => new Color(0.90f, 0.80f, 1.0f, 0.75f)
                };
            }
            if (isDayMode)
            {
                return tierIdx switch
                {
                    0 => new Color(1.0f, 0.98f, 0.82f, 0.52f), // Warm morning sunlight motes / dandelion seeds
                    1 => new Color(1.0f, 1.0f, 1.0f, 0.55f),   // Fluffy cloud breeze motes
                    2 => new Color(0.80f, 0.95f, 1.0f, 0.55f), // Ice crystal sparkles
                    _ => new Color(0.88f, 0.92f, 1.0f, 0.78f)
                };
            }

            return biomes[Mathf.Clamp(tierIdx, 0, biomes.Length - 1)].ambientParticleColor;
        }

        private string GetTierDisplayName(int tierIdx)
        {
            if (isSunsetMode)
            {
                return tierIdx switch
                {
                    0 => "SUNSET ALLEY",
                    1 => "DUSK SKYLINE",
                    2 => "TWILIGHT",
                    _ => "COSMIC NIGHT"
                };
            }
            if (isDayMode)
            {
                return tierIdx switch
                {
                    0 => "SUNNY ALLEY",
                    1 => "BLUE SKYLINE",
                    2 => "STRATOSPHERE",
                    _ => "DEEP SPACE"
                };
            }

            return biomes[Mathf.Clamp(tierIdx, 0, biomes.Length - 1)].name;
        }

        private void EnsureConnectedPanoramaStack()
        {
            Transform legacyPrimary = transform.Find("BiomeBackground_Primary");
            if (legacyPrimary != null) Destroy(legacyPrimary.gameObject);
            Transform legacySecondary = transform.Find("BiomeBackground_Secondary");
            if (legacySecondary != null) Destroy(legacySecondary.gameObject);

            // Load Night Mode 6-band stack
            bgBand0AlleyGround   = LoadBandSpriteRuntime(bgBand0AlleyGround,   "BG_Band0_AlleyGround.png",   0, false);
            bgBand1CityTower     = LoadBandSpriteRuntime(bgBand1CityTower,     "BG_Band1_CityTower.png",     1, false);
            bgBand2RooftopSunset = LoadBandSpriteRuntime(bgBand2RooftopSunset, "BG_Band2_RooftopSunset.png", 2, false);
            bgBand3SunsetClouds  = LoadBandSpriteRuntime(bgBand3SunsetClouds,  "BG_Band3_SunsetClouds.png",  3, false);
            bgBand4Stratosphere  = LoadBandSpriteRuntime(bgBand4Stratosphere,  "BG_Band4_Stratosphere.png",  4, false);
            bgBand5DeepSpace     = LoadBandSpriteRuntime(bgBand5DeepSpace,     "BG_Band5_DeepSpace.png",     5, false);

            nightBandSprites[0] = bgBand0AlleyGround;
            nightBandSprites[1] = bgBand1CityTower;
            nightBandSprites[2] = bgBand2RooftopSunset;
            nightBandSprites[3] = bgBand3SunsetClouds;
            nightBandSprites[4] = bgBand4Stratosphere;
            nightBandSprites[5] = bgBand5DeepSpace;

            // Load Day Mode 6-band stack
            bgDayBand0AlleyGround   = LoadBandSpriteRuntime(bgDayBand0AlleyGround,   "BG_Day_Band0_AlleyGround.png",   0, true);
            bgDayBand1CityTower     = LoadBandSpriteRuntime(bgDayBand1CityTower,     "BG_Day_Band1_CityTower.png",     1, true);
            bgDayBand2RooftopSunset = LoadBandSpriteRuntime(bgDayBand2RooftopSunset, "BG_Day_Band2_RooftopSunset.png", 2, true);
            bgDayBand3SunsetClouds  = LoadBandSpriteRuntime(bgDayBand3SunsetClouds,  "BG_Day_Band3_SunsetClouds.png",  3, true);
            bgDayBand4Stratosphere  = LoadBandSpriteRuntime(bgDayBand4Stratosphere,  "BG_Day_Band4_Stratosphere.png",  4, true);
            bgDayBand5DeepSpace     = LoadBandSpriteRuntime(bgDayBand5DeepSpace,     "BG_Day_Band5_DeepSpace.png",     5, true);

            dayBandSprites[0] = bgDayBand0AlleyGround;
            dayBandSprites[1] = bgDayBand1CityTower;
            dayBandSprites[2] = bgDayBand2RooftopSunset;
            dayBandSprites[3] = bgDayBand3SunsetClouds;
            dayBandSprites[4] = bgDayBand4Stratosphere;
            dayBandSprites[5] = bgDayBand5DeepSpace;

            if (nightBandSprites[0] != null && nightBandSprites[0].bounds.size.y > 1f)
            {
                bandWorldHeight = nightBandSprites[0].bounds.size.y;
            }

            for (int i = 0; i < ACTIVE_BAND_SLOTS; i++)
            {
                string slotName = $"PanoramaBand_Slot_{i}";
                bandRenderers[i] = CreateOrGetBgRenderer(slotName, -20);
                bandRenderers[i].drawMode = SpriteDrawMode.Simple;
                bandRenderers[i].color = GetActiveBackdropTint();
                bandRenderers[i].transform.localScale = Vector3.one;
            }
        }

        private Color GetActiveBackdropTint()
        {
            // Override legacy bright serialized scene defaults (>0.72) so platforms & spikes stay clearly separated
            Color dimmedNightTint = (backdropTint.r > 0.70f && backdropTint.g > 0.70f)
                ? new Color(0.56f, 0.60f, 0.72f, 0.92f)
                : backdropTint;
            if (isSunsetMode) return new Color(0.76f, 0.66f, 0.70f, 0.84f);
            return isDayMode ? new Color(0.75f, 0.81f, 0.90f, 0.78f) : dimmedNightTint;
        }

        private Sprite LoadBandSpriteRuntime(Sprite serialized, string fileName, int bandIndex, bool dayTheme)
        {
#if UNITY_EDITOR
            // Always prefer reading the latest stitched PNG directly from disk in Editor so updates appear immediately without waiting for AssetDatabase reimport
            string fullPath = Path.Combine(Application.dataPath, "_MyProject/Sprites", fileName);
            if (File.Exists(fullPath))
            {
                byte[] bytes = File.ReadAllBytes(fullPath);
                Texture2D tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                if (ImageConversion.LoadImage(tex, bytes))
                {
                    tex.filterMode = FilterMode.Point;
                    tex.wrapMode = TextureWrapMode.Clamp;
                    return Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 96f, 0, SpriteMeshType.FullRect);
                }
            }
#endif

            if (serialized != null) return serialized;

            string relPath = "Assets/_MyProject/Sprites/" + fileName;
#if UNITY_EDITOR
            Sprite editorSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>(relPath);
            if (editorSprite != null) return editorSprite;
#endif
            return CreateProceduralBandSprite(bandIndex, dayTheme);
        }

        private SpriteRenderer CreateOrGetBgRenderer(string objName, int sortingOrder)
        {
            Transform existing = transform.Find(objName);
            if (existing != null)
            {
                SpriteRenderer srExisting = existing.GetComponent<SpriteRenderer>();
                if (srExisting != null)
                {
                    srExisting.sortingOrder = sortingOrder;
                    return srExisting;
                }
            }

            GameObject go = new GameObject(objName);
            go.transform.SetParent(transform, false);
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sortingOrder = sortingOrder;
            return sr;
        }

        private Sprite GetBandSpriteForIndex(int bandIndex)
        {
            Sprite[] activeSet = isDayMode ? dayBandSprites : nightBandSprites;
            if (bandIndex <= 0) return activeSet[0];
            if (bandIndex < TOTAL_UNIQUE_BANDS) return activeSet[bandIndex];
            return activeSet[TOTAL_UNIQUE_BANDS - 1];
        }

        private void EnsureMidgroundParallaxProps()
        {
            CreateMidgroundPropSprites();

            for (int i = 0; i < MIDGROUND_PROP_COUNT; i++)
            {
                string propName = $"MidgroundProp_{i}";
                SpriteRenderer sr = CreateOrGetBgRenderer(propName, -14);
                sr.drawMode = SpriteDrawMode.Simple;

                float startVirtualY = 6.5f + i * 5.2f;
                float startX = ((i % 2 == 0) ? -1.35f : 1.35f) + Mathf.Sin(i * 2.1f) * 0.55f;
                float speed = ((i % 2 == 0) ? 1f : -1f) * (0.14f + (i % 3) * 0.06f);

                midgroundProps[i] = new MidgroundProp
                {
                    renderer = sr,
                    virtualY = startVirtualY,
                    xPos = startX,
                    driftSpeed = speed,
                    currentZone = -1
                };
                AssignMidgroundPropVisual(ref midgroundProps[i], i);
            }
        }

        private void AssignMidgroundPropVisual(ref MidgroundProp prop, int slotIdx)
        {
            if (prop.virtualY < 8.5f)
            {
                prop.renderer.enabled = false;
                prop.currentZone = 0;
                return;
            }

            prop.renderer.enabled = true;
            if (prop.virtualY < 48f)
            {
                prop.currentZone = 1;
                if (isDayMode)
                {
                    prop.renderer.sprite = (slotIdx % 2 == 0) ? spriteDayCloudLarge : spriteDayCloudSmall;
                    prop.renderer.color = new Color(1f, 1f, 1f, 0.86f);
                }
                else
                {
                    prop.renderer.sprite = (slotIdx % 2 == 0) ? spriteSunsetCloudLarge : spriteSunsetCloudSmall;
                    prop.renderer.color = new Color(1f, 0.88f, 0.92f, 0.72f);
                }
                prop.renderer.transform.localScale = Vector3.one * ((slotIdx % 2 == 0) ? 1.15f : 0.95f);
            }
            else if (prop.virtualY < 92f)
            {
                prop.currentZone = 2;
                prop.renderer.sprite = isDayMode ? spriteDayCloudSmall : spriteStratosphereCloud;
                prop.renderer.color = isDayMode
                    ? new Color(0.92f, 0.98f, 1f, 0.76f)
                    : new Color(0.75f, 0.92f, 1f, 0.65f);
                prop.renderer.transform.localScale = Vector3.one * 1.1f;
            }
            else
            {
                prop.currentZone = 3;
                bool isMoon = (slotIdx % 3 == 0);
                prop.renderer.sprite = isMoon ? spriteSpaceMoon : spriteSpaceRingedPlanet;
                prop.renderer.color = new Color(0.95f, 0.96f, 1f, 0.85f);
                prop.renderer.transform.localScale = Vector3.one * (isMoon ? 1.25f : 1.15f);
            }
        }

        private void CreateMidgroundPropSprites()
        {
            if (spriteSunsetCloudLarge == null)
            {
                spriteSunsetCloudLarge = CreatePixelCloudSprite(64, 28,
                    new Color(1.00f, 0.78f, 0.62f, 1f),
                    new Color(0.86f, 0.48f, 0.68f, 1f),
                    new Color(0.45f, 0.24f, 0.48f, 1f));
            }
            if (spriteSunsetCloudSmall == null)
            {
                spriteSunsetCloudSmall = CreatePixelCloudSprite(48, 22,
                    new Color(0.96f, 0.68f, 0.76f, 1f),
                    new Color(0.72f, 0.38f, 0.66f, 1f),
                    new Color(0.38f, 0.20f, 0.44f, 1f));
            }
            if (spriteDayCloudLarge == null)
            {
                spriteDayCloudLarge = CreatePixelCloudSprite(64, 28,
                    new Color(1.00f, 1.00f, 1.00f, 1f),
                    new Color(0.92f, 0.96f, 1.00f, 1f),
                    new Color(0.74f, 0.86f, 0.98f, 1f));
            }
            if (spriteDayCloudSmall == null)
            {
                spriteDayCloudSmall = CreatePixelCloudSprite(48, 22,
                    new Color(1.00f, 0.99f, 0.96f, 1f),
                    new Color(0.90f, 0.95f, 1.00f, 1f),
                    new Color(0.72f, 0.84f, 0.96f, 1f));
            }
            if (spriteStratosphereCloud == null)
            {
                spriteStratosphereCloud = CreatePixelCloudSprite(56, 20,
                    new Color(0.68f, 0.95f, 1.00f, 1f),
                    new Color(0.32f, 0.62f, 0.88f, 1f),
                    new Color(0.16f, 0.30f, 0.56f, 1f));
            }
            if (spriteSpaceMoon == null)
            {
                spriteSpaceMoon = CreatePixelMoonSprite(36, 36);
            }
            if (spriteSpaceRingedPlanet == null)
            {
                spriteSpaceRingedPlanet = CreatePixelRingedPlanetSprite(52, 32);
            }
        }

        private static Sprite previewIconSunset;

        public static Sprite GetOrCreateSkyPreviewSprite(string skyId)
        {
            if (skyId == "sunset")
            {
                if (previewIconSunset == null)
                {
                    previewIconSunset = CreateSunsetPreviewBadge();
                }
                return previewIconSunset;
            }
            if (skyId == "day")
            {
                if (previewIconDay == null)
                {
                    previewIconDay = CreateSkyPreviewBadge(true);
                }
                return previewIconDay;
            }
            else
            {
                if (previewIconNight == null)
                {
                    previewIconNight = CreateSkyPreviewBadge(false);
                }
                return previewIconNight;
            }
        }

        private static Sprite CreateSunsetPreviewBadge()
        {
            const int size = 64;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Clamp;

            Color bgTop = new Color(0.38f, 0.15f, 0.45f, 1f); // Deep sunset twilight violet
            Color bgBot = new Color(0.98f, 0.55f, 0.22f, 1f); // Radiant golden amber
            Color border = new Color(1.0f, 0.78f, 0.35f, 1f);

            for (int y = 0; y < size; y++)
            {
                float t = y / (float)(size - 1);
                Color row = Color.Lerp(bgBot, bgTop, t);
                for (int x = 0; x < size; x++)
                {
                    int dxEdge = Mathf.Min(x, size - 1 - x);
                    int dyEdge = Mathf.Min(y, size - 1 - y);
                    if (dxEdge + dyEdge < 5)
                    {
                        tex.SetPixel(x, y, Color.clear);
                        continue;
                    }
                    if (dxEdge < 2 || dyEdge < 2 || dxEdge + dyEdge == 5)
                    {
                        tex.SetPixel(x, y, border);
                        continue;
                    }

                    Color c = row;
                    // Setting sun low on horizon
                    float dSun = Vector2.Distance(new Vector2(x, y), new Vector2(32f, 24f));
                    if (dSun <= 12f)
                    {
                        c = dSun <= 8f ? new Color(1.0f, 0.92f, 0.45f, 1f) : new Color(1.0f, 0.65f, 0.25f, 1f);
                    }
                    // Dusk cloud streaks
                    if (y >= 16 && y <= 19 && x >= 12 && x <= 52)
                    {
                        c = Color.Lerp(c, new Color(0.85f, 0.30f, 0.45f, 1f), 0.75f);
                    }
                    if (y >= 28 && y <= 31 && x >= 8 && x <= 36)
                    {
                        c = Color.Lerp(c, new Color(0.65f, 0.25f, 0.55f, 1f), 0.70f);
                    }

                    tex.SetPixel(x, y, c);
                }
            }

            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        private static Sprite CreateSkyPreviewBadge(bool dayTheme)
        {
            const int size = 64;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Clamp;

            Color bgTop = dayTheme ? new Color(0.16f, 0.58f, 0.98f, 1f) : new Color(0.08f, 0.09f, 0.22f, 1f);
            Color bgBot = dayTheme ? new Color(0.52f, 0.82f, 1.00f, 1f) : new Color(0.24f, 0.14f, 0.36f, 1f);
            Color border = dayTheme ? new Color(1.0f, 0.86f, 0.32f, 1f) : new Color(0.55f, 0.68f, 0.98f, 1f);

            for (int y = 0; y < size; y++)
            {
                float t = y / (float)(size - 1);
                Color row = Color.Lerp(bgBot, bgTop, t);
                for (int x = 0; x < size; x++)
                {
                    // Rounded pixel frame
                    int dxEdge = Mathf.Min(x, size - 1 - x);
                    int dyEdge = Mathf.Min(y, size - 1 - y);
                    if (dxEdge + dyEdge < 5)
                    {
                        tex.SetPixel(x, y, Color.clear);
                        continue;
                    }
                    if (dxEdge < 2 || dyEdge < 2 || dxEdge + dyEdge == 5)
                    {
                        tex.SetPixel(x, y, border);
                        continue;
                    }

                    Color c = row;
                    if (dayTheme)
                    {
                        // Golden pixel Sun in upper-left + fluffy white cloud in lower-right
                        float dSun = Vector2.Distance(new Vector2(x, y), new Vector2(24f, 40f));
                        if (dSun <= 11f)
                        {
                            c = dSun <= 8f ? new Color(1.0f, 0.95f, 0.35f, 1f) : new Color(1.0f, 0.78f, 0.18f, 1f);
                        }
                        float dCloud1 = Vector2.Distance(new Vector2(x, y), new Vector2(38f, 20f));
                        float dCloud2 = Vector2.Distance(new Vector2(x, y), new Vector2(46f, 18f));
                        float dCloud3 = Vector2.Distance(new Vector2(x, y), new Vector2(30f, 17f));
                        if ((dCloud1 <= 9f || dCloud2 <= 7.5f || dCloud3 <= 7f) && y >= 13)
                        {
                            c = y > 18 ? Color.white : new Color(0.85f, 0.93f, 1.0f, 1f);
                        }
                    }
                    else
                    {
                        // Crescent Moon + twinkling pixel stars
                        float dOuter = Vector2.Distance(new Vector2(x, y), new Vector2(32f, 34f));
                        float dCut = Vector2.Distance(new Vector2(x, y), new Vector2(37.5f, 36.5f));
                        if (dOuter <= 13f && dCut > 10.5f)
                        {
                            c = new Color(1.0f, 0.94f, 0.56f, 1f);
                        }
                        else if ((x == 14 && y == 48) || (x == 49 && y == 46) || (x == 18 && y == 20) || (x == 48 && y == 18))
                        {
                            c = Color.white;
                        }
                    }
                    tex.SetPixel(x, y, c);
                }
            }

            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 64f);
        }

        private Sprite CreatePixelCloudSprite(int w, int h, Color highlight, Color midtone, Color shadow)
        {
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Clamp;

            Vector3[] puffs = new Vector3[]
            {
                new Vector3(w * 0.28f, h * 0.42f, h * 0.34f),
                new Vector3(w * 0.48f, h * 0.56f, h * 0.42f),
                new Vector3(w * 0.68f, h * 0.44f, h * 0.35f),
                new Vector3(w * 0.80f, h * 0.34f, h * 0.25f),
                new Vector3(w * 0.18f, h * 0.32f, h * 0.24f)
            };

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    if (y < 4)
                    {
                        tex.SetPixel(x, y, Color.clear);
                        continue;
                    }

                    float maxCoverage = 0f;
                    float bestNormalizedY = 0f;
                    for (int p = 0; p < puffs.Length; p++)
                    {
                        float dx = (x - puffs[p].x) / (puffs[p].z * 1.25f);
                        float dy = (y - puffs[p].y) / puffs[p].z;
                        float d2 = dx * dx + dy * dy;
                        if (d2 <= 1f)
                        {
                            float cov = 1f - d2;
                            if (cov > maxCoverage)
                            {
                                maxCoverage = cov;
                                bestNormalizedY = (y - (puffs[p].y - puffs[p].z)) / (puffs[p].z * 2f);
                            }
                        }
                    }

                    if (maxCoverage > 0f)
                    {
                        Color c = bestNormalizedY > 0.62f ? highlight
                                : bestNormalizedY > 0.32f ? midtone
                                : shadow;
                        tex.SetPixel(x, y, c);
                    }
                    else
                    {
                        tex.SetPixel(x, y, Color.clear);
                    }
                }
            }

            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 32f);
        }

        private Sprite CreatePixelMoonSprite(int w, int h)
        {
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Clamp;

            float cx = w * 0.5f;
            float cy = h * 0.5f;
            float rOuter = w * 0.42f;
            float rCut = w * 0.34f;
            Color paleGold = new Color(1.0f, 0.95f, 0.72f, 1f);
            Color warmAmber = new Color(0.92f, 0.78f, 0.48f, 1f);

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float dOuter = Vector2.Distance(new Vector2(x, y), new Vector2(cx, cy));
                    float dCut = Vector2.Distance(new Vector2(x, y), new Vector2(cx + rOuter * 0.42f, cy + rOuter * 0.18f));
                    if (dOuter <= rOuter && dCut > rCut)
                    {
                        tex.SetPixel(x, y, (dOuter > rOuter - 2.2f) ? paleGold : warmAmber);
                    }
                    else
                    {
                        tex.SetPixel(x, y, Color.clear);
                    }
                }
            }

            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 32f);
        }

        private Sprite CreatePixelRingedPlanetSprite(int w, int h)
        {
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Clamp;

            float cx = w * 0.5f;
            float cy = h * 0.5f;
            float rPlanet = h * 0.30f;

            Color bodyTop = new Color(0.58f, 0.42f, 0.88f, 1f);
            Color bodyBot = new Color(0.28f, 0.18f, 0.52f, 1f);
            Color ringCol = new Color(0.48f, 0.92f, 0.96f, 0.92f);

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float dx = x - cx;
                    float dy = y - cy;
                    float rx = dx * 0.94f + dy * 0.34f;
                    float ry = -dx * 0.34f + dy * 0.94f;
                    float ringDist = Mathf.Sqrt((rx * rx) / (21f * 21f) + (ry * ry) / (4.5f * 4.5f));
                    bool onRing = ringDist >= 0.72f && ringDist <= 1.05f;

                    float planetDist = Mathf.Sqrt(dx * dx + dy * dy);
                    bool onPlanet = planetDist <= rPlanet;

                    if (onRing && ry < 0f)
                    {
                        tex.SetPixel(x, y, ringCol);
                    }
                    else if (onPlanet)
                    {
                        float t = Mathf.Clamp01((dy + rPlanet) / (2f * rPlanet));
                        tex.SetPixel(x, y, ((int)y % 3 == 0) ? Color.Lerp(bodyBot, bodyTop, t * 0.8f) : Color.Lerp(bodyBot, bodyTop, t));
                    }
                    else if (onRing)
                    {
                        tex.SetPixel(x, y, ringCol * 0.8f);
                    }
                    else
                    {
                        tex.SetPixel(x, y, Color.clear);
                    }
                }
            }

            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 32f);
        }

        private Sprite CreateProceduralBandSprite(int bandIdx, bool dayTheme)
        {
            const int w = 144;
            const int h = 256;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Clamp;

            Color[] bandColors = dayTheme
                ? new Color[]
                {
                    new Color(0.32f, 0.64f, 0.94f, 1f),
                    new Color(0.24f, 0.58f, 0.96f, 1f),
                    new Color(0.18f, 0.54f, 0.94f, 1f),
                    new Color(0.14f, 0.42f, 0.86f, 1f),
                    new Color(0.08f, 0.22f, 0.54f, 1f),
                    new Color(0.04f, 0.05f, 0.12f, 1f),
                    new Color(0.04f, 0.05f, 0.12f, 1f)
                }
                : new Color[]
                {
                    new Color(0.08f, 0.09f, 0.14f, 1f),
                    new Color(0.14f, 0.11f, 0.22f, 1f),
                    new Color(0.32f, 0.16f, 0.28f, 1f),
                    new Color(0.48f, 0.24f, 0.42f, 1f),
                    new Color(0.10f, 0.20f, 0.38f, 1f),
                    new Color(0.04f, 0.05f, 0.12f, 1f),
                    new Color(0.04f, 0.05f, 0.12f, 1f)
                };

            Color botCol = bandColors[Mathf.Clamp(bandIdx, 0, 5)];
            Color topCol = bandColors[Mathf.Clamp(bandIdx + 1, 0, 6)];

            for (int y = 0; y < h; y++)
            {
                float t = y / (float)(h - 1);
                Color row = Color.Lerp(botCol, topCol, t);
                for (int x = 0; x < w; x++)
                {
                    tex.SetPixel(x, y, row);
                }
            }

            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 24f, 0, SpriteMeshType.FullRect);
        }

        private void EnsureBiomeTintsInitialized()
        {
            for (int i = 0; i < biomes.Length; i++)
            {
                if (biomes[i].wallTint.a <= 0.01f)
                {
                    biomes[i].wallTint = i switch
                    {
                        0 => Color.white,
                        1 => new Color(1.0f, 0.82f, 0.76f, 1f),
                        2 => new Color(0.76f, 0.90f, 1.0f, 1f),
                        _ => new Color(0.66f, 0.70f, 0.98f, 1f)
                    };
                }
                if (biomes[i].platformTint.a <= 0.01f)
                {
                    biomes[i].platformTint = i switch
                    {
                        0 => Color.white,
                        1 => new Color(1.0f, 0.88f, 0.78f, 1f),
                        2 => new Color(0.82f, 0.94f, 1.0f, 1f),
                        _ => new Color(0.72f, 0.86f, 1.0f, 1f)
                    };
                }
                if (biomes[i].ambientParticleColor.a <= 0.01f)
                {
                    biomes[i].ambientParticleColor = i switch
                    {
                        0 => new Color(1.0f, 0.92f, 0.55f, 0.48f),
                        1 => new Color(1.0f, 0.64f, 0.38f, 0.55f),
                        2 => new Color(0.75f, 0.92f, 1.0f, 0.52f),
                        _ => new Color(0.88f, 0.92f, 1.0f, 0.78f)
                    };
                }
            }
        }

        private void EnsureAmbientParticleSystem()
        {
            if (ambientParticles != null) return;

            Transform existing = transform.Find("BiomeAmbientFX");
            if (existing != null)
            {
                ambientParticles = existing.GetComponent<ParticleSystem>();
                return;
            }

            GameObject go = new GameObject("BiomeAmbientFX");
            go.transform.SetParent(transform, false);

            ambientParticles = go.AddComponent<ParticleSystem>();
            var main = ambientParticles.main;
            main.playOnAwake = true;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(3.0f, 5.5f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.08f, 0.32f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.13f);
            main.startColor = currentAmbientColor;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 60;
            main.gravityModifier = -0.02f;

            var emission = ambientParticles.emission;
            emission.enabled = true;
            emission.rateOverTime = 9f;

            var shape = ambientParticles.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(5.2f, 11.5f, 0.1f);

            var colorOverLifetime = ambientParticles.colorOverLifetime;
            colorOverLifetime.enabled = true;
            Gradient grad = new Gradient();
            grad.SetKeys(
                new GradientColorKey[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new GradientAlphaKey[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.85f, 0.3f), new GradientAlphaKey(0.85f, 0.7f), new GradientAlphaKey(0f, 1f) }
            );
            colorOverLifetime.color = grad;

            ParticleSystemRenderer renderer = go.GetComponent<ParticleSystemRenderer>();
            Shader shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default") ?? Shader.Find("Sprites/Default");
            if (shader != null)
            {
                renderer.material = new Material(shader);
            }
            renderer.sortingOrder = 0;

            ambientParticles.Play();
        }

        private void HandleGameStateChanged(GameState state)
        {
            if (state == GameState.MainMenu || state == GameState.GameOver)
            {
                currentBiomeIndex = 0;
                highestReachedBiomeIndex = 0;
                ResetBiomeGimmicks();
                if (biomes.Length > 0)
                {
                    if (targetCamera != null)
                    {
                        targetCamera.backgroundColor = GetTierSkyColor(0);
                    }
                    currentWallTint = GetTierWallTint(0);
                    currentPlatformTint = GetTierPlatformTint(0);
                    currentAmbientColor = GetTierAmbientColor(0);
                }

                for (int i = 0; i < MIDGROUND_PROP_COUNT; i++)
                {
                    if (midgroundProps[i].renderer != null)
                    {
                        midgroundProps[i].virtualY = 6.5f + i * 5.2f;
                        AssignMidgroundPropVisual(ref midgroundProps[i], i);
                    }
                }

                float camY = targetCamera != null ? targetCamera.transform.position.y : 0f;
                UpdateParallaxBackground(camY);
                AudioManager.Instance?.PlayBiomeMusic(0);
            }
            else if (state == GameState.Playing && (GameManager.Instance == null || GameManager.Instance.CurrentAltitude < 2f))
            {
                ResetBiomeGimmicks();
            }
        }

        public void SetAltitudeForTest(float meters)
        {
            currentAltitudeMeters = Mathf.Max(0f, meters);
            int activeIndex = 0;
            for (int i = biomes.Length - 1; i >= 0; i--)
            {
                if (currentAltitudeMeters >= biomes[i].minAltitude)
                {
                    activeIndex = i;
                    break;
                }
            }
            currentBiomeIndex = activeIndex;
            if (!IsUpdraftZoneActive)
            {
                updraftPhase = UpdraftPhase.Calm;
                updraftTimer = 0f;
            }
        }

        public void ResetBiomeGimmicks()
        {
            currentAltitudeMeters = 0f;
            updraftPhase = UpdraftPhase.Calm;
            updraftTimer = 0f;
            nextCrowSpawnWorldY = float.NegativeInfinity;

            for (int i = 0; i < crowPool.Length; i++)
            {
                if (crowPool[i] != null && crowPool[i].gameObject.activeSelf)
                {
                    crowPool[i].gameObject.SetActive(false);
                }
            }

            for (int i = 0; i < updraftStreaks.Length; i++)
            {
                if (updraftStreaks[i] != null)
                {
                    updraftStreaks[i].enabled = false;
                }
            }
        }

        public void AdvanceUpdraftCycle(float dt)
        {
            if (dt <= 0f) return;

            if (!IsUpdraftZoneActive)
            {
                updraftPhase = UpdraftPhase.Calm;
                updraftTimer = 0f;
                return;
            }

            updraftTimer += dt;
            switch (updraftPhase)
            {
                case UpdraftPhase.Calm:
                    if (updraftTimer >= UPDRAFT_CYCLE_COOLDOWN)
                    {
                        updraftPhase = UpdraftPhase.Telegraph;
                        updraftTimer = 0f;
                    }
                    break;

                case UpdraftPhase.Telegraph:
                    if (updraftTimer >= UPDRAFT_TELEGRAPH_DURATION)
                    {
                        updraftPhase = UpdraftPhase.Active;
                        updraftTimer = 0f;
                        if (Application.isPlaying)
                        {
                            AudioManager.Instance?.PlayJump();
                        }
                    }
                    break;

                case UpdraftPhase.Active:
                    if (updraftTimer >= UPDRAFT_ACTIVE_DURATION)
                    {
                        updraftPhase = UpdraftPhase.Calm;
                        updraftTimer = 0f;
                    }
                    break;
            }
        }

        private void EnsureCrowPool()
        {
            for (int i = 0; i < crowPool.Length; i++)
            {
                if (crowPool[i] != null) continue;
                Transform existing = transform.Find($"FlyingCrow_{i}");
                GameObject crowGo = existing != null ? existing.gameObject : new GameObject($"FlyingCrow_{i}");
                crowGo.transform.SetParent(transform, false);
                FlyingCrow crow = crowGo.GetComponent<FlyingCrow>() ?? crowGo.AddComponent<FlyingCrow>();
                crowGo.SetActive(false);
                crowPool[i] = crow;
            }
        }

        private void UpdateCrowSpawning(float camY)
        {
            for (int i = 0; i < crowPool.Length; i++)
            {
                FlyingCrow crow = crowPool[i];
                if (crow != null && crow.gameObject.activeSelf && crow.transform.position.y < camY - 8.5f)
                {
                    crow.gameObject.SetActive(false);
                }
            }

            if (!IsCrowZoneActive) return;

            if (float.IsNegativeInfinity(nextCrowSpawnWorldY) || nextCrowSpawnWorldY < camY + 5.0f)
            {
                nextCrowSpawnWorldY = camY + Random.Range(7.5f, 11.0f);
            }

            float minX = WallLanes.LeftWallX + 0.55f;
            float maxX = WallLanes.RightWallX - 0.55f;
            float t = Mathf.InverseLerp(CROW_MIN_ALTITUDE, 350f, currentAltitudeMeters);
            float minGap = Mathf.Lerp(14f, 11f, t);
            float maxGap = Mathf.Lerp(20f, 16f, t);
            float speed = Mathf.Lerp(1.55f, 2.35f, t);

            while (nextCrowSpawnWorldY <= camY + 12.0f)
            {
                FlyingCrow freeCrow = null;
                for (int i = 0; i < crowPool.Length; i++)
                {
                    if (crowPool[i] != null && !crowPool[i].gameObject.activeSelf)
                    {
                        freeCrow = crowPool[i];
                        break;
                    }
                }

                if (freeCrow == null) break;

                int startDir = Random.value < 0.5f ? 1 : -1;
                freeCrow.ConfigurePatrol(nextCrowSpawnWorldY, minX, maxX, speed, startDir);
                nextCrowSpawnWorldY += Random.Range(minGap, maxGap);
            }
        }

        private static Sprite GetOrCreateWindStreakSprite()
        {
            if (sharedWindStreakSprite != null) return sharedWindStreakSprite;

            const int w = 8;
            const int h = 48;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };

            for (int y = 0; y < h; y++)
            {
                float ny = y / (float)(h - 1);
                float verticalFade = Mathf.Sin(ny * Mathf.PI);
                for (int x = 0; x < w; x++)
                {
                    float nx = Mathf.Abs((x - (w - 1) * 0.5f) / ((w - 1) * 0.5f));
                    float horizontalFade = Mathf.Clamp01(1f - nx * 0.85f);
                    float alpha = verticalFade * verticalFade * horizontalFade;
                    tex.SetPixel(x, y, new Color(0.86f, 0.97f, 1.0f, alpha));
                }
            }

            tex.Apply(false, false);
            sharedWindStreakSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 32f);
            return sharedWindStreakSprite;
        }

        private void EnsureUpdraftVisuals()
        {
            Sprite streakSprite = GetOrCreateWindStreakSprite();
            for (int i = 0; i < UPDRAFT_STREAK_COUNT; i++)
            {
                if (updraftStreaks[i] != null) continue;
                Transform existing = transform.Find($"UpdraftStreak_{i}");
                GameObject go = existing != null ? existing.gameObject : new GameObject($"UpdraftStreak_{i}");
                go.transform.SetParent(transform, false);
                SpriteRenderer sr = go.GetComponent<SpriteRenderer>() ?? go.AddComponent<SpriteRenderer>();
                sr.sprite = streakSprite;
                sr.sortingOrder = 1;
                sr.enabled = false;
                updraftStreaks[i] = sr;
                updraftStreakOffsets[i] = (i * 2.15f) % 13.0f;
            }
        }

        private void UpdateUpdraftVisuals(float camY, float dt)
        {
            bool visible = IsUpdraftZoneActive && updraftPhase != UpdraftPhase.Calm;
            if (!visible)
            {
                for (int i = 0; i < updraftStreaks.Length; i++)
                {
                    if (updraftStreaks[i] != null && updraftStreaks[i].enabled)
                    {
                        updraftStreaks[i].enabled = false;
                    }
                }
                return;
            }

            bool isActivePhase = updraftPhase == UpdraftPhase.Active;
            float speed = isActivePhase ? 13.5f : 4.5f;
            float alpha = isActivePhase ? 0.72f : 0.24f;
            Color col = isSunsetMode
                ? new Color(1.0f, 0.85f, 0.95f, alpha)
                : new Color(0.76f, 0.95f, 1.0f, alpha);
            float scaleY = isActivePhase ? 1.25f : 0.85f;
            float[] lanesX = { -1.90f, -1.15f, -0.40f, 0.40f, 1.15f, 1.90f };

            for (int i = 0; i < updraftStreaks.Length; i++)
            {
                SpriteRenderer sr = updraftStreaks[i];
                if (sr == null) continue;
                updraftStreakOffsets[i] = (updraftStreakOffsets[i] + speed * dt) % 13.0f;
                float yPos = camY - 6.5f + updraftStreakOffsets[i];
                sr.transform.position = new Vector3(lanesX[i % lanesX.Length], yPos, 0f);
                sr.transform.localScale = new Vector3(1f, scaleY, 1f);
                sr.color = col;
                sr.enabled = true;
            }
        }

        private void LateUpdate()
        {
            if (targetCamera == null)
            {
                targetCamera = Camera.main;
                if (targetCamera == null) return;
            }

            float altitude = GameManager.Instance != null ? GameManager.Instance.CurrentAltitude : targetCamera.transform.position.y;
            if (altitude < 0f) altitude = 0f;
            currentAltitudeMeters = altitude;

            int activeIndex = 0;
            for (int i = biomes.Length - 1; i >= 0; i--)
            {
                if (altitude >= biomes[i].minAltitude)
                {
                    activeIndex = i;
                    break;
                }
            }

            if (activeIndex > highestReachedBiomeIndex)
            {
                highestReachedBiomeIndex = activeIndex;
                currentBiomeIndex = activeIndex;

                if (GameManager.Instance != null && GameManager.Instance.CurrentState == GameState.Playing)
                {
                    string reachedTitle = GetTierDisplayName(activeIndex);
                    string toastMsg = activeIndex switch
                    {
                        1 => $"{reachedTitle}! SLASH CROWS!",
                        2 => $"{reachedTitle}! CATCH UPDRAFTS!",
                        3 => $"{reachedTitle}! LOW GRAVITY!",
                        _ => $"BIOME: {reachedTitle}!"
                    };
                    UI.UIManager.Instance?.ShowToast(toastMsg, new Color(0.9f, 0.7f, 1f, 1f));
                    AudioManager.Instance?.PlayStreak();
                    AudioManager.Instance?.PlayBiomeMusic(activeIndex);
                    FXManager.Instance?.EmitBiomeBurst(new Vector3(0f, targetCamera.transform.position.y + 1.5f, 0f), GetTierAmbientColor(activeIndex));
                    CameraFollowTarget.Instance?.AddTrauma(0.12f);
                }
            }
            else if (activeIndex != currentBiomeIndex)
            {
                currentBiomeIndex = activeIndex;
                AudioManager.Instance?.PlayBiomeMusic(currentBiomeIndex);
            }

            if (Application.isPlaying && GameManager.Instance != null && GameManager.Instance.CurrentState == GameState.Playing)
            {
                AdvanceUpdraftCycle(Time.deltaTime);
                UpdateCrowSpawning(targetCamera.transform.position.y);
                UpdateUpdraftVisuals(targetCamera.transform.position.y, Time.deltaTime);
            }
            else
            {
                UpdateUpdraftVisuals(targetCamera.transform.position.y, 0f);
            }

            float lerpStep = Time.deltaTime * colorTransitionSpeed;
            targetCamera.backgroundColor = Color.Lerp(targetCamera.backgroundColor, GetTierSkyColor(currentBiomeIndex), lerpStep);
            currentWallTint = Color.Lerp(currentWallTint, GetTierWallTint(currentBiomeIndex), lerpStep);
            currentPlatformTint = Color.Lerp(currentPlatformTint, GetTierPlatformTint(currentBiomeIndex), lerpStep);
            currentAmbientColor = Color.Lerp(currentAmbientColor, GetTierAmbientColor(currentBiomeIndex), lerpStep);

            if (ambientParticles != null)
            {
                ambientParticles.transform.position = new Vector3(0f, targetCamera.transform.position.y, 0f);
                var main = ambientParticles.main;
                main.startColor = currentAmbientColor;
            }

            UpdateParallaxBackground(targetCamera.transform.position.y);
        }

        private void UpdateParallaxBackground(float camY)
        {
            if (bandRenderers[0] == null) return;

            float clampedClimbY = Mathf.Max(0f, camY);
            float panoramaOffset = clampedClimbY * parallaxFactor;
            float h = Mathf.Max(5.12f, bandWorldHeight);

            int centerBandIndex = Mathf.FloorToInt(panoramaOffset / h);
            int firstBandIndex = Mathf.Max(0, centerBandIndex - 1);
            Color activeTint = GetActiveBackdropTint();

            for (int slot = 0; slot < ACTIVE_BAND_SLOTS; slot++)
            {
                int bandIdx = firstBandIndex + slot;
                SpriteRenderer sr = bandRenderers[slot];
                if (sr == null) continue;

                Sprite desiredSprite = GetBandSpriteForIndex(bandIdx);
                if (sr.sprite != desiredSprite)
                {
                    sr.sprite = desiredSprite;
                }
                sr.color = activeTint;

                float bandWorldY = camY + (bandIdx * h - panoramaOffset);
                sr.transform.position = new Vector3(0f, bandWorldY, 0f);
            }

            float midScroll = clampedClimbY * midgroundParallaxFactor;
            float recycleSpan = MIDGROUND_PROP_COUNT * 5.2f;

            for (int i = 0; i < MIDGROUND_PROP_COUNT; i++)
            {
                SpriteRenderer propSr = midgroundProps[i].renderer;
                if (propSr == null) continue;

                midgroundProps[i].xPos += midgroundProps[i].driftSpeed * Time.deltaTime;
                if (midgroundProps[i].xPos > 3.3f) midgroundProps[i].xPos = -3.3f;
                else if (midgroundProps[i].xPos < -3.3f) midgroundProps[i].xPos = 3.3f;

                float relY = midgroundProps[i].virtualY - midScroll;
                if (relY < -7.5f)
                {
                    while (relY < -7.5f)
                    {
                        midgroundProps[i].virtualY += recycleSpan;
                        relY = midgroundProps[i].virtualY - midScroll;
                    }
                    AssignMidgroundPropVisual(ref midgroundProps[i], i);
                }
                else if (relY > recycleSpan - 7.5f && midgroundProps[i].virtualY > 36f)
                {
                    while (relY > recycleSpan - 7.5f && midgroundProps[i].virtualY > 12f)
                    {
                        midgroundProps[i].virtualY -= recycleSpan;
                        relY = midgroundProps[i].virtualY - midScroll;
                    }
                    AssignMidgroundPropVisual(ref midgroundProps[i], i);
                }

                propSr.transform.position = new Vector3(midgroundProps[i].xPos, camY + relY, 0f);
            }
        }
    }
}
