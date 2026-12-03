using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;
using MyProject.UI;

namespace MyProject
{
    [RequireComponent(typeof(Rigidbody2D))]
    [RequireComponent(typeof(CircleCollider2D))]
    public class PlayerController : MonoBehaviour
    {
        public static PlayerController Instance
        {
            get
            {
                if (instance == null)
                {
                    instance = Object.FindFirstObjectByType<PlayerController>();
                }
                return instance;
            }
            private set => instance = value;
        }
        private static PlayerController instance;

        [Header("Movement Settings")]
        [Tooltip("The speed of horizontal movement.")]
        [SerializeField] private float moveSpeed = 5f;

        [Header("Tilt / Gyro Settings")]
        [Tooltip("If true, the player can move horizontally using device tilt/gyro sensor.")]
        [SerializeField] private bool useTiltControl = true;

        [Tooltip("Multiplier for tilt value sensitivity.")]
        [SerializeField] private float tiltSensitivity = 2f;

        [Tooltip("Ignore tilt input below this threshold to prevent jitter.")]
        [SerializeField] private float tiltDeadZone = 0.05f;

        [Tooltip("If true, inverts the tilt direction.")]
        [SerializeField] private bool invertTilt = false;

        [Header("Climbing & Wall Locomotion Settings")]
        [Tooltip("The speed of vertical climbing on walls.")]
        [SerializeField] private float climbSpeed = 3.5f;

        [Tooltip("The downward slide speed when sliding along a wall.")]
        [SerializeField] private float wallSlideSpeed = -2f;

        [Tooltip("Horizontal impulse applied during a wall kick.")]
        [SerializeField] private float wallKickForceX = 6.5f;

        [Tooltip("Vertical impulse applied during a wall kick.")]
        [SerializeField] private float wallKickForceY = 7.5f;

        [Header("Touch & Drag Steering Settings")]
        [Tooltip("Responsiveness multiplier for following finger/pointer horizontally.")]
        [SerializeField] private float dragResponsiveness = 8f;

        [Tooltip("Minimum swipe distance in pixels to trigger a swipe gesture.")]
        [SerializeField] private float minSwipeDistance = 35f;

        [Tooltip("Maximum duration in seconds for a gesture to be considered a swipe.")]
        [SerializeField] private float maxSwipeDuration = 0.35f;

        [Header("Jump Settings")]
        [Tooltip("The vertical force applied when jumping.")]
        [SerializeField] private float jumpForce = 6f;

        [Tooltip("If true, the player can jump mid-air infinitely. If false, they must be touching the ground.")]
        [SerializeField] private bool allowInfiniteJumps = false;

        [Header("Melee Attack Settings")]
        [Tooltip("The range of the melee attack in front of the cat.")]
        [SerializeField] private float attackRadius = 0.6f;
        [Tooltip("The horizontal offset in front of the cat where the attack hits.")]
        [SerializeField] private float attackOffset = 0.5f;

        [Header("Sprite Settings")]
        [Tooltip("The sprite used when walking or moving (Frame 1).")]
        public Sprite walkingSprite;
        [Tooltip("The sprite used when walking or moving (Frame 2).")]
        public Sprite walkingSprite2;
        [Tooltip("The sprite used when walking or moving (Frame 3).")]
        public Sprite walkingSprite3;
        [Tooltip("The sprite used when walking or moving (Frame 4).")]
        public Sprite walkingSprite4;
        [Tooltip("The sprite used when staying still.")]
        public Sprite idleSprite;
        [Tooltip("The sprite used during transitions between moving and idle.")]
        public Sprite transitionSprite;
        [Tooltip("The sprite used when crouching down before jumping.")]
        public Sprite crouchSprite;
        [Tooltip("The sprite used when crouching deeply before jumping.")]
        public Sprite crouchDeepSprite;
        [Tooltip("The sprite used when taking off / launching into a jump.")]
        public Sprite takeoffSprite;
        [Tooltip("The sprite used when launching vertically.")]
        public Sprite launchSprite;
        [Tooltip("The sprite used when rising in a vertical jump (pose 1).")]
        public Sprite rise1Sprite;
        [Tooltip("The sprite used when rising in a vertical jump (pose 2).")]
        public Sprite rise2Sprite;
        [Tooltip("The sprite used when jumping left or right.")]
        public Sprite jumpSprite;
        [Tooltip("The sprite used when jumping vertically.")]
        public Sprite verticalJumpSprite;
        [Tooltip("The sprite used when climbing a wall (Frame 1).")]
        public Sprite climbSprite;
        [Tooltip("The sprite used when climbing a wall (Frame 2).")]
        public Sprite climbSprite2;
        [Tooltip("The sprite used when climbing a wall (Frame 3).")]
        public Sprite climbSprite3;
        [Tooltip("The sprite used when climbing a wall (Frame 4).")]
        public Sprite climbSprite4;

        [Header("Attack Settings")]
        [Tooltip("The sprite used for the attack animation (Frame 1).")]
        public Sprite attackSprite1;
        [Tooltip("The sprite used for the attack animation (Frame 2).")]
        public Sprite attackSprite2;
        [Tooltip("The sprite used for the attack animation (Frame 3).")]
        public Sprite attackSprite3;
        [Tooltip("The sprite used for the attack animation (Frame 4).")]
        public Sprite attackSprite4;

        [Header("Animation Loop Settings")]
        [Tooltip("Time in seconds per frame for walking and climbing loops.")]
        [SerializeField] private float frameDuration = 0.15f;

        private float animationTimer;
        private int animationFrameIndex;

        private enum CatState
        {
            Idle,
            GoingLeft,
            GoingRight,
            VerticalJump,
            JumpingLeft,
            JumpingRight,
            ClimbingLeft,
            ClimbingRight,
            JumpingTransition,
            LandingTransition,
            Attacking
        }

        private CatState currentVisualState = CatState.Idle;
        private Coroutine transitionCoroutine;
        private Coroutine landingTransitionCoroutine;
        private Coroutine jumpTransitionCoroutine;
        private Coroutine attackCoroutine;
        private readonly WaitForSeconds transitionDelay = new WaitForSeconds(0.08f);
        private readonly WaitForSeconds walkToJumpDelay = new WaitForSeconds(0.07f);
        private bool wasGrounded;

        [Header("Squash & Stretch Juice")]
        [SerializeField] private float squashRecoverySpeed = 14f;
        private readonly Vector3 baseVisualScale = new Vector3(0.5f, 0.5f, 1f);
        private float lastVerticalVelocity = 0f;
        private int comboCount = 0;

        private Rigidbody2D rb;
        private CircleCollider2D circleCollider;
        private SpriteRenderer spriteRenderer;
        
        private bool isGrounded;
        private bool isTouchingWall;
        private bool isTouchingLeftWall;
        private bool isTouchingRightWall;
        private bool isClimbing;
        private bool isWallSliding;

        private float facingDirectionX = 1f; // Default facing right (1.0f)

        private ContactFilter2D contactFilter;
        private readonly RaycastHit2D[] castResults = new RaycastHit2D[5];
        private float horizontalInput;
        private bool isPointerHeld;
        private Vector2 touchStartScreenPos;
        private float touchStartTime;
        private bool hasSwipedThisTouch;
        private bool touchStartedOverUI;
        private Vector2 currentPointerScreenPos;
        private Camera mainCamera;
        private bool isInvulnerable = false;
        private Coroutine invulnerabilityCoroutine;
        private bool isDying = false;
        public bool IsDying => isDying;
        private Coroutine deathTumbleCoroutine;
        private Coroutine meleeHitStopCoroutine;
        private float wallDustTimer = 0f;

        [Header("Input Forgiveness")]
        [Tooltip("Grace period after walking off a ledge during which a jump is still allowed.")]
        [SerializeField] private float coyoteTime = 0.1f;
        [Tooltip("A jump pressed this long before landing / touching a wall is executed automatically.")]
        [SerializeField] private float jumpBufferTime = 0.12f;
        [Tooltip("Grace period after leaving a wall during which a tap still performs a wall kick.")]
        [SerializeField] private float wallKickGrace = 0.1f;
        [Tooltip("Duration during which wall-kick lateral momentum overrides steering input (blends back to input).")]
        [SerializeField] private float wallKickLockDuration = 0.22f;
        private float kickLockRemaining = 0f;
        private float kickVelocityX = 0f;

        private float lastGroundedTime = -999f;
        private float lastWallContactTime = -999f;
        private float lastWallSideKickDir = 1f;
        private float bufferedJumpTime = -999f;

        [Header("Combo Settings")]
        [Tooltip("Minimum height gain (units) between landings for the landing to count toward the combo.")]
        [SerializeField] private float comboMinHeightGain = 0.6f;
        [Tooltip("Falling more than this many units below the last combo platform breaks the combo.")]
        [SerializeField] private float comboBreakFallDistance = 3f;
        private float lastComboLandY = float.NegativeInfinity;
        public int ComboCount => comboCount;
        public event System.Action<int> OnComboChanged;

        public const float FEVER_MAX_CHARGE = 100.0f;
        public const float FEVER_CHARGE_PER_METER = 2.0f;
        public const float FEVER_CHARGE_PER_FISH = 6.0f;
        public const float FEVER_CHARGE_PER_GOLDEN_FISH = 18.0f;
        public const float DEFAULT_FEVER_DURATION = 5.0f;

        [Header("Combo Fever Mode (Catnip Rush)")]
        [SerializeField] private float feverMaxCharge = FEVER_MAX_CHARGE;
        [SerializeField] private float feverChargePerMeter = FEVER_CHARGE_PER_METER;
        [SerializeField] private float feverChargePerFish = FEVER_CHARGE_PER_FISH;
        [SerializeField] private float feverChargePerGoldenFish = FEVER_CHARGE_PER_GOLDEN_FISH;
        [SerializeField] private float feverDuration = DEFAULT_FEVER_DURATION;
        [SerializeField] private float feverMoveSpeedMultiplier = 1.25f;
        [SerializeField] private float feverJumpForceMultiplier = 1.22f;
        [SerializeField] private float feverClimbSpeedMultiplier = 1.65f;
        [SerializeField] private float feverWallKickMultiplier = 1.18f;
        [SerializeField] private float feverMagnetRadius = 4.5f;
        [SerializeField] private float feverEndInvulnGrace = 1.2f;

        private float feverChargePoints = 0f;
        private float feverHighestTrackedY = float.NegativeInfinity;
        private int lastNotifiedFeverPercent = 0;
        private float feverRemainingTime = 0f;
        private float feverSparkleTimer = 0f;
        private float lastFeverSpikeBounceTime = -10f;
        private bool wasFeverActive = false;
        private SpriteRenderer feverAuraRenderer;
        private static Sprite sharedFeverAuraSprite;

        public bool IsFeverActive => feverRemainingTime > 0f;
        public float FeverRemainingTime => feverRemainingTime;
        public float FeverDuration => PermanentUpgrades.GetFeverDuration(feverDuration);
        public float FeverRemainingNormalized => IsFeverActive ? Mathf.Clamp01(feverRemainingTime / FeverDuration) : 0f;
        public float FeverChargePoints => feverChargePoints;
        public float FeverMaxCharge => Mathf.Max(1f, feverMaxCharge);
        public float FeverChargeNormalized => IsFeverActive ? 1f : Mathf.Clamp01(feverChargePoints / FeverMaxCharge);
        public int FeverChargePercent => IsFeverActive ? 100 : Mathf.Clamp(Mathf.FloorToInt(FeverChargeNormalized * 100f), 0, 100);
        public int CoinMultiplier => IsFeverActive ? 2 : 1;
        public bool IsMagnetPausedByFever => magnetRemainingTime > 0f && IsFeverActive;
        public bool IsShieldPausedByFever => shieldRemainingTime > 0f && IsFeverActive;

        public event System.Action<float, float, bool> OnFeverChargeProgressChanged;
        public event System.Action<bool> OnFeverStateChanged;

        public const float DEFAULT_GRAVITY_SCALE = 1.0f;
        public const float LOW_GRAVITY_SCALE = 0.62f;
        public const float LOW_GRAVITY_WALL_SLIDE_MULT = 0.78f;
        public const float UPDRAFT_ACCELERATION = 14.5f;
        public const float UPDRAFT_MAX_RISE_SPEED = 9.2f;
        public const float FEVER_CHARGE_PER_CROW = 10.0f;
        public const int CROW_BASE_COIN_REWARD = 2;

        private float updraftDustTimer = 0f;
        public bool IsLowGravityActive => BiomeManager.Instance != null && BiomeManager.Instance.IsLowGravityActive;
        public bool IsInUpdraft => BiomeManager.Instance != null && BiomeManager.Instance.IsUpdraftActive;
        public float CurrentGravityScale => rb != null ? rb.gravityScale : DEFAULT_GRAVITY_SCALE;

        // Zero-GC caches
        private PointerEventData cachedPointerEventData;
        private readonly System.Collections.Generic.List<RaycastResult> uiRaycastResults = new System.Collections.Generic.List<RaycastResult>(16);
        private readonly Collider2D[] attackHitBuffer = new Collider2D[8];
        private ContactFilter2D enemyContactFilter;
        private int enemyLayer = -1;
        private bool pointerOverUIThisFrame;
        private static readonly WaitForSeconds Wait005 = new WaitForSeconds(0.05f);
        private static readonly WaitForSeconds Wait006 = new WaitForSeconds(0.06f);
        private static readonly WaitForSeconds Wait012 = new WaitForSeconds(0.12f);

        public const string TILT_PREF_KEY = "CatClimb_TiltEnabled";
        public const string SELECTED_SKIN_KEY = "CatClimb_SelectedSkin";
        public const string SELECTED_HAT_KEY = "CatClimb_SelectedHat";
        public const string SELECTED_TRAIL_KEY = "CatClimb_SelectedTrail";

        [Header("Cosmetic Hat Sprites")]
        public Sprite hatCrownSprite;
        public Sprite hatNinjaBandSprite;
        public Sprite hatPartySprite;
        public Sprite hatAstroSprite;
        public Sprite hatChefSprite;
        public Sprite hatWizardSprite;
        public Sprite hatVikingSprite;
        public Sprite hatPirateSprite;

        [Header("Cat Breed Sprites")]
        public Sprite skinCalicoSprite;
        public Sprite skinSiameseSprite;
        public Sprite skinRussianBlueSprite;
        public Sprite skinTuxedoSprite;
        public Sprite skinBengalSprite;
        public Sprite skinPersianSprite;
        public Sprite skinMaineCoonSprite;
        public Sprite skinLuckyCatSprite;

        private SpriteRenderer hatRenderer;
        private TrailRenderer cosmeticTrail;
        private static Material sharedTrailMat;
        private static readonly System.Collections.Generic.Dictionary<string, Sprite> runtimeHatSprites = new System.Collections.Generic.Dictionary<string, Sprite>();
        private static readonly System.Collections.Generic.Dictionary<string, Sprite> runtimeBreedPreviewSprites = new System.Collections.Generic.Dictionary<string, Sprite>();
        private static readonly System.Collections.Generic.Dictionary<string, Sprite> runtimeBreedFrameSprites = new System.Collections.Generic.Dictionary<string, Sprite>();
        private string activeHatId = "none";
        private float activeHatScale = 0.30f;
        private float activeHatOffsetX = 0f;
        private float activeHatOffsetY = 0.04f;

        private bool baseSpritesCached = false;
        private Sprite baseWalkingSprite;
        private Sprite baseWalkingSprite2;
        private Sprite baseWalkingSprite3;
        private Sprite baseWalkingSprite4;
        private Sprite baseIdleSprite;
        private Sprite baseTransitionSprite;
        private Sprite baseCrouchSprite;
        private Sprite baseCrouchDeepSprite;
        private Sprite baseTakeoffSprite;
        private Sprite baseLaunchSprite;
        private Sprite baseRise1Sprite;
        private Sprite baseRise2Sprite;
        private Sprite baseJumpSprite;
        private Sprite baseVerticalJumpSprite;
        private Sprite baseClimbSprite;
        private Sprite baseClimbSprite2;
        private Sprite baseClimbSprite3;
        private Sprite baseClimbSprite4;
        private Sprite baseAttackSprite1;
        private Sprite baseAttackSprite2;
        private Sprite baseAttackSprite3;
        private Sprite baseAttackSprite4;

        public bool IsTiltControlEnabled => ActiveControlScheme == ControlScheme.Tilt;
        public ControlScheme ActiveControlScheme => SaveData.GetControlScheme();

        public void SetTiltControlEnabled(bool enabled)
        {
            SetControlScheme(enabled ? ControlScheme.Tilt : ControlScheme.VirtualJoystick);
        }

        public void SetControlScheme(ControlScheme scheme)
        {
            SaveData.SetControlScheme(scheme);
            bool tiltEnabled = (scheme == ControlScheme.Tilt);
            useTiltControl = tiltEnabled;

            if (tiltEnabled && isActiveAndEnabled)
            {
                if (GravitySensor.current != null) InputSystem.EnableDevice(GravitySensor.current);
                if (Accelerometer.current != null) InputSystem.EnableDevice(Accelerometer.current);
            }
            else
            {
                if (GravitySensor.current != null) InputSystem.DisableDevice(GravitySensor.current);
                if (Accelerometer.current != null) InputSystem.DisableDevice(Accelerometer.current);
            }

            if (VirtualJoystickUI.Instance != null)
            {
                VirtualJoystickUI.Instance.RefreshVisibility();
            }
            if (TutorialUI.Instance != null)
            {
                TutorialUI.Instance.RefreshCurrentStepText();
            }
        }

        /// <summary>
        /// Entry point called by VirtualJoystickUI's right-side JUMP/KICK button on pointer down.
        /// </summary>
        public void TriggerVirtualJumpAction()
        {
            if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameState.Playing)
            {
                return;
            }
            HandleTapAction();
        }

        private void Awake()
        {
            Instance = this;
            gameObject.tag = "Player";

            rb = GetComponent<Rigidbody2D>();
            circleCollider = GetComponent<CircleCollider2D>();
            spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            mainCamera = Camera.main;

            // Sync active control scheme (defaults to VirtualJoystick = 0)
            useTiltControl = (SaveData.GetControlScheme() == ControlScheme.Tilt);

            enemyLayer = LayerMask.NameToLayer("Enemy");
            enemyContactFilter = new ContactFilter2D { useTriggers = true };
            enemyContactFilter.SetLayerMask(LayerMask.GetMask("Enemy"));

            // Fallback in case walkingSprite is not assigned
            if (spriteRenderer != null && walkingSprite == null)
            {
                walkingSprite = spriteRenderer.sprite;
            }

            // Configure contact filter to ignore trigger colliders and use project physics layers
            contactFilter.useTriggers = false;
            contactFilter.SetLayerMask(Physics2D.AllLayers);
            contactFilter.useLayerMask = true;

            // Dynamically create a frictionless physics material and assign it to the collider.
            // This removes friction that slows the player down when pushing against walls.
            PhysicsMaterial2D frictionlessMaterial = new PhysicsMaterial2D("Frictionless")
            {
                friction = 0f,
                bounciness = 0f
            };
            circleCollider.sharedMaterial = frictionlessMaterial;

            // Pre-warm runtime hat sprite cache from serialized references for standalone builds
            if (hatCrownSprite != null) runtimeHatSprites["crown"] = hatCrownSprite;
            if (hatNinjaBandSprite != null) runtimeHatSprites["ninja_band"] = hatNinjaBandSprite;
            if (hatPartySprite != null) runtimeHatSprites["party"] = hatPartySprite;
            if (hatAstroSprite != null) runtimeHatSprites["astro"] = hatAstroSprite;
            if (hatChefSprite != null) runtimeHatSprites["chef"] = hatChefSprite;
            if (hatWizardSprite != null) runtimeHatSprites["wizard"] = hatWizardSprite;
            if (hatVikingSprite != null) runtimeHatSprites["viking"] = hatVikingSprite;
            if (hatPirateSprite != null) runtimeHatSprites["pirate"] = hatPirateSprite;

            EnsureBaseSpritesCached();
            // Pre-warm runtime breed preview sprite cache with uniform full-rect sprites
            string[] allBreedIds = { "orange", "calico", "siamese", "russian_blue", "tuxedo", "bengal", "persian", "maine_coon", "lucky_cat" };
            foreach (string bid in allBreedIds)
            {
                GetOrCreateRuntimeBreedPreviewSprite(bid);
            }

            ApplySelectedSkin();
        }

