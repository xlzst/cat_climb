using System.Collections.Generic;
using UnityEngine;

namespace MyProject
{
    [RequireComponent(typeof(CircleCollider2D))]
    public class FishTreat : MonoBehaviour
    {
        public static readonly List<FishTreat> ActiveFishTreats = new List<FishTreat>(32);

        [Tooltip("The amount of fish coins awarded when collected.")]
        [SerializeField] private int coinValue = 1;

        [Tooltip("Whether this fish treat is a high-value golden fish (5x coins).")]
        [SerializeField] private bool isGolden = false;

        public bool IsGolden => isGolden;
        public int CoinValue => coinValue;

        [Tooltip("Floating amplitude for gentle hover animation.")]
        [SerializeField] private float bobAmplitude = 0.08f;

        [Tooltip("Floating speed for gentle hover animation.")]
        [SerializeField] private float bobSpeed = 3.5f;

        [Tooltip("Speed at which the treat flies toward the player when magnetized.")]
        [SerializeField] private float magnetPullSpeed = 18f;

        private Vector3 initialLocalPos;
        private Vector3 baseLocalScale = Vector3.one;
        private bool hasBaseScale = false;
        private CircleCollider2D circleCollider;
        private SpriteRenderer spriteRenderer;
        private bool isAttracted = false;
        private static Sprite cachedGoldFishSprite;
        public bool IsAttracted => isAttracted;

        private void Awake()
        {
            circleCollider = GetComponent<CircleCollider2D>();
            circleCollider.isTrigger = true;
            spriteRenderer = GetComponent<SpriteRenderer>();
            if (!hasBaseScale)
            {
                baseLocalScale = transform.localScale;
                hasBaseScale = true;
            }
        }

        private void OnEnable()
        {
            if (!ActiveFishTreats.Contains(this))
            {
                ActiveFishTreats.Add(this);
            }

            isAttracted = false;
            initialLocalPos = transform.localPosition;
            if (!hasBaseScale)
            {
                baseLocalScale = transform.localScale;
                hasBaseScale = true;
            }
            transform.localScale = baseLocalScale;
            if (spriteRenderer != null)
            {
                spriteRenderer.color = Color.white;
            }
        }

        private void OnDisable()
        {
            ActiveFishTreats.Remove(this);
            isAttracted = false;
            if (hasBaseScale)
            {
                transform.localScale = baseLocalScale;
            }
        }

        private void OnDestroy()
        {
            ActiveFishTreats.Remove(this);
        }

        public void SetBasePosition(Vector3 pos)
        {
            isAttracted = false;
            initialLocalPos = pos;
            transform.localPosition = pos;
            baseLocalScale = transform.localScale;
            hasBaseScale = true;
            if (spriteRenderer != null)
            {
                spriteRenderer.color = Color.white;
            }
        }

        public void SetGolden(bool golden, Sprite normalSp = null, Sprite goldSp = null)
        {
            isGolden = golden;
            coinValue = isGolden ? 5 : 1;

            if (spriteRenderer != null)
            {
                if (isGolden)
                {
                    if (goldSp != null)
                    {
                        spriteRenderer.sprite = goldSp;
                    }
                    else
                    {
                        if (cachedGoldFishSprite == null)
                        {
                            cachedGoldFishSprite = Resources.Load<Sprite>("FishTreat_Gold");
#if UNITY_EDITOR
                            if (cachedGoldFishSprite == null)
                            {
                                cachedGoldFishSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_MyProject/Sprites/FishTreat_Gold.png");
                            }
#endif
                        }
                        if (cachedGoldFishSprite != null)
                        {
                            spriteRenderer.sprite = cachedGoldFishSprite;
                        }
                    }
                    spriteRenderer.color = Color.white;
                }
                else
                {
                    if (normalSp != null)
                    {
                        spriteRenderer.sprite = normalSp;
                    }
                    spriteRenderer.color = Color.white;
                }
            }
        }

        public void StartAttraction()
        {
            isAttracted = true;
        }

