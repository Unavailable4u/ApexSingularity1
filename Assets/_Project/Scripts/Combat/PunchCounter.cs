using UnityEngine;

namespace ApexSingularity.Combat
{
    /// <summary>
    /// Counts the punches that have landed on the thief (T-105).
    /// The story punches count too: two story punches plus the player's first = 3 landed.
    /// The screen shows only the number, never the limit, because the messenger is the one
    /// who tells the player how many more punches are too many.
    /// Placeholder look: it uses Unity's quick on-screen drawing (OnGUI), like SubtitleBox.
    /// </summary>
    [DisallowMultipleComponent]
    public class PunchCounter : MonoBehaviour
    {
        [Tooltip("Show the number on screen. The director switches this on when the player's turn starts.")]
        public bool visible;

        public int Landed { get; private set; }

        private float lastPunchTime = -10f;
        private GUIStyle style;

        public void Register()
        {
            Landed++;
            lastPunchTime = Time.unscaledTime;
        }

        public void ResetCount()
        {
            Landed = 0;
            visible = false;
        }

        private void OnGUI()
        {
            if (!visible) return;

            if (style == null)
            {
                style = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleRight };
            }

            // The number grows for a moment each time a punch lands, then settles back.
            float pop = Mathf.Clamp01(1f - (Time.unscaledTime - lastPunchTime) / 0.35f);
            int baseSize = Mathf.Max(16, Screen.height / 28);
            style.fontSize = Mathf.RoundToInt(baseSize * (1f + 0.6f * pop));
            style.normal.textColor = Color.Lerp(Color.white, new Color(1f, 0.35f, 0.3f), pop);

            Rect area = new Rect(Screen.width - 320f - 24f, 20f, 320f, baseSize * 2.4f);
            GUI.Label(area, "PUNCHES  " + Landed, style);
        }
    }
}
