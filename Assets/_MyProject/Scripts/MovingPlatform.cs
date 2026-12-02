using UnityEngine;

namespace MyProject
{
    public enum MoveAxis
    {
        None,
        Vertical,
        Horizontal
    }

    public class MovingPlatform : MonoBehaviour
    {
        [Header("Vertical Movement Settings")]
        [Tooltip("The speed of vertical movement in units per second.")]
        [SerializeField] private float moveSpeed = 1.5f;

        [Tooltip("Maximum distance to move up or down from the initial Y position.")]
        [SerializeField] private float moveRange = 1.2f;

        [Header("Horizontal Movement Settings")]
        [Tooltip("The speed range for horizontal movement in units per second.")]
        [SerializeField] private Vector2 horizontalSpeedRange = new Vector2(1.0f, 1.5f);

        [Tooltip("Safety clearance distance to prevent passing through adjacent platforms.")]
        [SerializeField] private float safetyMargin = 0.25f;

        private bool isMoving = false;
        private MoveAxis axis = MoveAxis.None;
        private int shapeChoice = -1; // 0 = Square, 1 = Vertical, 2 = Horizontal
        private float initialY;
        private float initialX;
        private float minX;
        private float maxX;
        private int moveDirection = 1; // Vertical: 1 = Up, -1 = Down. Horizontal: 1 = Right, -1 = Left.
        private BoxCollider2D boxCollider;
        private FragilePlatform fragilePlatform;
        private static readonly Collider2D[] overlapBuffer = new Collider2D[12];

        public bool IsMoving => isMoving;
        public MoveAxis Axis => axis;
        public int ShapeChoice => shapeChoice;
        public float MoveRange => moveRange;
        public float VerticalTravel => (axis == MoveAxis.Vertical && isMoving) ? moveRange : 0f;
        public float HorizontalMinX => minX;
        public float HorizontalMaxX => maxX;
        public float InitialY => initialY;
        public float InitialX => initialX;

        private void Awake()
        {
            boxCollider = GetComponent<BoxCollider2D>();
            fragilePlatform = GetComponent<FragilePlatform>();
        }

        public void ConfigureMovement(int shape, bool shouldMove, float speedMultiplier = 1f)
        {
            ConfigureMovement(shape, shouldMove ? MoveAxis.Vertical : MoveAxis.None, speedMultiplier, 0f, 0f);
        }

        public void ConfigureMovement(int shape, MoveAxis requestedAxis, float speedMultiplier = 1f, float travelMinX = 0f, float travelMaxX = 0f)
        {
            shapeChoice = shape;
            initialY = transform.position.y;
            initialX = transform.position.x;
            moveDirection = Random.value < 0.5f ? 1 : -1;

            // Pillar (shapeChoice == 1) never moves
            if (shapeChoice == 1 || requestedAxis == MoveAxis.None)
            {
                axis = MoveAxis.None;
                isMoving = false;
                return;
            }

            axis = requestedAxis;
            isMoving = true;

            if (axis == MoveAxis.Vertical)
            {
                moveSpeed = Random.Range(1.3f, 2.0f) * Mathf.Clamp(speedMultiplier, 0.5f, 2.2f);
            }
            else if (axis == MoveAxis.Horizontal)
            {
                minX = travelMinX;
                maxX = travelMaxX;
                moveSpeed = Random.Range(horizontalSpeedRange.x, horizontalSpeedRange.y) * Mathf.Clamp(speedMultiplier, 0.5f, 2.2f);
            }
        }

        public void SetMoving(bool active)
        {
            if (shapeChoice == 1)
            {
                isMoving = false;
                axis = MoveAxis.None;
                return;
            }

            if (!isMoving && active)
            {
                initialY = transform.position.y;
                initialX = transform.position.x;
                if (axis == MoveAxis.None)
                {
                    axis = MoveAxis.Vertical;
                }
            }
            isMoving = active;
        }

