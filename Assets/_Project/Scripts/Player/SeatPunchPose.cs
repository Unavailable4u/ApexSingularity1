using System;
using System.Collections.Generic;
using UnityEngine;

namespace ApexSingularity.Player
{
    /// <summary>
    /// A hand-made body pose for Raaid sitting on the thief and punching DOWN at his face. Put it on the same object
    /// as the Animator (Body_Superhero_Male_FullBody). It does nothing while Weight is 0. Key Weight in the Timeline:
    /// 0 before the punch, 1 at the moment of impact, 0 after. At 1 the listed bones are exactly at the rotations
    /// written in the list, and the body leans forward by Lean Degrees. In between it blends from the animation.
    /// In the running game it also follows the seated punch by itself (Follow Seat Punch), so it works without the
    /// Timeline: Weight rises to 1 at the moment of impact and falls back as the fist returns.
    /// It works on the bones after the Animator has posed them (LateUpdate), like HeadTurn does.
    /// If a bone is not reposed by the Animator (the game is frozen for a hit-stop), nothing is added twice.
    /// </summary>
    [DisallowMultipleComponent]
    [ExecuteAlways]
    [DefaultExecutionOrder(100)]
    public class SeatPunchPose : MonoBehaviour
    {
        [Serializable]
        public class BonePose
        {
            [Tooltip("The exact name of the bone in the Hierarchy, for example calf_l.")]
            public string boneName;
            [Tooltip("The Rotation numbers the Inspector shows for that bone (local, in degrees) when the pose is right.")]
            public Vector3 targetEuler;
        }

        private class BoneState
        {
            public Quaternion before;   // what the animation had posed
            public Quaternion written;  // what this script wrote on top
            public bool active;
        }

        [Tooltip("0 = the animation as it is. 1 = the full pose below. Key this in the Timeline (0, then 1 at impact, then 0). Leave it at 0 otherwise.")]
        [Range(0f, 1f)] public float weight = 0f;

        [Header("Hold the pose while he is sitting")]
        [Tooltip("Keep the full pose (knees bent, leaning over) for as long as Raaid is seated, not only at the punch. It blends in as he sits down and out as he gets up.")]
        public bool holdWhileSeated = true;
        [Tooltip("Seconds to blend into the pose when he sits and out of it when he stands.")]
        public float blendSeconds = 0.35f;

        [Header("Play in the game (no Timeline needed)")]
        [Tooltip("Follow the seated punch that AlleyDirector plays: the pose blends in, is full at the moment of impact, then blends out. The Timeline Weight above still works too. The bigger of the two wins.")]
        public bool followSeatPunch = true;
        [Tooltip("When the fist lands, as a fraction of the punch clip. Keep it the same as Punch Impact Fraction on AlleyDirector (0.4).")]
        [Range(0.05f, 0.95f)] public float impactFraction = 0.4f;
        [Tooltip("Writes a line in the Console when the game starts and each time the full pose is reached. Untick when you are happy.")]
        public bool logWhatItDoes = true;

        [Header("Lean over the thief")]
        [Tooltip("The bone the whole body bends forward from. The hips stay where they are, so Raaid stays on the seat.")]
        public string pelvisName = "pelvis";
        [Tooltip("How far the whole body tips forward at weight 1, in degrees. This is the Armature tilt from -90 to -82.25 (7.75 degrees). Raise it to bend over more.")]
        public float leanDegrees = 7.75f;

        [Header("Bone poses (spine and knees)")]
        [Tooltip("Add the thigh bones here too if you want them posed. Write the Rotation numbers from the Inspector.")]
        public List<BonePose> poses = new List<BonePose>
        {
            new BonePose { boneName = "spine_02", targetEuler = new Vector3(7.113f, 0f, 0f) },
            new BonePose { boneName = "calf_l",   targetEuler = new Vector3(14.27f, 174.87f, -172.03f) },
            new BonePose { boneName = "calf_r",   targetEuler = new Vector3(14.27f, 174.87f, 172.03f) },
        };

        private readonly Dictionary<Transform, BoneState> states = new Dictionary<Transform, BoneState>();
        private readonly Dictionary<string, Transform> found = new Dictionary<string, Transform>();
        private readonly HashSet<string> warned = new HashSet<string>();
        private Animator animator;
        private LocomotionAnimator locomotion;
        private float holdWeight;
        private bool wasFull;

        private void LateUpdate()
        {
            float w = Mathf.Clamp01(weight);
            if (followSeatPunch && Application.isPlaying) w = Mathf.Max(w, SeatPunchCurve());
            if (Application.isPlaying) w = Mathf.Max(w, SeatedHold());
            LogFullPose(w);

            if (poses != null)
            {
                for (int i = 0; i < poses.Count; i++)
                {
                    BonePose pose = poses[i];
                    if (pose == null) continue;
                    Transform bone = FindBone(pose.boneName);
                    if (bone != null) Apply(bone, Quaternion.Euler(pose.targetEuler), w);
                }
            }

            Transform pelvis = FindBone(pelvisName);
            if (pelvis != null) Apply(pelvis, LeanTarget(pelvis), w);
        }

