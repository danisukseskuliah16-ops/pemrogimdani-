using System.Collections.Generic;
using UnityEngine;

namespace DaniGame.UI
{
    public class FloatingTextItem
    {
        public string text;
        public Vector3 worldPosition;
        public Color color;
        public float duration;
        public float timer;
        public float floatSpeed;

        public FloatingTextItem(string text, Vector3 worldPos, Color color, float duration = 1.0f, float speed = 1.2f)
        {
            this.text = text;
            this.worldPosition = worldPos;
            this.color = color;
            this.duration = duration;
            this.timer = 0f;
            this.floatSpeed = speed;
        }
    }

    public class FloatingTextManager : MonoBehaviour
    {
        public static FloatingTextManager Instance { get; private set; }

        private static List<FloatingTextItem> activeTexts = new List<FloatingTextItem>();
        private GUIStyle textStyle;
        private GUIStyle shadowStyle;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            activeTexts.Clear();
        }

        public static void ClearAll()
        {
            activeTexts.Clear();
        }

        public static void ShowText(string text, Vector3 worldPos, Color color, float duration = 1.0f)
        {
            // Add slight random offset to prevent overlap
            Vector3 offsetPos = worldPos + new Vector3(Random.Range(-0.3f, 0.3f), Random.Range(-0.1f, 0.2f), 0);
            activeTexts.Add(new FloatingTextItem(text, offsetPos, color, duration));
        }

        private void Update()
        {
            for (int i = activeTexts.Count - 1; i >= 0; i--)
            {
                var item = activeTexts[i];
                item.timer += Time.deltaTime;
                item.worldPosition += Vector3.up * (item.floatSpeed * Time.deltaTime);

                if (item.timer >= item.duration)
                {
                    activeTexts.RemoveAt(i);
                }
            }
        }

        private void OnGUI()
        {
            if (activeTexts.Count == 0 || Camera.main == null) return;

            InitStyles();

            foreach (var item in activeTexts)
            {
                Vector3 screenPos = Camera.main.WorldToScreenPoint(item.worldPosition);
                if (screenPos.z < 0) continue; // Behind camera

                float alpha = Mathf.Clamp01(1f - (item.timer / item.duration));
                Color textColor = item.color;
                textColor.a = alpha;

                Color shadowColor = Color.black;
                shadowColor.a = alpha * 0.8f;

                float guiY = Screen.height - screenPos.y;
                Rect rect = new Rect(screenPos.x - 100, guiY - 20, 200, 40);

                shadowStyle.normal.textColor = shadowColor;
                GUI.Label(new Rect(rect.x + 1, rect.y + 1, rect.width, rect.height), item.text, shadowStyle);

                textStyle.normal.textColor = textColor;
                GUI.Label(rect, item.text, textStyle);
            }
        }

        private void InitStyles()
        {
            if (textStyle == null)
            {
                textStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 18,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleCenter
                };

                shadowStyle = new GUIStyle(textStyle);
            }
        }
    }
}
