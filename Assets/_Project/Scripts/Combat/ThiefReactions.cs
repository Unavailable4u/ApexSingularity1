using System.Collections.Generic;
using UnityEngine;
using ApexSingularity.Player;

namespace ApexSingularity.Combat
{
    /// <summary>
    /// Makes the thief look alive while he lies on the ground: he squirms and shakes his head ("no, no, please"),
    /// and every punch snaps his head sideways and jolts his body, so it looks like he really takes the hit.
    /// After the killing punch he jolts one last time and then does not move again.
    ///
    /// The fall clip (Death01) is held still, so this works by twisting a few bones on top of that frozen pose
    /// (LateUpdate, after the Animator, like HeadTurn does). Every turn is around a WORLD axis, so it does not
    /// matter which way he fell.
    /// The director calls: Begin (he is down), Hit (a punch landed), Die (the killing punch), Release (he is spared).
    /// If this component is not on the thief, AlleyDirector adds it by itself when the scene starts.
    /// </summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(50)]
    public class ThiefReactions : MonoBehaviour
    {
        public enum Mode { Off, Dazed, Struggling, Dying, Dead }

        [Header("Squirming")]
        [Tooltip("How much he moves when he is only dazed (lying there, before Raaid sits on him). 0 = nothing, 1 = a lot.")]
        public float dazedEnergy = 0.35f;
        [Tooltip("How much he moves with Raaid on top of him.")]
        public float strugglingEnergy = 0.85f;
        [Tooltip("He gets weaker with every punch. Energy lost per punch while struggling.")]
        public float weakenPerPunch = 0.12f;
        [Tooltip("The 'no, no, please' head shake, in degrees left and right at full energy.")]
        public float headShakeDegrees = 16f;
        public float headShakeSpeed = 1.6f;
        [Tooltip("Little twitches of the arms and legs, in degrees at full energy.")]
        public float twitchDegrees = 7f;
        public float twitchSpeed = 1.3f;
        [Tooltip("The chest heaving as he gasps, in degrees at full energy.")]
        public float breathDegrees = 3f;
        public float breathSpeed = 1.1f;

        [Header("A punch lands")]
        [Tooltip("How far the head snaps around (the neck twist), in degrees. It alternates left and right.")]
        public float hitHeadTwistDegrees = 42f;
        [Tooltip("How far the head is pushed down and away from the fist, in degrees.")]
        public float hitHeadTiltDegrees = 24f;
        [Tooltip("How much the chest and arms jolt, in degrees.")]
        public float hitBodyDegrees = 9f;
        [Tooltip("How hard the head is kicked. Bigger = a bigger, longer snap.")]
        public float hitKick = 26f;
        [Tooltip("Spring that brings the head back. Higher = snappier.")]
        public float springStiffness = 220f;
        [Tooltip("Higher = fewer wobbles after the snap.")]
        public float springDamping = 15f;

        [Header("The killing punch")]
        [Tooltip("After the last punch the head ends up slumped to one side by this many degrees, then nothing moves again. 0 = back where the fall left it.")]
        public float deadHeadSlumpDegrees = 10f;
        [Tooltip("Damping used for the last snap. Higher than the normal damping, so he settles fast and stays still.")]
        public float dyingDamping = 30f;

        private class BoneTrack
        {
            public Transform bone;
            public Quaternion baseLocal;   // what the animation had posed
            public Quaternion written;     // what this script wrote on top
            public bool active;
            public float seed;             // each bone twitches differently
        }

        private readonly List<BoneTrack> tracks = new List<BoneTrack>();
        private Transform head, neck, spine, chest, upperChest;
        private Transform leftUpperArm, rightUpperArm, leftLowerArm, rightLowerArm;
        private Transform leftUpperLeg, rightUpperLeg, leftLowerLeg, rightLowerLeg;
        private bool bonesFound;

        private Mode mode = Mode.Off;
        private float time;
        private float energy;
        private float spring;          // 1 = the head is fully snapped
        private float springSpeed;
        private float hitSide = 1f;    // flips on every punch, so the head does not always go the same way
        private int punches;
        private float slump;           // 0..1, how far the dead head has slumped
        private float dyingTime;
        private Vector3 pushDirection = Vector3.down; // the way the last punch pushed (down and away from the fist)
        private float noiseSeed;

