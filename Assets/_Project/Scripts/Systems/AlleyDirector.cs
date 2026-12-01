using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using ApexSingularity.Player;
using ApexSingularity.UI;

namespace ApexSingularity.Systems
{
    /// <summary>
    /// Runs the alley scene as a series of small beats, one coroutine per beat.
    /// A coroutine is a method that can pause ("yield") and carry on later, which is exactly
    /// what a scripted scene needs: walk, wait, grab, run.
    ///
    /// Beat 1 (this file, T-104 part 1): the snatch.
    /// Coming next: beat 2 (the bump and the two story punches), then the player's punch.
    ///
    /// All characters are placeholder capsules. Their root object sits at their FEET.
    /// </summary>
    [DisallowMultipleComponent]
    public class AlleyDirector : MonoBehaviour
    {
        [Header("Cast (filled in by the builder)")]
        public Transform raaid;
        public PlayerMotor raaidMotor;
        public ThirdPersonCamera cameraRig;
        public Transform woman;
        public Transform thief;
        public Transform purse;
        public SubtitleBox subtitles;

        [Header("Story lines")]
        public StoryLine womanHelpLine;

        [Header("Beat 1: the snatch")]
        [Tooltip("Seconds of quiet rain before the woman starts walking.")]
        public float startDelay = 1.5f;
        [Tooltip("Where the woman stops walking if nobody grabs her (metres, ground level).")]
        public Vector3 womanWalkTarget = new Vector3(0.6f, 0f, 4f);
        public float womanWalkSpeed = 1.4f;
        [Tooltip("How long the thief waits in the doorway after she passes him.")]
        public float lurkSeconds = 2.4f;
        public float thiefChaseSpeed = 4.5f;
        public float thiefRunSpeed = 6.5f;
        [Tooltip("How close behind her the thief must get to grab the purse.")]
        public float grabDistance = 0.9f;
        [Tooltip("Where the thief stops in front of Raaid (beat 2 will make him crash into Raaid).")]
        public float stopDistanceFromRaaid = 1.3f;

        private struct SavedPose
        {
            public Vector3 position;
            public Quaternion rotation;
        }

        private SavedPose womanStartPose;
        private SavedPose thiefStartPose;
        private SavedPose raaidStartPose;
        private Transform purseStartParent;
        private Vector3 purseStartLocalPosition;
        private Quaternion purseStartLocalRotation;
        private Coroutine womanWalk;
        private GUIStyle hintStyle;

        private void Awake()
        {
            // Remember where everyone starts, so R can put them back and play the scene again.
            womanStartPose = Save(woman);
            thiefStartPose = Save(thief);
            raaidStartPose = Save(raaid);
            purseStartParent = purse.parent;
            purseStartLocalPosition = purse.localPosition;
            purseStartLocalRotation = purse.localRotation;
        }

