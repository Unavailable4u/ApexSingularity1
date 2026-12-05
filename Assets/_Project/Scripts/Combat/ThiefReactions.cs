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
    ///
    /// Patch 26, surrender: once Raaid sits on him (Struggling), the thief raises both hands in front of his face, forearms up and
    /// palms toward Raaid, and shakes them as if saying "stop, stop". He looks straight at Raaid (the director gives him lookTarget),
    /// and he does not shake his head any more, because that was looking away. When the killing punch lands the hands drop.
    /// Both gestures are done by aiming bones at world directions (like HeadTurn), so they work whichever way he fell.
    ///
    /// Patch 27, looking at Raaid: the head is now solved directly. The script works out the orientation the head must have so his face points
    /// at the target (the camera, when it is the first-person shot) with the top of his head toward the crown side of the torso, and sets it,
    /// so it does not depend on how the held fall left the head. Before it nudged the head by the shortest turn, which could leave it facing
    /// away from Raaid. If his face is still a bit off, turn \"faceCorrection\" while playing. The Console prints the error once per run.
    ///
    /// Patch 28, why the head still looked down: patch 27 measured which way his face points ONCE, in Start. That runs after the director's
    /// Start (this script has execution order 50), so it could see him already in a pose, and it assumed the bone's own axes. Now the face axis
    /// is measured from the avatar's own neutral T-pose (HumanPoseHandler with every muscle at 0), using the shoulders and spine as the
    /// reference, so it does not depend on when it runs or on how the rig's bones are turned. He also aims from where his EYES are (a little above
    /// and in front of the head bone) and not from the neck, which matters when the camera is only a metre away.
    ///
    /// Patch 29, why he still looked the wrong way: patches 27 and 28 both worked out which way his face points from a pose the script had to
    /// guess at (the start-up pose, then a T-pose built from shoulder positions). Nobody could check either in the Console before the next patch, and
    /// the head went the opposite way both times. Now the face axis is taken from something that is certain: while he is UPRIGHT and his head is not
    /// turned (before the fall, while he stands up and runs at Raaid), his face points along his root's forward, because the model sits on the root
    /// with no turn and the director moves him along that forward. A few dozen frames of that are averaged into the face axis (SampleLiveFace).
    /// If the rig has eye bones, the axis is also checked against them and turned round if the eyes are behind it (CheckAgainstEyes). The T-pose
    /// measurement stays as the fallback. The Console line says which one was used and how far they disagreed. If the face STILL points the opposite
    /// way, tick "flipFaceAxis" while playing. The turn limit is also capped (maxLookTurnCap) so the neck never twists right round.
    ///
    /// Patch 27, dying: when the killing punch lands the arms and legs stop following the held fall pose and become limp. Each limb is a
    /// two-bone chain pinned to the shoulder or hip that falls under gravity, rests on the road and is kept out of the torso, so the hands
    /// drop onto the ground (or onto his chest) like a dead man's. His head also comes to rest facing the sky.
    ///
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

        [Header("Surrender (hands up, looking at Raaid)")]
        [Tooltip("Untick to go back to the old squirming only.")]
        public bool surrender = true;
        [Tooltip("What he looks at: Raaid's head. The director sets it. Empty = the object tagged Player.")]
        public Transform lookTarget;
        [Tooltip("Seconds he takes to bring his hands up when Raaid sits on him.")]
        public float surrenderSeconds = 0.4f;
        [Tooltip("The most his head may turn to face Raaid, in degrees. Very high on purpose: he must look at Raaid whichever way the fall left his head.")]
        public float maxLookTurnDegrees = 175f;
        [Tooltip("Look into the camera lens instead of at Raaid's head when the camera is this close to Raaid (the first-person shot). 0 = never.")]
        public float lookIntoCameraWithin = 2.5f;
        [Tooltip("Fine tuning while playing. If his face points a little off, turn this: X tips the face down (+) or up (-), Y turns it to his right (+) or left (-). 0, 0, 0 = as measured.")]
        public Vector3 faceCorrection = Vector3.zero;
        [Tooltip("Patch 29. Measure which way his face points from the live pose while he stands upright and runs (his face is along his root's forward then). Untick to use only the T-pose measurement.")]
        public bool calibrateFromPose = true;
        [Tooltip("Patch 29. If his face still points exactly the opposite way from the camera, tick this (works while playing). It turns the measured face axis half a turn.")]
        public bool flipFaceAxis = false;
        [Tooltip("Patch 29. The most his head may turn from where the fall left it, whatever 'Max Look Turn Degrees' says (an older scene may still hold 175 there). Keeps the neck from twisting right round.")]
        public float maxLookTurnCap = 110f;
        [Tooltip("Where his eyes are, compared with the head bone (the bone sits at the top of the neck). Metres at a body height of 1.8 m: up, and out of the face. He looks from here, not from the neck.")]
        public float eyeAboveHeadBone = 0.1f;
        public float eyeForwardOfHeadBone = 0.07f;
        [Tooltip("Upper arm: how much it points out to the side, toward the top of his head, and up. These three are mixed, so only the ratio matters.")]
        public float upperArmOut = 0.6f;
        public float upperArmTowardHead = 0.5f;
        public float upperArmUp = 0.15f;
        [Tooltip("Forearm: how much it points up (toward Raaid), in toward his face, and toward the top of his head. Mostly up = hands raised in front of the face.")]
        public float forearmUp = 0.85f;
        public float forearmInward = 0.3f;
        public float forearmTowardHead = 0.1f;
        [Tooltip("The \"stop, stop\" shake of the hands, in degrees each way, and how many shakes a second.")]
        public float handShakeDegrees = 12f;
        public float handShakeSpeed = 2.2f;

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

        [Header("Dead man (limp limbs and head)")]
        [Tooltip("When the killing punch lands the arms and legs go limp: they fall under gravity and lie on the ground. Untick to keep them in the held fall pose.")]
        public bool limpLimbs = true;
        [Tooltip("The legs go limp too (a half-fallen body often has a knee in the air).")]
        public bool limpLegs = true;
        [Tooltip("How hard gravity pulls the limp limbs, in metres per second squared.")]
        public float limbGravity = 9.81f;
        [Tooltip("How much of the limb's speed is kept each step. Lower = it settles faster.")]
        public float limbSpeedKept = 0.992f;
        [Tooltip("Height of the road, in metres. The director sets it from its own groundLevel.")]
        public float groundLevel = 0f;
        [Tooltip("The dead head rests facing the sky (as a dead man's does) instead of however the held fall left it.")]
        public bool deadHeadFacesSky = true;

        private class BoneTrack
        {
            public Transform bone;
            public Quaternion baseLocal;   // what the animation had posed
            public Quaternion written;     // what this script wrote on top
            public bool active;
            public float seed;             // each bone twitches differently
        }

        private readonly List<BoneTrack> tracks = new List<BoneTrack>();
        private Transform hips, head, neck, spine, chest, upperChest;
        private Transform leftUpperArm, rightUpperArm, leftLowerArm, rightLowerArm, leftHand, rightHand;
        private Transform leftUpperLeg, rightUpperLeg, leftLowerLeg, rightLowerLeg, leftFoot, rightFoot;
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
        private float surrenderWeight;     // 0..1, how far his hands are up
        private float lookWeight;          // 0..1, how much he looks at Raaid
        private Vector3 headForwardLocal = Vector3.forward; // the way his face points, in the head bone's own space (measured while he stands)
        private Vector3 headUpLocal = Vector3.up;           // the way the top of his head points, in the head bone's own space
        private bool faceMeasured;
        private HeadTurn headTurn;                       // on the same character: while it is turning the head, the live pose is not his neutral face
        private bool liveCalibrated;                     // the face axis has been taken from the live upright pose
        private int liveSamples;
        private Vector3 liveForwardSum, liveUpSum;       // face and top-of-head directions in the head bone's space, added up over the samples
        private const int LiveSamplesNeeded = 40;
        private string eyeCheckResult = "no eye bones in this rig";
        private string faceMeasuredBy = "not measured";   // what the face axis came from, printed in the Console line
        private Animator bodyAnimator;
        private float bodyScale = 1f;                    // the model's size compared with a 1.8 m person
        private bool lookReported;         // the Console line about the look error is printed once per run
        private float deadLookWeight;      // 0..1, how far the dead head has settled to face the sky
        private bool limpActive;           // true from the killing punch on

        private class Limb
        {
            public Transform upper, lower, end;   // shoulder, elbow, wrist (or hip, knee, ankle)
            public bool isArm;
            public float l1, l2;                  // bone lengths in metres
            public float r1, r2;                  // how far the joint centres stay above the road (the thickness of the limb)
            public Vector3 p1, p2, q1, q2;        // elbow and wrist now, and one step ago (that difference is the speed)
            public Vector3 hinge;                 // the way the joint may fold (zero = unknown)
            public bool started;
            public bool hasRecorded;
            public Vector3 rec1, rec2;            // where the joints were drawn last frame, so the fall starts from what the player saw
        }
        private readonly List<Limb> limbs = new List<Limb>();
        private float stillSeconds;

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
            limpActive = limpLimbs;   // from now on the arms and legs fall instead of following the held pose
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
            surrenderWeight = 0f;
            lookWeight = 0f;
            deadLookWeight = 0f;
            limpActive = false;
            lookReported = false;
            stillSeconds = 0f;
            for (int i = 0; i < limbs.Count; i++)
            {
                limbs[i].started = false;
                limbs[i].hasRecorded = false;
            }
        }

        // ---------------------------------------------------------------- unity

        private void Start()
        {
            // FindBones also measures the face axis (MeasureFace), from the avatar's neutral pose, so it does not matter that this
            // runs after the director's Start.
            FindBones();
        }

        private void OnDisable()
        {
            for (int i = 0; i < tracks.Count; i++) Restore(tracks[i]);
        }

        private void LateUpdate()
        {
            // While he is just standing and running (nothing of ours is on his bones yet), learn which way his face points.
            if (calibrateFromPose && !liveCalibrated && mode == Mode.Off && bonesFound && head != null) SampleLiveFace();

            if (mode == Mode.Off || !bonesFound || head == null) return;

            float dt = Time.deltaTime;
            // During a hit-stop the Animator does not repose the bones. Writing again would pile up, so do nothing.
            if (dt < 0.0001f) return;

            time += dt;
            StepSpring(dt);
            StepEnergy(dt);
            StepDying(dt);
            StepSurrender(dt);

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

        // Hands come up while Raaid sits on him and drop when he dies. He looks at Raaid for as long as he is struggling.
        private void StepSurrender(float dt)
        {
            bool pleading = surrender && mode == Mode.Struggling;
            surrenderWeight = Mathf.MoveTowards(surrenderWeight, pleading ? 1f : 0f, dt / Mathf.Max(0.05f, pleading ? surrenderSeconds : 0.25f));
            lookWeight = Mathf.MoveTowards(lookWeight, pleading ? 1f : 0f, dt / 0.3f);
            bool dead = deadHeadFacesSky && (mode == Mode.Dying || mode == Mode.Dead);
            deadLookWeight = Mathf.MoveTowards(deadLookWeight, dead ? 1f : 0f, dt / 0.4f);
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
            Vector3 headAxis = SpineDirection();                 // neck toward head, before he turns to look: the arms are aimed from this
            Vector3 torsoAxis = TorsoDirection();                // hips toward neck: the top of his head points this way
            Vector3 tiltAxis = Vector3.Cross(headAxis, pushDirection);
            bool canTilt = tiltAxis.sqrMagnitude > 0.0001f;
            if (canTilt) tiltAxis.Normalize();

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

            // Face Raaid first (or, once he is dead, the sky), then the shake and the snap are added on top of that.
            LookAtTarget(torsoAxis);
            LookAtSky(torsoAxis);

            // The head: shake, snap, slump. They turn around the neck as it is NOW (after he turned to look), not before.
            Vector3 turnAxis = SpineDirection();
            Vector3 headTiltAxis = Vector3.Cross(turnAxis, pushDirection);
            bool canTiltHead = headTiltAxis.sqrMagnitude > 0.0001f;
            if (canTiltHead) headTiltAxis.Normalize();

            // While he pleads he looks at Raaid, so the "no, no" head shake fades out (a shaking head looks away from him).
            float shake = Mathf.Sin(t * headShakeSpeed * 2f * Mathf.PI + noiseSeed) * headShakeDegrees * energy * (1f - 0.85f * lookWeight);
            float snap = spring * hitSide * hitHeadTwistDegrees;
            float slumpTwist = slump * deadHeadSlumpDegrees * hitSide;
            float headTwist = shake + snap + slumpTwist;
            float headTilt = spring * hitHeadTiltDegrees + slump * deadHeadSlumpDegrees * 0.5f;

            // Neck takes a share of the head's turn, so the snap does not look like a hinge.
            Rotate(neck, turnAxis, headTwist * 0.35f);
            if (canTiltHead) Rotate(neck, headTiltAxis, headTilt * 0.35f);
            Rotate(head, turnAxis, headTwist * 0.65f);
            if (canTiltHead) Rotate(head, headTiltAxis, headTilt * 0.65f);

            // The hands go up, in front of his face. Not once the limbs are limp.
            if (!limpActive) PutHandsUp(headAxis);

            // Arms and legs: little twitches, and a flail when he is hit. The arms twitch much less while the hands are up.
            for (int i = 0; i < tracks.Count; i++)
            {
                BoneTrack track = tracks[i];
                if (!IsLimb(track.bone)) continue;
                if (limpActive) continue;                         // limp limbs are moved by the simulation below
                float amount = twitchDegrees * energy + Mathf.Abs(spring) * hitBodyDegrees * 1.2f;
                if (IsArm(track.bone)) amount *= 1f - 0.8f * surrenderWeight;
                if (amount < 0.01f) continue;
                float n = t * twitchSpeed + track.seed;
                Vector3 axis = new Vector3(Noise(n, 0f) - 0.5f, Noise(n, 11f) - 0.5f, Noise(n, 23f) - 0.5f);
                if (axis.sqrMagnitude < 0.0001f) continue;
                float angle = (Noise(n, 37f) - 0.5f) * 2f * amount;
                Rotate(track.bone, axis.normalized, angle);
            }

            if (limpActive) StepLimbs(Time.deltaTime);
            else RecordLimbs();
        }

        // Turns the neck and head so his face points at the target (Raaid, or the camera lens when it is right by Raaid).
        private void LookAtTarget(Vector3 torsoUp)
        {
            if (lookWeight <= 0.001f || head == null) return;
            if (lookTarget == null)
            {
                GameObject player = GameObject.FindWithTag("Player");
                if (player == null) return;
                lookTarget = player.transform;
            }

            Vector3 point = lookTarget.position;
            if (lookIntoCameraWithin > 0f)
            {
                Camera main = Camera.main;
                if (main != null && Vector3.Distance(main.transform.position, point) < lookIntoCameraWithin) point = main.transform.position;
            }

            // He looks from his eyes, which sit above and in front of the head bone. Turning the head moves them a little, so the
            // solve is done twice: the second time from where the eyes will be.
            Quaternion faceBasis = FaceBasis();
            Vector3 eyeLocal = faceBasis * new Vector3(0f, eyeAboveHeadBone * bodyScale, eyeForwardOfHeadBone * bodyScale);
            Vector3 wanted = DirectionTo(point, head.position + head.rotation * eyeLocal, head.position);
            Quaternion target;
            float share;
            if (!SolveFace(wanted, torsoUp, faceBasis, out target, out share)) return;
            wanted = DirectionTo(point, head.position + target * eyeLocal, head.position);
            if (!SolveFace(wanted, torsoUp, faceBasis, out target, out share)) return;
            ApplyFace(target, share, lookWeight);

            // Say once what was measured, so a wrong face can be seen in the Console and not only guessed at.
            if (!lookReported && lookWeight > 0.98f)
            {
                lookReported = true;
                Vector3 face = FaceDirection();
                Vector3 toPoint = (point - head.position).normalized;
                Vector3 torso = TorsoDirection();
                Debug.Log("[ThiefReactions] Looking at " + (point == lookTarget.position ? "Raaid" : "the camera lens") + ": face is "
                    + Vector3.Angle(face, toPoint).ToString("F1") + " degrees from the target (about 0 to 10 is right, the eyes sit above the bone). "
                    + "Head is bent " + Vector3.Angle(torso, head.rotation * FaceBasis() * Vector3.up).ToString("F0") + " degrees from the spine. "
                    + "Face axis measured from: " + faceMeasuredBy + (flipFaceAxis ? " (flipped by flipFaceAxis)" : "") + ". Eye check: " + eyeCheckResult + ". Face is the head bone's " + AxisName(headForwardLocal)
                    + " axis, top of head is its " + AxisName(headUpLocal) + " axis. If the face still points wrong, turn faceCorrection.");
            }
        }

        private static Vector3 DirectionTo(Vector3 point, Vector3 from, Vector3 fallbackFrom)
        {
            Vector3 d = point - from;
            if (d.sqrMagnitude < 0.0001f) d = point - fallbackFrom;
            return d.sqrMagnitude < 0.0001f ? Vector3.up : d.normalized;
        }

        // "+X", "-Z" and so on: the bone axis that a direction in the bone's own space lines up with best.
        private static string AxisName(Vector3 local)
        {
            float ax = Mathf.Abs(local.x), ay = Mathf.Abs(local.y), az = Mathf.Abs(local.z);
            if (ax >= ay && ax >= az) return local.x >= 0f ? "+X" : "-X";
            if (ay >= az) return local.y >= 0f ? "+Y" : "-Y";
            return local.z >= 0f ? "+Z" : "-Z";
        }

        // Once he is dead his head rests facing the sky.
        private void LookAtSky(Vector3 torsoUp)
        {
            if (deadLookWeight <= 0.001f || head == null) return;
            AimFace(Vector3.up, torsoUp, deadLookWeight);
        }

        // The way his face points right now, in the world, including the tuning in faceCorrection.
        private Vector3 FaceDirection()
        {
            return head.rotation * FaceBasis() * Vector3.forward;
        }

        // The head bone's own space turned so that its Z points out of the face and its Y points to the top of the head.
        private Quaternion FaceBasis()
        {
            Quaternion basis = Quaternion.LookRotation(flipFaceAxis ? -headForwardLocal : headForwardLocal, headUpLocal);
            if (faceCorrection != Vector3.zero) basis = basis * Quaternion.Euler(faceCorrection.x, faceCorrection.y, faceCorrection.z);
            return basis;
        }

        private void AimFace(Vector3 wanted, Vector3 torsoUp, float weight)
        {
            Quaternion target;
            float share;
            if (!SolveFace(wanted, torsoUp, FaceBasis(), out target, out share)) return;
            ApplyFace(target, share, weight);
        }

        // Works out the head orientation whose face points along "wanted", with the top of the head toward the crown side of the torso
        // (so the head is not rolled). It does not depend on how the head was posed before.
        private bool SolveFace(Vector3 wanted, Vector3 torsoUp, Quaternion faceBasis, out Quaternion target, out float share)
        {
            target = head.rotation;
            share = 0f;
            Vector3 face = head.rotation * faceBasis * Vector3.forward;
            float angle = Vector3.Angle(face, wanted);
            float limit = Mathf.Max(1f, Mathf.Min(maxLookTurnDegrees, maxLookTurnCap));
            share = angle > limit ? limit / angle : 1f;   // never flip the head right round

            Vector3 crown = Vector3.ProjectOnPlane(torsoUp, wanted);
            if (crown.sqrMagnitude < 0.0001f) crown = Vector3.ProjectOnPlane(head.rotation * faceBasis * Vector3.up, wanted);
            if (crown.sqrMagnitude < 0.0001f) return false;
            crown.Normalize();

            target = Quaternion.LookRotation(wanted, crown) * Quaternion.Inverse(faceBasis);
            return true;
        }

        // The neck turns a part of the way, then the head goes the rest, so it looks like a neck and not a hinge.
        private void ApplyFace(Quaternion target, float share, float weight)
        {
            float w = Mathf.Clamp01(share * weight);
            if (neck != null)
            {
                Quaternion total = target * Quaternion.Inverse(head.rotation);
                neck.rotation = Quaternion.Slerp(Quaternion.identity, total, 0.4f * w) * neck.rotation;
            }
            head.rotation = Quaternion.Slerp(head.rotation, target, w);
        }

        // ---------------------------------------------------------------- which way the face points (measured from the neutral pose)

        // Finds the head bone's face axis and top-of-head axis. The best source is the avatar's own T-pose (every muscle at 0): there the
        // head is level and faces the front of the body, whatever the rig's bone axes are. The front of the body is worked out from the
        // spine and the line between the shoulders, so nothing is assumed about the model's axes. If that cannot be done, the current
        // pose is used (the old way).
        private void MeasureFace()
        {
            if (faceMeasured || head == null) return;
            Vector3 forward, up;
            Quaternion headRotation;
            if (TryNeutralFrame(out forward, out up, out headRotation))
            {
                Quaternion inverse = Quaternion.Inverse(headRotation);
                headForwardLocal = inverse * forward;
                headUpLocal = inverse * up;
                faceMeasuredBy = "the avatar's neutral T-pose";
            }
            else
            {
                headForwardLocal = Quaternion.Inverse(head.rotation) * transform.forward;
                headUpLocal = Quaternion.Inverse(head.rotation) * transform.up;
                faceMeasuredBy = "the pose at start-up (the neutral pose could not be read, so this may be off)";
            }
            faceMeasured = true;
            CheckAgainstEyes();
        }

        // ---------------------------------------------------------------- which way the face points (measured from the live pose, patch 29)

        // Called every frame until it has enough samples. A sample counts only when he really is in his neutral stance: the spine is upright, he is
        // not crouching (the hiding pose) and his head is not being turned (looking back at the woman). Then his face points along the root's
        // forward, whatever the rig's bone axes are, so the head bone's own axes can be worked out from it.
        private void SampleLiveFace()
        {
            if (hips == null || neck == null || head == null) return;
            if (Time.deltaTime < 0.0001f) return;

            Vector3 spineVector = neck.position - hips.position;
            float spineLength = spineVector.magnitude;
            if (spineLength < 0.05f) return;
            Vector3 bodyUp = spineVector / spineLength;
            if (Vector3.Dot(bodyUp, Vector3.up) < 0.92f) return;                         // leaning over or lying
            if (hips.position.y - transform.position.y < 1.2f * spineLength) return;     // crouching
            if (headTurn == null) headTurn = GetComponent<HeadTurn>();
            if (headTurn != null && headTurn.IsTurned) return;                           // looking over his shoulder

            Vector3 forward = Vector3.ProjectOnPlane(transform.forward, bodyUp);
            if (forward.sqrMagnitude < 0.25f) return;
            forward.Normalize();

            Quaternion inverse = Quaternion.Inverse(head.rotation);
            liveForwardSum += inverse * forward;
            liveUpSum += inverse * bodyUp;
            liveSamples++;
            if (liveSamples >= LiveSamplesNeeded) FinishLiveCalibration();
        }

        private void FinishLiveCalibration()
        {
            Vector3 meanForward = liveForwardSum / liveSamples;
            Vector3 meanUp = liveUpSum / liveSamples;
            // The samples must agree with each other (a mean of unit vectors that point everywhere is short). If not, start again.
            if (meanForward.magnitude < 0.9f || meanUp.magnitude < 0.9f)
            {
                liveSamples = 0;
                liveForwardSum = Vector3.zero;
                liveUpSum = Vector3.zero;
                return;
            }

            Vector3 forwardLocal = meanForward.normalized;
            Vector3 upLocal = Vector3.ProjectOnPlane(meanUp, forwardLocal);
            if (upLocal.sqrMagnitude < 0.01f)
            {
                liveSamples = 0;
                liveForwardSum = Vector3.zero;
                liveUpSum = Vector3.zero;
                return;
            }

            float disagreement = faceMeasured ? Vector3.Angle(forwardLocal, headForwardLocal) : -1f;
            string before = faceMeasuredBy;
            headForwardLocal = forwardLocal;
            headUpLocal = upLocal.normalized;
            faceMeasured = true;
            liveCalibrated = true;
            faceMeasuredBy = "the live standing pose (his face points along his root's forward there)";
            CheckAgainstEyes();

            Debug.Log("[ThiefReactions] Face axis taken from the live standing pose: the head bone's " + AxisName(headForwardLocal) + " axis is the face, "
                + AxisName(headUpLocal) + " is the top of the head. "
                + (disagreement >= 0f ? "The earlier measurement (" + before + ") differed from it by " + disagreement.ToString("F0") + " degrees"
                    + (disagreement > 25f ? " - that was the old head problem, now replaced." : " - they agree.") : "There was no earlier measurement.")
                + " Eye check: " + eyeCheckResult + ".");
        }

        // If the rig has eye bones, the eyes must be in FRONT of the face axis. If they are behind it, the axis points out of the back of the head,
        // so turn it round. (Only the sign is checked. Without eye bones this does nothing.)
        private void CheckAgainstEyes()
        {
            if (bodyAnimator == null || head == null) return;
            Transform leftEye = bodyAnimator.GetBoneTransform(HumanBodyBones.LeftEye);
            Transform rightEye = bodyAnimator.GetBoneTransform(HumanBodyBones.RightEye);
            if (leftEye == null && rightEye == null) return;
            Vector3 middle = leftEye != null && rightEye != null ? (leftEye.position + rightEye.position) * 0.5f : (leftEye != null ? leftEye.position : rightEye.position);
            Vector3 toEyes = Quaternion.Inverse(head.rotation) * (middle - head.position);
            if (toEyes.sqrMagnitude < 0.000001f) return;

            Vector3 flat = Vector3.ProjectOnPlane(toEyes, headUpLocal);   // across the face and out of it, not up
            if (flat.sqrMagnitude < 0.000001f) return;
            float inFront = Vector3.Dot(headForwardLocal, flat.normalized);
            if (inFront < -0.2f)
            {
                headForwardLocal = -headForwardLocal;   // a half turn about the top-of-head axis: still a proper rotation
                eyeCheckResult = "the eyes were behind the axis (" + inFront.ToString("F2") + "), so it was turned round";
            }
            else
            {
                eyeCheckResult = "the eyes are in front of the axis (" + inFront.ToString("F2") + "), fine";
            }
        }

        private bool TryNeutralFrame(out Vector3 forward, out Vector3 up, out Quaternion headRotation)
        {
            forward = transform.forward;
            up = transform.up;
            headRotation = head.rotation;
            if (bodyAnimator == null || bodyAnimator.avatar == null || !bodyAnimator.avatar.isHuman) return false;
            if (hips == null || neck == null || leftUpperArm == null || rightUpperArm == null) return false;

            // Everything under the model is put back exactly as it was, whatever happens below.
            Transform root = bodyAnimator.transform;
            Transform[] all = root.GetComponentsInChildren<Transform>(true);
            Vector3[] positions = new Vector3[all.Length];
            Quaternion[] rotations = new Quaternion[all.Length];
            Vector3[] scales = new Vector3[all.Length];
            for (int i = 0; i < all.Length; i++)
            {
                positions[i] = all[i].localPosition;
                rotations[i] = all[i].localRotation;
                scales[i] = all[i].localScale;
            }

            bool ok = false;
            HumanPoseHandler handler = null;
            try
            {
                handler = new HumanPoseHandler(bodyAnimator.avatar, root);
                HumanPose pose = new HumanPose();
                handler.GetHumanPose(ref pose);
                if (pose.muscles == null || pose.muscles.Length == 0) pose.muscles = new float[HumanTrait.MuscleCount];
                for (int i = 0; i < pose.muscles.Length; i++) pose.muscles[i] = 0f;
                handler.SetHumanPose(ref pose);

                // The spine says which way is up, the shoulders say which way is right, and the front is across the two.
                Vector3 spine = neck.position - hips.position;
                Vector3 shoulders = rightUpperArm.position - leftUpperArm.position;
                if (spine.sqrMagnitude > 0.0001f && shoulders.sqrMagnitude > 0.0001f)
                {
                    Vector3 bodyUp = spine.normalized;
                    Vector3 bodyRight = Vector3.ProjectOnPlane(shoulders, bodyUp);
                    if (bodyRight.sqrMagnitude > 0.0001f)
                    {
                        bodyRight.Normalize();
                        Vector3 bodyForward = Vector3.Cross(bodyRight, bodyUp);   // right x up = forward (Unity is left-handed)

                        // It must agree with the model's own front (the way the root object faces). If it does not, trust the root.
                        float agree = Vector3.Dot(bodyForward, root.forward);
                        if (agree < 0.5f)
                        {
                            Debug.LogWarning("[ThiefReactions] The body's front from the shoulders disagrees with the model's forward ("
                                + Mathf.Acos(Mathf.Clamp(agree, -1f, 1f)) * Mathf.Rad2Deg + " degrees). Using the model's forward instead.");
                            bodyForward = Vector3.ProjectOnPlane(root.forward, bodyUp);
                            if (bodyForward.sqrMagnitude < 0.0001f) bodyForward = root.forward;
                            bodyForward.Normalize();
                        }
                        forward = bodyForward;
                        up = Vector3.Cross(bodyForward, Vector3.Cross(bodyUp, bodyForward)).normalized;
                        headRotation = head.rotation;
                        ok = true;
                    }
                }
            }
            catch (System.Exception exception)
            {
                Debug.LogWarning("[ThiefReactions] Could not read the neutral pose: " + exception.Message);
                ok = false;
            }
            finally
            {
                for (int i = 0; i < all.Length; i++)
                {
                    if (all[i] == null) continue;
                    all[i].localPosition = positions[i];
                    all[i].localRotation = rotations[i];
                    all[i].localScale = scales[i];
                }
                if (handler != null) handler.Dispose();
            }
            return ok;
        }

        // Raises both hands: the upper arms go out beside the head, the forearms point up in front of the face, and the hands shake.
        private void PutHandsUp(Vector3 towardHead)
        {
            if (surrenderWeight <= 0.001f) return;
            if (leftUpperArm == null || rightUpperArm == null) return;
            Vector3 middle = (leftUpperArm.position + rightUpperArm.position) * 0.5f;
            AimArm(leftUpperArm, leftLowerArm, leftHand, middle, towardHead, 0f);
            AimArm(rightUpperArm, rightLowerArm, rightHand, middle, towardHead, Mathf.PI);
        }

        private void AimArm(Transform upper, Transform lower, Transform hand, Vector3 shoulderMiddle, Vector3 towardHead, float shakePhase)
        {
            if (upper == null || lower == null || hand == null) return;

            // Sideways, away from the middle of the shoulders, whichever way he lies.
            Vector3 outward = upper.position - shoulderMiddle;
            outward -= Vector3.Project(outward, towardHead);
            if (outward.sqrMagnitude < 0.00001f) return;
            outward.Normalize();

            Vector3 upperWanted = (outward * upperArmOut + towardHead * upperArmTowardHead + Vector3.up * upperArmUp).normalized;
            AimBone(upper, lower.position - upper.position, upperWanted, surrenderWeight);

            // The forearm moved with the upper arm. Now point it up, a little in toward his face, and shake it side to side.
            Vector3 forearmWanted = (Vector3.up * forearmUp - outward * forearmInward + towardHead * forearmTowardHead).normalized;
            float shake = Mathf.Sin(time * handShakeSpeed * 2f * Mathf.PI + shakePhase) * handShakeDegrees;
            forearmWanted = Quaternion.AngleAxis(shake, towardHead) * forearmWanted;
            AimBone(lower, hand.position - lower.position, forearmWanted, surrenderWeight);
        }

        // Turns a bone, around a world axis, so the direction "now" (the bone's own length) points along "wanted".
        private static void AimBone(Transform bone, Vector3 now, Vector3 wanted, float weight)
        {
            if (now.sqrMagnitude < 0.00001f || wanted.sqrMagnitude < 0.00001f) return;
            Quaternion turn = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(now, wanted), weight);
            bone.rotation = turn * bone.rotation;
        }

        private bool IsArm(Transform bone)
        {
            return bone == leftUpperArm || bone == rightUpperArm || bone == leftLowerArm || bone == rightLowerArm;
        }

        // The direction from the neck to the head (the way the top of his head points). Falls back to the bone's own up.
        private Vector3 SpineDirection()
        {
            Vector3 direction = neck != null ? head.position - neck.position : head.position - (head.parent != null ? head.parent.position : transform.position);
            if (direction.sqrMagnitude < 0.0001f) return transform.up;
            return direction.normalized;
        }

        // ---------------------------------------------------------------- limp limbs

        // While he is alive, remember where each elbow and wrist (or knee and ankle) was drawn. The fall starts from there.
        private void RecordLimbs()
        {
            for (int i = 0; i < limbs.Count; i++)
            {
                Limb limb = limbs[i];
                limb.rec1 = limb.lower.position;
                limb.rec2 = limb.end.position;
                limb.hasRecorded = true;
            }
        }

        // Each limb is a chain: shoulder (pinned to the moving body) - elbow - wrist. The elbow and wrist are points that fall under
        // gravity, keep the bone lengths, rest on the road and stay out of the torso. The bones are then turned to follow the points.
        private void StepLimbs(float dt)
        {
            if (limbs.Count == 0 || hips == null || neck == null) return;
            dt = Mathf.Min(dt, 0.05f);
            if (dt < 0.0001f) { AimLimbs(); return; }   // hit-stop: nothing moves, but the pose is still written back

            // The torso is a capsule from the hips to the neck. Its thickness follows the body size.
            Vector3 a = hips.position;
            Vector3 b = neck.position;
            float torsoRadius = 0.27f * (b - a).magnitude;

            float moved = 0f;
            const float step = 1f / 120f;
            float remaining = dt;
            while (remaining > 0.00001f)
            {
                float h = Mathf.Min(remaining, step);
                remaining -= h;
                for (int i = 0; i < limbs.Count; i++)
                {
                    Limb limb = limbs[i];
                    if (!limb.started) StartLimb(limb);
                    moved += StepOneLimb(limb, h, a, b, torsoRadius);
                }
            }

            // Once the body has stopped moving and the limbs have lain still for a while, count him as at rest.
            bool still = moved / Mathf.Max(0.0001f, dt) < 0.02f * limbs.Count;
            stillSeconds = still ? stillSeconds + dt : 0f;
            AimLimbs();
        }

        private void StartLimb(Limb limb)
        {
            Vector3 root = limb.upper.position;
            limb.l1 = (limb.lower.position - root).magnitude;
            limb.l2 = (limb.end.position - limb.lower.position).magnitude;
            limb.r1 = (limb.isArm ? 0.22f : 0.18f) * limb.l1;
            limb.r2 = (limb.isArm ? 0.15f : 0.17f) * limb.l2;

            Vector3 elbow = limb.hasRecorded ? limb.rec1 : limb.lower.position;
            Vector3 wrist = limb.hasRecorded ? limb.rec2 : limb.end.position;
            limb.p1 = root + SafeDirection(elbow - root, limb.lower.position - root) * limb.l1;
            limb.p2 = limb.p1 + SafeDirection(wrist - limb.p1, limb.end.position - limb.lower.position) * limb.l2;
            limb.q1 = limb.p1;
            limb.q2 = limb.p2;

            // Which way the joint folds, taken from how it is bent now. An arm or leg cannot fold the other way.
            Vector3 d1 = (limb.p1 - root).normalized;
            Vector3 d2 = (limb.p2 - limb.p1).normalized;
            Vector3 fold = Vector3.Cross(d1, d2);
            limb.hinge = fold.magnitude > 0.2f ? fold.normalized : Vector3.zero;
            limb.started = true;
        }

        private static Vector3 SafeDirection(Vector3 wanted, Vector3 fallback)
        {
            if (wanted.sqrMagnitude > 0.00001f) return wanted.normalized;
            return fallback.sqrMagnitude > 0.00001f ? fallback.normalized : Vector3.down;
        }

        // One small time step for one limb (Verlet: the speed is the difference between this position and the last one).
        // Returns how far the joints moved, to tell when everything has come to rest.
        private float StepOneLimb(Limb limb, float h, Vector3 torsoA, Vector3 torsoB, float torsoRadius)
        {
            Vector3 root = limb.upper.position;   // follows the body, so it is the pinned end
            Vector3 fall = Vector3.down * (limbGravity * h * h);
            Vector3 before1 = limb.p1, before2 = limb.p2;

            Vector3 n1 = limb.p1 + (limb.p1 - limb.q1) * limbSpeedKept + fall;
            Vector3 n2 = limb.p2 + (limb.p2 - limb.q2) * limbSpeedKept + fall;
            limb.q1 = limb.p1;
            limb.q2 = limb.p2;
            limb.p1 = n1;
            limb.p2 = n2;

            for (int iteration = 0; iteration < 6; iteration++)
            {
                // Bone lengths. The shoulder cannot move, the elbow and wrist share the correction.
                Vector3 d = limb.p1 - root;
                float length = d.magnitude;
                if (length > 0.00001f) limb.p1 = root + d * (limb.l1 / length);

                Vector3 e = limb.p2 - limb.p1;
                length = e.magnitude;
                if (length > 0.00001f)
                {
                    Vector3 correction = e * ((length - limb.l2) / length) * 0.5f;
                    limb.p1 += correction;
                    limb.p2 -= correction;
                }

                // Not folded the wrong way: if it is, straighten it.
                if (limb.hinge.sqrMagnitude > 0.5f)
                {
                    Vector3 d1 = limb.p1 - root;
                    Vector3 d2 = limb.p2 - limb.p1;
                    if (Vector3.Dot(Vector3.Cross(d1, d2), limb.hinge) < 0f && d1.sqrMagnitude > 0.00001f)
                    {
                        limb.p2 = limb.p1 + d1.normalized * limb.l2;
                    }
                }

                // Arms cannot sink into the body: push the elbow and wrist out of the torso capsule.
                if (limb.isArm)
                {
                    limb.p1 = PushOutOfTorso(limb.p1, limb.r1, torsoA, torsoB, torsoRadius);
                    limb.p2 = PushOutOfTorso(limb.p2, limb.r2, torsoA, torsoB, torsoRadius);
                }

                // The road.
                limb.p1 = LandOnRoad(limb.p1, ref limb.q1, limb.r1);
                limb.p2 = LandOnRoad(limb.p2, ref limb.q2, limb.r2);
            }
            return (limb.p1 - before1).magnitude + (limb.p2 - before2).magnitude;
        }

        private Vector3 LandOnRoad(Vector3 point, ref Vector3 previous, float radius)
        {
            float floor = groundLevel + radius;
            if (point.y >= floor) return point;
            point.y = floor;
            previous.y = floor;                                   // it does not bounce
            previous.x = Mathf.Lerp(previous.x, point.x, 0.7f);   // and the road rubs the sliding off
            previous.z = Mathf.Lerp(previous.z, point.z, 0.7f);
            return point;
        }

        private static Vector3 PushOutOfTorso(Vector3 point, float radius, Vector3 a, Vector3 b, float torsoRadius)
        {
            Vector3 axis = b - a;
            float axisLength = axis.sqrMagnitude;
            if (axisLength < 0.00001f) return point;
            float along = Mathf.Clamp01(Vector3.Dot(point - a, axis) / axisLength);
            Vector3 nearest = a + axis * along;
            Vector3 away = point - nearest;
            float distance = away.magnitude;
            float needed = torsoRadius + radius;
            if (distance >= needed) return point;
            away = distance > 0.0001f ? away / distance : Vector3.up;
            return nearest + away * needed;
        }

        // Turns each limb's bones so the elbow and wrist sit where the simulation put them.
        private void AimLimbs()
        {
            for (int i = 0; i < limbs.Count; i++)
            {
                Limb limb = limbs[i];
                if (!limb.started) continue;
                AimBone(limb.upper, limb.lower.position - limb.upper.position, limb.p1 - limb.upper.position, 1f);
                AimBone(limb.lower, limb.end.position - limb.lower.position, limb.p2 - limb.lower.position, 1f);
            }
        }

        // The direction from the hips to the neck: the way the top of his head points when it rests in line with the body.
        private Vector3 TorsoDirection()
        {
            Transform from = hips != null ? hips : (spine != null ? spine : transform);
            Transform to = neck != null ? neck : head;
            Vector3 direction = to.position - from.position;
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
            bodyAnimator = animator;
            bodyScale = Mathf.Max(0.1f, animator.transform.lossyScale.y);

            hips = animator.GetBoneTransform(HumanBodyBones.Hips);
            head = animator.GetBoneTransform(HumanBodyBones.Head);
            neck = animator.GetBoneTransform(HumanBodyBones.Neck);
            spine = animator.GetBoneTransform(HumanBodyBones.Spine);
            chest = animator.GetBoneTransform(HumanBodyBones.Chest);
            upperChest = animator.GetBoneTransform(HumanBodyBones.UpperChest);
            leftUpperArm = animator.GetBoneTransform(HumanBodyBones.LeftUpperArm);
            rightUpperArm = animator.GetBoneTransform(HumanBodyBones.RightUpperArm);
            leftLowerArm = animator.GetBoneTransform(HumanBodyBones.LeftLowerArm);
            rightLowerArm = animator.GetBoneTransform(HumanBodyBones.RightLowerArm);
            leftHand = animator.GetBoneTransform(HumanBodyBones.LeftHand);
            rightHand = animator.GetBoneTransform(HumanBodyBones.RightHand);
            leftFoot = animator.GetBoneTransform(HumanBodyBones.LeftFoot);
            rightFoot = animator.GetBoneTransform(HumanBodyBones.RightFoot);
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
            limbs.Clear();
            AddLimb(leftUpperArm, leftLowerArm, leftHand, true);
            AddLimb(rightUpperArm, rightLowerArm, rightHand, true);
            if (limpLegs)
            {
                AddLimb(leftUpperLeg, leftLowerLeg, leftFoot, false);
                AddLimb(rightUpperLeg, rightLowerLeg, rightFoot, false);
            }
            bonesFound = true;
            MeasureFace();
        }

        private void AddLimb(Transform upper, Transform lower, Transform end, bool isArm)
        {
            if (upper == null || lower == null || end == null) return;
            limbs.Add(new Limb { upper = upper, lower = lower, end = end, isArm = isArm });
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
