using UnityEngine;
using UnityEngine.InputSystem;

namespace ApexSingularity.Cinematics
{
    /// <summary>
    /// The camera for directed scenes (the alley). The player cannot move it: there is no mouse look.
    /// The scene director chooses a SHOT and this script does the rest:
    ///   ThirdPerson : close behind Raaid, a little to the right and just above his head, so the frame sits
    ///                 over his right shoulder. It looks where he looks. With a focus set it turns toward that.
    ///   FirstPerson : at Raaid's eyes, looking at the focus (the thief). Raaid's head is shrunk away while this
    ///                 shot is on, so the camera never sees the inside of his own face.
    /// Moving between shots blends smoothly (or cuts, with 0 seconds). Shake rattles the camera for an impact.
    /// Every shot follows Raaid's HEAD BONE, not his root object, so it does not care where his root sits.
    /// Runs last in LateUpdate, after the animation and the pose scripts have finished moving the bones.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Camera))]
    [DefaultExecutionOrder(1000)]
    public class CutsceneCamera : MonoBehaviour
    {
        public enum Shot { ThirdPerson, FirstPerson }

        [Header("Who and what")]
        [Tooltip("Raaid's root object. Filled in by the builder.")]
        public Transform subject;

        [Header("Third person (over the right shoulder)")]
        [Tooltip("Metres behind his head. Smaller = closer to him.")]
        public float thirdDistance = 1.5f;
        [Tooltip("Metres to the right of his head. Positive = right shoulder, negative = left.")]
        public float thirdShoulder = 0.55f;
        [Tooltip("Metres above his head.")]
        public float thirdHeight = 0.15f;
        public float thirdFieldOfView = 52f;
        [Tooltip("With no focus, the camera looks at a point this far ahead of him (metres).")]
        public float thirdLookAhead = 8f;
        [Tooltip("With no focus, that point is this far below his head (metres). Positive = look a little downward.")]
        public float thirdLookDrop = 0.35f;
        [Tooltip("How much the camera turns toward the focus (0 = keeps looking where he looks, 1 = looks right at it).")]
        [Range(0f, 1f)] public float thirdFocusWeight = 0.85f;
        [Tooltip("Seconds the camera lags behind his head. Higher = floatier.")]
        public float thirdLag = 0.18f;

        [Header("First person (Raaid's eyes)")]
        [Tooltip("Metres above the head bone (the bone sits at the top of the neck).")]
        public float eyeUp = 0.09f;
        [Tooltip("Metres forward of the head bone, along the way the camera looks.")]
        public float eyeForward = 0.1f;
        public float firstFieldOfView = 72f;
        public float firstLag = 0.05f;
        [Tooltip("Hide Raaid's head during first person. Untick if his head shows up wrongly.")]
        public bool hideHeadInFirstPerson = true;

        [Header("Feel")]
        [Tooltip("How quickly the camera turns to its aim. Higher = snappier.")]
        public float turnSharpness = 10f;
        [Tooltip("How quickly the aim point follows the focus (the thief's head). Lower = the head can snap away from the middle of the picture when a punch lands, so you SEE it move. Higher = the camera glues itself to the head.")]
        public float focusFollowSharpness = 5f;
        [Tooltip("What can block the third-person camera (walls). By default everything except the Ignore Raycast layer.")]
        public LayerMask obstacleMask = ~(1 << 2);
        public float collisionRadius = 0.2f;

        private struct CameraPose
        {
            public Vector3 position;
            public Quaternion rotation;
            public float fieldOfView;
        }

        private Camera cam;
        private Animator subjectAnimator;
        private Transform head;
        private Vector3 headRestScale = Vector3.one;
        private Shot shot = Shot.ThirdPerson;
        private Transform focus;
        private float focusHeight;
        private Vector3 focusSmoothed;     // the aim point, following the focus a little late
        private bool focusSmoothedValid;

        private CameraPose live;          // the active shot's own smoothed pose
        private Vector3 positionVelocity;
        private bool snap = true;         // jump straight to the shot's pose on the next frame (no smoothing from the old one)
        private CameraPose blendFrom;     // where the camera was when the shot changed
        private float blendTime;
        private float blendLength;
        private bool blending;

        private float shakeStrength;
        private float shakeDuration;
        private float shakeTimeLeft;

        private const float HiddenScale = 0.0001f;

        // ---------------------------------------------------------------- what the director calls

        /// <summary>Switch to a shot. Seconds 0 = a hard cut, more = a smooth blend from where the camera is now.</summary>
        public void CutTo(Shot newShot, float blendSeconds)
        {
            if (newShot == shot && !snap) return;
            blendFrom = new CameraPose { position = transform.position, rotation = transform.rotation, fieldOfView = cam.fieldOfView };
            blendLength = Mathf.Max(0f, blendSeconds);
            blendTime = 0f;
            blending = blendLength > 0.001f;
            shot = newShot;
            snap = true;
            ApplyHeadVisibility();
        }