        private void Update()
        {
            PlayerController player = PlayerController.Instance;

            // 1. If currently attracted by magnet, fly directly towards the player
            if (isAttracted)
            {
                if (player != null)
                {
                    FlyTowardsPlayer(player);
                }
                return;
            }

            // 2. Self-detect active magnet power-up on player within suction radius (paused during Fever)
            if (player != null && player.IsMagnetActive && !player.IsFeverActive)
            {
                float magnetRadius = player.MagnetRadius;
                float distSq = (player.transform.position - transform.position).sqrMagnitude;
                if (distSq <= magnetRadius * magnetRadius)
                {
                    isAttracted = true;
                    FlyTowardsPlayer(player);
                    return;
                }
            }

            // 3. Normal gentle idle hovering bobbing animation when not magnetized
            float newY = initialLocalPos.y + Mathf.Sin(Time.time * bobSpeed) * bobAmplitude;
            transform.localPosition = new Vector3(initialLocalPos.x, newY, initialLocalPos.z);

            if (isGolden && hasBaseScale)
            {
                float pulse = 1f + Mathf.Sin(Time.time * 5.2f) * 0.09f;
                transform.localScale = new Vector3(baseLocalScale.x * pulse, baseLocalScale.y * pulse, baseLocalScale.z);
            }
        }

        private void FlyTowardsPlayer(PlayerController player)
        {
            Vector3 targetPos = player.transform.position;
            float dist = Vector3.Distance(transform.position, targetPos);

            // If close enough to the cat, collect immediately
            if (dist <= 0.65f)
            {
                Collect();
                return;
            }

            // Accelerate speed dynamically so farther coins catch up quickly
            float effectiveSpeed = Mathf.Max(magnetPullSpeed, dist * 4.0f);
            transform.position = Vector3.MoveTowards(transform.position, targetPos, effectiveSpeed * Time.deltaTime);

            // Subtle magnetic sparkle glow
            if (spriteRenderer != null)
            {
                spriteRenderer.color = new Color(1f, 0.95f, 0.65f, 1f);
            }

            // Secondary check after moving this frame
            if (Vector3.Distance(transform.position, targetPos) <= 0.65f)
            {
                Collect();
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other.GetComponentInParent<PlayerController>() != null || other.CompareTag("Player") || other.name.Contains("Cat"))
            {
                Collect();
            }
        }

        public void Collect()
        {
            PlayerController player = PlayerController.Instance;
            bool wasFever = player != null && player.IsFeverActive;
            int multiplier = wasFever ? player.CoinMultiplier : 1;
            int awardedCoins = coinValue * multiplier;

            if (GameManager.Instance != null)
            {
                GameManager.Instance.AddCoins(awardedCoins);
            }

            if (isGolden)
            {
                string label = multiplier > 1 ? Loc.Format("floating_gold_2x", awardedCoins) : Loc.Format("floating_gold", awardedCoins);
                float scale = multiplier > 1 ? 1.48f : 1.35f;
                FXManager.Instance?.SpawnFloatingText(transform.position + Vector3.up * 0.35f, label, new Color(1f, 0.88f, 0.2f), scale);
                FXManager.Instance?.EmitCoinSparkle(transform.position);
                AudioManager.Instance?.PlayGoldenFish();
                Haptics.Medium();
            }
            else
            {
                string label = multiplier > 1 ? Loc.Format("floating_fish_2x", awardedCoins) : $"+{awardedCoins}";
                Color col = multiplier > 1 ? new Color(1f, 0.88f, 0.22f, 1f) : new Color(0.45f, 0.95f, 1f);
                float scale = multiplier > 1 ? 1.22f : 1.0f;
                FXManager.Instance?.SpawnFloatingText(transform.position + Vector3.up * 0.35f, label, col, scale);
                FXManager.Instance?.EmitCoinSparkle(transform.position);
                AudioManager.Instance?.PlayCoin();
                Haptics.Light();
            }

            if (!wasFever && player != null)
            {
                player.AddFeverFromFish(isGolden);
            }

            // Deactivate and return to pool without allocations
            gameObject.SetActive(false);
        }
    }
}
