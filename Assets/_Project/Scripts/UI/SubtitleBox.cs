using UnityEngine;

namespace ApexSingularity.UI
{
    /// <summary>
    /// A simple subtitle strip at the bottom of the screen.
    /// Placeholder: it uses Unity's quick on-screen drawing (OnGUI) so it needs no Canvas or setup.
    /// It will be replaced by the proper TextMeshPro HUD when we build the messenger window (T-108).
    /// </summary>
    [DisallowMultipleComponent]
    public class SubtitleBox : MonoBehaviour
    {
        private string speaker = "";
        private string text = "";
        private float hideAtTime;
        private string promptText = "";

        private GUIStyle speakerStyle;
        private GUIStyle textStyle;
        private GUIStyle promptStyle;

        public void Show(string speakerName, string line, float seconds)
        {
            speaker = speakerName ?? "";
            text = line ?? "";
            hideAtTime = Time.time + seconds;
        }

        public void Clear()
        {
            text = "";
        }

        /// <summary>A big pulsing message in the middle of the screen that stays until HidePrompt (for "Left click to punch").</summary>
        public void ShowPrompt(string message)
        {
            promptText = message ?? "";
        }

        public void HidePrompt()
        {
            promptText = "";
        }

        private void OnGUI()
        {
            DrawPrompt();
            DrawSubtitle();
        }

        private void DrawPrompt()
        {
            if (string.IsNullOrEmpty(promptText)) return;

            if (promptStyle == null)
            {
                promptStyle = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold };
            }
            // Set every frame, because the prompt once jumped to the left corner. No word wrap and left
            // alignment, and the centring is done by hand below, so nothing depends on style alignment.
            promptStyle.alignment = TextAnchor.UpperLeft;
            promptStyle.wordWrap = false;
            promptStyle.fontSize = Mathf.Max(18, Screen.height / 22);

            // Slow pulse so the eye is drawn to it.
            float pulse = 0.65f + 0.35f * Mathf.Sin(Time.unscaledTime * 4f);
            promptStyle.normal.textColor = new Color(1f, 1f, 1f, pulse);

            // Measure the text, then put its box in the exact middle of the screen.
            Vector2 size = promptStyle.CalcSize(new GUIContent(promptText));
            Rect area = new Rect((Screen.width - size.x) * 0.5f, Screen.height * 0.62f, size.x + 4f, size.y);
            GUI.Label(area, promptText, promptStyle);
        }

        private void DrawSubtitle()
        {
            if (string.IsNullOrEmpty(text) || Time.time >= hideAtTime) return;

            int fontSize = Mathf.Max(14, Screen.height / 32);
            if (speakerStyle == null)
            {
                speakerStyle = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, alignment = TextAnchor.LowerCenter };
                textStyle = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.UpperCenter, wordWrap = true };
            }
            speakerStyle.fontSize = fontSize;
            textStyle.fontSize = fontSize;

            float boxHeight = fontSize * 3.6f;
            Rect box = new Rect(Screen.width * 0.2f, Screen.height - boxHeight - Screen.height * 0.06f, Screen.width * 0.6f, boxHeight);

            // Dark strip behind the text so it stays readable over the rain.
            Color oldColor = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, 0.55f);
            GUI.DrawTexture(box, Texture2D.whiteTexture);
            GUI.color = oldColor;

            Rect speakerRect = new Rect(box.x, box.y + fontSize * 0.2f, box.width, fontSize * 1.4f);
            Rect textRect = new Rect(box.x + fontSize, box.y + fontSize * 1.6f, box.width - fontSize * 2f, box.height - fontSize * 1.6f);
            speakerStyle.normal.textColor = new Color(1f, 0.8f, 0.5f);
            textStyle.normal.textColor = Color.white;
            if (!string.IsNullOrEmpty(speaker))
            {
                GUI.Label(speakerRect, speaker, speakerStyle);
            }
            GUI.Label(textRect, text, textStyle);
        }
    }
}
