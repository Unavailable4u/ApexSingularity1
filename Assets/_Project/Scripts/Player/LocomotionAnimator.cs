using UnityEngine;

namespace ApexSingularity.Player
{
    /// <summary>
    /// Makes a character play the right movement animation (stand, walk or run) by watching how fast
    /// its root object actually moves on the ground. It does not care WHO moves it: the player's
    /// controls and the scene director's scripted walking both work, because it only looks at the result.
    /// The Animator has a parameter called Speed (metres per second). A blend tree turns that number
    /// into Idle, Walk or Run (see the builder, AC_Mannequin).
    /// It also starts the punch clip (PlayPunch) and keeps the hips over the root (see keepHipsOverRoot).
    /// </summary>
    [DisallowMultipleComponent]
    public class LocomotionAnimator : MonoBehaviour
    {
        [Tooltip("The Animator on the mannequin. Filled in by the builder.")]
        public Animator animator;
        public string speedParameter = "Speed";
        [Tooltip("How quickly the Speed number follows the real speed. Higher = snappier.")]
        public float smoothing = 12f;

        [Header("Punch")]
        [Tooltip("The trigger in AC_Mannequin that starts the punch.")]
        public string punchTrigger = "Punch";
        [Tooltip("The name of the punch clip, used to read how long it lasts.")]
        public string punchClipName = "Punch_Cross";
        [Tooltip("Used if the clip cannot be found.")]
        public float fallbackPunchSeconds = 0.8f;

        [Header("Body position")]
        [Tooltip("Keeps the hips straight over the character's root. Run and walk clips sway the body from side to side or drift it forward, so it looks like it zigzags next to the spot the scripts move. Off during the punch, which needs the hip movement.")]
        public bool keepHipsOverRoot = true;

        private Vector3 lastPosition;
        private float smoothedSpeed;
        private int speedHash;
        private int punchHash;
        private bool frozen;
        private Transform hips;

        private void Awake()
        {
            speedHash = Animator.StringToHash(speedParameter);
            punchHash = Animator.StringToHash(punchTrigger);
            lastPosition = transform.position;
        }

        private void Start()
        {
            if (animator != null) hips = animator.GetBoneTransform(HumanBodyBones.Hips);
        }

        private void LateUpdate()
        {
            // LateUpdate runs after the Animator has posed the body, so this is the last word on the hips.
            KeepHipsOverRoot();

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

        // Puts the hips back over the middle of the body's own root, sideways and forward (their height is left alone).
        private void KeepHipsOverRoot()
        {
            if (!keepHipsOverRoot || animator == null || hips == null) return;
            if (animator.GetCurrentAnimatorStateInfo(0).IsName("Punch")) return;

            Transform body = animator.transform;
            Vector3 local = body.InverseTransformPoint(hips.position);
            hips.position = body.TransformPoint(new Vector3(0f, local.y, 0f));
        }

        /// <summary>Starts the punch animation. Returns how long the clip lasts, in seconds.</summary>
        public float PlayPunch()
        {
            if (animator == null) return fallbackPunchSeconds;
            animator.ResetTrigger(punchHash);
            animator.SetTrigger(punchHash);
            return PunchSeconds();
        }

        /// <summary>How long the punch clip lasts (read from the Animator, so a new clip is picked up by itself).</summary>
        public float PunchSeconds()
        {
            if (animator == null || animator.runtimeAnimatorController == null) return fallbackPunchSeconds;
            foreach (AnimationClip clip in animator.runtimeAnimatorController.animationClips)
            {
                if (clip.name == punchClipName) return clip.length;
            }
            return fallbackPunchSeconds;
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