        private void OnEnable()
        {
            animator = GetComponent<Animator>();
            locomotion = GetComponentInParent<LocomotionAnimator>();
            holdWeight = 0f;
            if (logWhatItDoes && Application.isPlaying)
            {
                int layers = animator != null ? animator.layerCount : 0;
                Debug.Log("[SeatPunchPose] Ready on " + name + ". Animator layers: " + layers
                    + (layers < 2 ? " (needs 2: run Apex Singularity > Build Alley Prototype)" : "")
                    + ". Follows the seated punch: " + followSeatPunch + ".");
            }
        }

        // 1 for as long as Raaid is seated, eased in and out. Time stands still in a hit-stop, so it does not move then.
        private float SeatedHold()
        {
            float target = holdWhileSeated && locomotion != null && locomotion.IsSeated ? 1f : 0f;
            holdWeight = Mathf.MoveTowards(holdWeight, target, Time.deltaTime / Mathf.Max(0.01f, blendSeconds));
            return holdWeight;
        }

        // 0 outside the seated punch, rising to 1 at the moment of impact, then easing back to 0 as the fist returns.
        // The seated punch plays on the UpperBody layer (layer 1) of AC_Mannequin, in a state called SeatPunch.
        private float SeatPunchCurve()
        {
            if (animator == null || animator.layerCount < 2) return 0f;
            AnimatorStateInfo state = animator.GetCurrentAnimatorStateInfo(1);
            if (!state.IsName("SeatPunch")) return 0f;

            float t = Mathf.Clamp01(state.normalizedTime);
            if (t < impactFraction) return Mathf.SmoothStep(0f, 1f, t / impactFraction);
            return 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - impactFraction) / (0.85f - impactFraction)));
        }

        private void LogFullPose(float w)
        {
            bool full = w > 0.95f;
            if (full && !wasFull && logWhatItDoes && Application.isPlaying)
            {
                Debug.Log("[SeatPunchPose] Full pose reached (weight " + w.ToString("0.00") + "). Posed " + (poses != null ? poses.Count : 0)
                    + " bones and leaned " + leanDegrees + " degrees.");
            }
            wasFull = full;
        }

        private void OnDisable()
        {
            foreach (KeyValuePair<Transform, BoneState> pair in states)
            {
                BoneState state = pair.Value;
                if (pair.Key != null && state.active && Quaternion.Angle(pair.Key.localRotation, state.written) < 0.01f)
                {
                    pair.Key.localRotation = state.before;
                }
                state.active = false;
            }
        }

        // Blends one bone from the animation toward a target. If the bone still holds what we wrote last time, the
        // Animator has not reposed it since (hit-stop, or the Timeline is not scrubbing), so nothing is added again.
        private void Apply(Transform bone, Quaternion targetLocal, float w)
        {
            BoneState state;
            bool known = states.TryGetValue(bone, out state);

            if (known && state.active && Quaternion.Angle(bone.localRotation, state.written) < 0.01f)
            {
                if (w <= 0.001f)
                {
                    bone.localRotation = state.before; // the weight is back to 0, give the animation's pose back
                    state.active = false;
                }
                return;
            }

            if (w <= 0.001f)
            {
                if (known) state.active = false;
                return;
            }

            if (!known)
            {
                state = new BoneState();
                states[bone] = state;
            }
            state.before = bone.localRotation;
            bone.localRotation = Quaternion.Slerp(state.before, targetLocal, w);
            state.written = bone.localRotation;
            state.active = true;
        }

        // The pelvis tipped forward around Raaid's own right-hand axis (so it works whichever way he faces).
        private Quaternion LeanTarget(Transform pelvis)
        {
            Quaternion world = Quaternion.AngleAxis(leanDegrees, transform.right) * pelvis.rotation;
            return pelvis.parent != null ? Quaternion.Inverse(pelvis.parent.rotation) * world : world;
        }

        private Transform FindBone(string boneName)
        {
            if (string.IsNullOrEmpty(boneName)) return null;
            Transform bone;
            if (found.TryGetValue(boneName, out bone) && bone != null) return bone;

            bone = FindDeep(transform, boneName);
            if (bone != null) found[boneName] = bone;
            else if (warned.Add(boneName)) Debug.LogWarning("[SeatPunchPose] No bone called '" + boneName + "' under " + name + ".");
            return bone;
        }

        private static Transform FindDeep(Transform parent, string boneName)
        {
            foreach (Transform child in parent)
            {
                if (child.name == boneName) return child;
                Transform deeper = FindDeep(child, boneName);
                if (deeper != null) return deeper;
            }
            return null;
        }
    }
}
