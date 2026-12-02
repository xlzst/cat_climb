using UnityEngine;

namespace MyProject
{
    public class FXManager : MonoBehaviour
    {
        public static FXManager Instance
        {
            get
            {
                if (instance == null)
                {
                    if (!Application.isPlaying)
                    {
                        return null;
                    }
                    instance = Object.FindFirstObjectByType<FXManager>();
                    if (instance == null)
                    {
                        GameObject go = new GameObject("FXManager");
                        instance = go.AddComponent<FXManager>();
                    }
                }
                return instance;
            }
            private set => instance = value;
        }
        private static FXManager instance;

        [Header("Particle Systems")]
        private ParticleSystem jumpDustPS;
        private ParticleSystem coinSparklePS;
        private ParticleSystem debrisPS;
        private ParticleSystem deathBurstPS;
        private ParticleSystem softPuffPS;

        [Header("Floating World Text & Pooled FX")]
        private readonly System.Collections.Generic.List<FloatingWorldText> floatingTextPool = new System.Collections.Generic.List<FloatingWorldText>(16);
        private readonly System.Collections.Generic.List<ClawSlashEntry> clawSlashPool = new System.Collections.Generic.List<ClawSlashEntry>(4);
        private readonly System.Collections.Generic.List<RingPulseEntry> ringPulsePool = new System.Collections.Generic.List<RingPulseEntry>(4);

        private static Sprite sharedClawSlashSprite;
        private static Sprite sharedRingPulseSprite;

        private void Awake()
        {
            if (instance == null)
            {
                instance = this;
            }
            CleanupFXChildren();
            InitializeParticleSystems();
            InitializeFloatingTextPool();
            InitializeFXSpritePools();
        }

        public static void CleanupOrphanedEditorFXObjects()
        {
            FXManager[] managers = Object.FindObjectsByType<FXManager>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < managers.Length; i++)
            {
                if (managers[i] != null)
                {
                    managers[i].CleanupFXChildren();
                }
            }
        }

