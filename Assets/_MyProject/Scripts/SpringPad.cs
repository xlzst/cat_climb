using System.Collections;
using UnityEngine;

namespace MyProject
{
    [RequireComponent(typeof(BoxCollider2D))]
    public class SpringPad : MonoBehaviour
    {
        [Header("Boost Settings")]
        [Tooltip("The vertical launch velocity applied to the cat (1.75x normal jump).")]
        [SerializeField] private float boostVelocity = 10.5f;

        [Tooltip("Brief upward invulnerability granted while rocketing up.")]
        [SerializeField] private float invulnerabilityDuration = 1.0f;

        [Tooltip("Re-trigger cooldown to avoid double firing.")]
        [SerializeField] private float cooldownTime = 0.4f;

        private BoxCollider2D boxCollider;
        private SpriteRenderer spriteRenderer;
        private Vector3 initialLocalScale;
        private Coroutine bounceAnimCoroutine;
        private bool isTriggered = false;
        private float lastTriggerTime = -10f;

        public bool IsTriggered => isTriggered;

        private void Awake()
        {
            boxCollider = GetComponent<BoxCollider2D>();
            boxCollider.isTrigger = true;
            spriteRenderer = GetComponent<SpriteRenderer>();
            initialLocalScale = transform.localScale;
        }

        private void OnEnable()
        {
            ResetPad();
        }

        public void SetBaseScale(Vector3 scale)
        {
            initialLocalScale = scale;
            transform.localScale = scale;
        }

        public void ResetPad()
        {
            isTriggered = false;
            if (bounceAnimCoroutine != null)
            {
                StopCoroutine(bounceAnimCoroutine);
                bounceAnimCoroutine = null;
            }
            transform.localScale = initialLocalScale;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            CheckAndTrigger(other);
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            CheckAndTrigger(other);
        }

        private void CheckAndTrigger(Collider2D other)
        {
            if (isTriggered || Time.time - lastTriggerTime < cooldownTime) return;

            PlayerController player = other.GetComponentInParent<PlayerController>();
            if (player == null && (other.CompareTag("Player") || other.name.Contains("Cat")))
            {
                player = PlayerController.Instance;
            }

            if (player != null)
            {
                // Verify player is falling or descending towards the cushion
                if (player.Rb != null && player.Rb.linearVelocity.y <= 0.65f)
                {
                    TriggerBounce(player);
                }
            }
        }

        public void TriggerBounce(PlayerController player)
        {
            if (isTriggered) return;
            isTriggered = true;
            lastTriggerTime = Time.time;

            // 1. Launch player upward with spring boost and upward invulnerability
            player.LaunchFromSpring(boostVelocity, invulnerabilityDuration);

            // 2. Visual Effects & Floating World Text
            Vector3 worldPos = transform.position;
            FXManager.Instance?.SpawnFloatingText(worldPos + Vector3.up * 0.42f, Loc.Get("floating_boing"), new Color(0.35f, 1f, 0.45f), 1.35f);
            FXManager.Instance?.EmitJumpDust(worldPos, Vector2.up);
            FXManager.Instance?.EmitCoinSparkle(worldPos);

            // 3. Audio & Haptics
            AudioManager.Instance?.PlaySpring();
            Haptics.Medium();

            // 4. Bouncy squash and stretch animation on cushion
            if (bounceAnimCoroutine != null)
            {
                StopCoroutine(bounceAnimCoroutine);
            }
            bounceAnimCoroutine = StartCoroutine(BounceAnimationRoutine());
        }

        private IEnumerator BounceAnimationRoutine()
        {
            Vector3 baseScale = initialLocalScale;

            // Phase 1: Rapid squash (pad compresses downward)
            float elapsed = 0f;
            float squashDuration = 0.06f;
            Vector3 squashedScale = new Vector3(baseScale.x * 1.32f, baseScale.y * 0.42f, baseScale.z);

            while (elapsed < squashDuration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / squashDuration);
                transform.localScale = Vector3.Lerp(baseScale, squashedScale, t);
                yield return null;
            }

            // Phase 2: Elastic rebound stretch upward
            elapsed = 0f;
            float reboundDuration = 0.14f;
            Vector3 stretchedScale = new Vector3(baseScale.x * 0.88f, baseScale.y * 1.30f, baseScale.z);

            while (elapsed < reboundDuration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / reboundDuration);
                // Ease out overshoot
                float ease = Mathf.Sin(t * Mathf.PI * 0.5f);
                transform.localScale = Vector3.Lerp(squashedScale, stretchedScale, ease);
                yield return null;
            }

            // Phase 3: Settle back to base scale
            elapsed = 0f;
            float settleDuration = 0.10f;
            while (elapsed < settleDuration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / settleDuration);
                transform.localScale = Vector3.Lerp(stretchedScale, baseScale, t);
                yield return null;
            }

            transform.localScale = baseScale;
            bounceAnimCoroutine = null;
            isTriggered = false;
        }
    }
}