        private void Start()
        {
            ApplySelectedSkin();
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void EnsureBaseSpritesCached()
        {
            if (baseSpritesCached) return;
            if (idleSprite == null && walkingSprite == null) return;

            baseWalkingSprite = walkingSprite;
            baseWalkingSprite2 = walkingSprite2;
            baseWalkingSprite3 = walkingSprite3;
            baseWalkingSprite4 = walkingSprite4;
            baseIdleSprite = idleSprite;
            baseTransitionSprite = transitionSprite;
            baseCrouchSprite = crouchSprite;
            baseCrouchDeepSprite = crouchDeepSprite;
            baseTakeoffSprite = takeoffSprite;
            baseLaunchSprite = launchSprite;
            baseRise1Sprite = rise1Sprite;
            baseRise2Sprite = rise2Sprite;
            baseJumpSprite = jumpSprite;
            baseVerticalJumpSprite = verticalJumpSprite;
            baseClimbSprite = climbSprite;
            baseClimbSprite2 = climbSprite2;
            baseClimbSprite3 = climbSprite3;
            baseClimbSprite4 = climbSprite4;
            baseAttackSprite1 = attackSprite1;
            baseAttackSprite2 = attackSprite2;
            baseAttackSprite3 = attackSprite3;
            baseAttackSprite4 = attackSprite4;
            baseSpritesCached = true;
        }

        public static string NormalizeSkinId(string skinId)
        {
            if (string.IsNullOrEmpty(skinId)) return "orange";
            switch (skinId)
            {
                case "pink":
                case "calico":
                    return "calico";
                case "ninja":
                case "siamese":
                    return "siamese";
                case "gold":
                case "russian_blue":
                    return "russian_blue";
                case "cyan":
                case "tuxedo":
                    return "tuxedo";
                case "bengal":
                    return "bengal";
                case "persian":
                    return "persian";
                case "maine_coon":
                    return "maine_coon";
                case "lucky_cat":
                    return "lucky_cat";
                case "orange":
                default:
                    return "orange";
            }
        }

        public void ApplySelectedSkin()
        {
            if (spriteRenderer == null)
            {
                spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            }

            EnsureBaseSpritesCached();
            string rawSkinId = PlayerPrefs.GetString(SELECTED_SKIN_KEY, "orange");
            string selectedSkinId = NormalizeSkinId(rawSkinId);
            if (rawSkinId != selectedSkinId)
            {
                PlayerPrefs.SetString(SELECTED_SKIN_KEY, selectedSkinId);
            }

            if (baseSpritesCached)
            {
                walkingSprite = GetBreedFrameSprite(baseWalkingSprite, selectedSkinId, false);
                walkingSprite2 = GetBreedFrameSprite(baseWalkingSprite2, selectedSkinId, false);
                walkingSprite3 = GetBreedFrameSprite(baseWalkingSprite3, selectedSkinId, false);
                walkingSprite4 = GetBreedFrameSprite(baseWalkingSprite4, selectedSkinId, false);
                idleSprite = GetBreedFrameSprite(baseIdleSprite, selectedSkinId, true);
                transitionSprite = GetBreedFrameSprite(baseTransitionSprite, selectedSkinId, false);
                crouchSprite = GetBreedFrameSprite(baseCrouchSprite, selectedSkinId, false);
                crouchDeepSprite = GetBreedFrameSprite(baseCrouchDeepSprite, selectedSkinId, false);
                takeoffSprite = GetBreedFrameSprite(baseTakeoffSprite, selectedSkinId, false);
                launchSprite = GetBreedFrameSprite(baseLaunchSprite, selectedSkinId, false);
                rise1Sprite = GetBreedFrameSprite(baseRise1Sprite, selectedSkinId, false);
                rise2Sprite = GetBreedFrameSprite(baseRise2Sprite, selectedSkinId, false);
                jumpSprite = GetBreedFrameSprite(baseJumpSprite, selectedSkinId, false);
                verticalJumpSprite = GetBreedFrameSprite(baseVerticalJumpSprite, selectedSkinId, false);
                climbSprite = GetBreedFrameSprite(baseClimbSprite, selectedSkinId, false);
                climbSprite2 = GetBreedFrameSprite(baseClimbSprite2, selectedSkinId, false);
                climbSprite3 = GetBreedFrameSprite(baseClimbSprite3, selectedSkinId, false);
                climbSprite4 = GetBreedFrameSprite(baseClimbSprite4, selectedSkinId, false);
                attackSprite1 = GetBreedFrameSprite(baseAttackSprite1, selectedSkinId, false);
                attackSprite2 = GetBreedFrameSprite(baseAttackSprite2, selectedSkinId, false);
                attackSprite3 = GetBreedFrameSprite(baseAttackSprite3, selectedSkinId, false);
                attackSprite4 = GetBreedFrameSprite(baseAttackSprite4, selectedSkinId, false);
            }

            if (spriteRenderer != null)
            {
                // Always render true pixel-art colors of each cat breed without flat color tinting
                spriteRenderer.color = Color.white;
                ApplySpriteState(currentVisualState);
            }

            ApplySelectedHat();
            ApplySelectedTrail();
        }

        public static Color GetSkinColor(string skinId)
        {
            return Color.white;
        }

        public static Sprite GetOrCreateRuntimeBreedPreviewSprite(string skinId)
        {
            string breedId = NormalizeSkinId(skinId);
            if (runtimeBreedPreviewSprites.TryGetValue(breedId, out Sprite cached) && cached != null)
            {
                // Ensure cached sprite is uniform full canvas size (128x128)
                if (cached.texture == null || (cached.rect.width >= cached.texture.width && cached.rect.height >= cached.texture.height))
                {
                    return cached;
                }
            }

            Sprite loaded = null;

#if UNITY_EDITOR
            string assetPath = "Assets/_MyProject/Sprites/pixel_cat_idle.png";
            if (breedId == "calico") assetPath = "Assets/_MyProject/Sprites/Skin_Calico.png";
            else if (breedId == "siamese") assetPath = "Assets/_MyProject/Sprites/Skin_Siamese.png";
            else if (breedId == "russian_blue") assetPath = "Assets/_MyProject/Sprites/Skin_RussianBlue.png";
            else if (breedId == "tuxedo") assetPath = "Assets/_MyProject/Sprites/Skin_Tuxedo.png";
            else if (breedId == "bengal") assetPath = "Assets/_MyProject/Sprites/Skin_Bengal.png";
            else if (breedId == "persian") assetPath = "Assets/_MyProject/Sprites/Skin_Persian.png";
            else if (breedId == "maine_coon") assetPath = "Assets/_MyProject/Sprites/Skin_MaineCoon.png";
            else if (breedId == "lucky_cat") assetPath = "Assets/_MyProject/Sprites/Skin_LuckyCat.png";

            loaded = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
#endif

            if (loaded == null)
            {
                string resName = breedId switch
                {
                    "orange" => "pixel_cat_idle",
                    "calico" => "Skin_Calico",
                    "siamese" => "Skin_Siamese",
                    "russian_blue" => "Skin_RussianBlue",
                    "tuxedo" => "Skin_Tuxedo",
                    "bengal" => "Skin_Bengal",
                    "persian" => "Skin_Persian",
                    "maine_coon" => "Skin_MaineCoon",
                    "lucky_cat" => "Skin_LuckyCat",
                    _ => null
                };

                if (resName != null)
                {
                    loaded = Resources.Load<Sprite>(resName);
                }
            }

#if UNITY_EDITOR
            if (loaded == null)
            {
                string fileName = breedId switch
                {
                    "orange" => "pixel_cat_idle.png",
                    "calico" => "Skin_Calico.png",
                    "siamese" => "Skin_Siamese.png",
                    "russian_blue" => "Skin_RussianBlue.png",
                    "tuxedo" => "Skin_Tuxedo.png",
                    "bengal" => "Skin_Bengal.png",
                    "persian" => "Skin_Persian.png",
                    "maine_coon" => "Skin_MaineCoon.png",
                    "lucky_cat" => "Skin_LuckyCat.png",
                    _ => null
                };

                if (!string.IsNullOrEmpty(fileName))
                {
                    string fullPath = System.IO.Path.Combine(Application.dataPath, "_MyProject/Sprites", fileName);
                    if (System.IO.File.Exists(fullPath))
                    {
                        byte[] bytes = System.IO.File.ReadAllBytes(fullPath);
                        Texture2D tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                        if (tex.LoadImage(bytes))
                        {
                            tex.filterMode = FilterMode.Point;
                            tex.wrapMode = TextureWrapMode.Clamp;
                            loaded = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
                            loaded.name = breedId + "_disk";
                        }
                    }
                }
            }
#endif

            if (loaded == null && Instance != null)
            {
                Instance.EnsureBaseSpritesCached();
                loaded = breedId switch
                {
                    "orange" => Instance.baseIdleSprite,
                    "calico" => Instance.skinCalicoSprite,
                    "siamese" => Instance.skinSiameseSprite,
                    "russian_blue" => Instance.skinRussianBlueSprite,
                    "tuxedo" => Instance.skinTuxedoSprite,
                    "bengal" => Instance.skinBengalSprite,
                    "persian" => Instance.skinPersianSprite,
                    "maine_coon" => Instance.skinMaineCoonSprite,
                    "lucky_cat" => Instance.skinLuckyCatSprite,
                    _ => null
                };

                if (loaded == null && Instance.baseIdleSprite != null)
                {
                    loaded = CreateBreedRemappedSprite(Instance.baseIdleSprite, breedId);
                }
            }

            // GUARANTEE UNIFORM SPRITE SIZE:
            // Every cat breed MUST use a full 128x128 canvas with (0.5, 0.5) center pivot and 100 PPU
            // so all cats have 100% consistent size in both the 3x3 Wardrobe cards and the Preview Stage.
            if (loaded != null)
            {
                if (loaded.texture != null && (loaded.rect.width < loaded.texture.width || loaded.rect.height < loaded.texture.height))
                {
                    loaded = Sprite.Create(loaded.texture, new Rect(0, 0, loaded.texture.width, loaded.texture.height), new Vector2(0.5f, 0.5f), 100f);
                    loaded.name = breedId + "_uniform";
                }
                runtimeBreedPreviewSprites[breedId] = loaded;
                return loaded;
            }

            return null;
        }

        private Sprite GetBreedFrameSprite(Sprite baseSprite, string breedId, bool isIdle)
        {
            if (baseSprite == null) return null;
            breedId = NormalizeSkinId(breedId);
            if (breedId == "orange") return baseSprite;

            if (isIdle)
            {
                Sprite preview = GetOrCreateRuntimeBreedPreviewSprite(breedId);
                if (preview != null) return preview;
            }

            string cacheKey = breedId + "_" + baseSprite.GetInstanceID();
            if (runtimeBreedFrameSprites.TryGetValue(cacheKey, out Sprite cached) && cached != null)
            {
                return cached;
            }

            Sprite remapped = CreateBreedRemappedSprite(baseSprite, breedId);
            runtimeBreedFrameSprites[cacheKey] = remapped;
            return remapped;
        }

        private static Sprite CreateBreedRemappedSprite(Sprite sourceSprite, string breedId)
        {
            if (sourceSprite == null || sourceSprite.texture == null) return sourceSprite;
            Texture2D srcTex = sourceSprite.texture;
            int w = srcTex.width;
            int h = srcTex.height;

            Color32[] pixels = null;
            if (srcTex.isReadable)
            {
                pixels = srcTex.GetPixels32();
            }
            else
            {
                RenderTexture rt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
                RenderTexture prev = RenderTexture.active;
                Graphics.Blit(srcTex, rt);
                RenderTexture.active = rt;
                Texture2D tempRead = new Texture2D(w, h, TextureFormat.RGBA32, false);
                tempRead.ReadPixels(new Rect(0, 0, w, h), 0, 0);
                tempRead.Apply();
                RenderTexture.active = prev;
                RenderTexture.ReleaseTemporary(rt);
                pixels = tempRead.GetPixels32();
                Destroy(tempRead);
            }

            if (pixels == null || pixels.Length != w * h) return sourceSprite;

            // Compute opaque bounding box so coat zones adapt naturally to crouch, jump, climb, and attack poses
            int minX = w, maxX = 0, minY = h, maxY = 0;
            for (int y = 0; y < h; y++)
            {
                int row = y * w;
                for (int x = 0; x < w; x++)
                {
                    if (pixels[row + x].a > 128)
                    {
                        if (x < minX) minX = x;
                        if (x > maxX) maxX = x;
                        if (y < minY) minY = y;
                        if (y > maxY) maxY = y;
                    }
                }
            }

            float spanX = Mathf.Max(1f, maxX - minX);
            float spanY = Mathf.Max(1f, maxY - minY);

            for (int y = minY; y <= maxY; y++)
            {
                int row = y * w;
                float ny = (y - minY) / spanY; // 0.0 at bottom/paws, 1.0 at top/ears
                for (int x = minX; x <= maxX; x++)
                {
                    int idx = row + x;
                    Color32 c = pixels[idx];
                    if (c.a <= 128) continue;

                    float nx = (x - minX) / spanX; // 0.0 at left/head, 1.0 at right/tail
                    int r = c.r;
                    int g = c.g;
                    int b = c.b;

                    bool isDarkOutline = (r < 75 && g < 55 && b < 55);
                    bool isWhitePawOrEye = (r > 235 && g > 230 && b > 210);
                    bool isPinkEarOrNose = (r > 180 && b > g + 10);
                    bool isCreamChestOrMuzzle = !isWhitePawOrEye && !isPinkEarOrNose && (r > 220 && g > 170 && b > 95 && b <= 215);

                    if (isDarkOutline)
                    {
                        // Check if this dark pixel is inside the eye iris (adjacent to eye-white in the head region)
                        if (nx < 0.48f && ny > 0.35f && ny < 0.80f && HasNearbyEyeWhite(pixels, w, h, x, y))
                        {
                            if (breedId == "siamese")
                            {
                                pixels[idx] = new Color32(42, 148, 250, c.a); // Sapphire-blue eyes
                            }
                            else if (breedId == "russian_blue" || breedId == "bengal")
                            {
                                pixels[idx] = new Color32(42, 212, 108, c.a); // Vivid emerald-green eyes
                            }
                            else if (breedId == "tuxedo" || breedId == "persian")
                            {
                                pixels[idx] = new Color32(238, 145, 28, c.a); // Golden-copper eyes
                            }
                            else if (breedId == "maine_coon")
                            {
                                pixels[idx] = new Color32(195, 175, 45, c.a); // Amber hazel eyes
                            }
                            else if (breedId == "lucky_cat")
                            {
                                pixels[idx] = new Color32(35, 220, 250, c.a); // Radiant cyan eyes
                            }
                        }
                        continue;
                    }

                    if (isWhitePawOrEye)
                    {
                        if (breedId == "siamese" && ny < 0.25f)
                        {
                            pixels[idx] = new Color32(58, 34, 24, c.a); // Dark chocolate seal-point paws
                        }
                        continue;
                    }

                    if (isPinkEarOrNose)
                    {
                        if (breedId == "siamese" && ny < 0.65f && nx < 0.28f)
                        {
                            pixels[idx] = new Color32(48, 28, 20, c.a); // Dark seal-point nose
                        }
                        continue;
                    }

                    if (isCreamChestOrMuzzle)
                    {
                        if (breedId == "calico")
                        {
                            pixels[idx] = new Color32(250, 248, 246, c.a); // Crisp snow-white chest & muzzle
                        }
                        else if (breedId == "siamese")
                        {
                            if (nx < 0.36f && ny > 0.42f && ny < 0.74f)
                            {
                                pixels[idx] = new Color32(66, 38, 26, c.a); // Seal-point face mask
                            }
                            else
                            {
                                pixels[idx] = new Color32(248, 235, 208, c.a); // Warm ivory cream chest
                            }
                        }
                        else if (breedId == "russian_blue")
                        {
                            pixels[idx] = new Color32(158, 174, 198, c.a); // Silver-frosted slate ruff
                        }
                        else if (breedId == "tuxedo")
                        {
                            pixels[idx] = new Color32(250, 250, 255, c.a); // Snowy-white tuxedo bib & muzzle
                        }
                        else if (breedId == "bengal")
                        {
                            pixels[idx] = new Color32(245, 230, 195, c.a); // Warm golden-cream chest
                        }
                        else if (breedId == "persian")
                        {
                            pixels[idx] = new Color32(248, 246, 252, c.a); // Fluffy pure white ruff
                        }
                        else if (breedId == "maine_coon")
                        {
                            pixels[idx] = new Color32(185, 160, 135, c.a); // Shaggy lion-like chest ruff
                        }
                        else if (breedId == "lucky_cat")
                        {
                            pixels[idx] = new Color32(220, 38, 48, c.a); // Royal red ceremonial collar/bib
                        }
                        continue;
                    }

                    // Remaining pixels are base orange fur & darker tabby stripes
                    float shade = Mathf.Clamp01((r - 110f) / 140f); // 0 = dark stripe, 1 = bright fur

                    if (breedId == "calico")
                    {
                        bool inCharcoalPatch =
                            (nx > 0.30f && nx <= 0.48f && ny > 0.66f) ||                       // Right ear & crown patch
                            (nx >= 0.58f && nx <= 0.80f && ny >= 0.42f && ny <= 0.68f) ||      // Rear back charcoal patch
                            (nx >= 0.27f && nx <= 0.41f && ny >= 0.24f && ny <= 0.42f) ||      // Shoulder charcoal spot
                            (nx > 0.76f && ny > 0.62f);                                        // Tail tip charcoal patch

                        bool inGingerPatch = !inCharcoalPatch && (
                            (nx >= 0.08f && nx <= 0.46f && ny >= 0.46f) ||                     // Forehead/cheek & left ear ginger patch
                            (nx >= 0.40f && nx <= 0.72f && ny >= 0.24f && ny <= 0.62f) ||      // Mid-back & hip ginger patches
                            (nx > 0.74f && ny >= 0.38f));                                      // Mid-tail ginger ring

                        if (inCharcoalPatch)
                        {
                            byte v = (byte)Mathf.RoundToInt(Mathf.Lerp(40f, 64f, shade));
                            pixels[idx] = new Color32(v, (byte)(v - 2), (byte)(v + 4), c.a);
                        }
                        else if (inGingerPatch)
                        {
                            byte gr = (byte)Mathf.RoundToInt(Mathf.Lerp(205f, 238f, shade));
                            byte gg = (byte)Mathf.RoundToInt(Mathf.Lerp(95f, 132f, shade));
                            byte gb = (byte)Mathf.RoundToInt(Mathf.Lerp(22f, 34f, shade));
                            pixels[idx] = new Color32(gr, gg, gb, c.a);
                        }
                        else
                        {
                            byte wr = (byte)Mathf.RoundToInt(Mathf.Lerp(212f, 250f, shade));
                            byte wg = (byte)Mathf.RoundToInt(Mathf.Lerp(216f, 250f, shade));
                            byte wb = (byte)Mathf.RoundToInt(Mathf.Lerp(228f, 253f, shade));
                            pixels[idx] = new Color32(wr, wg, wb, c.a);
                        }
                    }
                    else if (breedId == "siamese")
                    {
                        bool inSealPoint =
                            (ny > 0.72f) ||                                                    // Dark seal-point ears
                            (nx < 0.36f && ny > 0.42f && ny < 0.74f) ||                        // Dark seal-point face mask
                            (ny < 0.28f) ||                                                    // Dark seal-point lower legs & paws
                            (nx > 0.72f);                                                      // Dark seal-point tail

                        if (inSealPoint)
                        {
                            byte sr = (byte)Mathf.RoundToInt(Mathf.Lerp(52f, 78f, shade));
                            byte sg = (byte)Mathf.RoundToInt(Mathf.Lerp(30f, 48f, shade));
                            byte sb = (byte)Mathf.RoundToInt(Mathf.Lerp(20f, 34f, shade));
                            pixels[idx] = new Color32(sr, sg, sb, c.a);
                        }
                        else
                        {
                            byte cr = (byte)Mathf.RoundToInt(Mathf.Lerp(232f, 250f, shade));
                            byte cg = (byte)Mathf.RoundToInt(Mathf.Lerp(210f, 235f, shade));
                            byte cb = (byte)Mathf.RoundToInt(Mathf.Lerp(175f, 204f, shade));
                            pixels[idx] = new Color32(cr, cg, cb, c.a);
                        }
                    }
                    else if (breedId == "russian_blue")
                    {
                        byte br = (byte)Mathf.RoundToInt(Mathf.Lerp(64f, 104f, shade));
                        byte bg = (byte)Mathf.RoundToInt(Mathf.Lerp(76f, 122f, shade));
                        byte bb = (byte)Mathf.RoundToInt(Mathf.Lerp(98f, 152f, shade));
                        pixels[idx] = new Color32(br, bg, bb, c.a);
                    }
                    else if (breedId == "tuxedo")
                    {
                        bool inWhiteBlazeOrSocks =
                            (nx >= 0.12f && nx <= 0.23f && ny >= 0.44f && ny <= 0.64f) ||      // White nose/forehead blaze
                            (ny < 0.13f);                                                      // White socks

                        if (inWhiteBlazeOrSocks)
                        {
                            pixels[idx] = new Color32(248, 248, 252, c.a);
                        }
                        else
                        {
                            byte tr = (byte)Mathf.RoundToInt(Mathf.Lerp(24f, 44f, shade));
                            byte tg = (byte)Mathf.RoundToInt(Mathf.Lerp(26f, 48f, shade));
                            byte tb = (byte)Mathf.RoundToInt(Mathf.Lerp(34f, 60f, shade));
                            pixels[idx] = new Color32(tr, tg, tb, c.a);
                        }
                    }
                    else if (breedId == "bengal")
                    {
                        bool isSpot = ((x / 3 + y / 3) % 2 == 0) && (shade < 0.55f);
                        if (isSpot)
                        {
                            byte sr = (byte)Mathf.RoundToInt(Mathf.Lerp(88f, 130f, shade));
                            byte sg = (byte)Mathf.RoundToInt(Mathf.Lerp(45f, 75f, shade));
                            byte sb = (byte)Mathf.RoundToInt(Mathf.Lerp(18f, 32f, shade));
                            pixels[idx] = new Color32(sr, sg, sb, c.a);
                        }
                        else
                        {
                            byte br = (byte)Mathf.RoundToInt(Mathf.Lerp(210f, 245f, shade));
                            byte bg = (byte)Mathf.RoundToInt(Mathf.Lerp(135f, 175f, shade));
                            byte bb = (byte)Mathf.RoundToInt(Mathf.Lerp(38f, 65f, shade));
                            pixels[idx] = new Color32(br, bg, bb, c.a);
                        }
                    }
                    else if (breedId == "persian")
                    {
                        byte pr = (byte)Mathf.RoundToInt(Mathf.Lerp(225f, 252f, shade));
                        byte pg = (byte)Mathf.RoundToInt(Mathf.Lerp(225f, 252f, shade));
                        byte pb = (byte)Mathf.RoundToInt(Mathf.Lerp(235f, 255f, shade));
                        pixels[idx] = new Color32(pr, pg, pb, c.a);
                    }
                    else if (breedId == "maine_coon")
                    {
                        bool isStripe = ((x + y * 2) % 6 < 2);
                        if (isStripe || shade < 0.35f)
                        {
                            byte dr = (byte)Mathf.RoundToInt(Mathf.Lerp(48f, 72f, shade));
                            byte dg = (byte)Mathf.RoundToInt(Mathf.Lerp(34f, 54f, shade));
                            byte db = (byte)Mathf.RoundToInt(Mathf.Lerp(26f, 42f, shade));
                            pixels[idx] = new Color32(dr, dg, db, c.a);
                        }
                        else
                        {
                            byte mr = (byte)Mathf.RoundToInt(Mathf.Lerp(118f, 165f, shade));
                            byte mg = (byte)Mathf.RoundToInt(Mathf.Lerp(84f, 125f, shade));
                            byte mb = (byte)Mathf.RoundToInt(Mathf.Lerp(62f, 95f, shade));
                            pixels[idx] = new Color32(mr, mg, mb, c.a);
                        }
                    }
                    else if (breedId == "lucky_cat")
                    {
                        byte lr = (byte)Mathf.RoundToInt(Mathf.Lerp(245f, 255f, shade));
                        byte lg = (byte)Mathf.RoundToInt(Mathf.Lerp(195f, 228f, shade));
                        byte lb = (byte)Mathf.RoundToInt(Mathf.Lerp(15f, 65f, shade));
                        pixels[idx] = new Color32(lr, lg, lb, c.a);
                    }
                }
            }

            Texture2D outTex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            outTex.filterMode = FilterMode.Point;
            outTex.wrapMode = TextureWrapMode.Clamp;
            outTex.SetPixels32(pixels);
            outTex.Apply();

            Rect rect = sourceSprite.rect;
            Vector2 pivot = new Vector2(sourceSprite.pivot.x / rect.width, sourceSprite.pivot.y / rect.height);
            Sprite newSprite = Sprite.Create(outTex, rect, pivot, sourceSprite.pixelsPerUnit);
            newSprite.name = sourceSprite.name + "_" + breedId;
            return newSprite;
        }

        private static bool HasNearbyEyeWhite(Color32[] pixels, int w, int h, int cx, int cy)
        {
            for (int dy = -2; dy <= 2; dy++)
            {
                int ny = cy + dy;
                if (ny < 0 || ny >= h) continue;
                int row = ny * w;
                for (int dx = -2; dx <= 2; dx++)
                {
                    int nx = cx + dx;
                    if (nx < 0 || nx >= w) continue;
                    Color32 p = pixels[row + nx];
                    if (p.a > 128 && p.r > 235 && p.g > 230 && p.b > 210)
                    {
                        return true;
                    }
                }
            }
            return false;
        }

        private void ApplySelectedHat()
        {
            if (spriteRenderer == null) return;

            string hatId = PlayerPrefs.GetString(SELECTED_HAT_KEY, "none");
            activeHatId = hatId;
            if (string.IsNullOrEmpty(hatId) || hatId == "none")
            {
                if (hatRenderer != null)
                {
                    hatRenderer.enabled = false;
                }
                return;
            }

            GetHatConfig(hatId, out activeHatScale, out activeHatOffsetX, out activeHatOffsetY);

            if (hatRenderer == null)
            {
                Transform existing = spriteRenderer.transform.Find("CatHatVisual");
                if (existing != null)
                {
                    hatRenderer = existing.GetComponent<SpriteRenderer>();
                }
                else
                {
                    GameObject hatGo = new GameObject("CatHatVisual");
                    hatGo.transform.SetParent(spriteRenderer.transform, false);
                    hatRenderer = hatGo.AddComponent<SpriteRenderer>();
                    hatRenderer.sortingOrder = spriteRenderer.sortingOrder + 2;
                }
            }

            Sprite hatSprite = GetHatSprite(hatId);
            if (hatSprite != null)
            {
                hatRenderer.sprite = hatSprite;
                hatRenderer.color = Color.white;
                hatRenderer.enabled = true;
                UpdateHatTransform();
            }
            else
            {
                hatRenderer.enabled = false;
            }
        }

        public static void GetHatConfig(string hatId, out float scale, out float offsetX, out float offsetY)
        {
            switch (hatId)
            {
                case "crown":
                    scale = 0.30f;
                    offsetX = 0.00f;
                    offsetY = 0.03f;
                    break;
                case "ninja_band":
                    scale = 0.32f;
                    offsetX = 0.03f;
                    offsetY = -0.05f;
                    break;
                case "party":
                    scale = 0.30f;
                    offsetX = 0.00f;
                    offsetY = 0.06f;
                    break;
                case "chef":
                    scale = 0.34f;
                    offsetX = -0.01f;
                    offsetY = 0.08f;
                    break;
                case "wizard":
                    scale = 0.38f;
                    offsetX = 0.01f;
                    offsetY = 0.09f;
                    break;
                case "viking":
                    scale = 0.36f;
                    offsetX = 0.00f;
                    offsetY = 0.04f;
                    break;
                case "pirate":
                    scale = 0.38f;
                    offsetX = 0.00f;
                    offsetY = 0.05f;
                    break;
                case "astro":
                    scale = 0.40f;
                    offsetX = -0.01f;
                    offsetY = -0.08f;
                    break;
                default:
                    scale = 0.30f;
                    offsetX = 0.00f;
                    offsetY = 0.03f;
                    break;
            }
        }

        /// <summary>
        /// Converts the in-game idle cat head coordinates (on the 128x128 @ 100 PPU = 1.28x1.28 unit canvas)
        /// into normalized UI RectTransform anchors and relative size for the Wardrobe Preview Stage.
        /// </summary>
        public static void GetIdleHatPreviewPlacement(string hatId, out Vector2 normalizedAnchor, out float relativeScale)
        {
            GetHatConfig(hatId, out relativeScale, out float hatOffsetX, out float hatOffsetY);

            // In pixel_cat_idle.png (128x128 @ 100 PPU), verified skull crown between the ears is at (-0.240u, +0.170u)
            const float idleHeadX = -0.240f;
            const float idleHeadY = 0.170f;
            const float canvasWorldUnits = 1.28f;

            float finalX = idleHeadX + hatOffsetX;
            float finalY = idleHeadY + hatOffsetY;

            normalizedAnchor = new Vector2(
                0.5f + (finalX / canvasWorldUnits),
                0.5f + (finalY / canvasWorldUnits));
        }

        private readonly struct HatPoseAnchor
        {
            public readonly float headX;
            public readonly float headY;
            public readonly float tiltDeg;

            public HatPoseAnchor(float x, float y, float tilt)
            {
                headX = x;
                headY = y;
                tiltDeg = tilt;
            }
        }

        private HatPoseAnchor GetHatPoseAnchor(Sprite currentCatSprite)
        {
            if (currentCatSprite == null)
            {
                return new HatPoseAnchor(-0.240f, 0.170f, 0f);
            }

            if (currentCatSprite == idleSprite) return new HatPoseAnchor(-0.240f, 0.170f, 0f);
            if (currentCatSprite == transitionSprite) return new HatPoseAnchor(-0.200f, 0.180f, -4f);
            if (currentCatSprite == walkingSprite) return new HatPoseAnchor(-0.275f, 0.115f, 4f);
            if (currentCatSprite == walkingSprite2) return new HatPoseAnchor(-0.260f, 0.110f, 4f);
            if (currentCatSprite == walkingSprite3) return new HatPoseAnchor(-0.280f, 0.115f, 4f);
            if (currentCatSprite == walkingSprite4) return new HatPoseAnchor(-0.260f, 0.110f, 4f);
            if (currentCatSprite == crouchSprite) return new HatPoseAnchor(-0.335f, 0.095f, 8f);
            if (currentCatSprite == crouchDeepSprite) return new HatPoseAnchor(-0.320f, 0.055f, 10f);
            if (currentCatSprite == takeoffSprite) return new HatPoseAnchor(-0.335f, 0.440f, -10f);
            if (currentCatSprite == launchSprite || currentCatSprite == rise1Sprite) return new HatPoseAnchor(-0.335f, 0.460f, -10f);
            if (currentCatSprite == rise2Sprite || currentCatSprite == verticalJumpSprite) return new HatPoseAnchor(-0.048f, 0.395f, -8f);
            if (currentCatSprite == jumpSprite) return new HatPoseAnchor(-0.285f, 0.325f, 12f);
            if (currentCatSprite == climbSprite) return new HatPoseAnchor(-0.315f, 0.265f, -10f);
            if (currentCatSprite == climbSprite2) return new HatPoseAnchor(-0.285f, 0.215f, -8f);
            if (currentCatSprite == climbSprite3) return new HatPoseAnchor(-0.320f, 0.230f, -10f);
            if (currentCatSprite == climbSprite4) return new HatPoseAnchor(-0.305f, 0.255f, -8f);
            if (currentCatSprite == attackSprite1) return new HatPoseAnchor(-0.195f, 0.345f, 10f);
            if (currentCatSprite == attackSprite2) return new HatPoseAnchor(-0.280f, 0.300f, 12f);
            if (currentCatSprite == attackSprite3) return new HatPoseAnchor(-0.190f, 0.205f, 14f);
            if (currentCatSprite == attackSprite4) return new HatPoseAnchor(-0.310f, 0.245f, 8f);

            // Name-based fallback in case a breed sprite instance differs
            string spName = currentCatSprite.name ?? "";
            if (spName.Contains("turn")) return new HatPoseAnchor(-0.200f, 0.180f, -4f);
            if (spName.Contains("walk_2")) return new HatPoseAnchor(-0.260f, 0.110f, 4f);
            if (spName.Contains("walk_3")) return new HatPoseAnchor(-0.280f, 0.115f, 4f);
            if (spName.Contains("walk_4")) return new HatPoseAnchor(-0.260f, 0.110f, 4f);
            if (spName.Contains("crouch_deep")) return new HatPoseAnchor(-0.320f, 0.055f, 10f);
            if (spName.Contains("crouch") || spName.Contains("land")) return new HatPoseAnchor(-0.335f, 0.095f, 8f);
            if (spName.Contains("takeoff")) return new HatPoseAnchor(-0.335f, 0.440f, -10f);
            if (spName.Contains("launch") || spName.Contains("rise_1")) return new HatPoseAnchor(-0.335f, 0.460f, -10f);
            if (spName.Contains("rise_2") || spName.Contains("jump_up")) return new HatPoseAnchor(-0.048f, 0.395f, -8f);
            if (spName.Contains("jump")) return new HatPoseAnchor(-0.285f, 0.325f, 12f);
            if (spName.Contains("climb_2")) return new HatPoseAnchor(-0.285f, 0.215f, -8f);
            if (spName.Contains("climb_3")) return new HatPoseAnchor(-0.320f, 0.230f, -10f);
            if (spName.Contains("climb_4")) return new HatPoseAnchor(-0.305f, 0.255f, -8f);
            if (spName.Contains("climb")) return new HatPoseAnchor(-0.315f, 0.265f, -10f);
            if (spName.Contains("attack_1")) return new HatPoseAnchor(-0.195f, 0.345f, 10f);
            if (spName.Contains("attack_2")) return new HatPoseAnchor(-0.280f, 0.300f, 12f);
            if (spName.Contains("attack_3")) return new HatPoseAnchor(-0.190f, 0.205f, 14f);
            if (spName.Contains("attack_4")) return new HatPoseAnchor(-0.310f, 0.245f, 8f);

            return new HatPoseAnchor(-0.240f, 0.170f, 0f);
        }

        private void UpdateHatTransform()
        {
            if (hatRenderer == null || !hatRenderer.enabled || spriteRenderer == null) return;

            float hatScale = activeHatScale;
            float hatOffsetX = activeHatOffsetX;
            float hatOffsetY = activeHatOffsetY;

            HatPoseAnchor anchor = GetHatPoseAnchor(spriteRenderer.sprite);
            bool flipped = spriteRenderer.flipX;

            float effHeadX = flipped ? -anchor.headX : anchor.headX;
            float effOffX = flipped ? -hatOffsetX : hatOffsetX;
            float effTiltDeg = flipped ? -anchor.tiltDeg : anchor.tiltDeg;

            float rad = effTiltDeg * Mathf.Deg2Rad;
            float cos = Mathf.Cos(rad);
            float sin = Mathf.Sin(rad);
            float rotatedOffX = effOffX * cos - hatOffsetY * sin;
            float rotatedOffY = effOffX * sin + hatOffsetY * cos;

            float finalX = effHeadX + rotatedOffX;
            float finalY = anchor.headY + rotatedOffY;

            hatRenderer.flipX = flipped;
            hatRenderer.transform.localScale = new Vector3(hatScale, hatScale, 1f);
            hatRenderer.transform.localPosition = new Vector3(finalX, finalY, 0f);
            hatRenderer.transform.localRotation = Quaternion.Euler(0f, 0f, effTiltDeg);
        }

        public Sprite GetHatSprite(string hatId)
        {
#if UNITY_EDITOR
            if (hatCrownSprite == null) hatCrownSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_MyProject/Sprites/HatCrown.png");
            if (hatNinjaBandSprite == null) hatNinjaBandSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_MyProject/Sprites/HatNinjaBand.png");
            if (hatPartySprite == null) hatPartySprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_MyProject/Sprites/HatParty.png");
            if (hatAstroSprite == null) hatAstroSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_MyProject/Sprites/HatAstro.png");
            if (hatChefSprite == null) hatChefSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_MyProject/Sprites/HatChef.png");
            if (hatWizardSprite == null) hatWizardSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_MyProject/Sprites/HatWizard.png");
            if (hatVikingSprite == null) hatVikingSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_MyProject/Sprites/HatViking.png");
            if (hatPirateSprite == null) hatPirateSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_MyProject/Sprites/HatPirate.png");
#endif
            if (hatCrownSprite != null) runtimeHatSprites["crown"] = hatCrownSprite;
            if (hatNinjaBandSprite != null) runtimeHatSprites["ninja_band"] = hatNinjaBandSprite;
            if (hatPartySprite != null) runtimeHatSprites["party"] = hatPartySprite;
            if (hatAstroSprite != null) runtimeHatSprites["astro"] = hatAstroSprite;
            if (hatChefSprite != null) runtimeHatSprites["chef"] = hatChefSprite;
            if (hatWizardSprite != null) runtimeHatSprites["wizard"] = hatWizardSprite;
            if (hatVikingSprite != null) runtimeHatSprites["viking"] = hatVikingSprite;
            if (hatPirateSprite != null) runtimeHatSprites["pirate"] = hatPirateSprite;

            switch (hatId)
            {
                case "crown": return hatCrownSprite != null ? hatCrownSprite : GetOrCreateRuntimeHatSprite("crown");
                case "ninja_band": return hatNinjaBandSprite != null ? hatNinjaBandSprite : GetOrCreateRuntimeHatSprite("ninja_band");
                case "party": return hatPartySprite != null ? hatPartySprite : GetOrCreateRuntimeHatSprite("party");
                case "astro": return hatAstroSprite != null ? hatAstroSprite : GetOrCreateRuntimeHatSprite("astro");
                case "chef": return hatChefSprite != null ? hatChefSprite : GetOrCreateRuntimeHatSprite("chef");
                case "wizard": return hatWizardSprite != null ? hatWizardSprite : GetOrCreateRuntimeHatSprite("wizard");
                case "viking": return hatVikingSprite != null ? hatVikingSprite : GetOrCreateRuntimeHatSprite("viking");
                case "pirate": return hatPirateSprite != null ? hatPirateSprite : GetOrCreateRuntimeHatSprite("pirate");
                default: return null;
            }
        }

        public static Sprite GetOrCreateRuntimeHatSprite(string hatId)
        {
            if (string.IsNullOrEmpty(hatId) || hatId == "none") return null;
            if (runtimeHatSprites.TryGetValue(hatId, out Sprite cached) && cached != null)
            {
                return cached;
            }

#if UNITY_EDITOR
            string assetPath = null;
            if (hatId == "crown") assetPath = "Assets/_MyProject/Sprites/HatCrown.png";
            else if (hatId == "ninja_band") assetPath = "Assets/_MyProject/Sprites/HatNinjaBand.png";
            else if (hatId == "party") assetPath = "Assets/_MyProject/Sprites/HatParty.png";
            else if (hatId == "astro") assetPath = "Assets/_MyProject/Sprites/HatAstro.png";
            else if (hatId == "chef") assetPath = "Assets/_MyProject/Sprites/HatChef.png";
            else if (hatId == "wizard") assetPath = "Assets/_MyProject/Sprites/HatWizard.png";
            else if (hatId == "viking") assetPath = "Assets/_MyProject/Sprites/HatViking.png";
            else if (hatId == "pirate") assetPath = "Assets/_MyProject/Sprites/HatPirate.png";

            if (!string.IsNullOrEmpty(assetPath))
            {
                Sprite loaded = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
                if (loaded != null)
                {
                    runtimeHatSprites[hatId] = loaded;
                    return loaded;
                }
            }
#endif
            string resName = null;
            if (hatId == "chef") resName = "HatChef";
            else if (hatId == "wizard") resName = "HatWizard";
            else if (hatId == "viking") resName = "HatViking";
            else if (hatId == "pirate") resName = "HatPirate";
            else if (hatId == "crown") resName = "HatCrown";
            else if (hatId == "ninja_band") resName = "HatNinjaBand";
            else if (hatId == "party") resName = "HatParty";
            else if (hatId == "astro") resName = "HatAstro";

            if (resName != null)
            {
                Sprite resSprite = Resources.Load<Sprite>(resName);
                if (resSprite != null)
                {
                    runtimeHatSprites[hatId] = resSprite;
                    return resSprite;
                }
            }

            Texture2D tex = new Texture2D(16, 16, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Clamp;

            Color clear = new Color(0f, 0f, 0f, 0f);
            for (int y = 0; y < 16; y++)
                for (int x = 0; x < 16; x++)
                    tex.SetPixel(x, y, clear);

            if (hatId == "crown")
            {
                Color gold = new Color(1f, 0.84f, 0.16f, 1f);
                Color rim = new Color(0.86f, 0.6f, 0.1f, 1f);
                Color gem = new Color(0.95f, 0.2f, 0.3f, 1f);
                for (int x = 3; x <= 12; x++)
                {
                    tex.SetPixel(x, 5, rim);
                    tex.SetPixel(x, 6, gold);
                    tex.SetPixel(x, 7, gold);
                    tex.SetPixel(x, 8, gold);
                }
                tex.SetPixel(3, 9, gold); tex.SetPixel(3, 10, gold);
                tex.SetPixel(7, 9, gold); tex.SetPixel(8, 9, gold); tex.SetPixel(7, 10, gold); tex.SetPixel(8, 10, gold);
                tex.SetPixel(12, 9, gold); tex.SetPixel(12, 10, gold);
                tex.SetPixel(5, 7, gem); tex.SetPixel(10, 7, gem);
            }
            else if (hatId == "ninja_band")
            {
                Color red = new Color(0.9f, 0.18f, 0.24f, 1f);
                Color plate = new Color(0.86f, 0.9f, 0.96f, 1f);
                for (int x = 2; x <= 13; x++)
                {
                    tex.SetPixel(x, 6, red);
                    tex.SetPixel(x, 7, red);
                    tex.SetPixel(x, 8, red);
                }
                for (int x = 5; x <= 10; x++) tex.SetPixel(x, 7, plate);
                tex.SetPixel(14, 5, red); tex.SetPixel(15, 4, red);
            }
            else if (hatId == "party")
            {
                Color pink = new Color(0.96f, 0.32f, 0.68f, 1f);
                Color cyan = new Color(0.28f, 0.88f, 0.98f, 1f);
                Color pom = new Color(1f, 0.9f, 0.25f, 1f);
                for (int row = 0; row < 7; row++)
                {
                    int half = 5 - (row / 2);
                    int y = 5 + row;
                    for (int x = 8 - half; x <= 7 + half; x++)
                    {
                        tex.SetPixel(x, y, (row == 0) ? cyan : pink);
                    }
                }
                tex.SetPixel(7, 12, pom); tex.SetPixel(8, 12, pom);
                tex.SetPixel(7, 13, pom); tex.SetPixel(8, 13, pom);
            }
            else if (hatId == "chef")
            {
                Color white = new Color(0.96f, 0.96f, 0.98f, 1f);
                Color shaded = new Color(0.82f, 0.84f, 0.90f, 1f);
                Color band = new Color(0.90f, 0.90f, 0.94f, 1f);
                for (int x = 4; x <= 11; x++)
                {
                    tex.SetPixel(x, 4, band);
                    tex.SetPixel(x, 5, band);
                }
                for (int y = 6; y <= 11; y++)
                {
                    int minX = (y >= 10) ? 3 : 4;
                    int maxX = (y >= 10) ? 12 : 11;
                    for (int x = minX; x <= maxX; x++)
                    {
                        bool isPleat = (x == 5 || x == 7 || x == 9 || x == 11);
                        tex.SetPixel(x, y, isPleat ? shaded : white);
                    }
                }
                for (int x = 4; x <= 11; x++) tex.SetPixel(x, 12, white);
            }
            else if (hatId == "wizard")
            {
                Color purple = new Color(0.36f, 0.25f, 0.63f, 1f);
                Color brim = new Color(0.28f, 0.18f, 0.52f, 1f);
                Color goldStar = new Color(1f, 0.85f, 0.20f, 1f);
                for (int x = 1; x <= 14; x++) tex.SetPixel(x, 4, brim);
                for (int row = 0; row < 8; row++)
                {
                    int half = 5 - (row * 6 / 8);
                    int y = 5 + row;
                    for (int x = 8 - half; x <= 7 + half; x++)
                    {
                        tex.SetPixel(x, y, purple);
                    }
                }
                tex.SetPixel(7, 7, goldStar); tex.SetPixel(8, 7, goldStar);
                tex.SetPixel(7, 8, goldStar); tex.SetPixel(8, 8, goldStar);
                tex.SetPixel(9, 13, purple); tex.SetPixel(10, 13, goldStar); // crooked tip with star
            }
            else if (hatId == "viking")
            {
                Color steel = new Color(0.68f, 0.72f, 0.78f, 1f);
                Color band = new Color(0.55f, 0.40f, 0.22f, 1f);
                Color horn = new Color(0.95f, 0.92f, 0.82f, 1f);
                for (int x = 3; x <= 12; x++) tex.SetPixel(x, 4, band);
                for (int y = 5; y <= 8; y++)
                {
                    for (int x = 4; x <= 11; x++) tex.SetPixel(x, y, steel);
                }
                // Left horn
                tex.SetPixel(2, 6, horn); tex.SetPixel(1, 7, horn); tex.SetPixel(1, 8, horn); tex.SetPixel(2, 9, horn);
                // Right horn
                tex.SetPixel(13, 6, horn); tex.SetPixel(14, 7, horn); tex.SetPixel(14, 8, horn); tex.SetPixel(13, 9, horn);
            }
            else if (hatId == "pirate")
            {
                Color dark = new Color(0.14f, 0.15f, 0.20f, 1f);
                Color goldTrim = new Color(1f, 0.82f, 0.20f, 1f);
                Color white = Color.white;
                for (int x = 2; x <= 13; x++)
                {
                    tex.SetPixel(x, 4, goldTrim);
                    tex.SetPixel(x, 5, dark);
                    tex.SetPixel(x, 6, dark);
                }
                tex.SetPixel(2, 7, dark); tex.SetPixel(13, 7, dark);
                tex.SetPixel(2, 8, goldTrim); tex.SetPixel(13, 8, goldTrim);
                for (int x = 5; x <= 10; x++)
                {
                    tex.SetPixel(x, 7, dark);
                    tex.SetPixel(x, 8, goldTrim);
                }
                // Small Jolly Roger emblem
                tex.SetPixel(7, 6, white); tex.SetPixel(8, 6, white);
            }
            else if (hatId == "astro")
            {
                Color visor = new Color(0.38f, 0.86f, 1f, 0.82f);
                Color rim = new Color(0.92f, 0.95f, 1f, 1f);
                for (int y = 5; y <= 13; y++)
                {
                    for (int x = 2; x <= 13; x++)
                    {
                        float dx = x - 7.5f;
                        float dy = y - 9f;
                        float distSq = dx * dx + dy * dy;
                        if (distSq <= 26f)
                        {
                            tex.SetPixel(x, y, (distSq >= 17f || y == 5) ? rim : visor);
                        }
                    }
                }
            }

            tex.Apply();
            Sprite sp = Sprite.Create(tex, new Rect(0, 0, 16, 16), new Vector2(0.5f, 0.5f), 16f);
            runtimeHatSprites[hatId] = sp;
            return sp;
        }

        private void EnsureCosmeticTrail()
        {
            if (cosmeticTrail != null) return;

            Transform existing = transform.Find("CatTrailVisual");
            if (existing != null)
            {
                cosmeticTrail = existing.GetComponent<TrailRenderer>();
                return;
            }

            GameObject trailGo = new GameObject("CatTrailVisual");
            trailGo.transform.SetParent(transform, false);
            trailGo.transform.localPosition = new Vector3(0f, -0.05f, 0f);
            cosmeticTrail = trailGo.AddComponent<TrailRenderer>();
            cosmeticTrail.time = 0.28f;
            cosmeticTrail.minVertexDistance = 0.08f;
            cosmeticTrail.startWidth = 0.24f;
            cosmeticTrail.endWidth = 0.0f;
            cosmeticTrail.numCornerVertices = 2;
            cosmeticTrail.numCapVertices = 2;
            cosmeticTrail.sortingOrder = (spriteRenderer != null ? spriteRenderer.sortingOrder : 10) - 1;

            if (sharedTrailMat == null)
            {
                Shader sh = Shader.Find("Sprites/Default");
                if (sh != null) sharedTrailMat = new Material(sh);
            }
            if (sharedTrailMat != null)
            {
                cosmeticTrail.sharedMaterial = sharedTrailMat;
            }
        }

        private void ApplyFeverTrailOverride()
        {
            EnsureCosmeticTrail();
            if (cosmeticTrail == null) return;

            cosmeticTrail.time = 0.36f;
            cosmeticTrail.startWidth = 0.34f;
            cosmeticTrail.endWidth = 0.0f;

            Gradient grad = new Gradient();
            grad.SetKeys(
                new GradientColorKey[] {
                    new GradientColorKey(new Color(1.0f, 0.96f, 0.45f), 0.0f),
                    new GradientColorKey(new Color(0.96f, 0.71f, 0.10f), 0.25f),
                    new GradientColorKey(new Color(0.33f, 0.88f, 0.61f), 0.50f),
                    new GradientColorKey(new Color(0.91f, 0.42f, 0.35f), 0.75f),
                    new GradientColorKey(new Color(1.0f, 0.92f, 0.38f), 1.0f)
                },
                new GradientAlphaKey[] {
                    new GradientAlphaKey(0.98f, 0.0f),
                    new GradientAlphaKey(0.0f, 1.0f)
                }
            );
            cosmeticTrail.colorGradient = grad;
            cosmeticTrail.emitting = true;
        }

        private void ApplySelectedTrail()
        {
            if (IsFeverActive)
            {
                ApplyFeverTrailOverride();
                return;
            }

            string trailId = PlayerPrefs.GetString(SELECTED_TRAIL_KEY, "none");
            if (string.IsNullOrEmpty(trailId) || trailId == "none")
            {
                if (cosmeticTrail != null)
                {
                    cosmeticTrail.time = 0.28f;
                    cosmeticTrail.startWidth = 0.24f;
                    cosmeticTrail.emitting = false;
                    cosmeticTrail.Clear();
                }
                return;
            }

            EnsureCosmeticTrail();
            if (cosmeticTrail == null) return;

            cosmeticTrail.time = 0.28f;
            cosmeticTrail.startWidth = 0.24f;

            if (trailId == "rainbow")
            {
                Gradient grad = new Gradient();
                grad.SetKeys(
                    new GradientColorKey[] {
                        new GradientColorKey(new Color(1.0f, 0.25f, 0.35f), 0.0f),
                        new GradientColorKey(new Color(1.0f, 0.65f, 0.15f), 0.25f),
                        new GradientColorKey(new Color(0.35f, 0.90f, 0.35f), 0.50f),
                        new GradientColorKey(new Color(0.20f, 0.75f, 1.0f), 0.75f),
                        new GradientColorKey(new Color(0.70f, 0.35f, 0.95f), 1.0f)
                    },
                    new GradientAlphaKey[] {
                        new GradientAlphaKey(0.95f, 0.0f),
                        new GradientAlphaKey(0.0f, 1.0f)
                    }
                );
                cosmeticTrail.colorGradient = grad;
            }
            else
            {
                Color startCol = GetTrailColor(trailId, out Color endCol);
                Gradient grad = new Gradient();
                grad.SetKeys(
                    new GradientColorKey[] { new GradientColorKey(startCol, 0f), new GradientColorKey(endCol, 1f) },
                    new GradientAlphaKey[] { new GradientAlphaKey(0.80f, 0f), new GradientAlphaKey(0f, 1f) }
                );
                cosmeticTrail.colorGradient = grad;
            }
            cosmeticTrail.emitting = true;
        }

        public static Color GetTrailColor(string trailId, out Color endColor)
        {
            switch (trailId)
            {
                case "mint":
                    endColor = new Color(0.15f, 0.65f, 0.42f, 0f);
                    return new Color(0.31f, 0.89f, 0.63f, 1f);
                case "sakura":
                    endColor = new Color(1f, 0.85f, 0.92f, 0f);
                    return new Color(1f, 0.55f, 0.78f, 1f);
                case "ember":
                    endColor = new Color(0.85f, 0.15f, 0.08f, 0f);
                    return new Color(1.0f, 0.38f, 0.12f, 1f);
                case "starlight":
                    endColor = new Color(1f, 0.95f, 0.5f, 0f);
                    return new Color(1f, 0.84f, 0.15f, 1f);
                case "frost":
                    endColor = new Color(0.20f, 0.55f, 0.95f, 0f);
                    return new Color(0.50f, 0.90f, 1.0f, 1f);
                case "cyber":
                    endColor = new Color(0.6f, 0.3f, 1f, 0f);
                    return new Color(0.18f, 0.92f, 1f, 1f);
                case "void":
                    endColor = new Color(0.15f, 0.05f, 0.32f, 0f);
                    return new Color(0.66f, 0.33f, 0.97f, 1f);
                case "rainbow":
                    endColor = new Color(0.25f, 0.85f, 1f, 0f);
                    return new Color(1.0f, 0.40f, 0.70f, 1f);
                default:
                    endColor = new Color(0.6f, 0.3f, 1f, 0f);
                    return new Color(0.18f, 0.92f, 1f, 1f);
            }
        }

        public void ApplySuperSpringBooster()
        {
            LaunchFromSpring(17f, 3.0f);
            FXManager.Instance?.SpawnFloatingText(transform.position, Loc.Get("floating_super_boost"), new Color(1f, 0.88f, 0.25f, 1f), 1.4f);
            AudioManager.Instance?.PlaySpring();
            Haptics.Medium();
        }

        public void ApplyPreRunShieldBooster()
        {
            ActivateShield(PermanentUpgrades.GetPreRunShieldDuration(15f));
            AudioManager.Instance?.PlayShieldUp();
        }

        private void OnEnable()
        {
            if (useTiltControl)
            {
                if (GravitySensor.current != null)
                {
                    InputSystem.EnableDevice(GravitySensor.current);
                }
                if (Accelerometer.current != null)
                {
                    InputSystem.EnableDevice(Accelerometer.current);
                }
            }
        }

        private void OnDisable()
        {
            if (GravitySensor.current != null)
            {
                InputSystem.DisableDevice(GravitySensor.current);
            }
            if (Accelerometer.current != null)
            {
                InputSystem.DisableDevice(Accelerometer.current);
            }

            if (invulnerabilityCoroutine != null)
            {
                StopCoroutine(invulnerabilityCoroutine);
                invulnerabilityCoroutine = null;
            }
            if (deathTumbleCoroutine != null)
            {
                StopCoroutine(deathTumbleCoroutine);
                deathTumbleCoroutine = null;
            }
            if (meleeHitStopCoroutine != null)
            {
                StopCoroutine(meleeHitStopCoroutine);
                meleeHitStopCoroutine = null;
                if (GameManager.Instance == null || GameManager.Instance.CurrentState == GameState.Playing)
                {
                    Time.timeScale = 1f;
                }
            }
            isInvulnerable = false;
            isDying = false;
            ResetFeverState();
            if (spriteRenderer != null)
            {
                spriteRenderer.transform.localPosition = Vector3.zero;
                spriteRenderer.transform.localRotation = Quaternion.identity;
                spriteRenderer.transform.localScale = baseVisualScale;
                Color c = spriteRenderer.color;
                spriteRenderer.color = new Color(c.r, c.g, c.b, 1.0f);
            }
        }

        /// <summary>
        /// Returns whether the active pointer is over an interactive UI element this frame.
        /// The value is computed once per frame in <see cref="Update"/> (zero allocations).
        /// </summary>
        private bool IsPointerOverUI()
        {
            return pointerOverUIThisFrame;
        }

        private bool ComputePointerOverUI(Vector2 pointerPosition)
        {
            if (EventSystem.current == null) return false;

            if (cachedPointerEventData == null)
            {
                cachedPointerEventData = new PointerEventData(EventSystem.current);
            }
            cachedPointerEventData.Reset();
            cachedPointerEventData.position = pointerPosition;

            uiRaycastResults.Clear();
            EventSystem.current.RaycastAll(cachedPointerEventData, uiRaycastResults);

            for (int i = 0; i < uiRaycastResults.Count; i++)
            {
                GameObject hitGo = uiRaycastResults[i].gameObject;
                if (hitGo != null && hitGo.GetComponentInParent<UnityEngine.UI.Selectable>() != null)
                {
                    uiRaycastResults.Clear();
                    return true;
                }
            }

            uiRaycastResults.Clear();
            return false;
        }

        private void Update()
        {
            if (isDying) return;

            // Keep breathing idle in MainMenu and un-squashed base scale in Paused/Revive/GameOver
            if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameState.Playing)
            {
                if (spriteRenderer != null)
                {
                    if (GameManager.Instance.CurrentState == GameState.MainMenu)
                    {
                        float breath = Mathf.Sin(Time.unscaledTime * 3.2f);
                        spriteRenderer.transform.localScale = new Vector3(
                            baseVisualScale.x * (1f - breath * 0.022f),
                            baseVisualScale.y * (1f + breath * 0.032f),
                            baseVisualScale.z);
                    }
                    else if (spriteRenderer.transform.localScale != baseVisualScale)
                    {
                        spriteRenderer.transform.localScale = baseVisualScale;
                    }
                }
                horizontalInput = 0f;
                isPointerHeld = false;
                isClimbing = false;
                isWallSliding = false;
                return;
            }

            UpdateMagnet();
            UpdateFeverAltitude();
            UpdateFever();

            // Smooth procedural squash & stretch recovery + subtle grounded idle breathing
            if (spriteRenderer != null)
            {
                Vector3 targetVisualScale = baseVisualScale;
                if (isGrounded && !isClimbing && !isWallSliding && Mathf.Abs(horizontalInput) < 0.05f)
                {
                    float breath = Mathf.Sin(Time.time * 3.4f);
                    targetVisualScale = new Vector3(
                        baseVisualScale.x * (1f - breath * 0.022f),
                        baseVisualScale.y * (1f + breath * 0.032f),
                        baseVisualScale.z);
                }

                if (spriteRenderer.transform.localScale != targetVisualScale)
                {
                    spriteRenderer.transform.localScale = Vector3.Lerp(
                        spriteRenderer.transform.localScale,
                        targetVisualScale,
                        Time.deltaTime * squashRecoverySpeed
                    );
                }
            }

            ControlScheme controlScheme = ActiveControlScheme;
            useTiltControl = (controlScheme == ControlScheme.Tilt);

            // 1. Detect pointer / touch state (skipped in VirtualJoystick mode; VirtualJoystickUI handles multi-touch directly)
            isPointerHeld = false;
            bool pointerDownThisFrame = false;
            bool pointerUpThisFrame = false;
            Vector2 pointerScreenPos = Vector2.zero;

            if (controlScheme != ControlScheme.VirtualJoystick)
            {
                if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.isPressed)
                {
                    isPointerHeld = true;
                    pointerScreenPos = Touchscreen.current.primaryTouch.position.ReadValue();
                    if (Touchscreen.current.primaryTouch.press.wasPressedThisFrame) pointerDownThisFrame = true;
                }
                else if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasReleasedThisFrame)
                {
                    pointerUpThisFrame = true;
                    pointerScreenPos = Touchscreen.current.primaryTouch.position.ReadValue();
                }
                else if (Pointer.current != null && Pointer.current.press.isPressed)
                {
                    isPointerHeld = true;
                    pointerScreenPos = Pointer.current.position.ReadValue();
                    if (Pointer.current.press.wasPressedThisFrame) pointerDownThisFrame = true;
                }
                else if (Pointer.current != null && Pointer.current.press.wasReleasedThisFrame)
                {
                    pointerUpThisFrame = true;
                    pointerScreenPos = Pointer.current.position.ReadValue();
                }
                else if (Mouse.current != null && Mouse.current.leftButton.isPressed)
                {
                    isPointerHeld = true;
                    pointerScreenPos = Mouse.current.position.ReadValue();
                    if (Mouse.current.leftButton.wasPressedThisFrame) pointerDownThisFrame = true;
                }
                else if (Mouse.current != null && Mouse.current.leftButton.wasReleasedThisFrame)
                {
                    pointerUpThisFrame = true;
                    pointerScreenPos = Mouse.current.position.ReadValue();
                }

                currentPointerScreenPos = pointerScreenPos;

                // Single UI raycast per frame (only when a pointer is actually active)
                pointerOverUIThisFrame = (isPointerHeld || pointerUpThisFrame) && ComputePointerOverUI(pointerScreenPos);

                // Handle touch begin
                if (pointerDownThisFrame)
                {
                    touchStartedOverUI = pointerOverUIThisFrame;
                    if (!touchStartedOverUI)
                    {
                        touchStartScreenPos = pointerScreenPos;
                        touchStartTime = Time.time;
                        hasSwipedThisTouch = false;
                    }
                }

                // A touch that began on a button belongs to the UI for its entire lifetime
                if (touchStartedOverUI)
                {
                    pointerOverUIThisFrame = true;
                    if (pointerUpThisFrame) touchStartedOverUI = false;
                }
                if (pointerOverUIThisFrame)
                {
                    isPointerHeld = false;
                }
            }
            else
            {
                pointerOverUIThisFrame = false;
                touchStartedOverUI = false;
            }

