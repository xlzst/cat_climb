using System.Collections.Generic;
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
        [Tooltip("Spawn chance for fish treat on empty platforms.")]
        [SerializeField] private float fishTreatSpawnChance = 0.35f;
        [Tooltip("The target world scale for the fish treat sprite.")]
        [SerializeField] private float fishTreatScale = 0.45f;

        [Header("Power-up Settings")]
        [Tooltip("The magnet item sprite.")]
        public Sprite magnetItemSprite;
        [Tooltip("Spawn chance for magnet power-up.")]
        [SerializeField] private float magnetSpawnChance = 0.08f;
        [SerializeField] private float magnetItemScale = 0.5f;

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
        [Tooltip("Chance for an eligible platform above the threshold to move vertically.")]
        [SerializeField] private float movingPlatformChance = 0.35f;

        private List<GameObject> platformPool = new List<GameObject>();
        public IReadOnlyList<GameObject> PlatformPool => platformPool;
        private float highestPlatformY;
        private Transform cameraTransform;

        [Header("Platform Sprites")]
        public Sprite groundSprite;
        public Sprite groundSquareSprite;
        public Sprite groundVerticalSprite;
        public Sprite groundHorizontalSprite;
        public Sprite groundDirtOnlySprite;
        public Sprite wallSquareSprite;

        public static PlatformManager Instance { get; private set; }

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
            }
        }

        private void OnDestroy()
        {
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

            if (WallManager.Instance != null)
            {
                WallManager.Instance.EnsureInitialized();
            }

            InitializePool();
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

            float centerY = pos.y;
            float expandY = 0f;
            MovingPlatform mp = platform.GetComponent<MovingPlatform>();
            if (mp != null && mp.IsMoving)
            {
                centerY = mp.InitialY;
                expandY = mp.MoveRange;
            }

            float totalHeight = worldHeight + expandY * 2f;
            return new Rect(pos.x - worldWidth / 2f, centerY - totalHeight / 2f, worldWidth, totalHeight);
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

        private bool IsValidPlacement(GameObject currentPlatform, Vector3 candidatePos, Vector3 platformScale, bool hasEnemy, Vector3 enemyLocalPos, float verticalMoveExpand = 0f)
        {
            Rect baseRect = GetPlatformWorldRect(candidatePos, platformScale);
            Rect candidatePlatformRect = new Rect(
                baseRect.xMin,
                baseRect.yMin - verticalMoveExpand,
                baseRect.width,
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

            Rect candidateEnemyRect = hasEnemy ? GetEnemyWorldRect(candidatePos, platformScale, enemyLocalPos) : new Rect();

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

                Vector3 platformScale = platformInstance.transform.localScale;
                float worldWidth = platformScale.x * 1.28f;
                float maxX = Mathf.Max(0f, WallLanes.RightWallX - (worldWidth / 2f));
                float airMaxX = Mathf.Max(0f, (WallLanes.RightWallX - WallLanes.MinPassableGap) - (worldWidth / 2f));

                float enemyChance = DifficultyDirector.Instance != null
                    ? DifficultyDirector.Instance.GetEnemyChance(currentSpawnY)
                    : 0.1f;
                bool shouldSpawnEnemy = Random.value <= enemyChance;

                Vector3 chosenPos = Vector3.zero;
                Vector3 chosenEnemyLocalPos = Vector3.zero;
                bool found = false;

                float targetY = currentSpawnY;
                for (int yStep = 0; yStep < 30 && !found; yStep++)
                {
                    for (int xStep = 0; xStep < 20; xStep++)
                    {
                        float candidateX;
                        float randVal = Random.value;
                        if (randVal < 0.15f)
                        {
                            candidateX = -maxX; // Flush against left wall (15%)
                        }
                        else if (randVal < 0.30f)
                        {
                            candidateX = maxX; // Flush against right wall (15%)
                        }
                        else
                        {
                            candidateX = Random.Range(-airMaxX, airMaxX); // Spawning freely in middle/air with >= MinPassableGap to walls (70%)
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

                        if (IsValidPlacement(platformInstance, candidatePos, platformScale, shouldSpawnEnemy, candidateEnemyLocalPos))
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
                        if (IsValidPlacement(platformInstance, fallbackCandidate, platformScale, shouldSpawnEnemy, chosenEnemyLocalPos))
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

                platformInstance.transform.position = chosenPos;
                platformInstance.SetActive(true);

                // Configure MovingPlatform with final chosenPos.y (only allow moving if full travel range remains valid)
                MovingPlatform movingComp = platformInstance.GetComponent<MovingPlatform>();
                if (movingComp != null)
                {
                    float moveChance = DifficultyDirector.Instance != null
                        ? DifficultyDirector.Instance.GetMovingPlatformChance(chosenPos.y)
                        : ((chosenPos.y >= movingPlatformScoreThreshold) ? movingPlatformChance : 0f);
                    float speedMult = DifficultyDirector.Instance != null
                        ? DifficultyDirector.Instance.GetMovingSpeedMultiplier(chosenPos.y)
                        : 1f;
                    bool shouldMove = (shapeChoice == 0 || shapeChoice == 2) && (Random.value <= moveChance);
                    if (shouldMove && !IsValidPlacement(platformInstance, chosenPos, platformScale, shouldSpawnEnemy, chosenEnemyLocalPos, movingComp.MoveRange))
                    {
                        shouldMove = false;
                    }
                    movingComp.ConfigureMovement(shapeChoice, shouldMove, speedMult);
                }

                // Attach FragilePlatform component
                FragilePlatform fragileComp = platformInstance.AddComponent<FragilePlatform>();

                // Determine mutually exclusive item spawns
                bool shouldSpawnMagnet = !shouldSpawnEnemy && (Random.value <= magnetSpawnChance);
                bool shouldSpawnFishTreat = !shouldSpawnEnemy && !shouldSpawnMagnet && (Random.value <= fishTreatSpawnChance);

                // Ensure items never spawn on or dangerously near active wall spikes (accounting for moving platform travel range)
                if (WallManager.Instance != null && (shouldSpawnMagnet || shouldSpawnFishTreat))
                {
                    float itemWorldY = chosenPos.y + 0.64f * platformScale.y + (fishTreatScale * 0.5f + 0.25f);
                    float moveExpand = (movingComp != null && movingComp.IsMoving) ? movingComp.MoveRange : 0f;
                    if (WallManager.Instance.IsSpikeNear(chosenPos.x, itemWorldY, 1.35f + moveExpand))
                    {
                        shouldSpawnMagnet = false;
                        shouldSpawnFishTreat = false;
                    }
                }

                // Configure Fragile Platform (only on non-vertical platforms, when no enemy)
                float effFragileChance = DifficultyDirector.Instance != null
                    ? DifficultyDirector.Instance.GetFragileChance(chosenPos.y)
                    : fragilePlatformChance;
                bool isFragile = (shapeChoice != 1) && !shouldSpawnEnemy && (Random.value <= effFragileChance);
                SpriteRenderer sr = platformInstance.GetComponent<SpriteRenderer>();
                Color baseCol = (sr != null) ? sr.color : Color.white;
                fragileComp.ConfigureFragile(isFragile, baseCol);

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

                // Create and attach the pooled FishTreat child GameObject
                Vector3 chosenFishTreatLocalPos = Vector3.zero;
                if (shouldSpawnFishTreat)
                {
                    float localY = 0.64f + ((fishTreatScale / 2f + 0.25f) / platformScale.y);
                    chosenFishTreatLocalPos = new Vector3(0f, localY, 0f);
                }
                CreateFishTreatChild(platformInstance, shouldSpawnFishTreat, chosenFishTreatLocalPos);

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
            Sprite spriteToUse = wallSquareSprite;
            Color colorToUse = new Color(0.3f, 0.75f, 0.65f, 1f); // Premium soft teal for blocks

            if (shapeChoice == 0)
            {
                // Square
                if (groundSquareSprite != null)
                {
                    spriteToUse = groundSquareSprite;
                    colorToUse = Color.white;
                }
            }
            else if (shapeChoice == 1)
            {
                // Vertically Long Rectangle
                if (groundVerticalSprite != null)
                {
                    spriteToUse = groundVerticalSprite;
                    colorToUse = Color.white;
                }
            }
            else
            {
                // Horizontally Long Rectangle - use dedicated GroundHorizontal sprite so pixels are crisp and unstretched at (1.5, 0.3) scale
                if (groundHorizontalSprite != null)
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
                    colorToUse = Color.white; // Render full grass/dirt colors
                }
            }

            platform.transform.localScale = scale;

            if (spriteRenderer != null)
            {
                spriteRenderer.sprite = spriteToUse;
                spriteRenderer.color = colorToUse;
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
            enemyGo.AddComponent<Enemy>();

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

            Vector3 platformScale = platform.transform.localScale;
            float worldWidth = platformScale.x * 1.28f;
            float maxX = Mathf.Max(0f, WallLanes.RightWallX - (worldWidth / 2f));
            float airMaxX = Mathf.Max(0f, (WallLanes.RightWallX - WallLanes.MinPassableGap) - (worldWidth / 2f));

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

            Vector3 chosenPos = Vector3.zero;
            Vector3 chosenEnemyLocalPos = Vector3.zero;
            bool found = false;

            for (int yStep = 0; yStep < 30 && !found; yStep++)
            {
                for (int xStep = 0; xStep < 20; xStep++)
                {
                    float candidateX;
                    float randVal = Random.value;
                    if (randVal < 0.15f)
                    {
                        candidateX = -maxX; // Flush against left wall (15%)
                    }
                    else if (randVal < 0.30f)
                    {
                        candidateX = maxX; // Flush against right wall (15%)
                    }
                    else
                    {
                        candidateX = Random.Range(-airMaxX, airMaxX); // Spawning freely in middle/air with >= MinPassableGap to walls (70%)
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

            platform.transform.position = chosenPos;
            highestPlatformY = Mathf.Max(baseTopY, chosenPos.y);

            // Re-anchor MovingPlatform initial Y position after recycling (only allow moving if full travel range remains valid)
            MovingPlatform movingComp = platform.GetComponent<MovingPlatform>();
            if (movingComp != null)
            {
                float moveChance = DifficultyDirector.Instance != null
                    ? DifficultyDirector.Instance.GetMovingPlatformChance(chosenPos.y)
                    : ((chosenPos.y >= movingPlatformScoreThreshold) ? movingPlatformChance : 0f);
                float speedMult = DifficultyDirector.Instance != null
                    ? DifficultyDirector.Instance.GetMovingSpeedMultiplier(chosenPos.y)
                    : 1f;
                bool shouldMove = (movingComp.ShapeChoice == 0 || movingComp.ShapeChoice == 2) && (Random.value <= moveChance);
                if (shouldMove && !IsValidPlacement(platform, chosenPos, platformScale, shouldSpawnEnemy, chosenEnemyLocalPos, movingComp.MoveRange))
                {
                    shouldMove = false;
                }
                movingComp.ConfigureMovement(movingComp.ShapeChoice, shouldMove, speedMult);
            }

            // Handle enemy recycling
            Transform enemyTransform = platform.transform.Find("Enemy");
            if (enemyTransform != null)
            {
                enemyTransform.gameObject.SetActive(shouldSpawnEnemy);
                if (shouldSpawnEnemy)
                {
                    float px = platformScale.x;
                    float py = platformScale.y;

                    // Re-calculate scale compensation
                    enemyTransform.localScale = new Vector3(enemyScale / px, enemyScale / py, 1f);

                    // Set position flush on top surface
                    enemyTransform.localPosition = chosenEnemyLocalPos;
                }
            }

            // Determine mutually exclusive item spawns
            bool shouldSpawnMagnet = !shouldSpawnEnemy && (Random.value <= magnetSpawnChance);
            bool shouldSpawnFishTreat = !shouldSpawnEnemy && !shouldSpawnMagnet && (Random.value <= fishTreatSpawnChance);

            // Ensure items never spawn on or dangerously near active wall spikes (accounting for moving platform travel range)
            if (WallManager.Instance != null && (shouldSpawnMagnet || shouldSpawnFishTreat))
            {
                float itemWorldY = chosenPos.y + 0.64f * platformScale.y + (fishTreatScale * 0.5f + 0.25f);
                float moveExpand = (movingComp != null && movingComp.IsMoving) ? movingComp.MoveRange : 0f;
                if (WallManager.Instance.IsSpikeNear(chosenPos.x, itemWorldY, 1.35f + moveExpand))
                {
                    shouldSpawnMagnet = false;
                    shouldSpawnFishTreat = false;
                }
            }

            // Configure Fragile Platform (only on non-vertical platforms, when no enemy)
            FragilePlatform fragileComp = platform.GetComponent<FragilePlatform>();
            if (fragileComp != null)
            {
                fragileComp.ResetFragile();
                float effFragileChance = DifficultyDirector.Instance != null
                    ? DifficultyDirector.Instance.GetFragileChance(chosenPos.y)
                    : fragilePlatformChance;
                bool isFragile = (shapeChoice != 1) && !shouldSpawnEnemy && (Random.value <= effFragileChance);
                SpriteRenderer sr = platform.GetComponent<SpriteRenderer>();
                Color baseCol = (sr != null) ? sr.color : Color.white;
                fragileComp.ConfigureFragile(isFragile, baseCol);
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
                        fishTreat.SetBasePosition(chosenFishTreatLocalPos);
                    }
                    else
                    {
                        treatTransform.localPosition = chosenFishTreatLocalPos;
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

