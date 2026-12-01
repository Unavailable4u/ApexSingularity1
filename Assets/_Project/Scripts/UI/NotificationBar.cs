using UnityEngine;

namespace ApexSingularity.UI
{
    /// <summary>
    /// The messenger's notification bar (T-106), in the style of the system windows in Solo Leveling:
    /// a dark blue panel with a glowing blue frame that drops in from the top of the screen.
    /// In the alley it warns the player that two more punches will kill the thief.
    /// Placeholder look: it uses Unity's quick on-screen drawing (OnGUI), like SubtitleBox,
    /// so it needs no Canvas or setup. The proper messenger window comes with T-108.
    /// </summary>
    [DisallowMultipleComponent]
    public class NotificationBar : MonoBehaviour
    {
        [Tooltip("Seconds the bar takes to slide in.")]
        public float slideSeconds = 0.35f;

        private string title = "";
        private string body = "";
        private bool shown;
        private float shownAtTime;
        private float hideAtTime; // 0 = stays until Hide() is called

        private GUIStyle titleStyle;
        private GUIStyle bodyStyle;

        /// <summary>Show the bar (or swap its words if it is already up). If seconds is 0 or less it stays until Hide() is called.</summary>
        public void Show(string titleText, string bodyText, float seconds)
        {
            title = titleText ?? "";
            body = bodyText ?? "";
            // If the bar is already up, only the words change. It does not slide in a second time.
            if (!shown) shownAtTime = Time.unscaledTime;
            shown = true;
            hideAtTime = seconds > 0f ? Time.unscaledTime + seconds : 0f;
        }

        public void Hide()
        {
            shown = false;
        }

        private void OnGUI()
        {
            if (!shown) return;
            if (hideAtTime > 0f && Time.unscaledTime >= hideAtTime)
            {
                shown = false;
                return;
            }

            int fontSize = Mathf.Max(14, Screen.height / 30);
            if (titleStyle == null)
            {
                titleStyle = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft };
                bodyStyle = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft, wordWrap = true };
            }
            titleStyle.fontSize = Mathf.RoundToInt(fontSize * 0.8f);
            bodyStyle.fontSize = fontSize;

            // Slide in from above the screen edge, slowing down as it arrives.
            float slide = Mathf.Clamp01((Time.unscaledTime - shownAtTime) / Mathf.Max(0.01f, slideSeconds));
            float eased = 1f - (1f - slide) * (1f - slide);

            float width = Screen.width * 0.5f;
            float height = fontSize * 4.2f;
            float restY = Screen.height * 0.1f;
            float x = (Screen.width - width) * 0.5f;
            float y = Mathf.Lerp(-height, restY, eased);
            Rect panel = new Rect(x, y, width, height);

            Color oldColor = GUI.color;

            // Soft glow behind the frame, pulsing slowly.
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 3f);
            float glow = fontSize * 0.5f;
            GUI.color = new Color(0.25f, 0.6f, 1f, 0.10f + 0.12f * pulse);
            GUI.DrawTexture(new Rect(panel.x - glow, panel.y - glow, panel.width + glow * 2f, panel.height + glow * 2f), Texture2D.whiteTexture);

            // The frame, then the dark blue panel inside it.
            float border = Mathf.Max(2f, fontSize * 0.1f);
            GUI.color = new Color(0.45f, 0.8f, 1f, 0.9f);
            GUI.DrawTexture(panel, Texture2D.whiteTexture);
            GUI.color = new Color(0.03f, 0.07f, 0.16f, 0.92f);
            GUI.DrawTexture(new Rect(panel.x + border, panel.y + border, panel.width - border * 2f, panel.height - border * 2f), Texture2D.whiteTexture);
            GUI.color = oldColor;

            // Small header on top, the message under it.
            titleStyle.normal.textColor = new Color(0.55f, 0.85f, 1f);
            bodyStyle.normal.textColor = Color.white;
            float pad = fontSize;
            if (!string.IsNullOrEmpty(title))
            {
                GUI.Label(new Rect(panel.x + pad, panel.y + fontSize * 0.3f, panel.width - pad * 2f, fontSize * 1.2f), "[ " + title + " ]", titleStyle);
            }
            GUI.Label(new Rect(panel.x + pad, panel.y + fontSize * 1.5f, panel.width - pad * 2f, panel.height - fontSize * 1.7f), body, bodyStyle);
        }
    }
}
