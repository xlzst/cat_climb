using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace MyProject
{
    /// <summary>
    /// Shared wall-lane and passable-gap geometry used by WallManager and PlatformManager
    /// to guarantee that at every height at least one path remains passable and all gaps
    /// (left/right/top/bottom and platform-to-wall) are either flush (0) or wide enough for the cat.
    /// </summary>
    public static class WallLanes
    {
        public const float LeftWallX = -2.6125f;
        public const float RightWallX = 2.6125f;
        public const float TouchEpsilon = 0.02f;

        // Runtime-tunable (pushed from WallManager's serialized fields in Awake)
        public static float LaneWidth = 1.0f;         // Wall climbing lane width
        public static float MinLaneStagger = 1.6f;    // Vertical stagger required between opposite-wall blockers
        public static float MinPassableGap = 1.0f;    // Minimum passable gap (horizontal, vertical, or wall)
        public static float MinOpeningWidth = 1.8f;   // Option B: minimum horizontal opening between opposing blockers
        public static float StepMinBelow = 0.6f;      // Option B: stepping-stone top min distance below blockade bottom
        public static float StepMaxBelow = 2.2f;      // Option B: stepping-stone top max distance below blockade bottom

        public static bool IntrudesLeftLane(Rect r) => r.xMin < LeftWallX + LaneWidth;
        public static bool IntrudesRightLane(Rect r) => r.xMax > RightWallX - LaneWidth;

        /// <summary>
        /// True if two vertical bands are closer than MinLaneStagger (edge-to-edge).
        /// </summary>
        public static bool BandsConflict(float aMin, float aMax, float bMin, float bMax)
        {
            return aMin < bMax + MinLaneStagger && bMin < aMax + MinLaneStagger;
        }

        /// <summary>
        /// True if a gap between a platform and a wall is either flush (touching within TouchEpsilon)
        /// or at least MinPassableGap wide. Rejects penetrating (< -TouchEpsilon) or narrow gaps.
        /// </summary>
        public static bool IsWallGapValid(float gap)
        {
            if (gap < -TouchEpsilon) return false;
            if (gap <= TouchEpsilon) return true; // Completely flush against wall
            return gap >= MinPassableGap;
        }

        /// <summary>
        /// True if two platform rects (already expanded by any vertical movement range)
        /// are separated by at least MinPassableGap in all directions (side-to-side, top-to-bottom, and diagonal).
        /// </summary>
        public static bool ArePlatformRectsSeparatedEnough(Rect r1, Rect r2)
        {
            // Horizontal separation between the two rects (0 if overlapping in X)
            float dx = 0f;
            if (r1.xMin > r2.xMax) dx = r1.xMin - r2.xMax;
            else if (r2.xMin > r1.xMax) dx = r2.xMin - r1.xMax;

            // Vertical separation between the two rects (0 if overlapping in Y)
            float dy = 0f;
            if (r1.yMin > r2.yMax) dy = r1.yMin - r2.yMax;
            else if (r2.yMin > r1.yMax) dy = r2.yMin - r1.yMax;

            // 1. Direct overlap
            if (dx <= 0f && dy <= 0f)
            {
                return false;
            }

            // 2. Vertically overlapping/aligned -> side-to-side gap must be >= MinPassableGap
            if (dy == 0f)
            {
                return dx >= MinPassableGap;
            }

            // 3. Horizontally overlapping/aligned -> top-to-bottom gap must be >= MinPassableGap
            if (dx == 0f)
            {
                return dy >= MinPassableGap;
            }

            // 4. Diagonal corner-to-corner clearance -> Euclidean distance between nearest corners must be >= MinPassableGap
            return (dx * dx + dy * dy) >= (MinPassableGap * MinPassableGap);
        }
    }

    public class WallManager : MonoBehaviour
    {
        [Header("Recycle Settings")]
        [Tooltip("The vertical height of each wall segment. Default is 10 units to match URP Camera orthographic height.")]
        [SerializeField] private float segmentHeight = 10f;
        
        [Tooltip("Distance below the camera Y position at which a wall segment is recycled.")]
        [SerializeField] private float recycleOffset = 15f;

        [Header("Spike Settings")]
        [Tooltip("The triangle sprite to represent spikes. Assigned programmatically by the scene builder.")]
        public Sprite spikeSprite;

        [Header("Wall Lane & Clearance Rules")]
        [Tooltip("Width of each wall's climbing lane in world units.")]
        [SerializeField] private float laneWidth = 1.0f;

        [Tooltip("Minimum vertical stagger (edge-to-edge) required between blockers on opposite walls.")]
        [SerializeField] private float minLaneStagger = 1.6f;

        [Tooltip("Minimum passable gap between platforms or between a platform and a wall (when not flush).")]
        [SerializeField] private float minPassableGap = 1.0f;

        [Tooltip("Minimum central opening width required when opposite walls are blocked with a stepping-stone platform below.")]
        [SerializeField] private float minOpeningWidth = 1.8f;

        [Tooltip("Minimum distance below a dual-wall blockade for a stepping-stone platform's top surface.")]
        [SerializeField] private float stepMinBelow = 0.6f;

        [Tooltip("Maximum distance below a dual-wall blockade for a stepping-stone platform's top surface.")]
        [SerializeField] private float stepMaxBelow = 2.2f;

        private const float SpikeHalfHeight = 0.32f;
        private const float LeftSpikeInnerEdgeX = -2.1125f;
        private const float RightSpikeInnerEdgeX = 2.1125f;

        private List<Transform> leftWallSegments = new List<Transform>();
        private List<Transform> rightWallSegments = new List<Transform>();
        private List<SpriteRenderer> leftWallRenderers = new List<SpriteRenderer>();
        private List<SpriteRenderer> rightWallRenderers = new List<SpriteRenderer>();

        // Associated spikes for each segment index (segment index -> list of spikes)
        private List<List<GameObject>> leftSpikesList = new List<List<GameObject>>();
        private List<List<GameObject>> rightSpikesList = new List<List<GameObject>>();
        private readonly List<SpriteRenderer> cachedSpikeRenderers = new List<SpriteRenderer>();

        private Transform cameraTransform;
        private float spikeSuppressionY = float.NegativeInfinity;
        private bool isHiddenForTitle = false;

        [Header("Outlined Wall Sprites")]
        public Sprite leftWallTileSprite;
        public Sprite rightWallTileSprite;

        public Sprite LeftWallTileSprite
        {
            get
            {
                EnsureWallTileSpritesLoaded();
                return leftWallTileSprite;
            }
        }

        public Sprite RightWallTileSprite
        {
            get
            {
                EnsureWallTileSpritesLoaded();
                return rightWallTileSprite;
            }
        }

        public static WallManager Instance { get; private set; }

        public void SyncWallLanes()
        {
            WallLanes.LaneWidth = Mathf.Max(0.5f, laneWidth);
            WallLanes.MinLaneStagger = Mathf.Max(0.8f, minLaneStagger);
            WallLanes.MinPassableGap = Mathf.Max(0.6f, minPassableGap);
            WallLanes.MinOpeningWidth = Mathf.Max(1.0f, minOpeningWidth);
            WallLanes.StepMinBelow = Mathf.Max(0.2f, stepMinBelow);
            WallLanes.StepMaxBelow = Mathf.Max(WallLanes.StepMinBelow + 0.4f, stepMaxBelow);
        }

        private void OnValidate()
        {
            SyncWallLanes();
        }

        public void SetSpikeSuppressionUntil(float yThreshold)
        {
            spikeSuppressionY = yThreshold;
            DeactivateSpikesBelow(yThreshold);
        }

        private void DeactivateSpikesBelow(float yThreshold)
        {
            DeactivateListBelow(leftSpikesList, yThreshold);
            DeactivateListBelow(rightSpikesList, yThreshold);
        }

        private void DeactivateListBelow(List<List<GameObject>> spikesList, float yThreshold)
        {
            if (spikesList == null) return;
            for (int i = 0; i < spikesList.Count; i++)
            {
                var list = spikesList[i];
                if (list == null) continue;
                for (int j = 0; j < list.Count; j++)
                {
                    GameObject sp = list[j];
                    if (sp != null && sp.activeSelf && sp.transform.position.y < yThreshold)
                    {
                        sp.SetActive(false);
                    }
                }
            }
        }

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
            }
            SyncWallLanes();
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

        public void EnsureInitialized()
        {
            SyncWallLanes();
            if (leftWallSegments.Count == 0)
            {
                if (cameraTransform == null && Camera.main != null)
                {
                    cameraTransform = Camera.main.transform;
                }
                SetupWallPools();
            }
        }

        private void Start()
        {
            EnsureInitialized();
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnGameStateChanged -= HandleGameStateChanged;
                GameManager.Instance.OnGameStateChanged += HandleGameStateChanged;
            }
            SetTitleSpikeVisibility(GameManager.Instance != null && GameManager.Instance.CurrentState == GameState.MainMenu);
        }

        private void HandleGameStateChanged(GameState newState)
        {
            SetTitleSpikeVisibility(newState == GameState.MainMenu);
        }

        public void SetTitleSpikeVisibility(bool hideForTitle)
        {
            isHiddenForTitle = hideForTitle;
            bool visible = !isHiddenForTitle;
            for (int i = 0; i < cachedSpikeRenderers.Count; i++)
            {
                if (cachedSpikeRenderers[i] != null)
                {
                    cachedSpikeRenderers[i].enabled = visible;
                }
            }
        }

        public void EnsureWallTileSpritesLoaded()
        {
            if (leftWallTileSprite == null)
            {
                leftWallTileSprite = LoadWallTileSprite("WallTile_Left") ?? LoadWallTileSprite("pixel_wall_tile");
            }
            if (rightWallTileSprite == null)
            {
                rightWallTileSprite = LoadWallTileSprite("WallTile_Right") ?? leftWallTileSprite;
            }
        }

        private static Sprite LoadWallTileSprite(string baseName)
        {
#if UNITY_EDITOR
            string diskPath = Path.Combine(Application.dataPath, "_MyProject", "Sprites", $"{baseName}.png");
            if (File.Exists(diskPath))
            {
                byte[] bytes = File.ReadAllBytes(diskPath);
                Texture2D tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                if (ImageConversion.LoadImage(tex, bytes))
                {
                    tex.filterMode = FilterMode.Point;
                    tex.wrapMode = TextureWrapMode.Repeat;
                    tex.name = baseName;
                    Sprite runtimeSp = Sprite.Create(
                        tex,
                        new Rect(0f, 0f, tex.width, tex.height),
                        new Vector2(0.5f, 0.5f),
                        160f,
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

        private static void ApplyOutlinedWallSprite(GameObject wallGo, Sprite tileSprite, float height)
        {
            if (wallGo == null || tileSprite == null) return;
            SpriteRenderer sr = wallGo.GetComponent<SpriteRenderer>();
            if (sr != null)
            {
                sr.sprite = tileSprite;
                sr.drawMode = SpriteDrawMode.Tiled;
                sr.tileMode = SpriteTileMode.Continuous;
                sr.size = new Vector2(0.4f, height);
            }
        }

        private void SetupWallPools()
        {
            if (leftWallSegments.Count > 0) return;

            GameObject initialLeft = GameObject.Find("LeftWall");
            GameObject initialRight = GameObject.Find("RightWall");

            if (initialLeft == null || initialRight == null)
            {
                Debug.LogError("Initial LeftWall or RightWall GameObjects not found in the scene. WallManager cannot initialize pools.");
                return;
            }

            EnsureWallTileSpritesLoaded();
            ApplyOutlinedWallSprite(initialLeft, leftWallTileSprite, segmentHeight);
            ApplyOutlinedWallSprite(initialRight, rightWallTileSprite, segmentHeight);

            // Track initial segments
            leftWallSegments.Add(initialLeft.transform);
            rightWallSegments.Add(initialRight.transform);
            leftWallRenderers.Add(initialLeft.GetComponent<SpriteRenderer>());
            rightWallRenderers.Add(initialRight.GetComponent<SpriteRenderer>());

            // Pre-spawn and track initial spikes for Segment 0
            leftSpikesList.Add(CreateSpikesForSegment(true));
            rightSpikesList.Add(CreateSpikesForSegment(false));
            PositionSpikesForSegment(true, 0, initialLeft.transform.position.y);
            PositionSpikesForSegment(false, 0, initialRight.transform.position.y);

            // Clone 2 more segments for Left and Right walls
            for (int i = 1; i <= 2; i++)
            {
                // Create left segment
                GameObject leftClone = Instantiate(initialLeft, transform);
                leftClone.name = $"LeftWall_Segment_{i}";
                float leftY = initialLeft.transform.position.y + (segmentHeight * i);
                leftClone.transform.position = new Vector3(initialLeft.transform.position.x, leftY, 0f);
                leftWallSegments.Add(leftClone.transform);
                leftWallRenderers.Add(leftClone.GetComponent<SpriteRenderer>());

                // Setup spikes for left segment i
                leftSpikesList.Add(CreateSpikesForSegment(true));
                PositionSpikesForSegment(true, i, leftY);

                // Create right segment
                GameObject rightClone = Instantiate(initialRight, transform);
                rightClone.name = $"RightWall_Segment_{i}";
                float rightY = initialRight.transform.position.y + (segmentHeight * i);
                rightClone.transform.position = new Vector3(initialRight.transform.position.x, rightY, 0f);
                rightWallSegments.Add(rightClone.transform);
                rightWallRenderers.Add(rightClone.GetComponent<SpriteRenderer>());

                // Setup spikes for right segment i
                rightSpikesList.Add(CreateSpikesForSegment(false));
                PositionSpikesForSegment(false, i, rightY);
            }

            // Run initial validation to ensure no dual-wall blockages exist
            ValidateSpikePositions();

            Debug.Log("Successfully initialized infinite wall pools and hazards (3 segments, 6 spikes per side).");
        }

        private void Update()
        {
            if (cameraTransform == null) return;

            float recycleThresholdY = cameraTransform.position.y - recycleOffset;

            // Recycle left wall segments & hazards
            bool recycledLeft = RecycleWallListIfBelowThreshold(leftWallSegments, recycleThresholdY, true);

            // Recycle right wall segments & hazards
            bool recycledRight = RecycleWallListIfBelowThreshold(rightWallSegments, recycleThresholdY, false);

            // Only validate newly recycled off-screen spikes above the camera viewport so visible on-screen spikes never pop out
            if (recycledLeft || recycledRight)
            {
                float offscreenTopY = cameraTransform.position.y + 5.5f;
                ValidateSpikePositions(offscreenTopY);
            }

            if (BiomeManager.Instance != null)
            {
                Color wallTint = BiomeManager.Instance.CurrentWallTint;
                for (int i = 0; i < leftWallRenderers.Count; i++)
                {
                    if (leftWallRenderers[i] != null) leftWallRenderers[i].color = wallTint;
                }
                for (int i = 0; i < rightWallRenderers.Count; i++)
                {
                    if (rightWallRenderers[i] != null) rightWallRenderers[i].color = wallTint;
                }
            }

            // Subtle high-contrast metallic sheen on active wall spikes so hazards pop from background walls
            float sheen = 0.5f + 0.5f * Mathf.Sin(Time.time * 5.2f);
            Color spikeColor = Color.Lerp(new Color(0.90f, 0.94f, 1.0f, 1f), Color.white, sheen);
            for (int i = 0; i < cachedSpikeRenderers.Count; i++)
            {
                SpriteRenderer sr = cachedSpikeRenderers[i];
                if (sr != null && sr.gameObject.activeInHierarchy)
                {
                    sr.color = spikeColor;
                }
            }
        }

        private bool RecycleWallListIfBelowThreshold(List<Transform> segments, float thresholdY, bool isLeft)
        {
            bool anyRecycled = false;
            for (int i = 0; i < segments.Count; i++)
            {
                Transform segment = segments[i];
                if (segment.position.y < thresholdY)
                {
                    // Move the segment directly above the highest segment in the list
                    float highestY = GetHighestWallY(segments);
                    float newY = highestY + segmentHeight;
                    segment.position = new Vector3(segment.position.x, newY, segment.position.z);

                    // Re-randomize and position spikes on the recycled segment
                    PositionSpikesForSegment(isLeft, i, newY);
                    anyRecycled = true;
                }
            }
            return anyRecycled;
        }

        private float GetHighestWallY(List<Transform> segments)
        {
            float highestY = float.MinValue;
            for (int i = 0; i < segments.Count; i++)
            {
                if (segments[i].position.y > highestY)
                {
                    highestY = segments[i].position.y;
                }
            }
            return highestY;
        }

        private List<GameObject> CreateSpikesForSegment(bool isLeft)
        {
            List<GameObject> segmentSpikes = new List<GameObject>();
            
            // Pool 4 spike GameObjects per wall segment (DifficultyDirector activates 1..4 based on altitude)
            for (int i = 0; i < 4; i++)
            {
                GameObject spikeGo = new GameObject(isLeft ? "LeftSpike" : "RightSpike");
                spikeGo.transform.SetParent(transform); // Parent is WallManager (scale 1, 1, 1) to avoid non-uniform scale shear
                spikeGo.transform.localScale = new Vector3(0.5f, 0.5f, 1f); // Match Cat size

                // Rotate triangle to point outward from the wall
                // Left points right (-90 deg), Right points left (90 deg)
                spikeGo.transform.localRotation = Quaternion.Euler(0f, 0f, isLeft ? -90f : 90f);

                // Add visual
                SpriteRenderer renderer = spikeGo.AddComponent<SpriteRenderer>();
                if (spikeSprite != null)
                {
                    renderer.sprite = spikeSprite;
                    renderer.color = Color.white; // Render full pixel-art colors of WallSpike.png
                }
                else
                {
                    renderer.color = new Color(0.75f, 0.25f, 0.25f, 1f); // Warning dark red/metallic hazard tint fallback
                }
                renderer.sortingOrder = 5;
                cachedSpikeRenderers.Add(renderer);

                // Add standard solid collider matching the triangle shape (cat will collide physically)
                PolygonCollider2D polygonCollider = spikeGo.AddComponent<PolygonCollider2D>();
                polygonCollider.isTrigger = false;

                // Add to 'Enemy' layer so it registers in general physics filters if needed
                int enemyLayer = LayerMask.NameToLayer("Enemy");
                if (enemyLayer != -1)
                {
                    spikeGo.layer = enemyLayer;
                }

                spikeGo.SetActive(false); // Managed dynamically
                segmentSpikes.Add(spikeGo);
            }

            return segmentSpikes;
        }

        private void PositionSpikesForSegment(bool isLeft, int segmentIndex, float segmentY)
        {
            List<GameObject> spikes = isLeft ? leftSpikesList[segmentIndex] : rightSpikesList[segmentIndex];
            
            // Inner boundaries X coordinates:
            // Left inner boundary = -2.6125. Adding half-width (0.25) -> -2.3625.
            // Right inner boundary = 2.6125. Subtracting half-width (0.25) -> 2.3625.
            float targetX = isLeft ? -2.3625f : 2.3625f;

            int maxSlots = DifficultyDirector.Instance != null
                ? Mathf.Clamp(DifficultyDirector.Instance.GetMaxSpikesPerSegment(segmentY), 1, spikes.Count)
                : 2;
            float activationChance = DifficultyDirector.Instance != null
                ? DifficultyDirector.Instance.GetSpikeActivationChance(segmentY)
                : 0.5f;

            // Usable vertical band inside the 10-unit segment: [segmentY - 4.2, segmentY + 4.2]
            float bandBottom = segmentY - 4.2f;
            float bandTop = segmentY + 4.2f;
            float slotSpan = (bandTop - bandBottom) / maxSlots;

            bool anyActivated = false;
            for (int i = 0; i < spikes.Count; i++)
            {
                if (i < maxSlots)
                {
                    float slotMinY = bandBottom + i * slotSpan + 0.25f;
                    float slotMaxY = bandBottom + (i + 1) * slotSpan - 0.25f;
                    PositionSingleSpike(spikes[i], targetX, slotMinY, slotMaxY, isLeft, activationChance);
                    if (spikes[i].activeSelf)
                    {
                        anyActivated = true;
                    }
                }
                else
                {
                    spikes[i].SetActive(false);
                }
            }

            // Anti-free-climb safeguard: if all slots in this 10m segment rolled inactive and leaving it bare
            // would exceed maxEmptyWallSpan, force at least one slot to attempt spike activation.
            if (!anyActivated && bandTop > spikeSuppressionY && segmentY > 1.0f)
            {
                float maxEmptySpan = DifficultyDirector.Instance != null
                    ? DifficultyDirector.Instance.GetMaxEmptyWallSpan(segmentY)
                    : 7.5f;
                float prevBlockerY = PlatformManager.Instance != null
                    ? PlatformManager.Instance.GetHighestWallBlockerY(isLeft, bandBottom)
                    : Mathf.Max(-3.0f, GetHighestActiveSpikeTopY(isLeft, bandBottom));

                if ((bandTop - prevBlockerY) >= maxEmptySpan)
                {
                    for (int i = 0; i < maxSlots && i < spikes.Count; i++)
                    {
                        float slotMinY = bandBottom + i * slotSpan + 0.25f;
                        float slotMaxY = bandBottom + (i + 1) * slotSpan - 0.25f;
                        PositionSingleSpike(spikes[i], targetX, slotMinY, slotMaxY, isLeft, 1.0f);
                        if (spikes[i].activeSelf)
                        {
                            break;
                        }
                    }
                }
            }
        }

        /// <summary>
        /// Returns the highest top Y (spikeY + SpikeHalfHeight) among active spikes on the specified wall
        /// whose bottom edge is at or below maxY, or float.NegativeInfinity if none exist.
        /// </summary>
        public float GetHighestActiveSpikeTopY(bool leftWall, float maxY = float.PositiveInfinity)
        {
            List<List<GameObject>> spikesList = leftWall ? leftSpikesList : rightSpikesList;
            if (spikesList == null) return float.NegativeInfinity;

            float highest = float.NegativeInfinity;
            for (int seg = 0; seg < spikesList.Count; seg++)
            {
                List<GameObject> segmentSpikes = spikesList[seg];
                if (segmentSpikes == null) continue;
                for (int i = 0; i < segmentSpikes.Count; i++)
                {
                    GameObject sp = segmentSpikes[i];
                    if (sp == null || !sp.activeInHierarchy) continue;

                    float sy = sp.transform.position.y;
                    if ((sy - SpikeHalfHeight) <= maxY)
                    {
                        float topY = sy + SpikeHalfHeight;
                        if (topY > highest)
                        {
                            highest = topY;
                        }
                    }
                }
            }
            return highest;
        }

        /// <summary>
        /// Checks if any active spike is within clearance distance of the specified world coordinates.
        /// Accounts for wall side (left wall spikes if worldX <= 0.5f, right wall spikes if worldX >= -0.5f).
        /// </summary>
        public bool IsSpikeNear(float worldX, float worldY, float verticalClearance = 1.35f)
        {
            if (worldX <= 0.5f)
            {
                if (CheckSpikesInList(leftSpikesList, worldX, worldY, verticalClearance)) return true;
            }
            if (worldX >= -0.5f)
            {
                if (CheckSpikesInList(rightSpikesList, worldX, worldY, verticalClearance)) return true;
            }
            return false;
        }

        private bool CheckSpikesInList(List<List<GameObject>> spikesList, float worldX, float worldY, float clearance)
        {
            for (int seg = 0; seg < spikesList.Count; seg++)
            {
                List<GameObject> segmentSpikes = spikesList[seg];
                for (int i = 0; i < segmentSpikes.Count; i++)
                {
                    GameObject spike = segmentSpikes[i];
                    if (spike != null && spike.activeInHierarchy)
                    {
                        Vector3 spikePos = spike.transform.position;
                        if (Mathf.Abs(worldX - spikePos.x) < 1.4f && Mathf.Abs(worldY - spikePos.y) < clearance)
                        {
                            return true;
                        }
                    }
                }
            }
            return false;
        }

        /// <summary>
        /// Returns true if any active spike on the specified wall lane conflicts vertically (within MinLaneStagger)
        /// with the given [bandMinY, bandMaxY] range. Outputs the spike's inner edge X and lowest Y bound.
        /// </summary>
        public bool IsLaneBlockedBySpike(bool leftLane, float bandMinY, float bandMaxY, GameObject ignore, out float mostInnerEdgeX, out float blockerMinY)
        {
            mostInnerEdgeX = leftLane ? LeftSpikeInnerEdgeX : RightSpikeInnerEdgeX;
            blockerMinY = float.MaxValue;
            bool found = false;

            List<List<GameObject>> spikesList = leftLane ? leftSpikesList : rightSpikesList;
            if (spikesList == null) return false;

            for (int seg = 0; seg < spikesList.Count; seg++)
            {
                List<GameObject> segmentSpikes = spikesList[seg];
                if (segmentSpikes == null) continue;
                for (int i = 0; i < segmentSpikes.Count; i++)
                {
                    GameObject sp = segmentSpikes[i];
                    if (sp == null || sp == ignore || !sp.activeInHierarchy) continue;

                    float sy = sp.transform.position.y;
                    float sMin = sy - SpikeHalfHeight;
                    float sMax = sy + SpikeHalfHeight;

                    if (WallLanes.BandsConflict(bandMinY, bandMaxY, sMin, sMax))
                    {
                        found = true;
                        if (sMin < blockerMinY)
                        {
                            blockerMinY = sMin;
                        }
                    }
                }
            }

            return found;
        }

        private bool IsConflictWithItemOrPlatform(float candidateY, bool isLeft)
        {
            // 1. Check against active stationary FishTreats (ignore treats currently flying toward magnetized player)
            for (int i = 0; i < FishTreat.ActiveFishTreats.Count; i++)
            {
                FishTreat treat = FishTreat.ActiveFishTreats[i];
                if (treat != null && treat.gameObject.activeInHierarchy && !treat.IsAttracted)
                {
                    Vector3 treatPos = treat.transform.position;
                    bool onSameSide = isLeft ? (treatPos.x < -1.0f) : (treatPos.x > 1.0f);
                    if (onSameSide)
                    {
                        MovingPlatform mp = treat.GetComponentInParent<MovingPlatform>();
                        float moveExpand = (mp != null && mp.IsMoving) ? mp.VerticalTravel : 0f;
                        if (Mathf.Abs(candidateY - treatPos.y) < (1.35f + moveExpand))
                        {
                            return true;
                        }
                    }
                }
            }

            // 2. Check against active MagnetItems
            for (int i = 0; i < MagnetItem.ActiveMagnetItems.Count; i++)
            {
                MagnetItem magnet = MagnetItem.ActiveMagnetItems[i];
                if (magnet != null && magnet.gameObject.activeInHierarchy)
                {
                    Vector3 magnetPos = magnet.transform.position;
                    bool onSameSide = isLeft ? (magnetPos.x < -1.0f) : (magnetPos.x > 1.0f);
                    if (onSameSide)
                    {
                        MovingPlatform mp = magnet.GetComponentInParent<MovingPlatform>();
                        float moveExpand = (mp != null && mp.IsMoving) ? mp.VerticalTravel : 0f;
                        if (Mathf.Abs(candidateY - magnetPos.y) < (1.35f + moveExpand))
                        {
                            return true;
                        }
                    }
                }
            }

            // 3. Check against active platforms touching or close to this wall
            PlatformManager pm = PlatformManager.Instance;
            if (pm != null && pm.PlatformPool != null)
            {
                for (int i = 0; i < pm.PlatformPool.Count; i++)
                {
                    GameObject plat = pm.PlatformPool[i];
                    if (plat != null && plat.activeInHierarchy)
                    {
                        Rect platRect = pm.GetEffectivePlatformWorldRect(plat);
                        bool isNearThisWall = isLeft
                            ? WallLanes.IntrudesLeftLane(platRect)
                            : WallLanes.IntrudesRightLane(platRect);

                        if (isNearThisWall)
                        {
                            float sMin = candidateY - SpikeHalfHeight;
                            float sMax = candidateY + SpikeHalfHeight;
                            if (sMin < platRect.yMax + WallLanes.MinPassableGap && platRect.yMin < sMax + WallLanes.MinPassableGap)
                            {
                                return true;
                            }
                        }
                    }
                }
            }

            return false;
        }

        /// <summary>
        /// Checks whether placing or keeping a spike at candidateY on the specified wall creates an unfair
        /// dual-wall blockade (opposite wall blocked by a spike or wall-flush platform within MinLaneStagger
        /// without a wide central opening >= MinOpeningWidth and a valid stepping-stone platform below).
        /// </summary>
        public bool IsSpikeBlockadeUnfair(float candidateY, bool isLeft, GameObject ignoreSpike = null)
        {
            float sMin = candidateY - SpikeHalfHeight;
            float sMax = candidateY + SpikeHalfHeight;

            PlatformManager pm = PlatformManager.Instance;
            if (pm == null)
            {
                pm = FindFirstObjectByType<PlatformManager>();
            }

            bool oppSpikeBlocked = IsLaneBlockedBySpike(!isLeft, sMin, sMax, ignoreSpike, out float oppSpikeInnerX, out float oppSpikeMinY);
            float oppPlatInnerX = 0f;
            float oppPlatMinY = float.MaxValue;
            bool oppPlatBlocked = pm != null && pm.IsLaneBlockedByPlatform(!isLeft, sMin, sMax, null, out oppPlatInnerX, out oppPlatMinY);

            if (!oppSpikeBlocked && !oppPlatBlocked)
            {
                return false; // Opposite lane is completely open
            }

            // Compute horizontal opening between this spike and the opposite blocker(s)
            float leftInnerX;
            float rightInnerX;
            if (isLeft)
            {
                leftInnerX = LeftSpikeInnerEdgeX;
                rightInnerX = float.MaxValue;
                if (oppSpikeBlocked) rightInnerX = Mathf.Min(rightInnerX, oppSpikeInnerX);
                if (oppPlatBlocked) rightInnerX = Mathf.Min(rightInnerX, oppPlatInnerX);
            }
            else
            {
                rightInnerX = RightSpikeInnerEdgeX;
                leftInnerX = float.MinValue;
                if (oppSpikeBlocked) leftInnerX = Mathf.Max(leftInnerX, oppSpikeInnerX);
                if (oppPlatBlocked) leftInnerX = Mathf.Max(leftInnerX, oppPlatInnerX);
            }

            float blockadeBottomY = sMin;
            if (oppSpikeBlocked) blockadeBottomY = Mathf.Min(blockadeBottomY, oppSpikeMinY);
            if (oppPlatBlocked) blockadeBottomY = Mathf.Min(blockadeBottomY, oppPlatMinY);

            // Option B exception: valid only if central opening >= MinOpeningWidth and a safe stepping-stone platform sits below
            if (pm != null && pm.HasSteppingStone(blockadeBottomY, leftInnerX, rightInnerX, null))
            {
                return false;
            }

            return true;
        }

        private void PositionSingleSpike(GameObject spike, float targetX, float minY, float maxY, bool isLeft, float activationChance = 0.5f)
        {
            if (maxY < spikeSuppressionY)
            {
                spike.SetActive(false);
                return;
            }

            bool wantsActive = Random.value <= activationChance;
            if (!wantsActive)
            {
                float defaultY = (minY + maxY) * 0.5f;
                spike.transform.position = new Vector3(targetX, defaultY, 0f);
                spike.SetActive(false);
                return;
            }

            // Try up to 12 attempts to find a candidate position that doesn't create an impassable dual-wall barrier or overlap items/platforms
            for (int attempt = 0; attempt < 12; attempt++)
            {
                float candidateY = Random.Range(minY, maxY);

                // Spatial exclusion: Never place a spike where a collectible or same-wall platform already sits
                if (IsConflictWithItemOrPlatform(candidateY, isLeft))
                {
                    continue;
                }

                // Dual-wall blockade check (against both opposite spikes and opposite wall-flush platforms)
                if (IsSpikeBlockadeUnfair(candidateY, isLeft, spike))
                {
                    continue;
                }

                spike.transform.position = new Vector3(targetX, candidateY, 0f);
                spike.SetActive(true);
                return;
            }

            // Fallback: If no candidate Y in range resolves the conflict, deactivate spike
            float fallbackY = Random.Range(minY, maxY);
            spike.transform.position = new Vector3(targetX, fallbackY, 0f);
            spike.SetActive(false);
        }

        private bool TryRelocateSpikeInBand(GameObject spike, bool isLeft, float minYThreshold)
        {
            if (spike == null) return false;
            Vector3 origPos = spike.transform.position;
            float baseY = origPos.y;
            float floorY = Mathf.Max(minYThreshold, spikeSuppressionY + SpikeHalfHeight);

            float[] offsets = { -0.6f, 0.6f, -1.1f, 1.1f, -1.6f, 1.6f };
            for (int i = 0; i < offsets.Length; i++)
            {
                float candidateY = baseY + offsets[i];
                if (candidateY < floorY) continue;

                // Ensure minimum spacing from other active spikes on the same wall
                if (IsSpikeNear(origPos.x, candidateY, 1.35f)) continue;

                if (!IsConflictWithItemOrPlatform(candidateY, isLeft) && !IsSpikeBlockadeUnfair(candidateY, isLeft, spike))
                {
                    spike.transform.position = new Vector3(origPos.x, candidateY, origPos.z);
                    return true;
                }
            }

            return false;
        }

        public void ValidateSpikePositions(float minYThreshold = float.NegativeInfinity)
        {
            // 1. Validate left spikes (at or above minYThreshold) against opposite spikes and opposite wall-flush platforms
            for (int lSeg = 0; lSeg < leftSpikesList.Count; lSeg++)
            {
                List<GameObject> leftSegmentSpikes = leftSpikesList[lSeg];
                for (int l = 0; l < leftSegmentSpikes.Count; l++)
                {
                    GameObject leftSpike = leftSegmentSpikes[l];
                    if (leftSpike == null || !leftSpike.activeInHierarchy) continue;

                    float ly = leftSpike.transform.position.y;
                    if (ly < minYThreshold) continue;

                    if (IsConflictWithItemOrPlatform(ly, true) || IsSpikeBlockadeUnfair(ly, true, leftSpike))
                    {
                        if (!TryRelocateSpikeInBand(leftSpike, true, minYThreshold))
                        {
                            leftSpike.SetActive(false);
                        }
                    }
                }
            }

            // 2. Validate right spikes (at or above minYThreshold) against opposite spikes and opposite wall-flush platforms
            for (int rSeg = 0; rSeg < rightSpikesList.Count; rSeg++)
            {
                List<GameObject> rightSegmentSpikes = rightSpikesList[rSeg];
                for (int r = 0; r < rightSegmentSpikes.Count; r++)
                {
                    GameObject rightSpike = rightSegmentSpikes[r];
                    if (rightSpike == null || !rightSpike.activeInHierarchy) continue;

                    float ry = rightSpike.transform.position.y;
                    if (ry < minYThreshold) continue;

                    if (IsConflictWithItemOrPlatform(ry, false) || IsSpikeBlockadeUnfair(ry, false, rightSpike))
                    {
                        if (!TryRelocateSpikeInBand(rightSpike, false, minYThreshold))
                        {
                            rightSpike.SetActive(false);
                        }
                    }
                }
            }

            // Prevent newly spawned spikes from overlapping any stationary FishTreat or MagnetItem
            ValidateSpikesAgainstItems(leftSpikesList, true, minYThreshold);
            ValidateSpikesAgainstItems(rightSpikesList, false, minYThreshold);
        }

        private void ValidateSpikesAgainstItems(List<List<GameObject>> spikesList, bool isLeft, float minYThreshold = float.NegativeInfinity)
        {
            for (int seg = 0; seg < spikesList.Count; seg++)
            {
                List<GameObject> segmentSpikes = spikesList[seg];
                for (int i = 0; i < segmentSpikes.Count; i++)
                {
                    GameObject spike = segmentSpikes[i];
                    if (spike == null || !spike.activeInHierarchy) continue;

                    float sy = spike.transform.position.y;
                    if (sy < minYThreshold) continue;

                    // 1. Check against active stationary FishTreats (never deactivate a spike because a magnetized treat flies past it)
                    for (int f = 0; f < FishTreat.ActiveFishTreats.Count; f++)
                    {
                        FishTreat treat = FishTreat.ActiveFishTreats[f];
                        if (treat != null && treat.gameObject.activeInHierarchy && !treat.IsAttracted)
                        {
                            Vector3 ty = treat.transform.position;
                            bool onSameSide = isLeft ? (ty.x < -1.0f) : (ty.x > 1.0f);
                            if (onSameSide && Mathf.Abs(sy - ty.y) < 1.35f)
                            {
                                spike.SetActive(false);
                                break;
                            }
                        }
                    }

                    if (!spike.activeInHierarchy) continue;

                    // 2. Check against active MagnetItems
                    for (int m = 0; m < MagnetItem.ActiveMagnetItems.Count; m++)
                    {
                        MagnetItem magnet = MagnetItem.ActiveMagnetItems[m];
                        if (magnet != null && magnet.gameObject.activeInHierarchy)
                        {
                            Vector3 my = magnet.transform.position;
                            bool onSameSide = isLeft ? (my.x < -1.0f) : (my.x > 1.0f);
                            if (onSameSide && Mathf.Abs(sy - my.y) < 1.35f)
                            {
                                spike.SetActive(false);
                                break;
                            }
                        }
                    }
                }
            }
        }

#if UNITY_EDITOR
        private void OnDrawGizmos()
        {
            // Draw blocked wall lane bands in red for visual verification in Scene View
            Gizmos.color = new Color(1f, 0.2f, 0.2f, 0.35f);
            DrawSpikeLaneGizmos(leftSpikesList, true);
            DrawSpikeLaneGizmos(rightSpikesList, false);
        }

        private void DrawSpikeLaneGizmos(List<List<GameObject>> spikesList, bool isLeft)
        {
            if (spikesList == null) return;
            float laneCenterX = isLeft
                ? (WallLanes.LeftWallX + WallLanes.LaneWidth * 0.5f)
                : (WallLanes.RightWallX - WallLanes.LaneWidth * 0.5f);

            for (int seg = 0; seg < spikesList.Count; seg++)
            {
                var list = spikesList[seg];
                if (list == null) continue;
                for (int i = 0; i < list.Count; i++)
                {
                    GameObject sp = list[i];
                    if (sp != null && sp.activeInHierarchy)
                    {
                        Vector3 center = new Vector3(laneCenterX, sp.transform.position.y, 0f);
                        Vector3 size = new Vector3(WallLanes.LaneWidth, SpikeHalfHeight * 2f, 0.1f);
                        Gizmos.DrawCube(center, size);
                    }
                }
            }
        }
#endif
    }
}
