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

        private void Update()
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

        public void TakeDamage()
        {
            Debug.Log($"[Enemy] {gameObject.name} took damage and was defeated!");

            int defeated = Mathf.Max(PlayerPrefs.GetInt("CatClimb_DefeatedEnemies", 0), SaveData.Current.lifetimeDefeatedEnemies) + 1;
            PlayerPrefs.SetInt("CatClimb_DefeatedEnemies", defeated);
            SaveData.Current.lifetimeDefeatedEnemies = defeated;
            SaveData.MarkDirty();

            GameManager.Instance?.RecordMouseDefeated();
            Haptics.Medium();
            AudioManager.Instance?.PlayEnemyDefeat();
            CameraFollowTarget.Instance?.AddTrauma(0.18f);
            FXManager.Instance?.SpawnFloatingText(transform.position + Vector3.up * 0.35f, "SMASH!", new Color(1f, 0.45f, 0.15f), 1.30f);
            FXManager.Instance?.EmitEnemyDefeat(transform.position);

            // Deactivate the enemy GameObject to recycle it back into the PlatformManager's pool
            gameObject.SetActive(false);
        }
    }
}
