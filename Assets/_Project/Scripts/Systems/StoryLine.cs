using UnityEngine;

namespace ApexSingularity.Systems
{
    /// <summary>
    /// One line of spoken or shown text. Story text lives in these data files, not in code
    /// (see docs/CONVENTIONS.md), so you can reword a line in the Inspector without touching a script.
    /// Create a new one: right-click in the Project window, Create > Apex Singularity > Story Line.
    /// </summary>
    [CreateAssetMenu(menuName = "Apex Singularity/Story Line", fileName = "Line_New")]
    public class StoryLine : ScriptableObject
    {
        [Tooltip("Who says it, for example Woman or Messenger.")]
        public string speaker = "";

        [TextArea(1, 4)]
        public string text = "";

        [Tooltip("How long the line stays on screen, in seconds.")]
        public float seconds = 2.5f;
    }
}
