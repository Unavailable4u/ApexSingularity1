using UnityEngine;

namespace ApexSingularity.UI
{
    /// <summary>
    /// A two-option choice shown side by side at the bottom of the screen (T-107): for example
    /// "Left click: Punch" and "E: Let go". It only DRAWS the options. The scene director
    /// reads the buttons and decides what happens, so this stays a simple UI piece.
    /// Placeholder look: it uses Unity's quick on-screen drawing (OnGUI), like SubtitleBox.
    /// </summary>
    [DisallowMultipleComponent]
    public class ChoicePrompt : MonoBehaviour
    {
        private string leftText = "";
        private string rightText = "";
        private bool shown;
        private float shownAtTime;
        private GUIStyle style;

        public void Show(string left, string right)
        {
            leftText = left ?? "";
            rightText = right ?? "";
            shown = true;
            shownAtTime = Time.unscaledTime;
        }

        public void Hide()
        {
            shown = false;
        }

        private void OnGUI()
        {
            if (!shown) return;

            if (style == null)
            {
                style = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, wordWrap = true };
            }
            int fontSize = Mathf.Max(16, Screen.height / 28);
            style.fontSize = fontSize;

            // Fade in quickly so the options do not pop.
            float fade = Mathf.Clamp01((Time.unscaledTime - shownAtTime) / 0.25f);

            float boxWidth = Screen.width * 0.24f;
            float boxHeight = fontSize * 2.6f;
            float gap = Screen.width * 0.03f;
            float y = Screen.height * 0.62f;
            float leftX = Screen.width * 0.5f - gap * 0.5f - boxWidth;
            float rightX = Screen.width * 0.5f + gap * 0.5f;

            DrawOption(new Rect(leftX, y, boxWidth, boxHeight), leftText, fade, new Color(1f, 0.45f, 0.4f));
            DrawOption(new Rect(rightX, y, boxWidth, boxHeight), rightText, fade, new Color(0.5f, 0.85f, 1f));
        }

        private void DrawOption(Rect box, string text, float fade, Color accent)
        {
            Color oldColor = GUI.color;
            float border = Mathf.Max(2f, style.fontSize * 0.1f);

            GUI.color = new Color(accent.r, accent.g, accent.b, 0.9f * fade);
            GUI.DrawTexture(box, Texture2D.whiteTexture);
            GUI.color = new Color(0.04f, 0.05f, 0.09f, 0.9f * fade);
            GUI.DrawTexture(new Rect(box.x + border, box.y + border, box.width - border * 2f, box.height - border * 2f), Texture2D.whiteTexture);
            GUI.color = oldColor;

            style.normal.textColor = new Color(1f, 1f, 1f, fade);
            GUI.Label(box, text, style);
        }
    }
}