        private void Start()
        {
            StartCoroutine(PlayBeat1());
        }

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard.rKey.wasPressedThisFrame)
            {
                Replay();
            }
        }

        private void Replay()
        {
            StopAllCoroutines();
            womanWalk = null;
            if (subtitles != null) subtitles.Clear();

            Restore(woman, womanStartPose);
            Restore(thief, thiefStartPose);
            Restore(raaid, raaidStartPose);
            purse.SetParent(purseStartParent, false);
            purse.localPosition = purseStartLocalPosition;
            purse.localRotation = purseStartLocalRotation;

            if (cameraRig != null) cameraRig.ResetLook(raaidStartPose.rotation.eulerAngles.y);

            StartCoroutine(PlayBeat1());
        }

        // ---------------------------------------------------------------- beat 1

        private IEnumerator PlayBeat1()
        {
            // Raaid just stands there and watches. The player cannot move him during the cutscene.
            raaidMotor.enabled = false;
            yield return new WaitForSeconds(startDelay);

            // The woman walks toward the open end of the alley and the thief lurks in the doorway.
            womanWalk = StartCoroutine(WalkWoman());
            yield return new WaitForSeconds(lurkSeconds);

            // She has passed him. He steps out and catches up from behind.
            while (FlatDistance(thief.position, woman.position) > grabDistance)
            {
                MoveToward(thief, woman.position, thiefChaseSpeed);
                yield return null;
            }

            // The snatch: the purse jumps from her hand to his, and she goes down.
            StopCoroutine(womanWalk);
            womanWalk = null;
            purse.SetParent(thief, false);
            purse.localPosition = new Vector3(0.35f, 1.0f, 0.5f);
            purse.localRotation = Quaternion.identity;

            // She tips over onto her side, toward the right wall and away from the thief's escape line.
            StartCoroutine(FallDown(woman, woman.forward, 0.43f, 0.45f));
            Say(womanHelpLine);

            // The thief runs straight at Raaid.
            Vector3 stopPoint = new Vector3(raaid.position.x, 0f, raaid.position.z + stopDistanceFromRaaid);
            while (FlatDistance(thief.position, stopPoint) > 0.05f)
            {
                MoveToward(thief, stopPoint, thiefRunSpeed);
                yield return null;
            }
            Face(thief, raaid.position);

            // For now the scene stops here and you get control back, so you can look around.
            // Beat 2 (the bump and the two punches) will take over from this point.
            raaidMotor.enabled = true;
            Debug.Log("[AlleyDirector] Beat 1 (the snatch) finished. Press R to watch it again.");
        }

        private IEnumerator WalkWoman()
        {
            while (FlatDistance(woman.position, womanWalkTarget) > 0.05f)
            {
                MoveToward(woman, womanWalkTarget, womanWalkSpeed);
                yield return null;
            }
        }

        // The body tips over its feet (turning around the given axis) and ends up lying on the ground.
        // Turning around the character's forward axis = falling sideways; around the right axis = falling forward.
        private IEnumerator FallDown(Transform who, Vector3 axis, float lyingHeight, float seconds)
        {
            Quaternion fromRotation = who.rotation;
            Quaternion toRotation = Quaternion.AngleAxis(90f, axis) * fromRotation;
            Vector3 fromPosition = who.position;
            Vector3 toPosition = new Vector3(fromPosition.x, lyingHeight, fromPosition.z);

            float progress = 0f;
            while (progress < 1f)
            {
                progress = Mathf.Clamp01(progress + Time.deltaTime / seconds);
                float eased = progress * progress; // slow start, fast finish, like a real fall
                who.rotation = Quaternion.Slerp(fromRotation, toRotation, eased);
                who.position = Vector3.Lerp(fromPosition, toPosition, eased);
                yield return null;
            }
        }

        // ---------------------------------------------------------------- helpers

        private void Say(StoryLine line)
        {
            if (line == null || subtitles == null) return;
            subtitles.Show(line.speaker, line.text, line.seconds);
        }

        // Walks a character along the flat ground toward a point, turning to face the way they go.
        private static void MoveToward(Transform who, Vector3 target, float speed)
        {
            Vector3 flatTarget = new Vector3(target.x, who.position.y, target.z);
            Vector3 direction = flatTarget - who.position;
            if (direction.sqrMagnitude < 0.0001f) return;

            Quaternion look = Quaternion.LookRotation(direction.normalized, Vector3.up);
            who.rotation = Quaternion.RotateTowards(who.rotation, look, 720f * Time.deltaTime);
            who.position = Vector3.MoveTowards(who.position, flatTarget, speed * Time.deltaTime);
        }

        private static void Face(Transform who, Vector3 point)
        {
            Vector3 direction = point - who.position;
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.0001f) return;
            who.rotation = Quaternion.LookRotation(direction.normalized, Vector3.up);
        }

        private static float FlatDistance(Vector3 a, Vector3 b)
        {
            a.y = 0f;
            b.y = 0f;
            return Vector3.Distance(a, b);
        }

        private static SavedPose Save(Transform who)
        {
            return new SavedPose { position = who.position, rotation = who.rotation };
        }

        private static void Restore(Transform who, SavedPose pose)
        {
            // A CharacterController (Raaid) ignores direct moves unless it is switched off first.
            CharacterController controller = who.GetComponent<CharacterController>();
            if (controller != null) controller.enabled = false;
            who.SetPositionAndRotation(pose.position, pose.rotation);
            if (controller != null) controller.enabled = true;
        }

        private void OnGUI()
        {
            if (hintStyle == null)
            {
                hintStyle = new GUIStyle(GUI.skin.label);
                hintStyle.normal.textColor = new Color(1f, 1f, 1f, 0.6f);
            }
            hintStyle.fontSize = Mathf.Max(12, Screen.height / 60);
            GUI.Label(new Rect(12f, 8f, Screen.width * 0.6f, hintStyle.fontSize * 2f), "R = replay the scene   Esc = free the mouse", hintStyle);
        }
    }
}
