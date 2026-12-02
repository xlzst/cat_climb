using System.Collections.Generic;
using UnityEngine;

namespace MyProject
{
    [RequireComponent(typeof(CircleCollider2D))]
    public class MagnetItem : MonoBehaviour
    {
        public static readonly List<MagnetItem> ActiveMagnetItems = new List<MagnetItem>(16);

        [Tooltip("Duration in seconds that the coin magnet power-up remains active.")]
        [SerializeField] private float duration = 8f;

        [Tooltip("Floating amplitude for gentle hover animation.")]
        [SerializeField] private float bobAmplitude = 0.08f;

        [Tooltip("Floating speed for gentle hover animation.")]
        [SerializeField] private float bobSpeed = 3.2f;

        private Vector3 initialLocalPos;
        private Vector3 baseLocalScale = Vector3.one;
        private bool hasBaseScale = false;
        private CircleCollider2D circleCollider;

        private void Awake()
        {
            circleCollider = GetComponent<CircleCollider2D>();
            circleCollider.isTrigger = true;
            if (!hasBaseScale)
            {
                baseLocalScale = transform.localScale;
                hasBaseScale = true;
            }
        }

        private void OnEnable()
        {
            if (!ActiveMagnetItems.Contains(this))
            {
                ActiveMagnetItems.Add(this);
            }

            initialLocalPos = transform.localPosition;
            if (!hasBaseScale)
            {
                baseLocalScale = transform.localScale;
                hasBaseScale = true;
            }
            transform.localScale = baseLocalScale;
        }

        private void OnDisable()
        {
            ActiveMagnetItems.Remove(this);
            if (hasBaseScale)
            {
                transform.localScale = baseLocalScale;
            }
        }

        private void OnDestroy()
        {
            ActiveMagnetItems.Remove(this);
        }

        public void SetBasePosition(Vector3 pos)
        {
            initialLocalPos = pos;
            transform.localPosition = pos;
            baseLocalScale = transform.localScale;
            hasBaseScale = true;
        }

        private void Update()
        {
            // Gentle hovering bobbing + pulse animation
            float newY = initialLocalPos.y + Mathf.Sin(Time.time * bobSpeed) * bobAmplitude;
            transform.localPosition = new Vector3(initialLocalPos.x, newY, initialLocalPos.z);
            if (hasBaseScale)
            {
                float pulse = 1f + Mathf.Sin(Time.time * 4.5f) * 0.06f;
                transform.localScale = new Vector3(baseLocalScale.x * pulse, baseLocalScale.y * pulse, baseLocalScale.z);
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            PlayerController player = other.GetComponentInParent<PlayerController>();
            if (player == null && other.CompareTag("Player"))
            {
                player = other.GetComponent<PlayerController>();
            }
            if (player == null && (other.name.Contains("Cat") || other.name.Contains("Player")))
            {
                player = PlayerController.Instance;
            }

            if (player != null)
            {
                Collect(player);
            }
        }

        public void Collect(PlayerController player)
        {
            if (player != null)
            {
                player.ActivateMagnet(PermanentUpgrades.GetMagnetDuration(duration));
            }

            AudioManager.Instance?.PlayMagnet();

            // Deactivate back into pool without allocations
            gameObject.SetActive(false);
        }
    }

    [RequireComponent(typeof(CircleCollider2D))]
    public class ShieldItem : MonoBehaviour
    {
        public static readonly List<ShieldItem> ActiveShieldItems = new List<ShieldItem>(16);

        [Tooltip("Duration in seconds that the protective Catnip Shield remains active.")]
        [SerializeField] private float duration = 8f;

        [Tooltip("Floating amplitude for gentle hover animation.")]
        [SerializeField] private float bobAmplitude = 0.08f;

        [Tooltip("Floating speed for gentle hover animation.")]
        [SerializeField] private float bobSpeed = 3.0f;

