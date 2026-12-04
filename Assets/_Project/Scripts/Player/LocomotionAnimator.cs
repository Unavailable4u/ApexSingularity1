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
        [Tooltip("The crouch the thief waits in before the snatch (the Crouch_Idle_Loop clip). Patch 26.")]
        public string crouchState = "Crouch";
        [Tooltip("The trigger for the punch on the upper-body layer, used while sitting.")]
        public string seatPunchTrigger = "SeatPunch";
        [Tooltip("Clip names, used to read how long they last.")]
        public string fallClipName = "Death01";
        public string standUpClipName = "Sitting_Exit";
        [Tooltip("Seconds to blend into a pose.")]
        public float poseBlendSeconds = 0.15f;
        [Tooltip("Seconds to blend from standing into the sit. Longer than the other poses, so the legs fold while he is in the air over the thief instead of snapping into the sit.")]
        public float sitBlendSeconds = 0.3f;

        [Header("Seated punch aim (punching DOWN at a face)")]
        [Tooltip("Extra forward bend of the spine at the moment of impact, in degrees. The seated punch clip is thrown straight ahead, so the body bends over to bring the fist down onto the face. 0 = no bend.")]
        public float seatPunchBendDegrees = 35f;
        [Tooltip("How much the punching arm is turned toward the face at impact. 1 = fully pointed at the face, 0 = the clip's own straight punch.")]
        [Range(0f, 1f)] public float seatPunchAimWeight = 1f;
        [Tooltip("The face is a bit above the head bone (the bone sits at the neck). Metres.")]
        public float seatPunchFaceHeight = 0.08f;
        [Tooltip("Which arm throws the punch. Auto picks the arm that reaches furthest from the chest. If the wrong arm is aimed, set Right or Left.")]
        public SeatPunchArm seatPunchArm = SeatPunchArm.Auto;
        [Tooltip("When the fist lands, as a fraction of the punch clip. Filled in by the director from its Punch impact fraction.")]
        [Range(0.05f, 0.95f)] public float seatPunchImpactFraction = 0.4f;
        public enum SeatPunchArm { Auto, Right, Left }

        [Header("Left arm during a punch")]
        [Tooltip("Keeps the left arm where it was just before the punch (standing or sitting), so only the right arm moves.")]
        public bool freezeLeftArm = true;
        [Tooltip("Seconds the left arm takes to blend back into the animation after a punch.")]
        public float leftArmReleaseSeconds = 0.25f;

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
        private Transform seatPunchTarget;      // the thief's head bone (set by the director)
        private Transform spineBone, chestBone, upperChestBone;
        private Transform rightUpperArm, rightHand, leftUpperArm, leftHand;
        private bool aimArmLocked;              // the punching arm is chosen once per punch
        private bool aimUseRight = true;
        private Transform[] leftArmBones;        // shoulder down to the finger tips
        private Quaternion[] leftArmRest;        // their pose while he was last calm
        private bool hasLeftArmRest;
        private float leftArmHoldSeconds;        // time left in the current punch
        private float leftArmWeight;             // 1 = held, 0 = the animation

        private void Awake()
        {
            speedHash = Animator.StringToHash(speedParameter);
            punchHash = Animator.StringToHash(punchTrigger);
            lastPosition = transform.position;
        }

        private void Start()
        {
            if (animator != null)
            {
                hips = animator.GetBoneTransform(HumanBodyBones.Hips);
                spineBone = animator.GetBoneTransform(HumanBodyBones.Spine);
                chestBone = animator.GetBoneTransform(HumanBodyBones.Chest);
                upperChestBone = animator.GetBoneTransform(HumanBodyBones.UpperChest);
                rightUpperArm = animator.GetBoneTransform(HumanBodyBones.RightUpperArm);
                rightHand = animator.GetBoneTransform(HumanBodyBones.RightHand);
                leftUpperArm = animator.GetBoneTransform(HumanBodyBones.LeftUpperArm);
                leftHand = animator.GetBoneTransform(HumanBodyBones.LeftHand);

                Transform leftTop = animator.GetBoneTransform(HumanBodyBones.LeftShoulder);
                if (leftTop == null) leftTop = leftUpperArm;
                if (leftTop != null)
                {
                    leftArmBones = leftTop.GetComponentsInChildren<Transform>();
                    leftArmRest = new Quaternion[leftArmBones.Length];
                }
            }
        }

        private void LateUpdate()
        {
            // LateUpdate runs after the Animator has posed the body, so this is the last word on the hips.
            KeepHipsOverRoot();
            AimSeatedPunch();
            HoldLeftArm();

            if (animator == null || frozen) return;

            float dt = Time.deltaTime;
            if (dt < 0.0001f) return; // the game is frozen for a hit-stop

            // A fall, sit or stand-up is playing. The scripts move the root during it (the hop onto the thief, the knockback
            // slide), and that must NOT count as walking: the Speed number would rise and the walk or run legs would mix
            // into the pose for a moment. That was the messy look when Raaid jumped onto the thief.
            if (posed)
            {
                lastPosition = transform.position;
                smoothedSpeed = 0f;
                animator.SetFloat(speedHash, 0f);
                return;
            }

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


        /// <summary>
        /// Tells the seated punch where the face is. Pass the thief's head bone and the fraction of the punch clip
        /// at which the fist lands. Pass null to stop aiming.
        /// </summary>
        public void SetSeatPunchTarget(Transform headBone, float impactFraction)
        {
            seatPunchTarget = headBone;
            seatPunchImpactFraction = Mathf.Clamp(impactFraction, 0.05f, 0.95f);
        }

        /// <summary>The Transform of a bone of this character's skeleton, or null.</summary>
        public Transform GetBone(HumanBodyBones bone)
        {
            return animator != null ? animator.GetBoneTransform(bone) : null;
        }

        // The punch clip lifts the left arm into a guard. While a punch plays, put that arm back the way it was just
        // before. The rotations are relative to the parent bone, so the arm still travels with the body.
        private void HoldLeftArm()
        {
            if (!freezeLeftArm || leftArmBones == null) return;

            if (leftArmHoldSeconds > 0f)
            {
                leftArmHoldSeconds -= Time.deltaTime;
                leftArmWeight = 1f;
            }
            else
            {
                leftArmWeight = Mathf.MoveTowards(leftArmWeight, 0f, Time.deltaTime / Mathf.Max(0.01f, leftArmReleaseSeconds));
            }

            if (leftArmWeight > 0f)
            {
                for (int i = 0; i < leftArmBones.Length; i++)
                {
                    leftArmBones[i].localRotation = Quaternion.Slerp(leftArmBones[i].localRotation, leftArmRest[i], leftArmWeight);
                }
                return;
            }

            // Calm (sitting, or standing still): remember how the arm hangs.
            if (seated || (!posed && smoothedSpeed < 0.2f))
            {
                for (int i = 0; i < leftArmBones.Length; i++) leftArmRest[i] = leftArmBones[i].localRotation;
                hasLeftArmRest = true;
            }
        }

        // The seated punch clip is a straight punch at chest height. To hit a face on the ground, the spine bends
        // forward and the punching arm is turned toward the face, both strongest at the moment of impact and fading
        // back out as the fist returns. It twists the bones after the Animator has posed them (like HeadTurn).
        private void AimSeatedPunch()
        {
            if (!seated || seatPunchTarget == null || animator == null) return;
            // During the hit-stop the Animator does not repose the bones. Turning them again would add up every frame.
            if (Time.deltaTime < 0.0001f) return;

            float weight = SeatPunchWeight();
            if (weight <= 0.001f)
            {
                aimArmLocked = false;
                return;
            }

            // 1. Bend over the thief. The turn is around the body's own right axis, so it works whichever way he faces.
            Vector3 right = animator.transform.right;
            float bend = seatPunchBendDegrees * weight;
            Bend(spineBone, bend * 0.4f, right);
            Bend(chestBone, bend * 0.4f, right);
            Bend(upperChestBone, bend * 0.2f, right);
            if (upperChestBone == null) Bend(chestBone, bend * 0.2f, right);

            // 2. Turn the punching arm toward the face.
            if (seatPunchAimWeight <= 0.001f) return;
            ChoosePunchingArm(weight);
            Transform upperArm = aimUseRight ? rightUpperArm : leftUpperArm;
            Transform hand = aimUseRight ? rightHand : leftHand;
            if (upperArm == null || hand == null) return;

            Vector3 faceTarget = seatPunchTarget.position + Vector3.up * seatPunchFaceHeight;
            Vector3 armNow = hand.position - upperArm.position;
            Vector3 armWanted = faceTarget - upperArm.position;
            if (armNow.sqrMagnitude < 0.0001f || armWanted.sqrMagnitude < 0.0001f) return;

            Quaternion turn = Quaternion.FromToRotation(armNow, armWanted);
            turn = Quaternion.Slerp(Quaternion.identity, turn, weight * seatPunchAimWeight);
            upperArm.rotation = turn * upperArm.rotation;
        }

        // 0 outside the punch, rising to 1 at the moment of impact, then easing back to 0 as the fist returns.
        private float SeatPunchWeight()
        {
            if (animator.layerCount < 2) return 0f;
            AnimatorStateInfo state = animator.GetCurrentAnimatorStateInfo(1);
            if (!state.IsName("SeatPunch")) return 0f;

            float t = Mathf.Clamp01(state.normalizedTime);
            float impact = seatPunchImpactFraction;
            float rise = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / impact));
            float fall = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - impact) / (0.85f - impact)));
            return t < impact ? rise : fall;
        }

        // The arm that reaches furthest from the chest is the one throwing the punch. Decided once, when the punch
        // is well under way, so the choice cannot flicker between the two arms.
        private void ChoosePunchingArm(float weight)
        {
            if (seatPunchArm == SeatPunchArm.Right) { aimUseRight = true; return; }
            if (seatPunchArm == SeatPunchArm.Left) { aimUseRight = false; return; }
            if (freezeLeftArm) { aimUseRight = true; return; } // a held arm cannot be the punching one
            if (aimArmLocked || weight < 0.5f) return;
            Transform centre = chestBone != null ? chestBone : hips;
            if (centre == null || rightHand == null || leftHand == null) return;
            float rightReach = (rightHand.position - centre.position).sqrMagnitude;
            float leftReach = (leftHand.position - centre.position).sqrMagnitude;
            aimUseRight = rightReach >= leftReach;
            aimArmLocked = true;
        }

        private static void Bend(Transform bone, float degrees, Vector3 axis)
        {
            if (bone == null || Mathf.Abs(degrees) < 0.01f) return;
            bone.rotation = Quaternion.AngleAxis(degrees, axis) * bone.rotation;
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
            float seconds = PunchSeconds();
            if (freezeLeftArm && hasLeftArmRest) leftArmHoldSeconds = seconds + 0.2f; // 0.2 covers the blend back
            return seconds;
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

        /// <summary>True while this character is sitting (from PlaySit until PlayStandUp or EndPose).</summary>
        public bool IsSeated { get { return seated; } }

        /// <summary>
        /// The lowest point of this character's skin in the world right now, in metres. It is measured from the
        /// posed mesh itself, so a body lying on the ground reports the height of whatever part touches (or hovers over) it.
        /// Returns false if the character has no skinned mesh.
        /// </summary>
        public bool TryGetLowestPoint(out float lowestY)
        {
            lowestY = float.MaxValue;
            bool any = false;
            SkinnedMeshRenderer[] renderers = GetComponentsInChildren<SkinnedMeshRenderer>();
            Mesh baked = new Mesh();
            for (int i = 0; i < renderers.Length; i++)
            {
                SkinnedMeshRenderer renderer = renderers[i];
                if (renderer == null || !renderer.enabled || renderer.sharedMesh == null) continue;

                renderer.BakeMesh(baked, true); // the posed shape, with the object's scale already in it
                Matrix4x4 toWorld = Matrix4x4.TRS(renderer.transform.position, renderer.transform.rotation, Vector3.one);
                Vector3[] vertices = baked.vertices;
                for (int v = 0; v < vertices.Length; v++)
                {
                    float y = toWorld.MultiplyPoint3x4(vertices[v]).y;
                    if (y < lowestY) lowestY = y;
                    any = true;
                }
            }
            Destroy(baked);
            return any;
        }

        /// <summary>Starts the fall (Death01). Returns how long the whole clip lasts, or 0 if there is no fall state (capsule fallback).</summary>
        public float PlayFall()
        {
            if (!StartPose(fallState)) return 0f;
            return ClipSeconds(fallClipName, 2f);
        }

        /// <summary>
        /// Gets ready to play the held fall backwards, which is a get-up (the library has no get-up clip).
        /// Gives back how far into the clip the body is being held, and how long the whole clip lasts.
        /// Returns false if there is no fall to reverse (capsule fallback).
        /// </summary>
        public bool TryBeginGetUp(out float heldFraction, out float clipSeconds)
        {
            heldFraction = 0f;
            clipSeconds = 0f;
            if (animator == null || !animator.HasState(0, Animator.StringToHash(fallState))) return false;
            heldFraction = Mathf.Clamp01(animator.GetCurrentAnimatorStateInfo(0).normalizedTime);
            if (heldFraction < 0.01f) return false;
            clipSeconds = ClipSeconds(fallClipName, 2f);
            posed = true;
            frozen = true;
            animator.speed = 0f;
            return true;
        }

        /// <summary>Shows one frame of the fall clip (0 = standing, 1 = the end). Call TryBeginGetUp first.</summary>
        public void ShowFallFrame(float fraction)
        {
            animator.Play(Animator.StringToHash(fallState), 0, fraction);
            animator.Update(0f); // pose the bones now, so they can be measured in the same frame
        }

        /// <summary>Sit down (Sitting_Idle_Loop). Returns false if there is no sit state.</summary>
        public bool PlaySit()
        {
            if (!StartPose(sitState, sitBlendSeconds)) return false;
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

        /// <summary>Crouch low and stay there (Crouch_Idle_Loop). Returns false if there is no crouch state (the caller then lets him stand).</summary>
        public bool PlayCrouch()
        {
            return StartPose(crouchState, 0.25f);
        }

        /// <summary>
        /// Poses the bones right now, from the state the Animator is in. Call it when something must be measured in the same frame the
        /// state was changed (the director measures a hand to put the purse in it).
        /// </summary>
        public void PoseNow()
        {
            if (animator != null) animator.Update(0f);
        }

        /// <summary>Back to walking and standing, blended smoothly.</summary>
        public void EndPose()
        {
            EndPose(poseBlendSeconds);
        }

        /// <summary>Back to walking and standing, blended over the given seconds (a slower blend makes a crouch rise like a stand-up).</summary>
        public void EndPose(float blendSeconds)
        {
            if (animator == null) return;
            posed = false;
            seated = false;
            aimArmLocked = false;
            frozen = false;
            lastPosition = transform.position;
            smoothedSpeed = 0f;
            animator.speed = 1f;
            animator.SetFloat(speedHash, 0f);
            animator.CrossFadeInFixedTime(Animator.StringToHash(locomotionState), Mathf.Max(0.01f, blendSeconds), 0);
        }

        /// <summary>Back to standing at once (used when the scene is replayed).</summary>
        public void ResetPose()
        {
            posed = false;
            seated = false;
            aimArmLocked = false;
            leftArmHoldSeconds = 0f;
            leftArmWeight = 0f;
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
            return StartPose(stateName, poseBlendSeconds);
        }

        private bool StartPose(string stateName, float blendSeconds)
        {
            if (animator == null) return false;
            int hash = Animator.StringToHash(stateName);
            if (!animator.HasState(0, hash)) return false;
            posed = true;
            frozen = false;
            animator.speed = 1f;

            // Blend out of IDLE, never out of a walk: whatever speed the root had a moment ago must not leak into the blend.
            smoothedSpeed = 0f;
            lastPosition = transform.position;
            animator.SetFloat(speedHash, 0f);
            animator.CrossFadeInFixedTime(hash, Mathf.Max(0.01f, blendSeconds), 0);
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
