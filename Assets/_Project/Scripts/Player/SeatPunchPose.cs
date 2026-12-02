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

        private void LateUpdate()
        {
            float w = Mathf.Clamp01(weight);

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