        private Vector3 initialLocalPos;
        private Vector3 baseLocalScale = Vector3.one;
        private bool hasBaseScale = false;
        private CircleCollider2D circleCollider;
        private static Sprite fallbackShieldSprite;

        public static Sprite GetOrCreateFallbackSprite()
        {
            if (fallbackShieldSprite != null) return fallbackShieldSprite;

            const int size = 32;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Clamp;

            float center = (size - 1) * 0.5f;
            Color clear = new Color(0f, 0f, 0f, 0f);
            Color rimCyan = new Color(0.22f, 0.96f, 1.0f, 0.95f);
            Color innerGlow = new Color(0.20f, 0.85f, 0.72f, 0.48f);
            Color starGold = new Color(0.85f, 1.0f, 0.98f, 0.95f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x - center;
                    float dy = y - center;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);

                    if (dist > 13.5f)
                    {
                        tex.SetPixel(x, y, clear);
                    }
                    else if (dist >= 11.2f)
                    {
                        tex.SetPixel(x, y, rimCyan);
                    }
                    else
                    {
                        // Specular highlight in top-left or central diamond star
                        bool highlight = (dx < -3f && dy > 3f && dist >= 7.5f && dist <= 9.8f);
                        bool centerStar = (Mathf.Abs(dx) + Mathf.Abs(dy) <= 4.2f);
                        tex.SetPixel(x, y, (highlight || centerStar) ? starGold : innerGlow);
                    }
                }
            }

            tex.Apply();
            fallbackShieldSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 64f);
            return fallbackShieldSprite;
        }

        private void Awake()
        {
            circleCollider = GetComponent<CircleCollider2D>();
            circleCollider.isTrigger = true;
            if (!hasBaseScale)
            {
                baseLocalScale = transform.localScale;
                hasBaseScale = true;
            }
        }

        private void OnEnable()
        {
            if (!ActiveShieldItems.Contains(this))
            {
                ActiveShieldItems.Add(this);
            }

            initialLocalPos = transform.localPosition;
            if (!hasBaseScale)
            {
                baseLocalScale = transform.localScale;
                hasBaseScale = true;
            }
            transform.localScale = baseLocalScale;
        }

        private void OnDisable()
        {
            ActiveShieldItems.Remove(this);
            if (hasBaseScale)
            {
                transform.localScale = baseLocalScale;
            }
        }

        private void OnDestroy()
        {
            ActiveShieldItems.Remove(this);
        }

        public void SetBasePosition(Vector3 pos)
        {
            initialLocalPos = pos;
            transform.localPosition = pos;
            baseLocalScale = transform.localScale;
            hasBaseScale = true;
        }

        private void Update()
        {
            float newY = initialLocalPos.y + Mathf.Sin(Time.time * bobSpeed) * bobAmplitude;
            transform.localPosition = new Vector3(initialLocalPos.x, newY, initialLocalPos.z);
            if (hasBaseScale)
            {
                float pulse = 1f + Mathf.Sin(Time.time * 4.5f) * 0.06f;
                transform.localScale = new Vector3(baseLocalScale.x * pulse, baseLocalScale.y * pulse, baseLocalScale.z);
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            PlayerController player = other.GetComponentInParent<PlayerController>();
            if (player == null && other.CompareTag("Player"))
            {
                player = other.GetComponent<PlayerController>();
            }
            if (player == null && (other.name.Contains("Cat") || other.name.Contains("Player")))
            {
                player = PlayerController.Instance;
            }

            if (player != null)
            {
                Collect(player);
            }
        }

        public void Collect(PlayerController player)
        {
            if (player != null)
            {
                player.ActivateShield(PermanentUpgrades.GetShieldDuration(duration));
            }

            AudioManager.Instance?.PlayShieldUp();
            FXManager.Instance?.EmitCoinSparkle(transform.position);

            // Deactivate back into pool without allocations
            gameObject.SetActive(false);
        }
    }
}