        /// <summary>
        /// Returns true when the platform is configured to move and has not been disabled or crumbled.
        /// </summary>
        public bool CanStepMovement()
        {
            if (!isMoving || axis == MoveAxis.None) return false;

            if (boxCollider == null) boxCollider = GetComponent<BoxCollider2D>();
            if (boxCollider != null && !boxCollider.enabled) return false;

            // FragilePlatform may be added after MovingPlatform during pool initialization.
            if (fragilePlatform == null) fragilePlatform = GetComponent<FragilePlatform>();
            if (fragilePlatform != null && (fragilePlatform.IsTriggered || fragilePlatform.IsCrumbled))
            {
                return false;
            }

            return true;
        }

        private void Update()
        {
            if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameState.Playing)
            {
                return;
            }

            if (!CanStepMovement()) return;

            if (axis == MoveAxis.Vertical)
            {
                StepVertical();
            }
            else if (axis == MoveAxis.Horizontal)
            {
                StepHorizontal();
            }
        }

        private void StepVertical()
        {
            // Calculate vertical step
            float stepDistance = moveSpeed * Time.deltaTime;
            float deltaY = moveDirection * stepDistance;
            float currentY = transform.position.y;
            float targetY = currentY + deltaY;

            // 1. Range bounds check
            if (moveDirection == 1 && targetY >= initialY + moveRange)
            {
                moveDirection = -1;
                deltaY = moveDirection * stepDistance;
            }
            else if (moveDirection == -1 && targetY <= initialY - moveRange)
            {
                moveDirection = 1;
                deltaY = moveDirection * stepDistance;
            }

            // 2. Collision / overlap check to ensure platforms NEVER pass through each other
            if (WillOverlapOtherPlatform(moveDirection, stepDistance))
            {
                moveDirection = -moveDirection;
                deltaY = moveDirection * stepDistance;
            }

            // 3. Apply position change and carry player smoothly if standing on top
            MovePlatform(new Vector2(0f, deltaY));
        }

        private void StepHorizontal()
        {
            // Calculate horizontal step
            float stepDistance = moveSpeed * Time.deltaTime;
            float deltaX = moveDirection * stepDistance;
            float currentX = transform.position.x;
            float targetX = currentX + deltaX;

            // 1. Range bounds check
            if (moveDirection == 1 && targetX >= maxX)
            {
                moveDirection = -1;
                deltaX = moveDirection * stepDistance;
            }
            else if (moveDirection == -1 && targetX <= minX)
            {
                moveDirection = 1;
                deltaX = moveDirection * stepDistance;
            }

            // 2. Collision / overlap check to ensure platforms NEVER pass through each other horizontally
            if (WillOverlapOtherPlatformHorizontally(moveDirection, stepDistance))
            {
                moveDirection = -moveDirection;
                deltaX = moveDirection * stepDistance;
            }

            // 3. Apply position change and carry player smoothly if standing on top
            MovePlatform(new Vector2(deltaX, 0f));
        }

        private bool WillOverlapOtherPlatform(int dir, float stepDistance)
        {
            if (boxCollider == null) boxCollider = GetComponent<BoxCollider2D>();
            if (boxCollider == null) return false;

            Bounds b = boxCollider.bounds;
            float effectiveMargin = Mathf.Max(safetyMargin, WallLanes.MinPassableGap);
            float checkDist = stepDistance + effectiveMargin;

            Vector2 checkCenter;
            Vector2 checkSize;

            if (dir == 1) // Moving UP
            {
                float topEdge = b.max.y;
                Transform enemyTransform = transform.Find("Enemy");
                if (enemyTransform != null && enemyTransform.gameObject.activeSelf)
                {
                    SpriteRenderer enemyRenderer = enemyTransform.GetComponent<SpriteRenderer>();
                    if (enemyRenderer != null)
                    {
                        topEdge = Mathf.Max(topEdge, enemyRenderer.bounds.max.y);
                    }
                }

                checkCenter = new Vector2(b.center.x, topEdge + checkDist / 2f);
                checkSize = new Vector2(b.size.x * 0.95f, checkDist);
            }
            else // Moving DOWN
            {
                float bottomEdge = b.min.y;
                checkCenter = new Vector2(b.center.x, bottomEdge - checkDist / 2f);
                checkSize = new Vector2(b.size.x * 0.95f, checkDist);
            }

            int hitCount = Physics2D.OverlapBox(checkCenter, checkSize, 0f, ContactFilter2D.noFilter, overlapBuffer);
            for (int i = 0; i < hitCount; i++)
            {
                Collider2D hit = overlapBuffer[i];
                overlapBuffer[i] = null;
                if (hit == null || hit == boxCollider || hit.transform.IsChildOf(transform)) continue;

                // Ignore player and triggers
                if (hit.GetComponentInParent<PlayerController>() != null) continue;
                if (hit.isTrigger) continue;

                // If hit belongs to another platform or physical block collider, prevent passing through
                if (hit.GetComponent<MovingPlatform>() != null || (hit.transform.parent != null && hit.transform.parent == transform.parent))
                {
                    return true;
                }
            }

            // Check if moving toward an active wall spike
            if (WallManager.Instance != null && Mathf.Abs(transform.position.x) > 1.2f)
            {
                float targetNextY = transform.position.y + (dir * stepDistance);
                if (WallManager.Instance.IsSpikeNear(transform.position.x, targetNextY, b.size.y * 0.5f + 0.35f))
                {
                    return true;
                }
            }

            return false;
        }

