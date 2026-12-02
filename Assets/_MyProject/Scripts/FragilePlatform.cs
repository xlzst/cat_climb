using UnityEngine;
using System.Collections;

namespace MyProject
{
    public class FragilePlatform : MonoBehaviour
    {
        [Tooltip("Delay in seconds after the player steps on the platform before it crumbles.")]
        [SerializeField] private float crumbleDelay = 0.55f;

        [Tooltip("Delay in seconds when climbing or wall-sliding on the side of the platform before it crumbles.")]
        [SerializeField] private float sideClimbCrumbleDelay = 0.70f;

        [Tooltip("Horizontal wobble shake magnitude before crumbling.")]
        [SerializeField] private float shakeMagnitude = 0.05f;

        private bool isTriggered = false;
        private bool isCrumbled = false;
        public bool IsTriggered => isTriggered;
        public bool IsCrumbled => isCrumbled;
        private BoxCollider2D boxCollider;
        private SpriteRenderer spriteRenderer;
        private MovingPlatform movingPlatform;
        private Color originalColor = Color.white;
        private Coroutine crumbleCoroutine;

        private Sprite normalSprite;
        private Sprite fragileIdleSprite;
        private Sprite fragileBreakSprite;

        private void Awake()
        {
            boxCollider = GetComponent<BoxCollider2D>();
            spriteRenderer = GetComponent<SpriteRenderer>();
            movingPlatform = GetComponent<MovingPlatform>();
            if (spriteRenderer != null)
            {
                originalColor = spriteRenderer.color;
            }
        }

        public void ConfigureFragile(bool enableFragile)
        {
            ConfigureFragile(enableFragile, originalColor);
        }

        public void ConfigureFragile(bool enableFragile, Color defaultColor)
        {
            ConfigureFragile(enableFragile, defaultColor, normalSprite, fragileIdleSprite, fragileBreakSprite);
        }

        public void ConfigureFragile(bool enableFragile, Color defaultColor, Sprite normalSp, Sprite fragileIdleSp, Sprite fragileBreakSp)
        {
            if (spriteRenderer == null)
            {
                spriteRenderer = GetComponent<SpriteRenderer>();
            }
            if (boxCollider == null)
            {
                boxCollider = GetComponent<BoxCollider2D>();
            }

            enabled = enableFragile;
            originalColor = defaultColor;

            normalSprite = normalSp;
            fragileIdleSprite = fragileIdleSp;
            fragileBreakSprite = fragileBreakSp;

            if (spriteRenderer != null)
            {
                Sprite target = enableFragile
                    ? (isTriggered && fragileBreakSprite != null ? fragileBreakSprite : fragileIdleSprite)
                    : normalSprite;
                if (target != null)
                {
                    spriteRenderer.sprite = target;
                }
                spriteRenderer.color = originalColor;
            }
        }

        public void ResetFragile()
        {
            if (crumbleCoroutine != null)
            {
                StopCoroutine(crumbleCoroutine);
                crumbleCoroutine = null;
            }

            isTriggered = false;
            isCrumbled = false;

            if (boxCollider == null)
            {
                boxCollider = GetComponent<BoxCollider2D>();
            }
            if (spriteRenderer == null)
            {
                spriteRenderer = GetComponent<SpriteRenderer>();
            }

            if (boxCollider != null)
            {
                boxCollider.enabled = true;
            }
            if (spriteRenderer != null)
            {
                spriteRenderer.enabled = true;
                spriteRenderer.color = originalColor;
            }
        }

        /// <summary>
        /// Finalizes platform collapse by hiding visuals, disabling collision, and halting any movement.
        /// </summary>
        public void CompleteCrumble()
        {
            isTriggered = true;
            isCrumbled = true;

            if (boxCollider == null)
            {
                boxCollider = GetComponent<BoxCollider2D>();
            }
            if (spriteRenderer == null)
            {
                spriteRenderer = GetComponent<SpriteRenderer>();
            }
            if (movingPlatform == null)
            {
                movingPlatform = GetComponent<MovingPlatform>();
            }

            if (boxCollider != null)
            {
                boxCollider.enabled = false;
            }
            if (spriteRenderer != null)
            {
                spriteRenderer.enabled = false;
            }

            // Stop platform movement once crumbled so child items stay hovering at the crumble spot.
            if (movingPlatform != null)
            {
                movingPlatform.SetMoving(false);
            }
        }

        private void OnCollisionEnter2D(Collision2D collision)
        {
            TryTriggerCrumble(collision);
        }

