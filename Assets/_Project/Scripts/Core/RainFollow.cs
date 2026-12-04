using UnityEngine;

namespace ApexSingularity.Core
{
    /// <summary>
    /// Keeps the "near rain" emitter around the camera, so streaks of rain always cross the lens, however the camera moves.
    /// Why: the thick, close rain in the reference photos is what makes a storm feel heavy. The drops themselves stay in the world
    /// (they are spawned in world space), only the spawning box moves with the camera, so nothing looks glued to the lens.
    /// Added by AlleyRain. Runs after the cutscene camera has moved.
    /// </summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(1100)]
    public class RainFollow : MonoBehaviour
    {
        [Tooltip("The camera to follow. Empty = the camera tagged MainCamera.")]
        public Transform target;

        private void LateUpdate()
        {
            if (target == null)
            {
                Camera main = Camera.main;
                if (main == null) return;
                target = main.transform;
            }

            // Follow the position and only the left-right turn of the camera, so the box stays level when the camera looks down.
            transform.position = target.position;
            transform.rotation = Quaternion.Euler(0f, target.eulerAngles.y, 0f);
        }
    }
}
