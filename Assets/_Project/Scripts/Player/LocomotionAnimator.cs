using UnityEngine;

namespace ApexSingularity.Player
{
    /// <summary>
    /// Makes a character play the right movement animation (stand, walk or run) by watching how fast
    /// its root object actually moves on the ground. It does not care WHO moves it: the player's
    /// controls and the scene director's scripted walking both work, because it only looks at the result.
    /// The Animator has a parameter called Speed (metres per second). A blend tree turns that number
    /// into Idle, Walk or Run (see the builder, AC_Mannequin).
    /// </summary>
    [DisallowMultipleComponent]
    public class LocomotionAnimator : MonoBehaviour
    {
        [Tooltip("The Animator on the mannequin. Filled in by the builder.")]
        public Animator animator;
        public string speedParameter = "Speed";
        [Tooltip("How quickly the Speed number follows the real speed. Higher = snappier.")]
        public float smoothing = 12f;

        private Vector3 lastPosition;
        private float smoothedSpeed;
        private int speedHash;
        private bool frozen;

        private void Awake()
        {
            speedHash = Animator.StringToHash(speedParameter);
            lastPosition = transform.position;
        }

        private void LateUpdate()
        {
            if (animator == null || frozen) return;

            float dt = Time.deltaTime;
            if (dt < 0.0001f) return; // the game is frozen for a hit-stop

            Vector3 moved = transform.position - lastPosition;
            moved.y = 0f; // falling or hopping is not walking
            lastPosition = transform.position;

            // A teleport (replay) would look like a huge speed for one frame, so cap it.
            float speed = Mathf.Min(moved.magnitude / dt, 12f);
            smoothedSpeed = Mathf.Lerp(smoothedSpeed, speed, 1f - Mathf.Exp(-smoothing * dt));
            animator.SetFloat(speedHash, smoothedSpeed);
        }

        /// <summary>Stop the animation where it is (used while a character is knocked down, until real fall animations exist).</summary>
        public void Freeze()
        {
            frozen = true;
            if (animator != null) animator.speed = 0f;
        }

        /// <summary>Start animating again, after a teleport or a fall.</summary>
        public void Unfreeze()
        {
            frozen = false;
            lastPosition = transform.position;
            smoothedSpeed = 0f;
            if (animator != null)
            {
                animator.speed = 1f;
                animator.SetFloat(Animator.StringToHash(speedParameter), 0f);
            }
        }
    }
}