        private void OnCollisionStay2D(Collision2D collision)
        {
            TryTriggerCrumble(collision);
        }

        public void NotifyPlayerContact(bool isSideContact)
        {
            if (!enabled || isTriggered) return;

            isTriggered = true;
            float delay = isSideContact ? sideClimbCrumbleDelay : crumbleDelay;

            if (Application.isPlaying && gameObject.activeInHierarchy)
            {
                crumbleCoroutine = StartCoroutine(CrumbleRoutine(delay));
            }
            else if (spriteRenderer != null && fragileBreakSprite != null)
            {
                spriteRenderer.sprite = fragileBreakSprite;
            }
        }

        private void TryTriggerCrumble(Collision2D collision)
        {
            if (!enabled || isTriggered) return;

            PlayerController player = collision.gameObject.GetComponentInParent<PlayerController>();
            if (player == null && collision.gameObject.CompareTag("Player"))
            {
                player = collision.gameObject.GetComponent<PlayerController>();
            }

            if (player == null) return;

            if (boxCollider == null) boxCollider = GetComponent<BoxCollider2D>();
            Bounds platBounds = boxCollider != null ? boxCollider.bounds : new Bounds(transform.position, transform.localScale);

            // 1. Strict check: If the player's center is below the bottom of the platform,
            // this is a bottom head-bump or touching from below -> NEVER crumble!
            if (player.transform.position.y < platBounds.min.y)
            {
                return;
            }

            int count = collision.contactCount;
            bool topLanded = false;
            bool sideTouched = false;

            for (int i = 0; i < count; i++)
            {
                ContactPoint2D contact = collision.GetContact(i);
                Vector2 normal = contact.normal;
                Vector2 point = contact.point;

                // Ignore contact points located at or below the bottom edge of the platform
                if (point.y <= platBounds.min.y + 0.05f)
                {
                    continue;
                }

                // Verify the player is landing on or standing on the top surface
                // (Cat is above the top surface and normal points downward into the platform)
                if (normal.y < -0.4f && point.y >= platBounds.max.y - 0.15f)
                {
                    topLanded = true;
                    break;
                }

                // Or clinging/climbing/sliding on the left or right vertical side
                // (Contact point must be on the vertical sides above the bottom edge)
                if (Mathf.Abs(normal.x) > 0.45f && normal.y <= 0.35f && point.y > platBounds.min.y + 0.08f)
                {
                    sideTouched = true;
                }
            }

            if (topLanded)
            {
                NotifyPlayerContact(false);
            }
            else if (sideTouched)
            {
                NotifyPlayerContact(true);
            }
        }

        private IEnumerator CrumbleRoutine(float activeDelay)
        {
            float elapsed = 0f;
            Vector3 basePos = transform.position;
            bool midChipsEmitted = false;

            // Swap immediately to Shattering sprite when stepped on or climbed!
            if (spriteRenderer != null && fragileBreakSprite != null)
            {
                spriteRenderer.sprite = fragileBreakSprite;
            }

            AudioManager.Instance?.PlayCrack();
            FXManager.Instance?.EmitCrackChips(basePos, transform.localScale);

            while (elapsed < activeDelay)
            {
                // Wobble shake effect around current position
                float offsetX = (Random.value - 0.5f) * 2f * shakeMagnitude;
                transform.position = new Vector3(basePos.x + offsetX, basePos.y, basePos.z);

                if (!midChipsEmitted && elapsed >= activeDelay * 0.5f)
                {
                    midChipsEmitted = true;
                    FXManager.Instance?.EmitCrackChips(basePos, transform.localScale);
                }

                // Warning flash
                if (spriteRenderer != null)
                {
                    float flash = Mathf.PingPong(elapsed * 12f, 1f);
                    spriteRenderer.color = Color.Lerp(originalColor, new Color(1f, 0.45f, 0.45f, 1f), flash);
                }

                yield return null;
                elapsed += Time.deltaTime;
            }

            // Restore exact base position
            transform.position = basePos;
            CompleteCrumble();

            // Note: Uncollected items (MagnetItem, ShieldItem, FishTreat) deliberately stay active
            // and hovering in place even after a crumbling platform collapses beneath them!

            // Screen shake trauma on platform collapse
            CameraFollowTarget.Instance?.AddTrauma(0.22f);

            // Emit crumble debris particles
            FXManager.Instance?.EmitPlatformDebris(basePos, transform.localScale);

            // Play crumble sound effect
            AudioManager.Instance?.PlayCrumble();

            crumbleCoroutine = null;
        }
    }
}