        /// <summary>
        /// What the camera looks at (for example the thief's head bone). Pass null to look where Raaid looks.
        /// "heightOffset" lifts the aim point above the transform, in metres (use it when the transform is a feet-level root).
        /// </summary>
        public void SetFocus(Transform target, float heightOffset)
        {
            focus = target;
            focusHeight = heightOffset;
            focusSmoothedValid = false;
        }

        /// <summary>Rattles the camera for a moment (an impact). It fades out by itself.</summary>
        public void Shake(float strength, float seconds)
        {
            shakeStrength = strength;
            shakeDuration = Mathf.Max(0.01f, seconds);
            shakeTimeLeft = shakeDuration;
        }

        /// <summary>Back to the opening shot (used when the scene is replayed).</summary>
        public void ResetShot()
        {
            focus = null;
            focusSmoothedValid = false;
            shot = Shot.ThirdPerson;
            blending = false;
            snap = true;
            shakeTimeLeft = 0f;
            ApplyHeadVisibility();
        }

        // ---------------------------------------------------------------- unity

        private void Awake()
        {
            cam = GetComponent<Camera>();
        }

        private void Start()
        {
            FindSubjectBones();
            ApplyHeadVisibility();
            SetCursorLocked(true);
        }

        private void OnDisable()
        {
            RestoreHead();
        }

        private void Update()
        {
            // Esc frees the mouse so you can reach the Unity editor. A click grabs it back (it is not a punch, see AlleyDirector).
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
            {
                SetCursorLocked(false);
            }

            Mouse mouse = Mouse.current;
            if (mouse != null && mouse.leftButton.wasPressedThisFrame && Cursor.lockState != CursorLockMode.Locked)
            {
                SetCursorLocked(true);
            }
        }

        private void LateUpdate()
        {
            if (subject == null) return;
            if (head == null && subjectAnimator == null) FindSubjectBones();

            // The head is shrunk after the Animator and the pose scripts have run, before anything is drawn.
            ApplyHeadVisibility();

            float dt = Time.deltaTime;
            UpdateFocusPoint(dt);
            CameraPose target = EvaluateShot(shot);

            if (snap)
            {
                live = target;
                positionVelocity = Vector3.zero;
                snap = false;
            }
            else if (dt > 0f) // dt is 0 during a hit-stop: stay where we are
            {
                float lag = shot == Shot.FirstPerson ? firstLag : thirdLag;
                live.position = Vector3.SmoothDamp(live.position, target.position, ref positionVelocity, Mathf.Max(0.001f, lag));
                live.rotation = Quaternion.Slerp(live.rotation, target.rotation, 1f - Mathf.Exp(-turnSharpness * dt));
                live.fieldOfView = Mathf.Lerp(live.fieldOfView, target.fieldOfView, 1f - Mathf.Exp(-4f * dt));
            }

            CameraPose output = live;
            if (blending)
            {
                blendTime += dt;
                float t = Mathf.Clamp01(blendTime / blendLength);
                float eased = t * t * (3f - 2f * t); // smooth start and end
                output.position = Vector3.Lerp(blendFrom.position, live.position, eased);
                output.rotation = Quaternion.Slerp(blendFrom.rotation, live.rotation, eased);
                output.fieldOfView = Mathf.Lerp(blendFrom.fieldOfView, live.fieldOfView, eased);
                if (t >= 1f) blending = false;
            }

            transform.SetPositionAndRotation(output.position, output.rotation);
            cam.fieldOfView = output.fieldOfView;
            cam.nearClipPlane = shot == Shot.FirstPerson ? 0.04f : 0.1f; // a fist can be very close in first person

            if (shakeTimeLeft > 0f)
            {
                shakeTimeLeft -= dt;
                float fade = Mathf.Clamp01(shakeTimeLeft / shakeDuration);
                transform.position += Random.insideUnitSphere * shakeStrength * fade;
            }
        }

        // ---------------------------------------------------------------- the shots

        private CameraPose EvaluateShot(Shot which)
        {
            return which == Shot.FirstPerson ? EvaluateFirstPerson() : EvaluateThirdPerson();
        }

