using System.IO;
using UnityEngine;

namespace MyProject
{
    public class Enemy : MonoBehaviour
    {
        private Vector3 baseLocalPos;
        private Vector3 baseLocalScale = Vector3.one;
        private bool hasBaseTransform = false;
        private float idlePhase = 0f;

        private void Awake()
        {
            idlePhase = Random.Range(0f, Mathf.PI * 2f);
            CaptureBaseTransformIfUnset();
        }

        private void OnEnable()
        {
            CaptureBaseTransformIfUnset();
            if (hasBaseTransform)
            {
                transform.localPosition = baseLocalPos;
                transform.localScale = baseLocalScale;
            }
        }

        private void OnDisable()
        {
            if (hasBaseTransform)
            {
                transform.localPosition = baseLocalPos;
                transform.localScale = baseLocalScale;
            }
        }

        private void CaptureBaseTransformIfUnset()
        {
            if (!hasBaseTransform)
            {
                baseLocalPos = transform.localPosition;
                baseLocalScale = transform.localScale;
                hasBaseTransform = true;
            }
        }

        public void SetBaseTransform(Vector3 localPos, Vector3 localScale)
        {
            baseLocalPos = localPos;
            baseLocalScale = localScale;
            hasBaseTransform = true;
            transform.localPosition = localPos;
            transform.localScale = localScale;
        }

        protected virtual void Update()
        {
            if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameState.Playing)
            {
                return;
            }

            CaptureBaseTransformIfUnset();

            float t = Time.time * 4.5f + idlePhase;
            float hop = Mathf.Abs(Mathf.Sin(t)) * 0.09f * Mathf.Abs(baseLocalScale.y);
            float scurryX = Mathf.Sin(t * 0.5f) * 0.03f * Mathf.Abs(baseLocalScale.x);
            transform.localPosition = new Vector3(baseLocalPos.x + scurryX, baseLocalPos.y + hop, baseLocalPos.z);

            float squashY = 1f + Mathf.Sin(t * 2f) * 0.06f;
            float squashX = 1f - Mathf.Sin(t * 2f) * 0.05f;
            transform.localScale = new Vector3(baseLocalScale.x * squashX, baseLocalScale.y * squashY, baseLocalScale.z);
        }

        protected void RecordEnemyDefeatProgress()
        {
            int defeated = Mathf.Max(PlayerPrefs.GetInt("CatClimb_DefeatedEnemies", 0), SaveData.Current.lifetimeDefeatedEnemies) + 1;
            PlayerPrefs.SetInt("CatClimb_DefeatedEnemies", defeated);
            SaveData.Current.lifetimeDefeatedEnemies = defeated;
            SaveData.MarkDirty();

            GameManager.Instance?.RecordMouseDefeated();
        }

