using UnityEngine;
using MyProject.UI;

namespace MyProject
{
    public class FloatingWorldText : MonoBehaviour
    {
        private TextMesh textMesh;
        private MeshRenderer meshRenderer;
        private Color baseColor = Color.white;
        private float targetScale = 1.0f;
        private float lifetime = 0.70f;
        private float elapsed = 0f;
        private Vector3 startPos;

        private void Awake()
        {
            EnsureComponents();
        }

        private void EnsureComponents()
        {
            if (textMesh == null)
            {
                textMesh = GetComponent<TextMesh>();
                if (textMesh == null)
                {
                    textMesh = gameObject.AddComponent<TextMesh>();
                }
                textMesh.fontSize = 28;
                textMesh.characterSize = 0.08f;
                textMesh.anchor = TextAnchor.MiddleCenter;
                textMesh.alignment = TextAlignment.Center;
                textMesh.fontStyle = FontStyle.Bold;
            }

            if (meshRenderer == null)
            {
                meshRenderer = GetComponent<MeshRenderer>();
                if (meshRenderer != null)
                {
                    meshRenderer.sortingOrder = 30; // Above game world objects, below UI Canvas
                }
            }

            SyncFontMaterial();
        }

        private void SyncFontMaterial()
        {
            if (textMesh == null) return;
            Font activeFont = UIStyleKit.GetDisplayFont();
            if (activeFont != null && textMesh.font != activeFont)
            {
                textMesh.font = activeFont;
                if (meshRenderer != null && activeFont.material != null)
                {
                    meshRenderer.sharedMaterial = activeFont.material;
                }
            }
        }

        public void Spawn(Vector3 pos, string text, Color color, float scale = 1.0f)
        {
            EnsureComponents();
            startPos = pos;
            transform.position = pos;
            baseColor = color;
            targetScale = scale;
            elapsed = 0f;

            if (textMesh != null)
            {
                textMesh.text = text;
                textMesh.color = color;
            }
            transform.localScale = Vector3.one * (scale * 0.6f);
            gameObject.SetActive(true);
        }

        private void Update()
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / lifetime);

            // Upward float with gentle deceleration
            transform.position = startPos + new Vector3(0f, Mathf.Sin(t * Mathf.PI * 0.5f) * 1.15f, 0f);

            // Snappy scale pop (0.6 -> 1.25 -> 1.0)
            float s;
            if (t < 0.2f)
            {
                s = Mathf.Lerp(0.6f, 1.25f, t / 0.2f);
            }
            else if (t < 0.45f)
            {
                s = Mathf.Lerp(1.25f, 1.0f, (t - 0.2f) / 0.25f);
            }
            else
            {
                s = 1.0f;
            }
            transform.localScale = Vector3.one * (s * targetScale);

            // Smooth fade-out in latter half
            if (t > 0.45f)
            {
                float alphaT = (t - 0.45f) / 0.55f;
                if (textMesh != null)
                {
                    textMesh.color = new Color(baseColor.r, baseColor.g, baseColor.b, baseColor.a * (1f - alphaT));
                }
            }

            if (t >= 1f)
            {
                gameObject.SetActive(false);
            }
        }
    }
}