            // Execute a buffered jump as soon as it becomes possible
            TryConsumeBufferedJump();

            // 2. Keyboard horizontal input detection (Arrow keys / A & D)
            horizontalInput = 0f;
            bool keyboardActive = false;
            if (Keyboard.current != null)
            {
                if (Keyboard.current.leftArrowKey.isPressed || Keyboard.current.aKey.isPressed)
                {
                    horizontalInput = -1f;
                    facingDirectionX = -1f;
                    keyboardActive = true;
                }
                else if (Keyboard.current.rightArrowKey.isPressed || Keyboard.current.dKey.isPressed)
                {
                    horizontalInput = 1f;
                    facingDirectionX = 1f;
                    keyboardActive = true;
                }
            }

            // 3. Steering & Wall Climb & Action per active ControlScheme
            Vector2 joystickDir = (VirtualJoystickUI.Instance != null && VirtualJoystickUI.Instance.IsThumbHeld)
                ? VirtualJoystickUI.Instance.Direction
                : Vector2.zero;

            if (!keyboardActive)
            {
                if (controlScheme == ControlScheme.VirtualJoystick)
                {
                    if (Mathf.Abs(joystickDir.x) > 0.01f)
                    {
                        horizontalInput = Mathf.Clamp(joystickDir.x, -1f, 1f);
                        facingDirectionX = Mathf.Sign(joystickDir.x);
                    }
                }
                else if (controlScheme == ControlScheme.TouchDrag && isPointerHeld && !IsPointerOverUI())
                {
                    if (mainCamera == null) mainCamera = Camera.main;
                    if (mainCamera != null)
                    {
                        Vector3 worldPos = mainCamera.ScreenToWorldPoint(new Vector3(pointerScreenPos.x, pointerScreenPos.y, -mainCamera.transform.position.z));
                        float deltaX = worldPos.x - transform.position.x;
                        if (Mathf.Abs(deltaX) > 0.12f)
                        {
                            horizontalInput = Mathf.Clamp(deltaX * dragResponsiveness, -1f, 1f);
                            facingDirectionX = Mathf.Sign(deltaX);
                        }
                    }
                }
                else if (controlScheme == ControlScheme.Tilt && Mathf.Approximately(horizontalInput, 0f))
                {
                    float tiltInput = GetTiltHorizontalInput();
                    if (Mathf.Abs(tiltInput) > tiltDeadZone)
                    {
                        float processedTilt = tiltInput * tiltSensitivity;
                        horizontalInput = Mathf.Clamp(processedTilt, -1f, 1f);
                        if (horizontalInput < 0f) facingDirectionX = -1f;
                        else if (horizontalInput > 0f) facingDirectionX = 1f;
                    }
                }
            }