        public virtual void TakeDamage()
        {
            Debug.Log($"[Enemy] {gameObject.name} took damage and was defeated!");

            RecordEnemyDefeatProgress();
            Haptics.Medium();
            AudioManager.Instance?.PlayEnemyDefeat();
            CameraFollowTarget.Instance?.AddTrauma(0.18f);
            FXManager.Instance?.SpawnFloatingText(transform.position + Vector3.up * 0.35f, "SMASH!", new Color(1f, 0.45f, 0.15f), 1.30f);
            FXManager.Instance?.EmitEnemyDefeat(transform.position);

            // Deactivate the enemy GameObject to recycle it back into the PlatformManager's pool
            gameObject.SetActive(false);
        }
    }

    /// <summary>
    /// Altitude-unlocked flying rooftop enemy (50m+). Patrols horizontally across the tower,
    /// flaps 2-frame pixel wings, and grants bonus Fish Coins, Fever charge, and an air pogo bounce when slashed.
    /// </summary>
    public class FlyingCrow : Enemy
    {
        public const float CROW_WORLD_SCALE = 0.52f;
        public const float CROW_LOCAL_COLLIDER_RADIUS = 0.48f;

        private static Sprite wingUpSprite;
        private static Sprite wingDownSprite;

        private float patrolMinX = -2.0f;
        private float patrolMaxX = 2.0f;
        private float patrolSpeed = 1.6f;
        private float baseY = 0f;
        private int moveDir = 1;
        private float bobPhase = 0f;
        private float flapTimer = 0f;
        private bool wingUp = true;
        private SpriteRenderer spriteRenderer;

        public int MoveDirection => moveDir;
        public float PatrolSpeed => patrolSpeed;

        public static Sprite GetOrCreateWingUpSprite()
        {
            if (wingUpSprite != null) return wingUpSprite;

            string[] rows =
            {
                "........................",
                "......OOOO..............",
                ".....OWWWWO.............",
                "....OWWWWWWO............",
                "...OWWBBBBWWO...........",
                "...OBBBBBBBBO...........",
                "....OBBBBBBBBO.OOOO.....",
                "....OBBBBBBBBBOOBBBO....",
                "..OOOBBBBBBBBBBOBEEBO...",
                ".OBBBBBBBBBBBBBBBBBOGGO.",
                "OOBBBBBBBBBBBBBBBBOGGGGO",
                ".OOBBBBBBBBBBBBBBBBBOOO.",
                "..OOOBBBBBBBBBBBBBBO....",
                ".....OOBBBBBBBBBBBO.....",
                ".......OOBBBBBBBBO......",
                ".........OOOOOO.O.O.....",
                "................O.O.....",
                "........................",
                "........................",
                "........................",
                "........................",
                "........................",
                "........................",
                "........................"
            };
            wingUpSprite = LoadCrowFrameSprite("EnemyCrow_Up", rows);
            return wingUpSprite;
        }

        public static Sprite GetOrCreateWingDownSprite()
        {
            if (wingDownSprite != null) return wingDownSprite;

            string[] rows =
            {
                "........................",
                "........................",
                "........................",
                "........................",
                "...............OOOO.....",
                "..............OBBBBO....",
                "..OO.........OBBBEBOO...",
                ".OBBBOOOOOOOOBBBBBOGGO..",
                "OOBBBBBBBBBBBBBBBOGGGGGO",
                ".OOBBBBBBBBBBBBBBBBBOOO.",
                "..OOOBBBBBBBBBBBBBBO....",
                "....OBBBBBBBBBBBBO......",
                "....OBBWWWWWWBBBO.......",
                ".....OWWWWWWWWO.........",
                "......OWWWWWWO..........",
                ".......OOOOOO...........",
                "........................",
                "........................",
                "........................",
                "........................",
                "........................",
                "........................",
                "........................",
                "........................"
            };
            wingDownSprite = LoadCrowFrameSprite("EnemyCrow_Down", rows);
            return wingDownSprite;
        }

        private static Sprite LoadCrowFrameSprite(string resourceName, string[] fallbackRows)
        {
            Sprite loaded = Resources.Load<Sprite>(resourceName);
            if (loaded != null) return loaded;

#if UNITY_EDITOR
            loaded = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>($"Assets/_MyProject/Resources/{resourceName}.png");
            if (loaded != null) return loaded;

            string fullPath = Path.Combine(Application.dataPath, "_MyProject/Resources", resourceName + ".png");
            if (File.Exists(fullPath))
            {
                byte[] bytes = File.ReadAllBytes(fullPath);
                Texture2D diskTex = new Texture2D(2, 2, TextureFormat.RGBA32, false)
                {
                    filterMode = FilterMode.Point,
                    wrapMode = TextureWrapMode.Clamp
                };
                if (ImageConversion.LoadImage(diskTex, bytes))
                {
                    diskTex.filterMode = FilterMode.Point;
                    diskTex.wrapMode = TextureWrapMode.Clamp;
                    return Sprite.Create(diskTex, new Rect(0, 0, diskTex.width, diskTex.height), new Vector2(0.5f, 0.5f), 100f);
                }
            }
#endif

            return BuildCrowSprite(fallbackRows);
        }

        private static Sprite BuildCrowSprite(string[] rows)
        {
            const int grid = 24;
            const int scale = 2;
            int size = grid * scale;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };

            Color clear = new Color(0f, 0f, 0f, 0f);
            Color outline = new Color(0.08f, 0.08f, 0.12f, 1f);
            Color body = new Color(0.15f, 0.17f, 0.27f, 1f);
            Color wingHighlight = new Color(0.32f, 0.37f, 0.54f, 1f);
            Color beakGold = new Color(0.96f, 0.71f, 0.10f, 1f);
            Color eyeAmber = new Color(1.0f, 0.88f, 0.36f, 1f);

            for (int r = 0; r < grid; r++)
            {
                string line = r < rows.Length ? rows[r] : "";
                int gy = grid - 1 - r;
                for (int gx = 0; gx < grid; gx++)
                {
                    char ch = gx < line.Length ? line[gx] : '.';
                    Color col = ch switch
                    {
                        'O' => outline,
                        'B' => body,
                        'W' => wingHighlight,
                        'G' => beakGold,
                        'E' => eyeAmber,
                        _ => clear
                    };

                    for (int dy = 0; dy < scale; dy++)
                    {
                        for (int dx = 0; dx < scale; dx++)
                        {
                            tex.SetPixel(gx * scale + dx, gy * scale + dy, col);
                        }
                    }
                }
            }

            tex.Apply(false, false);
            // 48px at 37.5 PPU = 1.28 world units @ scale 1.0 (0.6656 @ CROW_WORLD_SCALE = 0.52f)
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 37.5f);
        }

        public void ConfigurePatrol(float spawnY, float minX, float maxX, float speed, int startDir)
        {
            spriteRenderer = GetComponent<SpriteRenderer>();
            if (spriteRenderer == null)
            {
                spriteRenderer = gameObject.AddComponent<SpriteRenderer>();
            }
            spriteRenderer.sprite = GetOrCreateWingUpSprite();
            spriteRenderer.color = Color.white;
            spriteRenderer.sortingOrder = 6;

            CircleCollider2D triggerCol = GetComponent<CircleCollider2D>();
            if (triggerCol == null)
            {
                triggerCol = gameObject.AddComponent<CircleCollider2D>();
            }
            triggerCol.isTrigger = true;
            triggerCol.radius = CROW_LOCAL_COLLIDER_RADIUS;

            int enemyLayerIdx = LayerMask.NameToLayer("Enemy");
            if (enemyLayerIdx != -1)
            {
                gameObject.layer = enemyLayerIdx;
            }

            baseY = spawnY;
            patrolMinX = Mathf.Min(minX, maxX);
            patrolMaxX = Mathf.Max(minX, maxX);
            patrolSpeed = Mathf.Max(0.2f, speed);
            moveDir = startDir >= 0 ? 1 : -1;

            float startX = moveDir > 0 ? patrolMinX : patrolMaxX;
            transform.position = new Vector3(startX, spawnY, 0f);
            transform.localScale = new Vector3(CROW_WORLD_SCALE, CROW_WORLD_SCALE, 1f);
            SetBaseTransform(transform.localPosition, transform.localScale);
            spriteRenderer.flipX = (moveDir < 0);

            bobPhase = Random.Range(0f, Mathf.PI * 2f);
            flapTimer = 0f;
            wingUp = true;

            gameObject.SetActive(true);
        }

        protected override void Update()
        {
            if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameState.Playing)
            {
                return;
            }

            StepPatrol(Time.deltaTime);
        }

        public void StepPatrol(float dt)
        {
            if (dt <= 0f) return;

            if (spriteRenderer == null)
            {
                spriteRenderer = GetComponent<SpriteRenderer>();
            }

            float nextX = transform.position.x + moveDir * patrolSpeed * dt;
            if (nextX >= patrolMaxX)
            {
                nextX = patrolMaxX;
                moveDir = -1;
            }
            else if (nextX <= patrolMinX)
            {
                nextX = patrolMinX;
                moveDir = 1;
            }

            bobPhase += dt * 5.2f;
            float nextY = baseY + Mathf.Sin(bobPhase) * 0.16f;
            transform.position = new Vector3(nextX, nextY, transform.position.z);

            if (spriteRenderer != null)
            {
                spriteRenderer.flipX = (moveDir < 0);
                flapTimer += dt;
                if (flapTimer >= 0.16f)
                {
                    flapTimer -= 0.16f;
                    wingUp = !wingUp;
                    spriteRenderer.sprite = wingUp ? GetOrCreateWingUpSprite() : GetOrCreateWingDownSprite();
                }
            }
        }

        public override void TakeDamage()
        {
            Debug.Log($"[FlyingCrow] {gameObject.name} was slashed!");

            RecordEnemyDefeatProgress();

            PlayerController player = PlayerController.Instance;
            int coins = PlayerController.CROW_BASE_COIN_REWARD * (player != null ? player.CoinMultiplier : 1);
            if (player != null)
            {
                player.OnFlyingCrowSlashed(applyAirBounce: true);
            }
            else
            {
                GameManager.Instance?.AddCoins(coins);
            }

            Haptics.Medium();
            AudioManager.Instance?.PlayEnemyDefeat();
            CameraFollowTarget.Instance?.AddTrauma(0.20f);
            FXManager.Instance?.SpawnFloatingText(
                transform.position + Vector3.up * 0.40f,
                Loc.Format("floating_crow_slash", coins),
                new Color(1f, 0.85f, 0.22f, 1f),
                1.35f);
            FXManager.Instance?.EmitEnemyDefeat(transform.position);
            FXManager.Instance?.SpawnRingPulse(
                transform.position,
                new Color(1f, 0.72f, 0.25f, 0.9f),
                0.25f,
                1.35f,
                0.22f);

            gameObject.SetActive(false);
        }
    }
}