        public Mode Current { get { return mode; } }
        public bool IsDead { get { return mode == Mode.Dead; } }

        // ---------------------------------------------------------------- what the director calls

        /// <summary>He is down. Dazed = lying there, Struggling = Raaid is on top of him. Ignored once he is dead.</summary>
        public void Begin(Mode newMode)
        {
            if (mode == Mode.Dead || mode == Mode.Dying) return;
            if (newMode != Mode.Dazed && newMode != Mode.Struggling) return;
            FindBones();
            if (mode == Mode.Off) noiseSeed = Random.value * 100f;
            mode = newMode;
        }

        /// <summary>A punch landed. "fistPosition" is roughly where the punch comes from (Raaid), so the head is pushed away from it.</summary>
        public void Hit(Vector3 fistPosition, float strength)
        {
            if (mode == Mode.Off || mode == Mode.Dying || mode == Mode.Dead) return;
            Kick(fistPosition, strength);
            energy = Mathf.Min(1.2f, energy + 0.6f);
        }

        /// <summary>The killing punch: one last snap, then he goes limp and never moves again.</summary>
        public void Die(Vector3 fistPosition)
        {
            if (mode == Mode.Dead || mode == Mode.Dying) return;
            FindBones();
            if (mode == Mode.Off) noiseSeed = Random.value * 100f;
            Kick(fistPosition, 1.3f);
            mode = Mode.Dying;
            dyingTime = 0f;
        }

        /// <summary>Stop all of it and give the animation its bones back (he is spared and gets up, or the scene is replayed).</summary>
        public void Release()
        {
            for (int i = 0; i < tracks.Count; i++) Restore(tracks[i]);
            mode = Mode.Off;
            energy = 0f;
            spring = 0f;
            springSpeed = 0f;
            slump = 0f;
            punches = 0;
            dyingTime = 0f;
        }

        // ---------------------------------------------------------------- unity

        private void OnDisable()
        {
            for (int i = 0; i < tracks.Count; i++) Restore(tracks[i]);
        }

        private void LateUpdate()
        {
            if (mode == Mode.Off || !bonesFound || head == null) return;

            float dt = Time.deltaTime;
            // During a hit-stop the Animator does not repose the bones. Writing again would pile up, so do nothing.
            if (dt < 0.0001f) return;

            time += dt;
            StepSpring(dt);
            StepEnergy(dt);
            StepDying(dt);

            // 1. Give every bone back to the animation (or take its new pose as the base).
            for (int i = 0; i < tracks.Count; i++) Capture(tracks[i]);

            // 2. Twist them, parents before children.
            ApplyMotion();

            // 3. Remember what was written, so the next frame can tell if the Animator reposed the bone.
            for (int i = 0; i < tracks.Count; i++)
            {
                BoneTrack track = tracks[i];
                track.written = track.bone.localRotation;
                track.active = true;
            }
        }

        // ---------------------------------------------------------------- the motion

        // Small fixed steps, so the snap looks the same at 30 and at 120 frames per second. One big step at a low frame
        // rate would soak up most of the kick and the head would barely move.
        private void StepSpring(float dt)
        {
            float damping = mode == Mode.Dying ? dyingDamping : springDamping;
            const float step = 1f / 240f;
            float remaining = dt;
            while (remaining > 0.00001f)
            {
                float h = Mathf.Min(remaining, step);
                float acceleration = -springStiffness * spring - damping * springSpeed;
                springSpeed += acceleration * h;
                spring = Mathf.Clamp(spring + springSpeed * h, -1.6f, 1.6f);
                remaining -= h;
            }
        }

        private void StepEnergy(float dt)
        {
            float target;
            switch (mode)
            {
                case Mode.Struggling: target = Mathf.Max(dazedEnergy * 0.7f, strugglingEnergy - weakenPerPunch * punches); break;
                case Mode.Dazed: target = dazedEnergy; break;
                default: target = 0f; break; // dying or dead: no squirming
            }
            float speed = mode == Mode.Dying ? 8f : 1.5f;
            energy = Mathf.MoveTowards(energy, target, speed * dt);
        }