            // 4. Wall Climb input detection
            bool climbInput = false;
            if (isTouchingWall)
            {
                if (Keyboard.current != null && (Keyboard.current.upArrowKey.isPressed || Keyboard.current.wKey.isPressed))
                {
                    climbInput = true;
                }
                else if (controlScheme == ControlScheme.VirtualJoystick)
                {
                    if (VirtualJoystickUI.Instance != null &&
                        VirtualJoystickUI.Instance.IsThumbHeld &&
                        joystickDir.y >= -0.35f &&
                        !VirtualJoystickUI.Instance.IsPullingAwayFromWall(isTouchingLeftWall, isTouchingRightWall))
                    {
                        climbInput = true;
                    }
                }
                else if (isPointerHeld && !IsPointerOverUI())
                {
                    // Holding touch against wall commands upward climb in Drag / Tilt modes
                    climbInput = true;
                }
            }
            isClimbing = isTouchingWall && climbInput && kickLockRemaining <= 0f;

            // 5. Swipe gesture detection (TouchDrag mode only)
            if (controlScheme == ControlScheme.TouchDrag && isPointerHeld && !hasSwipedThisTouch && !IsPointerOverUI())
            {
                Vector2 dragDelta = pointerScreenPos - touchStartScreenPos;
                float dragDuration = Time.time - touchStartTime;

                if (dragDelta.magnitude >= minSwipeDistance && dragDuration <= maxSwipeDuration)
                {
                    hasSwipedThisTouch = true;
                    ProcessSwipe(dragDelta);
                }
            }

