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
    /// Poses: PlayFall (Death01), PlaySit (Sitting_Idle_Loop) and PlayStandUp (Sitting_Exit) take the body
    /// out of the walking blend for a while. EndPose or ResetPose brings it back.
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

        [Header("Poses (fall, sit, stand up)")]
        [Tooltip("Names of the states in AC_Mannequin (the builder creates them).")]
        public string locomotionState = "Locomotion";
        public string fallState = "Fall";
        public string sitState = "Sit";
        public string standUpState = "StandUp";
        [Tooltip("The trigger for the punch on the upper-body layer, used while sitting.")]
        public string seatPunchTrigger = "SeatPunch";
        [Tooltip("Clip names, used to read how long they last.")]
        public string fallClipName = "Death01";
        public string standUpClipName = "Sitting_Exit";
        [Tooltip("Seconds to blend into a pose.")]
        public float poseBlendSeconds = 0.15f;

        [Header("Body position")]
        [Tooltip("Keeps the hips straight over the character's root. Run and walk clips sway the body from side to side or drift it forward, so it looks like it zigzags next to the spot the scripts move. Off during the punch, which needs the hip movement.")]
        public bool keepHipsOverRoot = true;

        private Vector3 lastPosition;
        private float smoothedSpeed;
        private int speedHash;
        private int punchHash;
        private bool frozen;
        private bool posed;   // a fall, sit or stand-up is playing (the hips must move freely)
        private bool seated;  // punches use the upper-body layer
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
            if (!keepHipsOverRoot || animator == null || hips == null || posed) return;
            if (animator.GetCurrentAnimatorStateInfo(0).IsName("Punch")) return;

            Transform body = animator.transform;
            Vector3 local = body.InverseTransformPoint(hips.position);
            hips.position = body.TransformPoint(new Vector3(0f, local.y, 0f));
        }

        /// <summary>Starts the punch animation. Returns how long the clip lasts, in seconds.</summary>
        public float PlayPunch()
        {
            if (animator == null) return fallbackPunchSeconds;
            // Sitting: only the arms punch (upper-body layer), the legs stay seated.
            int trigger = punchHash;
            if (seated && HasParameter(seatPunchTrigger)) trigger = Animator.StringToHash(seatPunchTrigger);
            animator.ResetTrigger(trigger);
            animator.SetTrigger(trigger);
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

        /// <summary>Where the hips are in the world right now (used to put a sitting character exactly on a seat).</summary>
        public Vector3 HipsPosition
        {
            get { return hips != null ? hips.position : transform.position; }
        }

        /// <summary>Where a bone of the skeleton is in the world right now (for example the chest of a character lying on the ground).</summary>
        public bool TryGetBonePosition(HumanBodyBones bone, out Vector3 position)
        {
            Transform found = animator != null ? animator.GetBoneTransform(bone) : null;
            position = found != null ? found.position : transform.position;
            return found != null;
        }

        /// <summary>Starts the fall (Death01). Returns how long the whole clip lasts, or 0 if there is no fall state (capsule fallback).</summary>
        public float PlayFall()
        {
            if (!StartPose(fallState)) return 0f;
            return ClipSeconds(fallClipName, 2f);
        }

        /// <summary>Plays the held fall backwards, which is a get-up (the library has no get-up clip). Returns how long it takes.</summary>
        public float PlayGetUp(float speedMultiplier)
        {
            if (animator == null) return 0f;
            float fraction = Mathf.Clamp01(animator.GetCurrentAnimatorStateInfo(0).normalizedTime);
            frozen = false;
            posed = true;
            animator.speed = -Mathf.Abs(speedMultiplier);
            return ClipSeconds(fallClipName, 2f) * fraction / Mathf.Abs(speedMultiplier);
        }

        /// <summary>Sit down (Sitting_Idle_Loop). Returns false if there is no sit state.</summary>
        public bool PlaySit()
        {
            if (!StartPose(sitState)) return false;
            seated = true;
            return true;
        }

        /// <summary>Get up from sitting (Sitting_Exit). Returns how long it lasts, or 0 if there is no such state.</summary>
        public float PlayStandUp()
        {
            seated = false;
            if (!StartPose(standUpState)) return 0f;
            return ClipSeconds(standUpClipName, 1f);
        }

        /// <summary>Back to walking and standing, blended smoothly.</summary>
        public void EndPose()
        {
            if (animator == null) return;
            posed = false;
            seated = false;
            frozen = false;
            lastPosition = transform.position;
            smoothedSpeed = 0f;
            animator.speed = 1f;
            animator.SetFloat(speedHash, 0f);
            animator.CrossFadeInFixedTime(Animator.StringToHash(locomotionState), poseBlendSeconds, 0);
        }

        /// <summary>Back to standing at once (used when the scene is replayed).</summary>
        public void ResetPose()
        {
            posed = false;
            seated = false;
            Unfreeze();
            if (animator == null) return;
            int locomotion = Animator.StringToHash(locomotionState);
            if (animator.HasState(0, locomotion)) animator.Play(locomotion, 0, 0f);
            int none = Animator.StringToHash("None");
            if (animator.layerCount > 1 && animator.HasState(1, none)) animator.Play(none, 1, 0f);
            animator.ResetTrigger(punchHash);
            if (HasParameter(seatPunchTrigger)) animator.ResetTrigger(Animator.StringToHash(seatPunchTrigger));
        }

        private bool StartPose(string stateName)
        {
            if (animator == null) return false;
            int hash = Animator.StringToHash(stateName);
            if (!animator.HasState(0, hash)) return false;
            posed = true;
            frozen = false;
            animator.speed = 1f;
            animator.CrossFadeInFixedTime(hash, poseBlendSeconds, 0);
            return true;
        }

        private float ClipSeconds(string clipName, float fallback)
        {
            if (animator == null || animator.runtimeAnimatorController == null) return fallback;
            foreach (AnimationClip clip in animator.runtimeAnimatorController.animationClips)
            {
                if (clip.name == clipName) return clip.length;
            }
            return fallback;
        }

        private bool HasParameter(string parameterName)
        {
            if (animator == null) return false;
            foreach (AnimatorControllerParameter parameter in animator.parameters)
            {
                if (parameter.name == parameterName) return true;
            }
            return false;
        }

        /// <summary>Stop the animation where it is (used to hold a fall at the moment the body is down).</summary>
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