        private void StepDying(float dt)
        {
            if (mode != Mode.Dying) return;
            dyingTime += dt;
            slump = Mathf.MoveTowards(slump, 1f, dt / 0.35f);

            // Done when the snap has died down. After this the pose never changes again.
            bool settled = dyingTime > 0.3f && Mathf.Abs(spring) < 0.01f && Mathf.Abs(springSpeed) < 0.05f && energy < 0.01f;
            if (settled || dyingTime > 1.2f)
            {
                spring = 0f;
                springSpeed = 0f;
                energy = 0f;
                slump = 1f;
                mode = Mode.Dead;
            }
        }

        private void ApplyMotion()
        {
            float t = time;
            Vector3 headAxis = SpineDirection();                 // neck toward head: the head turns around this
            Vector3 tiltAxis = Vector3.Cross(headAxis, pushDirection);
            bool canTilt = tiltAxis.sqrMagnitude > 0.0001f;
            if (canTilt) tiltAxis.Normalize();

            // The head: shake, snap, slump.
            float shake = Mathf.Sin(t * headShakeSpeed * 2f * Mathf.PI + noiseSeed) * headShakeDegrees * energy;
            float snap = spring * hitSide * hitHeadTwistDegrees;
            float slumpTwist = slump * deadHeadSlumpDegrees * hitSide;
            float headTwist = shake + snap + slumpTwist;
            float headTilt = spring * hitHeadTiltDegrees + slump * deadHeadSlumpDegrees * 0.5f;

            // The chest heaves and jolts.
            float breath = Mathf.Sin(t * breathSpeed * 2f * Mathf.PI + noiseSeed * 0.5f) * breathDegrees * energy;
            float jolt = spring * hitBodyDegrees;

            Vector3 side = transform.right;
            Rotate(spine, side, breath * 0.5f);
            if (canTilt) Rotate(spine, tiltAxis, jolt * 0.4f);
            Rotate(chest, side, breath);
            if (canTilt) Rotate(chest, tiltAxis, jolt * 0.6f);
            if (upperChest != null)
            {
                Rotate(upperChest, side, breath * 0.5f);
                if (canTilt) Rotate(upperChest, tiltAxis, jolt * 0.4f);
            }

            // Neck takes a share of the head's turn, so the snap does not look like a hinge.
            Rotate(neck, headAxis, headTwist * 0.35f);
            if (canTilt) Rotate(neck, tiltAxis, headTilt * 0.35f);
            Rotate(head, headAxis, headTwist * 0.65f);
            if (canTilt) Rotate(head, tiltAxis, headTilt * 0.65f);

            // Arms and legs: little twitches, and a flail when he is hit.
            for (int i = 0; i < tracks.Count; i++)
            {
                BoneTrack track = tracks[i];
                if (!IsLimb(track.bone)) continue;
                float amount = twitchDegrees * energy + Mathf.Abs(spring) * hitBodyDegrees * 1.2f;
                if (amount < 0.01f) continue;
                float n = t * twitchSpeed + track.seed;
                Vector3 axis = new Vector3(Noise(n, 0f) - 0.5f, Noise(n, 11f) - 0.5f, Noise(n, 23f) - 0.5f);
                if (axis.sqrMagnitude < 0.0001f) continue;
                float angle = (Noise(n, 37f) - 0.5f) * 2f * amount;
                Rotate(track.bone, axis.normalized, angle);
            }
        }

        // The direction from the neck to the head (the way the top of his head points). Falls back to the bone's own up.
        private Vector3 SpineDirection()
        {
            Vector3 direction = neck != null ? head.position - neck.position : head.position - (head.parent != null ? head.parent.position : transform.position);
            if (direction.sqrMagnitude < 0.0001f) return transform.up;
            return direction.normalized;
        }