        private bool WillOverlapOtherPlatformHorizontally(int dir, float stepDistance)
        {
            if (boxCollider == null) boxCollider = GetComponent<BoxCollider2D>();
            if (boxCollider == null) return false;

            Bounds b = boxCollider.bounds;
            float checkDist = stepDistance + safetyMargin;

            Vector2 checkCenter;
            Vector2 checkSize;

            if (dir == 1) // Moving RIGHT
            {
                float rightEdge = b.max.x;
                checkCenter = new Vector2(rightEdge + checkDist / 2f, b.center.y);
                checkSize = new Vector2(checkDist, b.size.y * 0.95f);
            }
            else // Moving LEFT
            {
                float leftEdge = b.min.x;
                checkCenter = new Vector2(leftEdge - checkDist / 2f, b.center.y);
                checkSize = new Vector2(checkDist, b.size.y * 0.95f);
            }

            int hitCount = Physics2D.OverlapBox(checkCenter, checkSize, 0f, ContactFilter2D.noFilter, overlapBuffer);
            for (int i = 0; i < hitCount; i++)
            {
                Collider2D hit = overlapBuffer[i];
                overlapBuffer[i] = null;
                if (hit == null || hit == boxCollider || hit.transform.IsChildOf(transform)) continue;

                // Ignore player and triggers
                if (hit.GetComponentInParent<PlayerController>() != null) continue;
                if (hit.isTrigger) continue;

                // If hit belongs to another platform or physical block collider, prevent passing through
                if (hit.GetComponent<MovingPlatform>() != null || (hit.transform.parent != null && hit.transform.parent == transform.parent))
                {
                    return true;
                }
            }

            return false;
        }

        private void MovePlatform(Vector2 delta)
        {
            if (Mathf.Approximately(delta.sqrMagnitude, 0f)) return;

            // Carry player smoothly if standing on top of this platform
            if (boxCollider == null) boxCollider = GetComponent<BoxCollider2D>();
            if (boxCollider != null && boxCollider.enabled)
            {
                Bounds bounds = boxCollider.bounds;
                Vector2 checkCenter = new Vector2(bounds.center.x, bounds.max.y + 0.1f);
                Vector2 checkSize = new Vector2(bounds.size.x * 0.9f, 0.2f);

                int hitCount = Physics2D.OverlapBox(checkCenter, checkSize, 0f, ContactFilter2D.noFilter, overlapBuffer);
                bool carried = false;
                for (int i = 0; i < hitCount; i++)
                {
                    Collider2D hit = overlapBuffer[i];
                    overlapBuffer[i] = null;
                    if (!carried && hit != null)
                    {
                        PlayerController pc = hit.GetComponentInParent<PlayerController>();
                        if (pc != null)
                        {
                            pc.transform.position += new Vector3(delta.x, delta.y, 0f);
                            carried = true;
                        }
                    }
                }
            }

            transform.position += new Vector3(delta.x, delta.y, 0f);
        }

        private void MovePlatform(float deltaY)
        {
            MovePlatform(new Vector2(0f, deltaY));
        }
    }
}
