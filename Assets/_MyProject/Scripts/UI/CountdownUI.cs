using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace MyProject.UI
{
    public class CountdownUI : MonoBehaviour
    {
        public static CountdownUI Instance { get; private set; }

        [Header("UI References")]
        [SerializeField] private GameObject countdownPanel;
        [SerializeField] private Text countdownText;

        private Coroutine countdownCoroutine;
        private Action onCountdownComplete;

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
            }
            else if (Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            EnsureUIHierarchy();
        }

        private void EnsureUIHierarchy()
        {
            if (countdownPanel == null)
            {
                Transform panelTr = transform.Find("CountdownPanel");
                if (panelTr != null)
                {
                    countdownPanel = panelTr.gameObject;
                }
                else
                {
                    countdownPanel = new GameObject("CountdownPanel", typeof(RectTransform), typeof(Image));
                    countdownPanel.transform.SetParent(transform, false);
                    RectTransform panelRt = countdownPanel.GetComponent<RectTransform>();
                    panelRt.anchorMin = Vector2.zero;
                    panelRt.anchorMax = Vector2.one;
                    panelRt.sizeDelta = Vector2.zero;

                    Image bgImg = countdownPanel.GetComponent<Image>();
                    bgImg.color = new Color(0.14f, 0.08f, 0.04f, 0.36f);
                }
            }

            if (countdownText == null && countdownPanel != null)
            {
                Transform txtTr = countdownPanel.transform.Find("CountdownText");
                if (txtTr != null)
                {
                    countdownText = txtTr.GetComponent<Text>();
                }
                else
                {
                    GameObject txtGo = new GameObject("CountdownText", typeof(RectTransform), typeof(Text));
                    txtGo.transform.SetParent(countdownPanel.transform, false);
                    RectTransform txtRt = txtGo.GetComponent<RectTransform>();
                    txtRt.anchorMin = new Vector2(0.5f, 0.5f);
                    txtRt.anchorMax = new Vector2(0.5f, 0.5f);
                    txtRt.pivot = new Vector2(0.5f, 0.5f);
                    txtRt.sizeDelta = new Vector2(600f, 240f);

                    countdownText = txtGo.GetComponent<Text>();
                    UIStyleKit.StyleHeaderText(countdownText, 120, UIStyleKit.AccentGold, TextAnchor.MiddleCenter, addShadow: true);
                }
            }

            if (countdownPanel != null)
            {
                countdownPanel.SetActive(false);
            }
        }

        public void StartCountdown(Action onComplete)
        {
            EnsureUIHierarchy();
            if (countdownText != null)
            {
                UIStyleKit.StyleHeaderText(countdownText, 120, UIStyleKit.AccentGold, TextAnchor.MiddleCenter, addShadow: true);
            }
            onCountdownComplete = onComplete;

            if (countdownCoroutine != null)
            {
                StopCoroutine(countdownCoroutine);
            }

            if (countdownPanel != null)
            {
                countdownPanel.SetActive(true);
            }

            countdownCoroutine = StartCoroutine(CountdownRoutine());
        }

        public void CancelCountdown()
        {
            if (countdownCoroutine != null)
            {
                StopCoroutine(countdownCoroutine);
                countdownCoroutine = null;
            }

            onCountdownComplete = null;
            if (countdownPanel != null)
            {
                countdownPanel.SetActive(false);
            }
        }

        private IEnumerator CountdownRoutine()
        {
            string[] beats = new string[] { "3", "2", "1", Loc.Get("countdown_go") };
            Color[] colors = new Color[]
            {
                UIStyleKit.AccentGold,
                new Color(1f, 0.72f, 0.28f, 1f),
                UIStyleKit.AccentMint,
                UIStyleKit.AccentMint
            };

            for (int i = 0; i < beats.Length; i++)
            {
                string text = beats[i];
                Color color = colors[i];
                bool isGo = (i == beats.Length - 1);

                if (countdownText != null)
                {
                    countdownText.text = text;
                    countdownText.color = color;
                }

                // Audio tick & haptics
                if (isGo)
                {
                    AudioManager.Instance?.PlayJump();
                    Haptics.Medium();
                }
                else
                {
                    AudioManager.Instance?.PlayClick();
                    Haptics.Light();
                }

                // Scale pop animation using unscaled time
                float duration = isGo ? 0.32f : 0.38f;
                float elapsed = 0f;
                Transform txtTransform = countdownText != null ? countdownText.transform : null;

                while (elapsed < duration)
                {
                    elapsed += Time.unscaledDeltaTime;
                    float t = Mathf.Clamp01(elapsed / duration);

                    if (txtTransform != null)
                    {
                        // Overshoot spring scale: 1.55 -> 1.0
                        float s = Mathf.Lerp(1.55f, 1.0f, Mathf.Sin(t * Mathf.PI * 0.5f));
                        txtTransform.localScale = Vector3.one * s;
                    }
                    yield return null;
                }
            }

            if (countdownPanel != null)
            {
                countdownPanel.SetActive(false);
            }

            countdownCoroutine = null;
            Action callback = onCountdownComplete;
            onCountdownComplete = null;
            callback?.Invoke();
        }
    }
}