        private void Kick(Vector3 fistPosition, float strength)
        {
            FindBones();
            hitSide = -hitSide;
            punches++;
            springSpeed += hitKick * strength;

            // A punch from above comes down and away from the fist.
            Vector3 away = head != null ? head.position - fistPosition : transform.forward;
            away.y = 0f;
            away = away.sqrMagnitude < 0.0001f ? transform.forward : away.normalized;
            pushDirection = (away * 0.5f + Vector3.down * 0.85f).normalized;
        }

        // ---------------------------------------------------------------- bones

        private void FindBones()
        {
            if (bonesFound) return;
            Animator animator = null;
            LocomotionAnimator locomotion = GetComponent<LocomotionAnimator>();
            if (locomotion != null) animator = locomotion.animator;
            if (animator == null) animator = GetComponentInChildren<Animator>();
            if (animator == null) return;

            head = animator.GetBoneTransform(HumanBodyBones.Head);
            neck = animator.GetBoneTransform(HumanBodyBones.Neck);
            spine = animator.GetBoneTransform(HumanBodyBones.Spine);
            chest = animator.GetBoneTransform(HumanBodyBones.Chest);
            upperChest = animator.GetBoneTransform(HumanBodyBones.UpperChest);
            leftUpperArm = animator.GetBoneTransform(HumanBodyBones.LeftUpperArm);
            rightUpperArm = animator.GetBoneTransform(HumanBodyBones.RightUpperArm);
            leftLowerArm = animator.GetBoneTransform(HumanBodyBones.LeftLowerArm);
            rightLowerArm = animator.GetBoneTransform(HumanBodyBones.RightLowerArm);
            leftUpperLeg = animator.GetBoneTransform(HumanBodyBones.LeftUpperLeg);
            rightUpperLeg = animator.GetBoneTransform(HumanBodyBones.RightUpperLeg);
            leftLowerLeg = animator.GetBoneTransform(HumanBodyBones.LeftLowerLeg);
            rightLowerLeg = animator.GetBoneTransform(HumanBodyBones.RightLowerLeg);
            if (head == null) return; // capsule fallback: nothing to move

            // Pick the bones the scripts below twist. A missing bone is simply skipped.
            Transform[] wanted = { spine, chest, upperChest, neck, head, leftUpperArm, rightUpperArm, leftLowerArm, rightLowerArm, leftUpperLeg, rightUpperLeg, leftLowerLeg, rightLowerLeg };
            tracks.Clear();
            for (int i = 0; i < wanted.Length; i++)
            {
                if (wanted[i] == null) continue;
                tracks.Add(new BoneTrack { bone = wanted[i], seed = i * 7.31f });
            }
            bonesFound = true;
        }

        private bool IsLimb(Transform bone)
        {
            return bone == leftUpperArm || bone == rightUpperArm || bone == leftLowerArm || bone == rightLowerArm
                || bone == leftUpperLeg || bone == rightUpperLeg || bone == leftLowerLeg || bone == rightLowerLeg;
        }

        // If the bone still holds what we wrote last time, the Animator did not repose it: hand back the base pose.
        // Otherwise the Animator moved it, and its new pose becomes the base.
        private static void Capture(BoneTrack track)
        {
            if (track.bone == null) return;
            if (track.active && Quaternion.Angle(track.bone.localRotation, track.written) < 0.01f)
            {
                track.bone.localRotation = track.baseLocal;
            }
            else
            {
                track.baseLocal = track.bone.localRotation;
            }
        }

        private static void Restore(BoneTrack track)
        {
            if (track.bone != null && track.active && Quaternion.Angle(track.bone.localRotation, track.written) < 0.01f)
            {
                track.bone.localRotation = track.baseLocal;
            }
            track.active = false;
        }

        // Turn a bone around a world axis, whatever way the body lies.
        private static void Rotate(Transform bone, Vector3 axis, float degrees)
        {
            if (bone == null || Mathf.Abs(degrees) < 0.001f) return;
            bone.rotation = Quaternion.AngleAxis(degrees, axis) * bone.rotation;
        }

        // Smooth random numbers between 0 and 1.
        private static float Noise(float x, float y)
        {
            return Mathf.PerlinNoise(x, y + 3.7f);
        }
    }
}