        private CameraPose EvaluateThirdPerson()
        {
            Vector3 anchor = HeadPosition();
            Vector3 forward = FlatForward();
            Vector3 right = Vector3.Cross(Vector3.up, forward);

            // Behind him, to the right, a little above. Closer than a game camera: the frame is over his shoulder.
            Vector3 wanted = anchor - forward * thirdDistance + right * thirdShoulder + Vector3.up * thirdHeight;

            // Never put the camera inside a wall (a narrow alley).
            Vector3 toCamera = wanted - anchor;
            float length = toCamera.magnitude;
            if (length > 0.01f)
            {
                Vector3 direction = toCamera / length;
                RaycastHit hit;
                if (Physics.SphereCast(anchor, collisionRadius, direction, out hit, length, obstacleMask, QueryTriggerInteraction.Ignore))
                {
                    wanted = anchor + direction * Mathf.Max(0.3f, hit.distance);
                }
            }

            // It looks where he looks (far ahead, a touch downward), or turns toward the focus.
            Vector3 lookPoint = anchor + forward * thirdLookAhead + Vector3.down * thirdLookDrop;
            if (focus != null) lookPoint = Vector3.Lerp(lookPoint, FocusPoint(), thirdFocusWeight);

            return new CameraPose
            {
                position = wanted,
                rotation = LookAt(lookPoint - wanted, forward),
                fieldOfView = thirdFieldOfView
            };
        }

        private CameraPose EvaluateFirstPerson()
        {
            Vector3 headPosition = HeadPosition();
            Vector3 forward = FlatForward();

            Vector3 look = focus != null ? FocusPoint() - headPosition : forward;
            Quaternion rotation = LookAt(look, forward);

            // The eyes are a little above and in front of the head bone.
            Vector3 eyes = headPosition + Vector3.up * eyeUp + rotation * Vector3.forward * eyeForward;

            return new CameraPose { position = eyes, rotation = rotation, fieldOfView = firstFieldOfView };
        }

        // ---------------------------------------------------------------- helpers

        private void FindSubjectBones()
        {
            if (subject == null) return;
            subjectAnimator = subject.GetComponentInChildren<Animator>();
            if (subjectAnimator == null) return;
            head = subjectAnimator.GetBoneTransform(HumanBodyBones.Head);
            if (head != null) headRestScale = head.localScale;
        }

        private Vector3 HeadPosition()
        {
            // Capsule fallback (no skeleton): his root is at the middle of the capsule.
            return head != null ? head.position : subject.position + Vector3.up * 0.6f;
        }

        // The aim point trails the real focus a little. If the camera followed the thief's head exactly, a punch that
        // snaps his head sideways would just swing the whole picture with it and the head would look still.
        private void UpdateFocusPoint(float dt)
        {
            if (focus == null)
            {
                focusSmoothedValid = false;
                return;
            }
            Vector3 raw = focus.position + Vector3.up * focusHeight;
            if (!focusSmoothedValid || snap)
            {
                focusSmoothed = raw;
                focusSmoothedValid = true;
            }
            else if (dt > 0f)
            {
                focusSmoothed = Vector3.Lerp(focusSmoothed, raw, 1f - Mathf.Exp(-focusFollowSharpness * dt));
            }
        }

        private Vector3 FocusPoint()
        {
            return focusSmoothedValid ? focusSmoothed : focus.position + Vector3.up * focusHeight;
        }

        // The way Raaid faces on the flat ground. A tilted root (he leans while sitting) still gives a sensible answer.
        private Vector3 FlatForward()
        {
            Vector3 forward = subject.forward;
            forward.y = 0f;
            return forward.sqrMagnitude < 0.0001f ? Vector3.forward : forward.normalized;
        }

        // A look rotation that never rolls. If the direction is (nearly) straight down or up, it keeps the given heading.
        private static Quaternion LookAt(Vector3 direction, Vector3 fallbackForward)
        {
            if (direction.sqrMagnitude < 0.0001f) return Quaternion.LookRotation(fallbackForward, Vector3.up);
            Vector3 flat = new Vector3(direction.x, 0f, direction.z);
            if (flat.sqrMagnitude < 0.0004f)
            {
                // Looking almost straight down: LookRotation would spin. Keep the heading and tip the camera down by hand.
                float pitch = direction.y < 0f ? 85f : -85f;
                return Quaternion.Euler(pitch, Quaternion.LookRotation(fallbackForward, Vector3.up).eulerAngles.y, 0f);
            }
            return Quaternion.LookRotation(direction.normalized, Vector3.up);
        }

        // Shrinks the head to nothing during first person, and puts it back for every other shot.
        private void ApplyHeadVisibility()
        {
            if (head == null) return;
            bool hide = hideHeadInFirstPerson && shot == Shot.FirstPerson;
            head.localScale = hide ? Vector3.one * HiddenScale : headRestScale;
        }

        private void RestoreHead()
        {
            if (head != null) head.localScale = headRestScale;
        }

        private static void SetCursorLocked(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }
    }
}