            // 6. Tap release detection (TouchDrag & Tilt modes)
            if (controlScheme != ControlScheme.VirtualJoystick && pointerUpThisFrame && !hasSwipedThisTouch && !IsPointerOverUI())
            {
                float touchDuration = Time.time - touchStartTime;
                float touchDistance = (pointerScreenPos - touchStartScreenPos).magnitude;

                if (touchDuration <= maxSwipeDuration && touchDistance < minSwipeDistance)
                {
                    HandleTapAction();
                }
            }

            // 7. Keyboard Space / Jump triggers
            if (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame)
            {
                HandleTapAction();
            }
        }

        // ---------------------------------------------------------------
        // Forgiving action resolution (coyote time / wall-kick grace / jump buffer)
        // ---------------------------------------------------------------

        private bool IsInCoyoteWindow()
        {
            return !isGrounded && (Time.time - lastGroundedTime) <= coyoteTime && rb.linearVelocity.y <= 0.15f;
        }

        private bool TryGetWallKickDirection(out float kickDir)
        {
            if (isTouchingWall)
            {
                kickDir = isTouchingLeftWall ? 1f : -1f;
                return true;
            }
            if (!isGrounded && (Time.time - lastWallContactTime) <= wallKickGrace)
            {
                kickDir = lastWallSideKickDir;
                return true;
            }
            kickDir = 0f;
            return false;
        }

        private bool CanGroundJump()
        {
            return isGrounded || allowInfiniteJumps || IsInCoyoteWindow();
        }

        /// <summary>
        /// Tap / Space: wall kick if on (or just left) a wall, jump if grounded (or within coyote time),
        /// otherwise buffer the jump and perform an aerial melee swipe.
        /// </summary>
        private void HandleTapAction()
        {
            if (TryGetWallKickDirection(out float kickDir))
            {
                ExecuteWallKick(kickDir);
                return;
            }

            if (CanGroundJump())
            {
                Jump();
                return;
            }

            bufferedJumpTime = Time.time;
            MeleeAttack();
        }

        private void TryConsumeBufferedJump()
        {
            if (bufferedJumpTime < 0f) return;

            if (Time.time - bufferedJumpTime > jumpBufferTime)
            {
                bufferedJumpTime = -999f;
                return;
            }

            if (isTouchingWall)
            {
                bufferedJumpTime = -999f;
                ExecuteWallKick(isTouchingLeftWall ? 1f : -1f);
            }
            else if (isGrounded)
            {
                bufferedJumpTime = -999f;
                Jump();
            }
        }

        private void ProcessSwipe(Vector2 swipeDelta)
        {
            if (TryGetWallKickDirection(out float wallKickDir))
            {
                // If swipe is directed away from wall OR upwards
                if (Mathf.Sign(swipeDelta.x) == Mathf.Sign(wallKickDir) || swipeDelta.y > 0f)
                {
                    ExecuteWallKick(wallKickDir);
                    return;
                }
            }

            if (swipeDelta.y > 0f)
            {
                if (CanGroundJump())
                {
                    Jump();
                    return;
                }
                bufferedJumpTime = Time.time;
            }

            // Mid-air swipe triggers melee attack
            if (!isGrounded && !isTouchingWall)
            {
                MeleeAttack();
            }
        }

        public void ExecuteWallKick(float kickDirX)
        {
            isClimbing = false;
            isWallSliding = false;
            facingDirectionX = kickDirX;

            if (landingTransitionCoroutine != null)
            {
                StopCoroutine(landingTransitionCoroutine);
                landingTransitionCoroutine = null;
            }
            if (jumpTransitionCoroutine != null)
            {
                StopCoroutine(jumpTransitionCoroutine);
                jumpTransitionCoroutine = null;
            }
            if (attackCoroutine != null)
            {
                StopCoroutine(attackCoroutine);
                attackCoroutine = null;
            }

            // Apply diagonal wall kick impulse (boosted during Fever)
            float effectiveKickX = IsFeverActive ? wallKickForceX * feverWallKickMultiplier : wallKickForceX;
            float effectiveKickY = IsFeverActive ? wallKickForceY * feverWallKickMultiplier : wallKickForceY;
            rb.linearVelocity = new Vector2(kickDirX * effectiveKickX, effectiveKickY);

            // Preserve the lateral kick momentum briefly so FixedUpdate steering doesn't erase it
            kickVelocityX = kickDirX * effectiveKickX;
            kickLockRemaining = wallKickLockDuration;

            // Consume forgiveness windows so one input can't trigger two actions
            lastWallContactTime = -999f;
            lastGroundedTime = -999f;
            bufferedJumpTime = -999f;

            // Wall-kick lateral stretch and dust puff
            ApplySquashAndStretch(1.22f, 0.8f);
            FXManager.Instance?.EmitJumpDust(transform.position + new Vector3(-kickDirX * 0.25f, -0.1f, 0f), new Vector2(kickDirX, 0.4f));
            AudioManager.Instance?.PlayWallKick();
            Haptics.Light();
            GameManager.Instance?.RecordWallKick();

            // Snappy visual response
            currentVisualState = (kickDirX < 0f) ? CatState.JumpingLeft : CatState.JumpingRight;
            ApplySpriteState(currentVisualState);
        }

        public void SuperBounce(float bounceForce)
        {
            isClimbing = false;
            isWallSliding = false;
            isGrounded = false;

            if (landingTransitionCoroutine != null)
            {
                StopCoroutine(landingTransitionCoroutine);
                landingTransitionCoroutine = null;
            }
            if (jumpTransitionCoroutine != null)
            {
                StopCoroutine(jumpTransitionCoroutine);
                jumpTransitionCoroutine = null;
            }
            if (attackCoroutine != null)
            {
                StopCoroutine(attackCoroutine);
                attackCoroutine = null;
            }

            // High launch velocity upward
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, bounceForce);

            // Responsive aerial pose
            currentVisualState = (Mathf.Abs(rb.linearVelocity.x) > 0.4f) ? 
                (rb.linearVelocity.x < 0f ? CatState.JumpingLeft : CatState.JumpingRight) : 
                CatState.VerticalJump;
            ApplySpriteState(currentVisualState);
        }

        [Header("Power-up State")]
        [Tooltip("Suction radius in units for the coin magnet power-up.")]
        [SerializeField] private float magnetRadius = 7.5f;

        [Tooltip("Base speed at which attracted coins fly toward the cat.")]
        [SerializeField] private float magnetPullSpeed = 18f;

        private float magnetRemainingTime = 0f;
        public bool IsMagnetActive => magnetRemainingTime > 0f;
        public float MagnetRemainingTime => magnetRemainingTime;
        public float MagnetRadius => magnetRadius;
        public float MagnetPullSpeed => magnetPullSpeed;
        public Rigidbody2D Rb => rb;
        public Vector2 Velocity => rb != null ? rb.linearVelocity : Vector2.zero;

        public void LaunchFromSpring(float velocity, float invulnDuration = 1.0f)
        {
            float effectiveVelocity = IsFeverActive ? velocity * 1.12f : velocity;
            if (rb != null)
            {
                rb.linearVelocity = new Vector2(rb.linearVelocity.x, effectiveVelocity);
            }
            isGrounded = false;
            isClimbing = false;
            isWallSliding = false;
            ApplySquashAndStretch(0.7f, 1.45f);
            if (!IsFeverActive)
            {
                TriggerInvulnerability(invulnDuration);
            }
        }

        private float shieldRemainingTime = 0f;
        private SpriteRenderer shieldBubbleRenderer;
        private static Sprite sharedShieldBubbleSprite;
        private SpriteRenderer magnetAuraRenderer;
        private static Sprite sharedMagnetAuraSprite;
        private bool wasMagnetActive = false;
        private bool wasShieldActive = false;
        public bool IsShieldActive => shieldRemainingTime > 0f;
        public float ShieldRemainingTime => shieldRemainingTime;

        public void ActivateMagnet(float duration)
        {
            magnetRemainingTime = Mathf.Max(magnetRemainingTime, duration);
            wasMagnetActive = true;
            if (IsFeverActive)
            {
                if (magnetAuraRenderer != null) magnetAuraRenderer.gameObject.SetActive(false);
                FXManager.Instance?.SpawnFloatingText(transform.position + Vector3.up * 0.45f, Loc.Get("floating_magnet_saved"), new Color(1f, 0.55f, 0.35f, 1f), 1.25f);
            }
            else
            {
                EnsureMagnetAuraVisual();
                if (magnetAuraRenderer != null)
                {
                    magnetAuraRenderer.gameObject.SetActive(true);
                }
                FXManager.Instance?.SpawnFloatingText(transform.position + Vector3.up * 0.45f, Loc.Get("floating_magnet"), new Color(1f, 0.42f, 0.35f, 1f), 1.3f);
            }
            FXManager.Instance?.EmitCoinSparkle(transform.position);
            Haptics.Light();
        }

        public void ActivateShield(float duration)
        {
            shieldRemainingTime = Mathf.Max(shieldRemainingTime, duration);
            wasShieldActive = true;
            if (IsFeverActive)
            {
                if (shieldBubbleRenderer != null) shieldBubbleRenderer.gameObject.SetActive(false);
                FXManager.Instance?.SpawnFloatingText(transform.position + Vector3.up * 0.45f, Loc.Get("floating_shield_saved"), new Color(0.28f, 0.96f, 1.0f, 1f), 1.25f);
            }
            else
            {
                EnsureShieldBubbleVisual();
                if (shieldBubbleRenderer != null)
                {
                    shieldBubbleRenderer.gameObject.SetActive(true);
                }
                UIManager.Instance?.ShowToast(Loc.Get("toast_catnip_shield"), new Color(0.25f, 0.95f, 0.98f, 1f));
            }
            Haptics.Light();
        }

        private void EnsureMagnetAuraVisual()
        {
            if (magnetAuraRenderer != null) return;

            Transform existing = transform.Find("MagnetAuraVisual");
            if (existing != null)
            {
                magnetAuraRenderer = existing.GetComponent<SpriteRenderer>();
                return;
            }

            GameObject auraGo = new GameObject("MagnetAuraVisual");
            auraGo.transform.SetParent(transform, false);
            auraGo.transform.localPosition = Vector3.zero;
            auraGo.transform.localScale = new Vector3(1.65f, 1.65f, 1f);

            magnetAuraRenderer = auraGo.AddComponent<SpriteRenderer>();
            magnetAuraRenderer.sprite = GetOrCreateMagnetAuraSprite();
            magnetAuraRenderer.color = new Color(1f, 0.45f, 0.35f, 0.65f);
            magnetAuraRenderer.sortingOrder = (spriteRenderer != null ? spriteRenderer.sortingOrder : 10) - 1;
        }

        private static Sprite GetOrCreateMagnetAuraSprite()
        {
            if (sharedMagnetAuraSprite != null) return sharedMagnetAuraSprite;

            const int size = 48;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Clamp;

            float center = (size - 1) * 0.5f;
            Color clear = new Color(0f, 0f, 0f, 0f);
            Color outerCoral = new Color(1.0f, 0.36f, 0.32f, 0.92f);
            Color innerGold = new Color(1.0f, 0.88f, 0.35f, 0.90f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x - center;
                    float dy = y - center;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float angle = Mathf.Atan2(dy, dx);
                    int seg = Mathf.FloorToInt((angle + Mathf.PI) / (Mathf.PI * 0.25f));
                    bool isGap = (Mathf.Abs((angle + Mathf.PI) % (Mathf.PI * 0.25f) - (Mathf.PI * 0.125f)) > 0.26f);

                    if (!isGap && dist >= 19.5f && dist <= 22.5f)
                    {
                        tex.SetPixel(x, y, (seg % 2 == 0) ? outerCoral : innerGold);
                    }
                    else
                    {
                        tex.SetPixel(x, y, clear);
                    }
                }
            }

            tex.Apply();
            sharedMagnetAuraSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 64f);
            return sharedMagnetAuraSprite;
        }

        private void EnsureShieldBubbleVisual()
        {
            if (shieldBubbleRenderer != null) return;

            Transform existing = transform.Find("ShieldBubbleVisual");
            if (existing != null)
            {
                shieldBubbleRenderer = existing.GetComponent<SpriteRenderer>();
                return;
            }

            GameObject bubbleGo = new GameObject("ShieldBubbleVisual");
            bubbleGo.transform.SetParent(transform, false);
            bubbleGo.transform.localPosition = Vector3.zero;
            bubbleGo.transform.localScale = new Vector3(1.45f, 1.45f, 1f);

            shieldBubbleRenderer = bubbleGo.AddComponent<SpriteRenderer>();
            shieldBubbleRenderer.sprite = GetOrCreateShieldBubbleSprite();
            shieldBubbleRenderer.color = new Color(0.28f, 0.96f, 1.0f, 0.72f);
            shieldBubbleRenderer.sortingOrder = (spriteRenderer != null ? spriteRenderer.sortingOrder : 10) + 2;
        }

        private static Sprite GetOrCreateShieldBubbleSprite()
        {
            if (sharedShieldBubbleSprite != null) return sharedShieldBubbleSprite;

            const int size = 48;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Clamp;

            float center = (size - 1) * 0.5f;
            Color clear = new Color(0f, 0f, 0f, 0f);
            Color rimCol = new Color(0.32f, 0.98f, 1.0f, 0.90f);
            Color innerCol = new Color(0.18f, 0.85f, 0.95f, 0.22f);
            Color specCol = new Color(0.92f, 1.0f, 1.0f, 0.92f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x - center;
                    float dy = y - center;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    if (dist > 22.5f)
                    {
                        tex.SetPixel(x, y, clear);
                    }
                    else if (dist >= 19.5f)
                    {
                        tex.SetPixel(x, y, rimCol);
                    }
                    else
                    {
                        bool glint = (dx < -6f && dy > 6f && dist >= 13f && dist <= 16.5f);
                        tex.SetPixel(x, y, glint ? specCol : innerCol);
                    }
                }
            }

            tex.Apply();
            sharedShieldBubbleSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 64f);
            return sharedShieldBubbleSprite;
        }

        private void EnsureFeverAuraVisual()
        {
            if (feverAuraRenderer != null) return;

            Transform existing = transform.Find("FeverAuraVisual");
            if (existing != null)
            {
                feverAuraRenderer = existing.GetComponent<SpriteRenderer>();
                return;
            }

            GameObject auraGo = new GameObject("FeverAuraVisual");
            auraGo.transform.SetParent(transform, false);
            auraGo.transform.localPosition = Vector3.zero;
            auraGo.transform.localScale = new Vector3(1.75f, 1.75f, 1f);

            feverAuraRenderer = auraGo.AddComponent<SpriteRenderer>();
            feverAuraRenderer.sprite = GetOrCreateFeverAuraSprite();
            feverAuraRenderer.color = new Color(1f, 0.90f, 0.30f, 0.85f);
            feverAuraRenderer.sortingOrder = (spriteRenderer != null ? spriteRenderer.sortingOrder : 10) - 1;
        }

        private static Sprite GetOrCreateFeverAuraSprite()
        {
            if (sharedFeverAuraSprite != null) return sharedFeverAuraSprite;

            const int size = 48;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Clamp;

            float center = (size - 1) * 0.5f;
            Color clear = new Color(0f, 0f, 0f, 0f);
            Color outerGold = new Color(1.0f, 0.84f, 0.20f, 0.95f);
            Color innerBright = new Color(1.0f, 0.98f, 0.72f, 0.92f);
            Color rayAccent = new Color(0.45f, 0.96f, 0.75f, 0.90f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x - center;
                    float dy = y - center;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float angle = Mathf.Atan2(dy, dx);
                    float ray = Mathf.Abs(Mathf.Sin(angle * 4f));
                    float starOuter = 19.5f + ray * 3.5f;
                    float starInner = 16.5f + ray * 2.0f;

                    if (dist >= starInner && dist <= starOuter)
                    {
                        Color col = (dist <= starInner + 1.4f) ? innerBright : (ray > 0.78f ? rayAccent : outerGold);
                        tex.SetPixel(x, y, col);
                    }
                    else
                    {
                        tex.SetPixel(x, y, clear);
                    }
                }
            }

            tex.Apply();
            sharedFeverAuraSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 64f);
            return sharedFeverAuraSprite;
        }

        private void UpdateFeverAltitude()
        {
            float currentY = transform.position.y;
            if (float.IsNegativeInfinity(feverHighestTrackedY))
            {
                feverHighestTrackedY = currentY;
                return;
            }

            if (IsFeverActive)
            {
                if (currentY > feverHighestTrackedY)
                {
                    feverHighestTrackedY = currentY;
                }
                return;
            }

            if (currentY > feverHighestTrackedY)
            {
                float gained = currentY - feverHighestTrackedY;
                feverHighestTrackedY = currentY;
                AddFeverAltitude(gained);
            }
        }

        public void AddFeverAltitude(float meters)
        {
            if (meters <= 0f || IsFeverActive) return;
            AddFeverCharge(meters * Mathf.Max(0f, feverChargePerMeter), fromFish: false);
        }

        public void AddFeverFromFish(bool isGolden)
        {
            if (IsFeverActive) return;
            float pts = isGolden ? feverChargePerGoldenFish : feverChargePerFish;
            AddFeverCharge(Mathf.Max(0f, pts), fromFish: true);
        }

        public void AddFeverFromCrow()
        {
            if (IsFeverActive) return;
            AddFeverCharge(FEVER_CHARGE_PER_CROW, fromFish: true);
        }

        public void OnFlyingCrowSlashed(bool applyAirBounce)
        {
            bool wasFever = IsFeverActive;
            int coins = CROW_BASE_COIN_REWARD * CoinMultiplier;
            GameManager.Instance?.AddCoins(coins);

            if (!wasFever)
            {
                AddFeverFromCrow();
            }

            if (applyAirBounce && !isGrounded && !isClimbing && !isDying && rb != null)
            {
                rb.linearVelocity = new Vector2(rb.linearVelocity.x, Mathf.Max(rb.linearVelocity.y, 6.4f));
                ApplySquashAndStretch(0.84f, 1.22f);
            }
        }

        /// <summary>
        /// Updates gravity scaling for Deep Space and upward wind lift during Stratosphere updrafts.
        /// </summary>
        public void ApplyBiomePhysicsStep(float dt, bool lowGravity, bool updraftActive, ref float targetVerticalVelocity)
        {
            if (dt <= 0f) return;

            if (rb != null)
            {
                float targetGravity = lowGravity ? LOW_GRAVITY_SCALE : DEFAULT_GRAVITY_SCALE;
                rb.gravityScale = Mathf.MoveTowards(rb.gravityScale, targetGravity, 1.2f * dt);
            }

            if (updraftActive && !isGrounded && !isClimbing && !isDying)
            {
                if (targetVerticalVelocity < UPDRAFT_MAX_RISE_SPEED)
                {
                    targetVerticalVelocity = Mathf.Min(
                        UPDRAFT_MAX_RISE_SPEED,
                        targetVerticalVelocity + UPDRAFT_ACCELERATION * dt);
                }
            }
        }

        public void ApplyBiomePhysicsStep(float dt, bool lowGravity, bool updraftActive)
        {
            if (rb == null) rb = GetComponent<Rigidbody2D>();
            float vy = rb != null ? rb.linearVelocity.y : 0f;
            ApplyBiomePhysicsStep(dt, lowGravity, updraftActive, ref vy);
            if (rb != null && rb.bodyType != RigidbodyType2D.Static)
            {
                rb.linearVelocity = new Vector2(rb.linearVelocity.x, vy);
            }
        }

        private void AddFeverCharge(float points, bool fromFish)
        {
            if (points <= 0f || IsFeverActive) return;

            feverChargePoints += points;
            if (feverChargePoints >= FeverMaxCharge)
            {
                ActivateFeverMode();
            }
            else
            {
                int pct = FeverChargePercent;
                if (fromFish || pct != lastNotifiedFeverPercent)
                {
                    lastNotifiedFeverPercent = pct;
                    OnFeverChargeProgressChanged?.Invoke(feverChargePoints, FeverMaxCharge, fromFish);
                }
            }
        }

        public void ActivateFeverMode(float customDuration = -1f)
        {
            if (invulnerabilityCoroutine != null)
            {
                StopCoroutine(invulnerabilityCoroutine);
                invulnerabilityCoroutine = null;
            }
            isInvulnerable = false;
            if (spriteRenderer != null)
            {
                Color c = spriteRenderer.color;
                spriteRenderer.color = new Color(c.r, c.g, c.b, 1.0f);
            }

            float targetDuration = customDuration > 0f ? customDuration : FeverDuration;
            feverRemainingTime = Mathf.Max(feverRemainingTime, targetDuration);
            feverChargePoints = 0f;
            lastNotifiedFeverPercent = 0;
            feverHighestTrackedY = transform.position.y;
            wasFeverActive = true;
            feverSparkleTimer = 0f;

            if (magnetAuraRenderer != null) magnetAuraRenderer.gameObject.SetActive(false);
            if (shieldBubbleRenderer != null) shieldBubbleRenderer.gameObject.SetActive(false);

            EnsureFeverAuraVisual();
            if (feverAuraRenderer != null)
            {
                feverAuraRenderer.gameObject.SetActive(true);
            }
            ApplyFeverTrailOverride();

            if (rb != null && rb.bodyType == RigidbodyType2D.Dynamic)
            {
                rb.linearVelocity = new Vector2(rb.linearVelocity.x, Mathf.Max(rb.linearVelocity.y, jumpForce * 1.15f));
                ApplySquashAndStretch(0.76f, 1.32f);
            }

            AudioManager.Instance?.PlayFeverStart();
            AudioManager.Instance?.SetFeverMode(true);
            FXManager.Instance?.EmitFeverActivation(transform.position);
            FXManager.Instance?.SpawnFloatingText(transform.position + Vector3.up * 0.55f, Loc.Get("floating_catnip_rush"), new Color(1f, 0.88f, 0.22f, 1f), 1.50f);
            UIManager.Instance?.ShowToast(Loc.Get("toast_catnip_rush"), UIStyleKit.AccentGold);
            CameraFollowTarget.Instance?.AddTrauma(0.28f);
            Haptics.DoublePulse();

            OnFeverChargeProgressChanged?.Invoke(0f, FeverMaxCharge, false);
            OnFeverStateChanged?.Invoke(true);
        }

        private void UpdateFever()
        {
            if (feverRemainingTime > 0f)
            {
                feverRemainingTime -= Time.deltaTime;
                AttractNearbyFish(feverMagnetRadius);

                EnsureFeverAuraVisual();
                if (feverAuraRenderer != null)
                {
                    if (!feverAuraRenderer.gameObject.activeSelf)
                    {
                        feverAuraRenderer.gameObject.SetActive(true);
                    }
                    float pulse = 1.75f + Mathf.Sin(Time.time * 11f) * 0.14f;
                    feverAuraRenderer.transform.localScale = new Vector3(pulse, pulse, 1f);
                    feverAuraRenderer.transform.Rotate(0f, 0f, -140f * Time.deltaTime);

                    float hueCycle = 0.5f + 0.5f * Mathf.Sin(Time.time * 7f);
                    Color baseTint = Color.Lerp(new Color(1f, 0.90f, 0.32f, 1f), new Color(1f, 0.62f, 0.38f, 1f), hueCycle);
                    float alpha = (feverRemainingTime < 1.5f)
                        ? Mathf.Lerp(0.28f, 0.95f, Mathf.PingPong(Time.time * 12f, 1f))
                        : 0.85f;
                    feverAuraRenderer.color = new Color(baseTint.r, baseTint.g, baseTint.b, alpha);
                }

                feverSparkleTimer += Time.deltaTime;
                if (feverSparkleTimer >= 0.065f)
                {
                    feverSparkleTimer = 0f;
                    FXManager.Instance?.EmitFeverTrailSparkle(transform.position);
                }

                if (feverRemainingTime <= 0f)
                {
                    DeactivateFeverMode(grantGraceInvuln: true);
                }
            }
            else if (feverAuraRenderer != null && feverAuraRenderer.gameObject.activeSelf)
            {
                feverAuraRenderer.gameObject.SetActive(false);
            }
        }

        private void DeactivateFeverMode(bool grantGraceInvuln)
        {
            feverRemainingTime = 0f;
            wasFeverActive = false;

            if (feverAuraRenderer != null)
            {
                feverAuraRenderer.gameObject.SetActive(false);
            }

            if (gameObject.activeInHierarchy || cosmeticTrail != null)
            {
                ApplySelectedTrail();
            }

            AudioManager.Instance?.SetFeverMode(false);
            OnFeverStateChanged?.Invoke(false);

            if (grantGraceInvuln)
            {
                AudioManager.Instance?.PlayPowerupEnd();
                TriggerInvulnerability(feverEndInvulnGrace);
            }
        }

        public void ResetFeverState()
        {
            if (IsFeverActive || wasFeverActive)
            {
                DeactivateFeverMode(grantGraceInvuln: false);
            }
            feverChargePoints = 0f;
            lastNotifiedFeverPercent = 0;
            feverHighestTrackedY = transform.position.y;
            feverRemainingTime = 0f;
            wasFeverActive = false;
            feverSparkleTimer = 0f;
            updraftDustTimer = 0f;
            if (rb != null)
            {
                rb.gravityScale = DEFAULT_GRAVITY_SCALE;
            }
            if (feverAuraRenderer != null)
            {
                feverAuraRenderer.gameObject.SetActive(false);
            }
            OnFeverChargeProgressChanged?.Invoke(0f, FeverMaxCharge, false);
        }

        private void UpdateMagnet()
        {
            // Pause both Magnet and Shield timers and hide their auras cleanly while Fever is active
            if (IsFeverActive)
            {
                if (magnetAuraRenderer != null && magnetAuraRenderer.gameObject.activeSelf)
                {
                    magnetAuraRenderer.gameObject.SetActive(false);
                }
                if (shieldBubbleRenderer != null && shieldBubbleRenderer.gameObject.activeSelf)
                {
                    shieldBubbleRenderer.gameObject.SetActive(false);
                }
                return;
            }

            if (magnetRemainingTime > 0f)
            {
                magnetRemainingTime -= Time.deltaTime;
                AttractNearbyFish(magnetRadius);

                EnsureMagnetAuraVisual();
                if (magnetAuraRenderer != null)
                {
                    if (!magnetAuraRenderer.gameObject.activeSelf)
                    {
                        magnetAuraRenderer.gameObject.SetActive(true);
                    }
                    float pulse = 1.60f + Mathf.Sin(Time.time * 7.5f) * 0.09f;
                    magnetAuraRenderer.transform.localScale = new Vector3(pulse, pulse, 1f);
                    magnetAuraRenderer.transform.Rotate(0f, 0f, 75f * Time.deltaTime);
                    float alpha = (magnetRemainingTime < 2.0f)
                        ? Mathf.Lerp(0.20f, 0.85f, Mathf.PingPong(Time.time * 10f, 1f))
                        : 0.68f;
                    magnetAuraRenderer.color = new Color(1f, 0.92f, 0.88f, alpha);
                }

                if (magnetRemainingTime <= 0f && wasMagnetActive)
                {
                    wasMagnetActive = false;
                    if (magnetAuraRenderer != null) magnetAuraRenderer.gameObject.SetActive(false);
                    AudioManager.Instance?.PlayPowerupEnd();
                }
            }
            else if (magnetAuraRenderer != null && magnetAuraRenderer.gameObject.activeSelf)
            {
                magnetAuraRenderer.gameObject.SetActive(false);
            }

            if (shieldRemainingTime > 0f)
            {
                shieldRemainingTime -= Time.deltaTime;
                EnsureShieldBubbleVisual();
                if (shieldBubbleRenderer != null)
                {
                    if (!shieldBubbleRenderer.gameObject.activeSelf)
                    {
                        shieldBubbleRenderer.gameObject.SetActive(true);
                    }
                    float pulse = 1.42f + Mathf.Sin(Time.time * 6.5f) * 0.06f;
                    shieldBubbleRenderer.transform.localScale = new Vector3(pulse, pulse, 1f);
                    float alpha = (shieldRemainingTime < 2.0f)
                        ? Mathf.Lerp(0.25f, 0.85f, Mathf.PingPong(Time.time * 10f, 1f))
                        : 0.72f;
                    shieldBubbleRenderer.color = new Color(0.28f, 0.96f, 1.0f, alpha);
                }
                if (shieldRemainingTime <= 0f)
                {
                    if (shieldBubbleRenderer != null)
                    {
                        shieldBubbleRenderer.gameObject.SetActive(false);
                    }
                    if (wasShieldActive)
                    {
                        wasShieldActive = false;
                        AudioManager.Instance?.PlayPowerupEnd();
                    }
                }
            }
            else if (shieldBubbleRenderer != null && shieldBubbleRenderer.gameObject.activeSelf)
            {
                shieldBubbleRenderer.gameObject.SetActive(false);
            }
        }

        private void AttractNearbyFish(float radius)
        {
            var treats = FishTreat.ActiveFishTreats;
            Vector3 playerPos = transform.position;
            float radiusSq = radius * radius;

            for (int i = treats.Count - 1; i >= 0; i--)
            {
                FishTreat treat = treats[i];
                if (treat == null) continue;

                float distSq = (playerPos - treat.transform.position).sqrMagnitude;
                if (distSq <= radiusSq)
                {
                    treat.StartAttraction();
                }
            }
        }

        private void FixedUpdate()
        {
            if (isDying) return;

            // 1. Ground detection
            bool wasGroundedBefore = isGrounded;
            Collider2D groundCollider = null;
            if (!allowInfiniteJumps)
            {
                // When leaping rapidly upwards through one-way platforms, player cannot be grounded
                if (rb.linearVelocity.y > 0.15f)
                {
                    isGrounded = false;
                }
                else
                {
                    float castDistance = 0.05f;
                    int hitCount = circleCollider.Cast(Vector2.down, contactFilter, castResults, castDistance);

                    isGrounded = false;
                    for (int i = 0; i < hitCount; i++)
                    {
                        if (castResults[i].collider != null && castResults[i].collider.gameObject != gameObject)
                        {
                            isGrounded = true;
                            groundCollider = castResults[i].collider;
                            // Only notify fragile platform if landing on top (not rising or hitting from below)
                            if (rb.linearVelocity.y <= 0.15f && transform.position.y > groundCollider.bounds.center.y)
                            {
                                groundCollider.GetComponent<FragilePlatform>()?.NotifyPlayerContact(false);
                            }
                            break;
                        }
                    }
                }
            }
            else
            {
                isGrounded = true;
            }

            if (isGrounded)
            {
                lastGroundedTime = Time.time;
            }

            if (!wasGroundedBefore && isGrounded)
            {
                OnLanded(groundCollider);
            }
            lastVerticalVelocity = rb.linearVelocity.y;

            // Falling well below the last combo platform breaks the streak (paused during Fever)
            if (!IsFeverActive && comboCount > 0 && transform.position.y < lastComboLandY - comboBreakFallDistance)
            {
                BreakCombo();
            }

            // 2. Wall detection (left and right cast)
            float wallCastDistance = 0.06f;
            isTouchingLeftWall = false;
            isTouchingRightWall = false;

            // Check left wall
            int leftHits = circleCollider.Cast(Vector2.left, contactFilter, castResults, wallCastDistance);
            for (int i = 0; i < leftHits; i++)
            {
                if (castResults[i].collider != null && castResults[i].collider.gameObject != gameObject)
                {
                    isTouchingLeftWall = true;
                    break;
                }
            }

            // Check right wall
            int rightHits = circleCollider.Cast(Vector2.right, contactFilter, castResults, wallCastDistance);
            for (int i = 0; i < rightHits; i++)
            {
                if (castResults[i].collider != null && castResults[i].collider.gameObject != gameObject)
                {
                    isTouchingRightWall = true;
                    break;
                }
            }

            isTouchingWall = isTouchingLeftWall || isTouchingRightWall;

            if (isTouchingWall && !isGrounded)
            {
                lastWallContactTime = Time.time;
                lastWallSideKickDir = isTouchingLeftWall ? 1f : -1f;
            }

            // 3. Apply vertical movement (climbing vs wall slide vs gravity)
            float targetVerticalVelocity = rb.linearVelocity.y;
            isWallSliding = false;

            if (isClimbing)
            {
                // Override gravity with upward climbing speed (boosted during Fever)
                float effectiveClimbSpeed = IsFeverActive ? climbSpeed * feverClimbSpeedMultiplier : climbSpeed;
                targetVerticalVelocity = effectiveClimbSpeed;
                NotifySideClimbingFragilePlatform();
            }
            else if (isTouchingWall && !isGrounded && rb.linearVelocity.y < 0f)
            {
                // Wall slide: clamp downward fall speed (softer in Deep Space low gravity)
                isWallSliding = true;
                float effectiveWallSlideSpeed = IsLowGravityActive
                    ? wallSlideSpeed * LOW_GRAVITY_WALL_SLIDE_MULT
                    : wallSlideSpeed;
                targetVerticalVelocity = Mathf.Max(rb.linearVelocity.y, effectiveWallSlideSpeed);
                NotifySideClimbingFragilePlatform();
            }

            ApplyBiomePhysicsStep(Time.fixedDeltaTime, IsLowGravityActive, IsInUpdraft, ref targetVerticalVelocity);

            if (IsInUpdraft && !isGrounded && !isClimbing)
            {
                updraftDustTimer += Time.fixedDeltaTime;
                if (updraftDustTimer >= 0.20f)
                {
                    updraftDustTimer = 0f;
                    FXManager.Instance?.EmitJumpDust(transform.position + Vector3.down * 0.22f, Vector2.up);
                }
            }
            else
            {
                updraftDustTimer = 0f;
            }

            // Emit subtle wall-friction dust wisps while climbing or sliding
            if (isWallSliding || isClimbing)
            {
                wallDustTimer += Time.fixedDeltaTime;
                if (wallDustTimer >= 0.14f)
                {
                    wallDustTimer = 0f;
                    float sideSign = isTouchingLeftWall ? -1f : 1f;
                    Vector3 dustPos = transform.position + new Vector3(sideSign * 0.26f, -0.05f, 0f);
                    Vector2 dustNorm = new Vector2(-sideSign, isClimbing ? -0.6f : 0.6f);
                    FXManager.Instance?.EmitWallSlideDust(dustPos, dustNorm);
                }
            }
            else
            {
                wallDustTimer = 0f;
            }

            // 4. Horizontal velocity: steering input (boosted during Fever), blended with wall-kick momentum right after a kick
            float effectiveMoveSpeed = IsFeverActive ? moveSpeed * feverMoveSpeedMultiplier : moveSpeed;
            float targetHorizontalVelocity = horizontalInput * effectiveMoveSpeed;
            if (kickLockRemaining > 0f)
            {
                float kickWeight = Mathf.Clamp01(kickLockRemaining / Mathf.Max(0.01f, wallKickLockDuration));
                targetHorizontalVelocity = Mathf.Lerp(targetHorizontalVelocity, kickVelocityX, kickWeight);
                kickLockRemaining -= Time.fixedDeltaTime;
            }

            // 5. Apply final velocities
            rb.linearVelocity = new Vector2(targetHorizontalVelocity, targetVerticalVelocity);
        }

        private void NotifySideClimbingFragilePlatform()
        {
            if (!isTouchingWall) return;

            Vector2 castDir = isTouchingLeftWall ? Vector2.left : Vector2.right;
            int hits = circleCollider.Cast(castDir, contactFilter, castResults, 0.08f);
            for (int i = 0; i < hits; i++)
            {
                Collider2D col = castResults[i].collider;
                if (col != null && col.gameObject != gameObject)
                {
                    FragilePlatform fp = col.GetComponent<FragilePlatform>();
                    if (fp != null)
                    {
                        // Ensure cat center is alongside the platform, NOT beneath its bottom edge!
                        if (transform.position.y >= col.bounds.min.y + 0.05f)
                        {
                            fp.NotifyPlayerContact(true);
                        }
                    }
                }
            }
        }

        public void Jump()
        {
            bool inCoyote = IsInCoyoteWindow();
            if (isGrounded || inCoyote || isTouchingWall || isClimbing || allowInfiniteJumps)
            {
                if (isTouchingWall)
                {
                    float wallKickDir = isTouchingLeftWall ? 1f : -1f;
                    ExecuteWallKick(wallKickDir);
                    return;
                }

                bool physicallyGrounded = false;
                if (!allowInfiniteJumps)
                {
                    physicallyGrounded = isGrounded || inCoyote;
                }
                else
                {
                    // Check if we are physically grounded using the cast
                    float castDistance = 0.05f;
                    int hitCount = circleCollider.Cast(Vector2.down, contactFilter, castResults, castDistance);
                    for (int i = 0; i < hitCount; i++)
                    {
                        if (castResults[i].collider != null && castResults[i].collider.gameObject != gameObject)
                        {
                            physicallyGrounded = true;
                            break;
                        }
                    }
                }

                // Consume forgiveness windows
                lastGroundedTime = -999f;
                bufferedJumpTime = -999f;

                if (physicallyGrounded && !isClimbing)
                {
                    if (landingTransitionCoroutine != null)
                    {
                        StopCoroutine(landingTransitionCoroutine);
                        landingTransitionCoroutine = null;
                    }
                    if (jumpTransitionCoroutine != null)
                    {
                        StopCoroutine(jumpTransitionCoroutine);
                    }
                    if (attackCoroutine != null)
                    {
                        StopCoroutine(attackCoroutine);
                        attackCoroutine = null;
                    }

                    // Physics impulse is applied on the input frame; the coroutine only plays cosmetic frames.
                    ApplyGroundJumpImpulse();
                    jumpTransitionCoroutine = StartCoroutine(AnimateJumpTransition());
                }
                else
                {
                    float effectiveJumpForce = IsFeverActive ? jumpForce * feverJumpForceMultiplier : jumpForce;
                    rb.linearVelocity = new Vector2(rb.linearVelocity.x, effectiveJumpForce);
                    ApplySquashAndStretch(0.82f, 1.22f);
                    FXManager.Instance?.EmitJumpDust(transform.position + Vector3.down * 0.25f, Vector2.down);
                    AudioManager.Instance?.PlayJump();
                }
            }
        }

        private void ApplyGroundJumpImpulse()
        {
            isGrounded = false;
            float effectiveJumpForce = IsFeverActive ? jumpForce * feverJumpForceMultiplier : jumpForce;
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, effectiveJumpForce);
            ApplySquashAndStretch(0.8f, 1.25f);
            FXManager.Instance?.EmitJumpDust(transform.position + Vector3.down * 0.28f, Vector2.down);
            AudioManager.Instance?.PlayJump();
        }

        private void OnLanded(Collider2D groundCollider)
        {
            if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameState.Playing)
            {
                if (spriteRenderer != null)
                {
                    spriteRenderer.transform.localScale = baseVisualScale;
                }
                return;
            }

            float impactSpeed = Mathf.Abs(lastVerticalVelocity);
            float squashX = Mathf.Clamp(1.0f + impactSpeed * 0.035f, 1.15f, 1.35f);
            float squashY = Mathf.Clamp(1.0f - impactSpeed * 0.035f, 0.65f, 0.85f);
            ApplySquashAndStretch(squashX, squashY);

            FXManager.Instance?.EmitJumpDust(transform.position + Vector3.down * 0.25f, Vector2.up);
            if (impactSpeed > 1.2f)
            {
                AudioManager.Instance?.PlayLand(impactSpeed);
            }

            UpdateComboOnLanding(groundCollider);
        }

        /// <summary>
        /// Combo = consecutive landings on NEW, HIGHER platforms. Re-landing on the same platform does nothing;
        /// touching the starting floor, falling far, or getting hit resets it. Milestones pay fish.
        /// </summary>
        private void UpdateComboOnLanding(Collider2D groundCollider)
        {
            float landY = transform.position.y;
            bool onPlatform = groundCollider != null && PlatformManager.Instance != null &&
                              PlatformManager.Instance.IsPlatform(groundCollider.gameObject);

            if (!onPlatform)
            {
                if (!IsFeverActive)
                {
                    BreakCombo();
                }
                lastComboLandY = landY;
                return;
            }

            if (landY > lastComboLandY + comboMinHeightGain)
            {
                comboCount++;
                lastComboLandY = landY;
                OnComboChanged?.Invoke(comboCount);
                GameManager.Instance?.ReportCombo(comboCount);

                RewardComboMilestone(comboCount);

                bool isMilestone = (comboCount == 3 || comboCount == 5 || comboCount == 8 || comboCount == 12 || (comboCount > 12 && (comboCount - 12) % 4 == 0));
                if (comboCount >= 2 && !isMilestone)
                {
                    AudioManager.Instance?.PlayComboStep(comboCount);
                }
            }
            else if (!IsFeverActive && landY < lastComboLandY - comboBreakFallDistance)
            {
                BreakCombo();
                lastComboLandY = landY;
            }
        }

        private void RewardComboMilestone(int combo)
        {
            int bonusFish = 0;
            string label = null;
            Color color = Color.white;

            if (combo == 3) { bonusFish = 1; label = Loc.Get("toast_combo_3"); color = new Color(0.4f, 0.95f, 0.5f, 1f); }
            else if (combo == 5) { bonusFish = 2; label = Loc.Get("toast_combo_5"); color = new Color(0.3f, 0.85f, 1f, 1f); }
            else if (combo == 8) { bonusFish = 3; label = Loc.Get("toast_combo_fire"); color = new Color(1f, 0.5f, 0.2f, 1f); }
            else if (combo == 12) { bonusFish = 5; label = Loc.Get("toast_combo_unstoppable"); color = new Color(1f, 0.3f, 0.85f, 1f); }
            else if (combo > 12 && (combo - 12) % 4 == 0) { bonusFish = 5; label = Loc.Format("toast_combo_unstoppable_n", combo); color = new Color(1f, 0.3f, 0.85f, 1f); }

            if (bonusFish <= 0) return;

            GameManager.Instance?.AddCoins(bonusFish);
            UIManager.Instance?.ShowToast(Loc.Format("toast_combo_bonus_fish", label, bonusFish), color);
            AudioManager.Instance?.PlayStreak();
            FXManager.Instance?.EmitCoinSparkle(transform.position + Vector3.up * 0.4f);
            Haptics.Light();
        }

        private void BreakCombo()
        {
            if (comboCount == 0) return;
            comboCount = 0;
            OnComboChanged?.Invoke(0);
        }

        private void ApplySquashAndStretch(float multX, float multY)
        {
            if (spriteRenderer != null)
            {
                spriteRenderer.transform.localScale = new Vector3(baseVisualScale.x * multX, baseVisualScale.y * multY, 1f);
            }
        }

        private void MeleeAttack()
        {
            if (gameObject.activeInHierarchy)
            {
                if (attackCoroutine != null)
                {
                    StopCoroutine(attackCoroutine);
                }
                attackCoroutine = StartCoroutine(AnimateAttack());
            }

            // Determine attack center based on facing direction
            float dirX = (facingDirectionX != 0f) ? facingDirectionX : 1f;
            Vector2 attackCenter = (Vector2)transform.position + new Vector2(dirX * attackOffset, 0f);

            AudioManager.Instance?.PlayClawSwipe();
            FXManager.Instance?.SpawnClawSlash((Vector3)attackCenter, dirX);

            // Non-allocating spatial query on the "Enemy" layer
            int hitCount = Physics2D.OverlapCircle(attackCenter, attackRadius, enemyContactFilter, attackHitBuffer);
            bool hitAny = false;

            for (int i = 0; i < hitCount; i++)
            {
                Collider2D hit = attackHitBuffer[i];
                if (hit == null) continue;
                Enemy enemyComponent = hit.GetComponent<Enemy>();
                if (enemyComponent != null)
                {
                    enemyComponent.TakeDamage();
                    hitAny = true;
                }
                attackHitBuffer[i] = null;
            }

            if (hitAny && gameObject.activeInHierarchy && !isDying)
            {
                if (meleeHitStopCoroutine != null) StopCoroutine(meleeHitStopCoroutine);
                meleeHitStopCoroutine = StartCoroutine(MeleeHitStopRoutine());
            }
        }

        private System.Collections.IEnumerator MeleeHitStopRoutine()
        {
            Time.timeScale = 0.25f;
            yield return new WaitForSecondsRealtime(0.03f);
            if (GameManager.Instance == null || GameManager.Instance.CurrentState == GameState.Playing)
            {
                Time.timeScale = 1f;
            }
            meleeHitStopCoroutine = null;
        }

        private void OnCollisionEnter2D(Collision2D collision)
        {
            HandlePotentialHazardHit(collision.gameObject);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            HandlePotentialHazardHit(other.gameObject);
        }

        private void HandlePotentialHazardHit(GameObject hazardGo)
        {
            if (isDying || hazardGo == null) return;

            if (hazardGo.layer == enemyLayer)
            {
                if (IsFeverActive)
                {
                    HandleFeverHazardContact(hazardGo);
                    return;
                }
                if (isInvulnerable) return;
                if (TryConsumeShieldOnHit(hazardGo)) return;
                OnHazardHit();
            }
        }

        private void HandleFeverHazardContact(GameObject hazardGo)
        {
            if (hazardGo == null) return;

            Enemy enemy = hazardGo.GetComponent<Enemy>();
            if (enemy != null)
            {
                enemy.TakeDamage();
                FXManager.Instance?.SpawnFloatingText(hazardGo.transform.position + Vector3.up * 0.52f, Loc.Get("floating_fever_smash"), new Color(1f, 0.88f, 0.22f, 1f), 1.35f);
                FXManager.Instance?.SpawnRingPulse(hazardGo.transform.position, new Color(1f, 0.85f, 0.2f, 0.95f), 0.30f, 1.55f, 0.22f);
                CameraFollowTarget.Instance?.AddTrauma(0.22f);
            }
            else if (Time.time - lastFeverSpikeBounceTime >= 0.15f)
            {
                lastFeverSpikeBounceTime = Time.time;
                float pushDirX = (transform.position.x < 0f) ? 1f : -1f;
                isClimbing = false;
                isWallSliding = false;
                if (rb != null)
                {
                    rb.linearVelocity = new Vector2(pushDirX * 4.2f, Mathf.Max(rb.linearVelocity.y, 7.2f));
                }
                kickVelocityX = pushDirX * 4.2f;
                kickLockRemaining = 0.14f;
                FXManager.Instance?.SpawnRingPulse(transform.position, new Color(1f, 0.88f, 0.25f, 0.92f), 0.25f, 1.35f, 0.20f);
                FXManager.Instance?.SpawnFloatingText(transform.position + Vector3.up * 0.45f, Loc.Get("floating_clang"), new Color(1f, 0.92f, 0.45f, 1f), 1.20f);
                AudioManager.Instance?.PlayShieldBreak();
                Haptics.Light();
            }
        }

        private bool TryConsumeShieldOnHit(GameObject hazardGo)
        {
            if (shieldRemainingTime <= 0f) return false;

            shieldRemainingTime = 0f;
            wasShieldActive = false;
            if (shieldBubbleRenderer != null)
            {
                shieldBubbleRenderer.gameObject.SetActive(false);
            }

            // If we hit a mouse enemy, defeat it with the shield burst
            if (hazardGo != null)
            {
                Enemy enemy = hazardGo.GetComponent<Enemy>();
                if (enemy != null)
                {
                    enemy.TakeDamage();
                }
            }

            // Safe upward/inward bounce away from the hazard
            isClimbing = false;
            isWallSliding = false;
            float pushDirX = (transform.position.x < 0f) ? 1f : -1f;
            if (rb != null)
            {
                rb.linearVelocity = new Vector2(pushDirX * 3.8f, 6.2f);
            }

            FXManager.Instance?.EmitShieldBreak(transform.position);
            FXManager.Instance?.EmitJumpDust(transform.position, Vector2.up);
            FXManager.Instance?.SpawnFloatingText(transform.position + Vector3.up * 0.5f, Loc.Get("floating_saved"), new Color(0.25f, 0.95f, 1f), 1.35f);
            CameraFollowTarget.Instance?.AddTrauma(0.32f);
            AudioManager.Instance?.PlayShieldBreak();
            Haptics.Medium();
            UIManager.Instance?.ShowToast(Loc.Get("toast_shield_blocked"), new Color(0.30f, 0.96f, 1.0f, 1f));
            TriggerInvulnerability(1.1f);
            return true;
        }

        private void OnHazardHit()
        {
            if (isDying) return;
            if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameState.Playing) return;

            CameraFollowTarget.Instance?.AddTrauma(0.6f);
            BreakCombo();
            AudioManager.Instance?.PlayCatDeath();
            Haptics.Heavy();
            if (GameManager.Instance != null)
            {
                GameManager.Instance.HandlePlayerDefeat(true);
            }
        }

        public void PlayDeathTumbleAnimation(float duration = 0.42f)
        {
            if (isDying) return;
            isDying = true;

            if (landingTransitionCoroutine != null) { StopCoroutine(landingTransitionCoroutine); landingTransitionCoroutine = null; }
            if (jumpTransitionCoroutine != null) { StopCoroutine(jumpTransitionCoroutine); jumpTransitionCoroutine = null; }
            if (transitionCoroutine != null) { StopCoroutine(transitionCoroutine); transitionCoroutine = null; }
            if (attackCoroutine != null) { StopCoroutine(attackCoroutine); attackCoroutine = null; }
            if (invulnerabilityCoroutine != null) { StopCoroutine(invulnerabilityCoroutine); invulnerabilityCoroutine = null; }
            if (meleeHitStopCoroutine != null) { StopCoroutine(meleeHitStopCoroutine); meleeHitStopCoroutine = null; }
            isInvulnerable = false;
            ResetFeverState();
            updraftDustTimer = 0f;
            if (rb != null)
            {
                rb.gravityScale = DEFAULT_GRAVITY_SCALE;
            }

            if (magnetAuraRenderer != null) magnetAuraRenderer.gameObject.SetActive(false);

            if (rb != null)
            {
                if (rb.bodyType != RigidbodyType2D.Static) rb.linearVelocity = Vector2.zero;
                rb.bodyType = RigidbodyType2D.Kinematic;
                rb.simulated = false;
            }

            FXManager.Instance?.EmitDeathBurst(transform.position);

            if (gameObject.activeInHierarchy)
            {
                if (deathTumbleCoroutine != null) StopCoroutine(deathTumbleCoroutine);
                deathTumbleCoroutine = StartCoroutine(DeathTumbleRoutine(duration));
            }
        }

        private System.Collections.IEnumerator DeathTumbleRoutine(float duration)
        {
            float elapsed = 0f;
            float dir = (facingDirectionX != 0f) ? facingDirectionX : 1f;
            duration = Mathf.Max(0.15f, duration);

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);

                if (spriteRenderer != null)
                {
                    float hopY = Mathf.Sin(t * Mathf.PI) * 0.55f - t * t * 0.45f;
                    float pushX = -dir * t * 0.35f;
                    spriteRenderer.transform.localPosition = new Vector3(pushX, hopY, 0f);
                    spriteRenderer.transform.localRotation = Quaternion.Euler(0f, 0f, -dir * t * 420f);
                    spriteRenderer.transform.localScale = baseVisualScale * Mathf.Lerp(1.12f, 0.90f, t);

                    if (t < 0.22f)
                    {
                        bool flashRed = ((int)(elapsed * 45f) % 2) == 0;
                        spriteRenderer.color = flashRed ? new Color(1f, 0.32f, 0.32f, 1f) : Color.white;
                    }
                    else
                    {
                        spriteRenderer.color = Color.white;
                    }
                }
                yield return null;
            }

            deathTumbleCoroutine = null;
        }

        public void ResetDeathVisualState(bool makeStatic = false)
        {
            if (deathTumbleCoroutine != null)
            {
                StopCoroutine(deathTumbleCoroutine);
                deathTumbleCoroutine = null;
            }
            isDying = false;

            if (rb == null) rb = GetComponent<Rigidbody2D>();
            if (rb != null)
            {
                rb.simulated = true;
                if (rb.bodyType != RigidbodyType2D.Static)
                {
                    rb.linearVelocity = Vector2.zero;
                }
                rb.bodyType = makeStatic ? RigidbodyType2D.Static : RigidbodyType2D.Dynamic;
            }

            if (spriteRenderer != null)
            {
                spriteRenderer.transform.localPosition = Vector3.zero;
                spriteRenderer.transform.localRotation = Quaternion.identity;
                spriteRenderer.transform.localScale = baseVisualScale;
                spriteRenderer.color = Color.white;
            }
        }

        public void RespawnAt(Vector3 respawnPos)
        {
            ResetDeathVisualState(makeStatic: false);
            BreakCombo();
            lastComboLandY = float.NegativeInfinity;
            kickLockRemaining = 0f;
            bufferedJumpTime = -999f;
            lastWallContactTime = -999f;
            lastGroundedTime = -999f;

            if (landingTransitionCoroutine != null)
            {
                StopCoroutine(landingTransitionCoroutine);
                landingTransitionCoroutine = null;
            }
            if (jumpTransitionCoroutine != null)
            {
                StopCoroutine(jumpTransitionCoroutine);
                jumpTransitionCoroutine = null;
            }
            if (transitionCoroutine != null)
            {
                StopCoroutine(transitionCoroutine);
                transitionCoroutine = null;
            }
            if (attackCoroutine != null)
            {
                StopCoroutine(attackCoroutine);
                attackCoroutine = null;
            }

            transform.position = respawnPos;
            ResetFeverState();
            if (rb == null) rb = GetComponent<Rigidbody2D>();
            if (rb != null)
            {
                rb.bodyType = RigidbodyType2D.Dynamic;
                rb.linearVelocity = Vector2.zero;
            }
            enabled = true;
            isClimbing = false;
            isWallSliding = false;
            isGrounded = true;
            wasGrounded = true;
            currentVisualState = CatState.Idle;

            if (spriteRenderer != null)
            {
                spriteRenderer.transform.localScale = baseVisualScale;
                ApplySpriteState(CatState.Idle);
                UpdateHatTransform();
            }

            // Ensure cat is fully opaque and cancel any lingering transparency
            if (invulnerabilityCoroutine != null)
            {
                StopCoroutine(invulnerabilityCoroutine);
                invulnerabilityCoroutine = null;
            }
            if (spriteRenderer != null)
            {
                Color c = spriteRenderer.color;
                spriteRenderer.color = new Color(c.r, c.g, c.b, 1.0f);
            }

            TriggerInvulnerability(2.5f);
        }

        public void TriggerInvulnerability(float duration = 2.5f)
        {
            if (invulnerabilityCoroutine != null)
            {
                StopCoroutine(invulnerabilityCoroutine);
                invulnerabilityCoroutine = null;
            }

            // Immediately reset to fully opaque before starting a new routine
            if (spriteRenderer != null)
            {
                Color c = spriteRenderer.color;
                spriteRenderer.color = new Color(c.r, c.g, c.b, 1.0f);
            }

            if (gameObject.activeInHierarchy)
            {
                invulnerabilityCoroutine = StartCoroutine(InvulnerabilityRoutine(duration));
            }
        }

        private System.Collections.IEnumerator InvulnerabilityRoutine(float duration)
        {
            isInvulnerable = true;
            float elapsed = 0f;
            Color baseColor = (spriteRenderer != null) ? spriteRenderer.color : Color.white;
            baseColor.a = 1.0f; // Always anchor base alpha strictly to 1.0f so it never latches onto semi-transparency

            while (elapsed < duration)
            {
                if (spriteRenderer != null)
                {
                    spriteRenderer.color = new Color(baseColor.r, baseColor.g, baseColor.b, 0.35f);
                }
                yield return new WaitForSecondsRealtime(0.12f);
                if (spriteRenderer != null)
                {
                    spriteRenderer.color = baseColor;
                }
                yield return new WaitForSecondsRealtime(0.12f);
                elapsed += 0.24f;
            }

            if (spriteRenderer != null)
            {
                spriteRenderer.color = baseColor;
            }
            isInvulnerable = false;
            invulnerabilityCoroutine = null;
        }

        private void LateUpdate()
        {
            if (isDying) return;

            if (spriteRenderer != null)
            {
                bool isPlaying = GameManager.Instance == null || GameManager.Instance.CurrentState == GameState.Playing;

                // 1. Detect landing transition trigger (active gameplay only)
                if (isPlaying && !wasGrounded && isGrounded && !isClimbing && !isWallSliding && jumpTransitionCoroutine == null)
                {
                    if (landingTransitionCoroutine != null)
                    {
                        StopCoroutine(landingTransitionCoroutine);
                    }
                    if (transitionCoroutine != null)
                    {
                        StopCoroutine(transitionCoroutine);
                        transitionCoroutine = null;
                    }
                    if (attackCoroutine != null)
                    {
                        StopCoroutine(attackCoroutine);
                        attackCoroutine = null;
                    }
                    bool landedVertically = (currentVisualState == CatState.VerticalJump);
                    landingTransitionCoroutine = StartCoroutine(AnimateLandingTransition(landedVertically));
                }

                // 2. If climbing or wall sliding, cancel landing/jump/attack transitions immediately
                if (isClimbing || isWallSliding)
                {
                    if (landingTransitionCoroutine != null)
                    {
                        StopCoroutine(landingTransitionCoroutine);
                        landingTransitionCoroutine = null;
                    }
                    if (jumpTransitionCoroutine != null)
                    {
                        StopCoroutine(jumpTransitionCoroutine);
                        jumpTransitionCoroutine = null;
                    }
                    if (attackCoroutine != null)
                    {
                        StopCoroutine(attackCoroutine);
                        attackCoroutine = null;
                    }
                }

                // 3. If jump transition is running, let it control the sprite
                if (jumpTransitionCoroutine != null)
                {
                    UpdateHatTransform();
                    wasGrounded = isGrounded;
                    return;
                }

                // 4. If landing transition is running, let it control the sprite (and handle horizontal flip)
                if (landingTransitionCoroutine != null)
                {
                    spriteRenderer.flipX = facingDirectionX > 0f;
                    UpdateHatTransform();
                    wasGrounded = isGrounded;
                    return;
                }

                // 5. If attack animation is running, let it control the sprite (and handle horizontal flip)
                if (attackCoroutine != null)
                {
                    spriteRenderer.flipX = facingDirectionX > 0f;
                    UpdateHatTransform();
                    wasGrounded = isGrounded;
                    return;
                }

                // Determine target visual state (force full Idle stand outside active gameplay)
                CatState targetState = CatState.Idle;

                if (!isPlaying)
                {
                    targetState = CatState.Idle;
                }
                else if (isClimbing || isWallSliding)
                {
                    if (isTouchingLeftWall) targetState = CatState.ClimbingLeft;
                    else if (isTouchingRightWall) targetState = CatState.ClimbingRight;
                }
                else if (!isGrounded)
                {
                    if (horizontalInput < -0.1f) targetState = CatState.JumpingLeft;
                    else if (horizontalInput > 0.1f) targetState = CatState.JumpingRight;
                    else targetState = CatState.VerticalJump;
                }
                else
                {
                    if (Mathf.Approximately(horizontalInput, 0f)) targetState = CatState.Idle;
                    else targetState = (facingDirectionX < 0f) ? CatState.GoingLeft : CatState.GoingRight;
                }

                if (targetState != currentVisualState)
                {
                    TriggerStateTransition(currentVisualState, targetState);
                    currentVisualState = targetState;
                }

                // Update looping animation frame index over time
                if (IsLoopingState(currentVisualState))
                {
                    float currentFrameDuration = isWallSliding ? (frameDuration * 2.5f) : frameDuration;
                    animationTimer += Time.deltaTime;
                    if (animationTimer >= currentFrameDuration)
                    {
                        animationTimer -= currentFrameDuration;
                        
                        // For walking states, loop through 4 steps (Frame 1 -> 2 -> 3 -> 2)
                        if (currentVisualState == CatState.GoingLeft || currentVisualState == CatState.GoingRight)
                        {
                            animationFrameIndex = (animationFrameIndex + 1) % 4;
                        }
                        else // For climbing states, loop through 4 steps (Frame 1 -> 2 -> 3 -> 4)
                        {
                            animationFrameIndex = (animationFrameIndex + 1) % 4;
                        }
                    }
                }
                else
                {
                    animationTimer = 0f;
                    animationFrameIndex = 0;
                }

                // If not animating transition, apply base sprite and flip state directly
                if (transitionCoroutine == null)
                {
                    ApplySpriteState(currentVisualState);
                }

                UpdateHatTransform();
            }

            wasGrounded = isGrounded;
        }

        private bool ShouldAnimateTransition(CatState from, CatState to)
        {
            // Grounded turn/idle transitions
            bool isFromGroundedState = from == CatState.Idle || from == CatState.GoingLeft || from == CatState.GoingRight;
            bool isToGroundedState = to == CatState.Idle || to == CatState.GoingLeft || to == CatState.GoingRight;
            if (isFromGroundedState && isToGroundedState) return true;

            // Walk-to-jump transitions (GoingLeft -> JumpingLeft, GoingRight -> JumpingRight)
            if (from == CatState.GoingLeft && to == CatState.JumpingLeft) return true;
            if (from == CatState.GoingRight && to == CatState.JumpingRight) return true;

            return false;
        }

        private void TriggerStateTransition(CatState fromState, CatState toState)
        {
            if (gameObject.activeInHierarchy && ShouldAnimateTransition(fromState, toState))
            {
                if (transitionCoroutine != null)
                {
                    StopCoroutine(transitionCoroutine);
                }
                transitionCoroutine = StartCoroutine(AnimateTransition(fromState, toState));
            }
            else
            {
                if (transitionCoroutine != null)
                {
                    StopCoroutine(transitionCoroutine);
                    transitionCoroutine = null;
                }
                ApplySpriteState(toState);
            }
        }

        private System.Collections.IEnumerator AnimateTransition(CatState fromState, CatState toState)
        {
            if ((fromState == CatState.GoingLeft && toState == CatState.JumpingLeft) ||
                (fromState == CatState.GoingRight && toState == CatState.JumpingRight))
            {
                // 1. Crouch frame (Squat)
                ApplyCrouchSpriteState(toState);
                yield return walkToJumpDelay;

                // 2. Takeoff frame (Launch)
                ApplyTakeoffSpriteState(toState);
                yield return walkToJumpDelay;
            }
            else
            {
                // Ground turn transition
                ApplyTransitionSpriteState(fromState, toState);
                yield return transitionDelay;
            }

            // Swap to final destination sprite
            ApplySpriteState(toState);
            transitionCoroutine = null;
        }

        private System.Collections.IEnumerator AnimateJumpTransition()
        {
            currentVisualState = CatState.JumpingTransition;

            // Capture initial jump input at the moment of jump trigger
            float jumpDirectionX = horizontalInput;
            bool isVertical = Mathf.Approximately(jumpDirectionX, 0f);
            bool isRight = isVertical ? (facingDirectionX > 0f) : (jumpDirectionX > 0f);

            // Frame 1: Immediate Takeoff (physics impulse was already applied in Jump())
            if (isVertical)
            {
                if (launchSprite != null) spriteRenderer.sprite = launchSprite;
            }
            else
            {
                if (takeoffSprite != null) spriteRenderer.sprite = takeoffSprite;
            }
            spriteRenderer.flipX = isRight;
            yield return Wait005;

            // Frame 2: Rise 1
            if (isVertical)
            {
                if (rise1Sprite != null) spriteRenderer.sprite = rise1Sprite;
            }
            else
            {
                if (jumpSprite != null) spriteRenderer.sprite = jumpSprite;
            }
            spriteRenderer.flipX = isRight;
            yield return Wait005;

            // Frame 3: Rise 2
            if (isVertical)
            {
                if (rise2Sprite != null) spriteRenderer.sprite = rise2Sprite;
            }
            else
            {
                if (jumpSprite != null) spriteRenderer.sprite = jumpSprite;
            }
            spriteRenderer.flipX = isRight;
            yield return Wait005;

            jumpTransitionCoroutine = null;
            // Let the standard state machine in LateUpdate take over
            currentVisualState = isVertical ? CatState.VerticalJump : (jumpDirectionX < 0f ? CatState.JumpingLeft : CatState.JumpingRight);
        }

        private System.Collections.IEnumerator AnimateLandingTransition(bool isVertical)
        {
            currentVisualState = CatState.LandingTransition;
            bool isRight = facingDirectionX > 0f;

            // Frame 1: Deep impact cushion
            if (crouchDeepSprite != null)
            {
                spriteRenderer.sprite = crouchDeepSprite;
            }
            else if (crouchSprite != null)
            {
                spriteRenderer.sprite = crouchSprite;
            }
            spriteRenderer.flipX = isRight;
            yield return Wait006;

            // Frame 2: Mid-crouch recovery
            if (crouchSprite != null)
            {
                spriteRenderer.sprite = crouchSprite;
            }
            else if (idleSprite != null)
            {
                spriteRenderer.sprite = idleSprite;
            }
            spriteRenderer.flipX = isRight;
            yield return Wait006;

            landingTransitionCoroutine = null;
            // Let the standard state machine take over in the next frames
            currentVisualState = CatState.Idle;
        }

        private System.Collections.IEnumerator AnimateAttack()
        {
            currentVisualState = CatState.Attacking;

            // Frame 1
            if (attackSprite1 != null) spriteRenderer.sprite = attackSprite1;
            spriteRenderer.flipX = facingDirectionX > 0f;
            yield return Wait005;

            // Frame 2
            if (attackSprite2 != null) spriteRenderer.sprite = attackSprite2;
            spriteRenderer.flipX = facingDirectionX > 0f;
            yield return Wait005;

            // Frame 3
            if (attackSprite3 != null) spriteRenderer.sprite = attackSprite3;
            spriteRenderer.flipX = facingDirectionX > 0f;
            yield return Wait005;

            // Frame 4
            if (attackSprite4 != null) spriteRenderer.sprite = attackSprite4;
            spriteRenderer.flipX = facingDirectionX > 0f;
            yield return Wait005;

            attackCoroutine = null;
        }

        private void ApplyCrouchSpriteState(CatState targetJumpState)
        {
            if (spriteRenderer == null || crouchSprite == null) return;
            spriteRenderer.sprite = crouchSprite;
            spriteRenderer.flipX = (targetJumpState == CatState.JumpingRight);
        }

        private void ApplyTakeoffSpriteState(CatState targetJumpState)
        {
            if (spriteRenderer == null || takeoffSprite == null) return;
            spriteRenderer.sprite = takeoffSprite;
            spriteRenderer.flipX = (targetJumpState == CatState.JumpingRight);
        }

        private void ApplySpriteState(CatState state)
        {
            if (spriteRenderer == null) return;

            switch (state)
            {
                case CatState.Idle:
                    if (idleSprite != null) spriteRenderer.sprite = idleSprite;
                    spriteRenderer.flipX = facingDirectionX > 0f;
                    break;
                case CatState.GoingLeft:
                    spriteRenderer.sprite = GetWalkingSpriteForFrame(animationFrameIndex);
                    spriteRenderer.flipX = false;
                    break;
                case CatState.GoingRight:
                    spriteRenderer.sprite = GetWalkingSpriteForFrame(animationFrameIndex);
                    spriteRenderer.flipX = true;
                    break;
                case CatState.VerticalJump:
                    if (rise2Sprite != null) spriteRenderer.sprite = rise2Sprite;
                    else if (verticalJumpSprite != null) spriteRenderer.sprite = verticalJumpSprite;
                    spriteRenderer.flipX = facingDirectionX > 0f;
                    break;
                case CatState.JumpingLeft:
                    if (jumpSprite != null) spriteRenderer.sprite = jumpSprite;
                    spriteRenderer.flipX = false;
                    break;
                case CatState.JumpingRight:
                    if (jumpSprite != null) spriteRenderer.sprite = jumpSprite;
                    spriteRenderer.flipX = true;
                    break;
                case CatState.ClimbingLeft:
                    spriteRenderer.sprite = GetClimbingSpriteForFrame(animationFrameIndex);
                    spriteRenderer.flipX = false;
                    break;
                case CatState.ClimbingRight:
                    spriteRenderer.sprite = GetClimbingSpriteForFrame(animationFrameIndex);
                    spriteRenderer.flipX = true;
                    break;
            }
        }

        private void ApplyTransitionSpriteState(CatState from, CatState to)
        {
            if (spriteRenderer == null || transitionSprite == null) return;

            spriteRenderer.sprite = transitionSprite;

            // Determine flipX based on direction
            // If the target or source state points left:
            if (to == CatState.GoingLeft || to == CatState.JumpingLeft || to == CatState.ClimbingLeft ||
                from == CatState.GoingLeft || from == CatState.JumpingLeft || from == CatState.ClimbingLeft)
            {
                spriteRenderer.flipX = false;
            }
            // If the target or source state points right:
            else if (to == CatState.GoingRight || to == CatState.JumpingRight || to == CatState.ClimbingRight ||
                     from == CatState.GoingRight || from == CatState.JumpingRight || from == CatState.ClimbingRight)
            {
                spriteRenderer.flipX = true;
            }
        }

        private Sprite GetWalkingSpriteForFrame(int frameIndex)
        {
            switch (frameIndex)
            {
                case 0: return walkingSprite;
                case 1: return (walkingSprite2 != null) ? walkingSprite2 : walkingSprite;
                case 2: return (walkingSprite3 != null) ? walkingSprite3 : walkingSprite;
                case 3: return (walkingSprite4 != null) ? walkingSprite4 : walkingSprite;
                default: return walkingSprite;
            }
        }

        private Sprite GetClimbingSpriteForFrame(int frameIndex)
        {
            switch (frameIndex)
            {
                case 0: return climbSprite;
                case 1: return (climbSprite2 != null) ? climbSprite2 : climbSprite;
                case 2: return (climbSprite3 != null) ? climbSprite3 : climbSprite;
                case 3: return (climbSprite4 != null) ? climbSprite4 : climbSprite;
                default: return climbSprite;
            }
        }

        private bool IsLoopingState(CatState state)
        {
            return state == CatState.GoingLeft || state == CatState.GoingRight ||
                   state == CatState.ClimbingLeft || state == CatState.ClimbingRight;
        }

        private float GetTiltHorizontalInput()
        {
            float tiltValue = 0f;

            if (useTiltControl)
            {
                // 1. GravitySensor has cleaner, filtered acceleration due to gravity
                if (GravitySensor.current != null && GravitySensor.current.enabled)
                {
                    tiltValue = GravitySensor.current.gravity.ReadValue().x;
                }
                // 2. Accelerometer fallback
                else if (Accelerometer.current != null && Accelerometer.current.enabled)
                {
                    tiltValue = Accelerometer.current.acceleration.ReadValue().x;
                }
            }

            if (invertTilt)
            {
                tiltValue = -tiltValue;
            }

            return tiltValue;
        }


        // Draw debug lines in the Scene view to show ground, wall, and attack ranges
        private void OnDrawGizmos()
        {
            if (circleCollider == null) circleCollider = GetComponent<CircleCollider2D>();
            if (circleCollider != null)
            {
                // Draw ground check (Green if grounded, Red if not)
                Gizmos.color = isGrounded ? Color.green : Color.red;
                Vector3 center = transform.position + (Vector3)circleCollider.offset;
                float worldRadius = circleCollider.radius * transform.localScale.x;
                Gizmos.DrawWireSphere(center + Vector3.down * 0.05f, worldRadius);

                // Draw wall check range (Blue if touching wall, Orange if not)
                Gizmos.color = isTouchingWall ? Color.blue : new Color(1f, 0.5f, 0f);
                Gizmos.DrawWireSphere(center + Vector3.left * 0.05f, worldRadius);
                Gizmos.DrawWireSphere(center + Vector3.right * 0.05f, worldRadius);

                // Draw melee attack check range in front of the cat (Yellow)
                Gizmos.color = Color.yellow;
                float dirX = (facingDirectionX != 0f) ? facingDirectionX : 1f;
                Vector3 attackCenter = transform.position + new Vector3(dirX * attackOffset, 0f, 0f);
                Gizmos.DrawWireSphere(attackCenter, attackRadius);
            }
        }
    }
}