        public void CleanupFXChildren()
        {
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                Transform child = transform.GetChild(i);
                if (child == null) continue;
                string childName = child.name;
                if (childName.StartsWith("RingPulseFX_") || childName.StartsWith("ClawSlashFX_"))
                {
                    if (Application.isPlaying)
                    {
                        Destroy(child.gameObject);
                    }
                    else
                    {
                        DestroyImmediate(child.gameObject);
                    }
                }
            }
        }

        private void InitializeFloatingTextPool()
        {
            for (int i = 0; i < 8; i++)
            {
                GameObject textGo = new GameObject($"FloatingTextItem_{i}");
                textGo.hideFlags = HideFlags.DontSave;
                textGo.transform.SetParent(transform, false);
                FloatingWorldText item = textGo.AddComponent<FloatingWorldText>();
                textGo.SetActive(false);
                floatingTextPool.Add(item);
            }
        }

        private void InitializeFXSpritePools()
        {
            for (int i = 0; i < 4; i++)
            {
                clawSlashPool.Add(CreateClawSlashEntry(i));
                ringPulsePool.Add(CreateRingPulseEntry(i));
            }
        }

        private ClawSlashEntry CreateClawSlashEntry(int index)
        {
            GameObject go = new GameObject($"ClawSlashFX_{index}");
            go.hideFlags = HideFlags.DontSave;
            go.transform.SetParent(transform, false);
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sortingOrder = 18;
            go.SetActive(false);
            return new ClawSlashEntry
            {
                go = go,
                tr = go.transform,
                sr = sr,
                active = false
            };
        }

        private RingPulseEntry CreateRingPulseEntry(int index)
        {
            GameObject go = new GameObject($"RingPulseFX_{index}");
            go.hideFlags = HideFlags.DontSave;
            go.transform.SetParent(transform, false);
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sortingOrder = 17;
            go.SetActive(false);
            return new RingPulseEntry
            {
                go = go,
                tr = go.transform,
                sr = sr,
                active = false
            };
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;

            for (int i = 0; i < clawSlashPool.Count; i++)
            {
                ClawSlashEntry entry = clawSlashPool[i];
                if (entry == null || !entry.active) continue;
                if (entry.go == null)
                {
                    entry.active = false;
                    continue;
                }

                entry.elapsed += dt;
                float t = Mathf.Clamp01(entry.elapsed / ClawSlashEntry.Duration);
                entry.tr.position = entry.startPos + new Vector3(entry.dir * 0.28f * t, 0f, 0f);
                float s = Mathf.Lerp(0.75f, 1.18f, t);
                entry.tr.localScale = new Vector3(s, s, 1f);
                if (entry.sr != null)
                {
                    entry.sr.color = new Color(1f, 1f, 1f, 1f - (t * t));
                }
                if (t >= 1f)
                {
                    entry.active = false;
                    entry.go.SetActive(false);
                }
            }

            for (int i = 0; i < ringPulsePool.Count; i++)
            {
                RingPulseEntry entry = ringPulsePool[i];
                if (entry == null || !entry.active) continue;
                if (entry.go == null)
                {
                    entry.active = false;
                    continue;
                }

                entry.elapsed += dt;
                float t = Mathf.Clamp01(entry.elapsed / entry.duration);
                float ease = 1f - Mathf.Pow(1f - t, 2f);
                float s = Mathf.Lerp(entry.startScale, entry.endScale, ease);
                entry.tr.localScale = new Vector3(s, s, 1f);
                if (entry.sr != null)
                {
                    entry.sr.color = new Color(entry.baseColor.r, entry.baseColor.g, entry.baseColor.b, entry.baseColor.a * (1f - t));
                }
                if (t >= 1f)
                {
                    entry.active = false;
                    entry.go.SetActive(false);
                }
            }
        }

        private void OnDestroy()
        {
            if (instance == this)
            {
                instance = null;
            }
        }

        private void InitializeParticleSystems()
        {
            jumpDustPS = CreateParticleSystem("JumpDustFX", new Color(0.95f, 0.95f, 0.95f, 0.75f), 0.12f, 0.28f, false);
            coinSparklePS = CreateParticleSystem("CoinSparkleFX", new Color(1f, 0.88f, 0.25f, 0.95f), 0.15f, 0.45f, true);
            debrisPS = CreateParticleSystem("PlatformDebrisFX", new Color(0.92f, 0.65f, 0.38f, 0.9f), 0.14f, 0.5f, false);
            deathBurstPS = CreateParticleSystem("DeathBurstFX", new Color(1f, 0.35f, 0.35f, 1f), 0.18f, 0.48f, true, 0.6f, 18);
            softPuffPS = CreateParticleSystem("SoftPuffFX", new Color(0.96f, 0.96f, 0.96f, 0.78f), 0.15f, 0.38f, false, -0.15f, 16);
        }

        private ParticleSystem CreateParticleSystem(string name, Color baseColor, float startSize, float lifetime, bool isSparkle, float customGravity = float.NaN, int sortingOrder = 15)
        {
            Transform existing = transform.Find(name);
            if (existing != null)
            {
                return existing.GetComponent<ParticleSystem>();
            }

            GameObject go = new GameObject(name);
            go.hideFlags = HideFlags.DontSave;
            go.transform.SetParent(transform, false);

            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.startLifetime = lifetime;
            main.startSpeed = isSparkle ? 3.5f : 2.2f;
            main.startSize = startSize;
            main.startColor = baseColor;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 120;
            main.gravityModifier = float.IsNaN(customGravity) ? (isSparkle ? 0.3f : 1.2f) : customGravity;

            var emission = ps.emission;
            emission.enabled = false;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.15f;

            var colorOverLifetime = ps.colorOverLifetime;
            colorOverLifetime.enabled = true;
            Gradient grad = new Gradient();
            grad.SetKeys(
                new GradientColorKey[] { new GradientColorKey(baseColor, 0f), new GradientColorKey(baseColor, 0.7f), new GradientColorKey(Color.white, 1f) },
                new GradientAlphaKey[] { new GradientAlphaKey(baseColor.a, 0f), new GradientAlphaKey(baseColor.a, 0.6f), new GradientAlphaKey(0f, 1f) }
            );
            colorOverLifetime.color = grad;

            var sizeOverLifetime = ps.sizeOverLifetime;
            sizeOverLifetime.enabled = true;
            AnimationCurve curve = new AnimationCurve();
            curve.AddKey(0f, 1.2f);
            curve.AddKey(1f, 0f);
            sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, curve);

            ParticleSystemRenderer renderer = go.GetComponent<ParticleSystemRenderer>();
            Shader shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default") ?? Shader.Find("Sprites/Default");
            if (shader != null)
            {
                renderer.material = new Material(shader);
            }
            renderer.sortingOrder = sortingOrder;

            return ps;
        }

        public void EmitJumpDust(Vector3 position, Vector2 normal)
        {
            if (jumpDustPS == null) return;
            jumpDustPS.transform.position = position;

            ParticleSystem.EmitParams emitParams = new ParticleSystem.EmitParams
            {
                position = position,
                applyShapeToPosition = true,
                startColor = new Color(0.92f, 0.92f, 0.95f, 0.75f)
            };

            int count = 6;
            for (int i = 0; i < count; i++)
            {
                float angle = Random.Range(-45f, 45f) * Mathf.Deg2Rad;
                Vector2 dir = Quaternion.Euler(0, 0, angle * Mathf.Rad2Deg) * normal;
                emitParams.velocity = dir * Random.Range(1.2f, 2.5f);
                jumpDustPS.Emit(emitParams, 1);
            }
        }

        public void EmitCoinSparkle(Vector3 position)
        {
            if (coinSparklePS == null) return;
            coinSparklePS.transform.position = position;

            ParticleSystem.EmitParams emitParams = new ParticleSystem.EmitParams
            {
                position = position,
                startColor = new Color(1f, 0.9f, 0.3f, 1f)
            };

            int count = 12;
            for (int i = 0; i < count; i++)
            {
                float angle = (i * 360f / count + Random.Range(-15f, 15f)) * Mathf.Deg2Rad;
                Vector2 dir = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                emitParams.velocity = dir * Random.Range(2.0f, 4.5f);
                coinSparklePS.Emit(emitParams, 1);
            }
        }

        public void EmitPlatformDebris(Vector3 position, Vector3 platformScale)
        {
            if (debrisPS == null) return;
            debrisPS.transform.position = position;

            ParticleSystem.EmitParams emitParams = new ParticleSystem.EmitParams
            {
                applyShapeToPosition = true,
                startColor = new Color(0.95f, 0.68f, 0.42f, 0.9f)
            };

            float spreadX = platformScale.x * 0.5f;
            int count = 10;
            for (int i = 0; i < count; i++)
            {
                Vector3 p = position + new Vector3(Random.Range(-spreadX, spreadX), Random.Range(-0.1f, 0.1f), 0f);
                emitParams.position = p;
                emitParams.velocity = new Vector2(Random.Range(-1.5f, 1.5f), Random.Range(1.0f, 3.0f));
                debrisPS.Emit(emitParams, 1);
            }
        }

        public void EmitDeathBurst(Vector3 position)
        {
            if (deathBurstPS == null) return;
            deathBurstPS.transform.position = position;

            Color[] palette =
            {
                new Color(1f, 0.25f, 0.28f, 1f),
                new Color(1f, 0.88f, 0.25f, 1f),
                new Color(1f, 1f, 1f, 1f)
            };

            int count = 18;
            for (int i = 0; i < count; i++)
            {
                float angle = (i * 360f / count + Random.Range(-12f, 12f)) * Mathf.Deg2Rad;
                Vector2 dir = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                ParticleSystem.EmitParams ep = new ParticleSystem.EmitParams
                {
                    position = position,
                    velocity = dir * Random.Range(2.8f, 5.8f),
                    startColor = palette[i % palette.Length],
                    startSize = Random.Range(0.14f, 0.24f)
                };
                deathBurstPS.Emit(ep, 1);
            }
        }

        public void EmitFallPuff(Vector3 position)
        {
            if (softPuffPS == null) return;
            softPuffPS.transform.position = position;

            int count = 12;
            for (int i = 0; i < count; i++)
            {
                float angle = Random.Range(-55f, 55f);
                Vector2 dir = Quaternion.Euler(0f, 0f, angle) * Vector2.up;
                ParticleSystem.EmitParams ep = new ParticleSystem.EmitParams
                {
                    position = position + new Vector3(Random.Range(-0.28f, 0.28f), 0f, 0f),
                    velocity = dir * Random.Range(1.4f, 3.4f),
                    startColor = new Color(0.98f, 0.95f, 0.90f, 0.85f),
                    startSize = Random.Range(0.14f, 0.22f)
                };
                softPuffPS.Emit(ep, 1);
            }
        }

        public void EmitEnemyDefeat(Vector3 position)
        {
            if (softPuffPS != null)
            {
                softPuffPS.transform.position = position;
                for (int i = 0; i < 8; i++)
                {
                    float angle = (i * 45f + Random.Range(-15f, 15f)) * Mathf.Deg2Rad;
                    Vector2 dir = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                    ParticleSystem.EmitParams ep = new ParticleSystem.EmitParams
                    {
                        position = position,
                        velocity = dir * Random.Range(1.2f, 2.6f),
                        startColor = new Color(0.96f, 0.94f, 0.90f, 0.85f),
                        startSize = Random.Range(0.15f, 0.22f)
                    };
                    softPuffPS.Emit(ep, 1);
                }
            }

            if (deathBurstPS != null)
            {
                deathBurstPS.transform.position = position;
                for (int i = 0; i < 10; i++)
                {
                    float angle = (i * 36f + Random.Range(-12f, 12f)) * Mathf.Deg2Rad;
                    Vector2 dir = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                    ParticleSystem.EmitParams ep = new ParticleSystem.EmitParams
                    {
                        position = position,
                        velocity = dir * Random.Range(2.4f, 4.6f),
                        startColor = (i % 2 == 0) ? new Color(1f, 0.55f, 0.18f, 1f) : new Color(1f, 0.90f, 0.28f, 1f),
                        startSize = Random.Range(0.12f, 0.20f)
                    };
                    deathBurstPS.Emit(ep, 1);
                }
            }
        }

        public void EmitWallSlideDust(Vector3 position, Vector2 wallNormal)
        {
            if (softPuffPS == null) return;
            softPuffPS.transform.position = position;

            int count = Random.Range(2, 4);
            for (int i = 0; i < count; i++)
            {
                float angle = Random.Range(-30f, 30f);
                Vector2 dir = Quaternion.Euler(0f, 0f, angle) * wallNormal.normalized;
                ParticleSystem.EmitParams ep = new ParticleSystem.EmitParams
                {
                    position = position + new Vector3(0f, Random.Range(-0.10f, 0.10f), 0f),
                    velocity = dir * Random.Range(0.7f, 1.5f),
                    startColor = new Color(0.92f, 0.92f, 0.96f, 0.65f),
                    startSize = Random.Range(0.08f, 0.13f),
                    startLifetime = 0.24f
                };
                softPuffPS.Emit(ep, 1);
            }
        }

        public void EmitCrackChips(Vector3 position, Vector3 platformScale)
        {
            if (debrisPS == null) return;
            debrisPS.transform.position = position;

            float spreadX = Mathf.Max(0.15f, platformScale.x * 0.45f);
            for (int i = 0; i < 5; i++)
            {
                ParticleSystem.EmitParams ep = new ParticleSystem.EmitParams
                {
                    position = position + new Vector3(Random.Range(-spreadX, spreadX), -0.08f, 0f),
                    velocity = new Vector2(Random.Range(-0.9f, 0.9f), Random.Range(-0.4f, 0.6f)),
                    startColor = (i % 2 == 0) ? new Color(0.78f, 0.54f, 0.32f, 0.95f) : new Color(0.94f, 0.72f, 0.45f, 0.95f),
                    startSize = Random.Range(0.08f, 0.13f),
                    startLifetime = 0.34f
                };
                debrisPS.Emit(ep, 1);
            }
        }

        public void EmitShieldBreak(Vector3 position)
        {
            if (deathBurstPS != null)
            {
                deathBurstPS.transform.position = position;
                int count = 16;
                for (int i = 0; i < count; i++)
                {
                    float angle = (i * 360f / count + Random.Range(-10f, 10f)) * Mathf.Deg2Rad;
                    Vector2 dir = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                    ParticleSystem.EmitParams ep = new ParticleSystem.EmitParams
                    {
                        position = position,
                        velocity = dir * Random.Range(2.8f, 5.2f),
                        startColor = (i % 2 == 0) ? new Color(0.30f, 0.96f, 1f, 1f) : new Color(0.88f, 1f, 1f, 1f),
                        startSize = Random.Range(0.12f, 0.20f)
                    };
                    deathBurstPS.Emit(ep, 1);
                }
            }

            SpawnRingPulse(position, new Color(0.30f, 0.96f, 1f, 0.95f), 0.35f, 1.85f, 0.28f);
        }

        public void EmitReviveBurst(Vector3 position)
        {
            if (coinSparklePS != null)
            {
                coinSparklePS.transform.position = position;
                int count = 18;
                for (int i = 0; i < count; i++)
                {
                    float angle = (i * 360f / count + Random.Range(-10f, 10f)) * Mathf.Deg2Rad;
                    Vector2 dir = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                    ParticleSystem.EmitParams ep = new ParticleSystem.EmitParams
                    {
                        position = position,
                        velocity = dir * Random.Range(2.2f, 4.8f) + Vector2.up * 0.8f,
                        startColor = (i % 2 == 0) ? new Color(1f, 0.92f, 0.35f, 1f) : new Color(0.35f, 0.96f, 1f, 1f),
                        startSize = Random.Range(0.13f, 0.21f)
                    };
                    coinSparklePS.Emit(ep, 1);
                }
            }

            SpawnRingPulse(position, new Color(1f, 0.92f, 0.35f, 0.95f), 0.30f, 2.10f, 0.36f);
        }

        public void EmitRecordCelebration(Vector3 centerPos, float width = 4.2f)
        {
            if (coinSparklePS == null) return;
            coinSparklePS.transform.position = centerPos;

            Color[] confetti =
            {
                new Color(1f, 0.88f, 0.22f, 1f),
                new Color(0.32f, 0.94f, 1f, 1f),
                new Color(1f, 0.42f, 0.55f, 1f),
                new Color(0.42f, 0.96f, 0.55f, 1f),
                new Color(0.88f, 0.42f, 1f, 1f)
            };

            float halfW = width * 0.5f;
            int count = 28;
            for (int i = 0; i < count; i++)
            {
                Vector3 pos = centerPos + new Vector3(Random.Range(-halfW, halfW), Random.Range(-0.15f, 0.2f), 0f);
                ParticleSystem.EmitParams ep = new ParticleSystem.EmitParams
                {
                    position = pos,
                    velocity = new Vector2(Random.Range(-1.8f, 1.8f), Random.Range(2.0f, 5.0f)),
                    startColor = confetti[i % confetti.Length],
                    startSize = Random.Range(0.13f, 0.22f),
                    startLifetime = 0.65f
                };
                coinSparklePS.Emit(ep, 1);
            }
        }

        public void EmitBiomeBurst(Vector3 centerPos, Color accentColor)
        {
            if (coinSparklePS == null) return;
            coinSparklePS.transform.position = centerPos;

            Color bright = new Color(accentColor.r, accentColor.g, accentColor.b, 1f);
            int count = 18;
            for (int i = 0; i < count; i++)
            {
                Vector3 pos = centerPos + new Vector3(Random.Range(-2.1f, 2.1f), Random.Range(-0.4f, 0.4f), 0f);
                ParticleSystem.EmitParams ep = new ParticleSystem.EmitParams
                {
                    position = pos,
                    velocity = new Vector2(Random.Range(-0.8f, 0.8f), Random.Range(1.5f, 3.6f)),
                    startColor = (i % 3 == 0) ? Color.white : bright,
                    startSize = Random.Range(0.12f, 0.20f),
                    startLifetime = 0.55f
                };
                coinSparklePS.Emit(ep, 1);
            }
        }

        public void EmitFeverActivation(Vector3 position)
        {
            if (coinSparklePS != null)
            {
                coinSparklePS.transform.position = position;
                Color[] palette =
                {
                    new Color(1f, 0.88f, 0.22f, 1f),
                    new Color(0.33f, 0.88f, 0.61f, 1f),
                    new Color(0.95f, 0.44f, 0.35f, 1f),
                    Color.white
                };

                const int count = 24;
                for (int i = 0; i < count; i++)
                {
                    float angle = (i * 360f / count + Random.Range(-10f, 10f)) * Mathf.Deg2Rad;
                    Vector2 dir = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                    ParticleSystem.EmitParams ep = new ParticleSystem.EmitParams
                    {
                        position = position,
                        velocity = dir * Random.Range(2.6f, 6.0f),
                        startColor = palette[i % palette.Length],
                        startSize = Random.Range(0.14f, 0.24f),
                        startLifetime = 0.55f
                    };
                    coinSparklePS.Emit(ep, 1);
                }
            }

            SpawnRingPulse(position, new Color(1f, 0.86f, 0.20f, 0.96f), 0.35f, 2.55f, 0.36f);
            SpawnRingPulse(position, new Color(0.35f, 0.96f, 0.72f, 0.90f), 0.25f, 1.95f, 0.28f);
        }

        public void EmitFeverTrailSparkle(Vector3 position)
        {
            if (coinSparklePS == null) return;
            coinSparklePS.transform.position = position;

            Color[] palette =
            {
                new Color(1f, 0.88f, 0.24f, 1f),
                new Color(0.96f, 0.45f, 0.36f, 1f),
                new Color(0.34f, 0.92f, 0.65f, 1f)
            };

            int colorOffset = Time.frameCount % palette.Length;
            for (int i = 0; i < 2; i++)
            {
                ParticleSystem.EmitParams ep = new ParticleSystem.EmitParams
                {
                    position = position + new Vector3(Random.Range(-0.22f, 0.22f), Random.Range(-0.18f, 0.12f), 0f),
                    velocity = new Vector2(Random.Range(-0.75f, 0.75f), Random.Range(-1.4f, -0.35f)),
                    startColor = palette[(colorOffset + i) % palette.Length],
                    startSize = Random.Range(0.09f, 0.15f),
                    startLifetime = 0.30f
                };
                coinSparklePS.Emit(ep, 1);
            }
        }

        public void SpawnClawSlash(Vector3 position, float dirX)
        {
            ClawSlashEntry available = null;
            for (int i = 0; i < clawSlashPool.Count; i++)
            {
                if (clawSlashPool[i] != null && !clawSlashPool[i].active && clawSlashPool[i].go != null)
                {
                    available = clawSlashPool[i];
                    break;
                }
            }
            if (available == null)
            {
                available = CreateClawSlashEntry(clawSlashPool.Count);
                clawSlashPool.Add(available);
            }
            available.Play(position, dirX, GetOrCreateClawSlashSprite());
        }

        public void SpawnRingPulse(Vector3 position, Color color, float startScale, float endScale, float duration)
        {
            RingPulseEntry available = null;
            for (int i = 0; i < ringPulsePool.Count; i++)
            {
                if (ringPulsePool[i] != null && !ringPulsePool[i].active && ringPulsePool[i].go != null)
                {
                    available = ringPulsePool[i];
                    break;
                }
            }
            if (available == null)
            {
                available = CreateRingPulseEntry(ringPulsePool.Count);
                ringPulsePool.Add(available);
            }
            available.Play(position, color, startScale, endScale, duration, GetOrCreateRingPulseSprite());
        }

        private static Sprite GetOrCreateClawSlashSprite()
        {
            if (sharedClawSlashSprite != null) return sharedClawSlashSprite;

            const int size = 32;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };

            Color clear = new Color(0f, 0f, 0f, 0f);
            Color outerCol = new Color(0.55f, 0.94f, 1.0f, 0.90f);
            Color coreCol = new Color(1.0f, 1.0f, 1.0f, 1.0f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    tex.SetPixel(x, y, clear);
                }
            }

            // Draw 3 sweeping crescent claw arcs (facing right by default)
            int[] yOffsets = { -7, 0, 7 };
            for (int c = 0; c < yOffsets.Length; c++)
            {
                int oy = yOffsets[c];
                for (int step = 0; step <= 20; step++)
                {
                    float t = step / 20f; // 0..1 top to bottom of arc
                    float arcAngle = Mathf.Lerp(-0.95f, 0.95f, t);
                    float cx = 10f + Mathf.Cos(arcAngle) * 14f;
                    float cy = 16f + oy + Mathf.Sin(arcAngle) * 7f;
                    float thickness = Mathf.Sin(t * Mathf.PI) * 1.9f + 0.5f;

                    int minX = Mathf.Max(0, Mathf.FloorToInt(cx - thickness));
                    int maxX = Mathf.Min(size - 1, Mathf.CeilToInt(cx + thickness));
                    int minY = Mathf.Max(0, Mathf.FloorToInt(cy - thickness));
                    int maxY = Mathf.Min(size - 1, Mathf.CeilToInt(cy + thickness));

                    for (int py = minY; py <= maxY; py++)
                    {
                        for (int px = minX; px <= maxX; px++)
                        {
                            float d = Mathf.Sqrt((px - cx) * (px - cx) + (py - cy) * (py - cy));
                            if (d <= thickness)
                            {
                                tex.SetPixel(px, py, d <= thickness * 0.55f ? coreCol : outerCol);
                            }
                        }
                    }
                }
            }

            tex.Apply();
            sharedClawSlashSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 32f);
            return sharedClawSlashSprite;
        }

        private static Sprite GetOrCreateRingPulseSprite()
        {
            if (sharedRingPulseSprite != null) return sharedRingPulseSprite;

            const int size = 48;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };

            float center = (size - 1) * 0.5f;
            Color clear = new Color(0f, 0f, 0f, 0f);
            Color rimOuter = new Color(1f, 1f, 1f, 0.85f);
            Color rimCore = new Color(1f, 1f, 1f, 1f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x - center;
                    float dy = y - center;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    if (dist >= 18.5f && dist <= 22.5f)
                    {
                        tex.SetPixel(x, y, (dist >= 19.5f && dist <= 21.5f) ? rimCore : rimOuter);
                    }
                    else
                    {
                        tex.SetPixel(x, y, clear);
                    }
                }
            }

            tex.Apply();
            sharedRingPulseSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 32f);
            return sharedRingPulseSprite;
        }

        public void SpawnFloatingText(Vector3 position, string text, Color color, float scale = 1.0f)
        {
            FloatingWorldText available = null;
            for (int i = 0; i < floatingTextPool.Count; i++)
            {
                if (floatingTextPool[i] != null && !floatingTextPool[i].gameObject.activeSelf)
                {
                    available = floatingTextPool[i];
                    break;
                }
            }

            if (available == null)
            {
                GameObject textGo = new GameObject($"FloatingTextItem_{floatingTextPool.Count}");
                textGo.hideFlags = HideFlags.DontSave;
                textGo.transform.SetParent(transform, false);
                available = textGo.AddComponent<FloatingWorldText>();
                floatingTextPool.Add(available);
            }

            available.Spawn(position, text, color, scale);
        }

        private sealed class ClawSlashEntry
        {
            public GameObject go;
            public Transform tr;
            public SpriteRenderer sr;
            public Vector3 startPos;
            public float dir;
            public float elapsed;
            public bool active;
            public const float Duration = 0.14f;

            public void Play(Vector3 pos, float dirX, Sprite sp)
            {
                if (go == null || sr == null || tr == null) return;
                dir = (dirX < 0f) ? -1f : 1f;
                startPos = pos;
                elapsed = 0f;
                active = true;
                sr.sprite = sp;
                sr.flipX = dir < 0f;
                sr.color = Color.white;
                tr.position = pos;
                tr.localScale = Vector3.one * 0.75f;
                go.SetActive(true);
            }
        }

        private sealed class RingPulseEntry
        {
            public GameObject go;
            public Transform tr;
            public SpriteRenderer sr;
            public Color baseColor;
            public float startScale;
            public float endScale;
            public float duration;
            public float elapsed;
            public bool active;

            public void Play(Vector3 pos, Color color, float sScale, float eScale, float dur, Sprite sp)
            {
                if (go == null || sr == null || tr == null) return;
                baseColor = color;
                startScale = sScale;
                endScale = eScale;
                duration = Mathf.Max(0.05f, dur);
                elapsed = 0f;
                active = true;
                sr.sprite = sp;
                sr.color = baseColor;
                tr.position = pos;
                tr.localScale = Vector3.one * startScale;
                go.SetActive(true);
            }
        }
    }
}
