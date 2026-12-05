using UnityEngine;

namespace ApexSingularity.Player
{
    /// <summary>
    /// Turns a character's head (and a little of the neck and upper body) to one side while the animation
    /// keeps playing, so a runner can look back over his shoulder without a special animation.
    /// Works by twisting the bones after the Animator has posed them (LateUpdate).
    /// Used by the scene director: LookOverShoulder(70) turns the head 70 degrees to the right,
    /// LookOverShoulder(-70) to the left, Release() turns it back to the front.
    /// </summary>
    [DisallowMultipleComponent]
    public class HeadTurn : MonoBehaviour
    {
        [Tooltip("The Animator on the mannequin. Filled in by the builder.")]
        public Animator animator;
        [Tooltip("How quickly the head turns. Higher = snappier.")]
        public float turnSpeed = 7f;

        private Transform chest;
        private Transform neck;
        private Transform head;
        private float targetYaw;
        private float currentYaw;

        private void Start()
        {
            if (animator == null) return;
            chest = animator.GetBoneTransform(HumanBodyBones.Chest);
            neck = animator.GetBoneTransform(HumanBodyBones.Neck);
            head = animator.GetBoneTransform(HumanBodyBones.Head);
        }

        /// <summary>Turn the head this many degrees from straight ahead. Positive = to his right, negative = to his left.</summary>
        public void LookOverShoulder(float degrees)
        {
            targetYaw = Mathf.Clamp(degrees, -110f, 110f);
        }

        /// <summary>True while the head is turned, or is being asked to turn, away from straight ahead. ThiefReactions uses it to know when his head is NOT in its neutral pose.</summary>
        public bool IsTurned { get { return Mathf.Abs(currentYaw) > 1.5f || Mathf.Abs(targetYaw) > 1.5f; } }

        /// <summary>Look straight ahead again.</summary>
        public void Release()
        {
            targetYaw = 0f;
        }

        private void LateUpdate()
        {
            if (head == null) return;

            currentYaw = Mathf.Lerp(currentYaw, targetYaw, 1f - Mathf.Exp(-turnSpeed * Time.deltaTime));
            if (Mathf.Abs(currentYaw) < 0.05f) return;

            // The turn is shared along the spine so the neck does not snap. Turning around the body's own
            // up axis keeps the head level even though the bones are tilted by the animation.
            Vector3 up = transform.up;
            Twist(chest, currentYaw * 0.25f, up);
            Twist(neck, currentYaw * 0.30f, up);
            Twist(head, currentYaw * 0.45f, up);
        }

        private static void Twist(Transform bone, float degrees, Vector3 axis)
        {
            if (bone == null) return;
            bone.rotation = Quaternion.AngleAxis(degrees, axis) * bone.rotation;
        }
    }
}
