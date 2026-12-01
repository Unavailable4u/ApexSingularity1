using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using ApexSingularity.Combat;
using ApexSingularity.Player;
using ApexSingularity.UI;

namespace ApexSingularity.Systems
{
    /// <summary>
    /// Runs the alley scene as a series of small beats, one coroutine per beat.
    /// A coroutine is a method that can pause ("yield") and carry on later, which is exactly
    /// what a scripted scene needs: walk, wait, grab, run.
    ///
    /// Built so far (see docs/ALLEY_SCENE.md): the snatch, the bump, story punch 1, and Raaid
    /// sitting on the thief for story punch 2, the player's own punch (the tutorial), and the
    /// messenger's warning bar.
    /// Coming next: kill or spare.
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
        public Transform fist;
        public SubtitleBox subtitles;
        public PunchCounter punchCounter;
        public NotificationBar notificationBar;

        [Header("Story lines")]
        public StoryLine womanHelpLine;
        public StoryLine womanHelpAgainLine;
        [Tooltip("The tutorial prompt, for example: Left click to punch.")]
        public StoryLine punchPromptLine;
        [Tooltip("The messenger's warning. The speaker field is the small header on the bar, for example NOTIFICATION.")]
        public StoryLine warningLine;

        [Header("The snatch")]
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

        [Header("The bump and story punch 1")]
        [Tooltip("Centre-to-centre distance when the thief hits Raaid. About 1 means the capsules touch.")]
        public float bumpDistance = 1.0f;
        [Tooltip("How far the bump knocks the thief back, in metres.")]
        public float bumpRecoil = 0.4f;
        [Tooltip("Silent seconds after the bump, before Raaid reacts.")]
        public float afterBumpPause = 1.0f;
        [Tooltip("Where the fist rests and where it ends up when it hits, in Raaid's own space.")]
        public Vector3 fistRest = new Vector3(0.3f, 0.1f, 0.45f);
        public Vector3 fistHit = new Vector3(0.1f, 0.5f, 1.05f);
        [Tooltip("Seconds the whole game freezes at the moment of impact. Makes the punch feel heavy.")]
        public float hitStopSeconds = 0.07f;
        public float shakeStrength = 0.15f;
        [Tooltip("How far the punch throws the thief across the ground, in metres.")]
        public float knockbackDistance = 0.6f;

        [Header("Sitting on the thief and story punch 2")]
        [Tooltip("How far Raaid leans forward over him, in degrees. 0 = upright, 90 = flat.")]
        public float sitLeanDegrees = 60f;
        [Tooltip("Height of Raaid's centre while he sits. The thief lies about 0.9 m high.")]
        public float sitHeight = 1.6f;
        [Tooltip("Where he sits, in metres from the thief's feet toward his head.")]
        public float sitAlongBody = 0.9f;
        public float sitSeconds = 0.6f;
        [Tooltip("Pause after he sits, before the second punch.")]
        public float beforePunch2Pause = 0.6f;

        [Header("The player's punch (tutorial)")]
        [Tooltip("Seconds of quiet after story punch 2, before the prompt appears.")]
        public float beforePromptPause = 0.7f;

        [Header("The messenger's warning")]
        [Tooltip("Quiet seconds after the player's punch, before the notification bar drops in.")]
        public float beforeWarningPause = 0.6f;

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
        private bool sceneEnded;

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
            StartCoroutine(PlayScene());
        }

        // Never leave the game frozen if we stop in the middle of a hit-stop.
        private void OnDisable()
        {
            Time.timeScale = 1f;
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
            if (subtitles != null)
            {
                subtitles.Clear();
                subtitles.HidePrompt();
            }
            if (notificationBar != null) notificationBar.Hide();

            Restore(woman, womanStartPose);
            Restore(thief, thiefStartPose);
            Restore(raaid, raaidStartPose);
            Time.timeScale = 1f;
            sceneEnded = false;
            if (punchCounter != null) punchCounter.ResetCount();
            if (fist != null) fist.localPosition = fistRest;
            purse.SetParent(purseStartParent, false);
            purse.localPosition = purseStartLocalPosition;
            purse.localRotation = purseStartLocalRotation;

            if (cameraRig != null) cameraRig.ResetLook(raaidStartPose.rotation.eulerAngles.y);

            StartCoroutine(PlayScene());
        }

        // ---------------------------------------------------------------- the scene

        // The whole scene, beat after beat. "yield return SomeBeat()" means: run that beat, wait for it to end.
        private IEnumerator PlayScene()
        {
            yield return PlaySnatch();
            yield return PlayBump();
            yield return PlayFirstPunch();
            yield return PlaySitAndSecondPunch();
            yield return PlayPlayerPunch();
            yield return PlayWarning();

            // The scene stops here. Raaid stays sitting and you cannot move him. You can still look around.
            // Next patch: kill or spare.
            sceneEnded = true;
            Debug.Log("[AlleyDirector] The warning is up. Punches counted: " + (punchCounter != null ? punchCounter.Landed : -1) + ". Press R to watch it again.");
        }

        // ---------------------------------------------------------------- beat: the snatch

        private IEnumerator PlaySnatch()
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
            StartCoroutine(FallDown(woman, woman.forward, Vector3.zero, 0.43f, 0.45f));
            Say(womanHelpLine);

            // The thief runs straight at Raaid and does not slow down.
            Vector3 bumpPoint = new Vector3(raaid.position.x, 0f, raaid.position.z + bumpDistance);
            while (FlatDistance(thief.position, bumpPoint) > 0.05f)
            {
                MoveToward(thief, bumpPoint, thiefRunSpeed);
                yield return null;
            }
        }

        // ---------------------------------------------------------------- beat: the bump

        private IEnumerator PlayBump()
        {
            // He hits Raaid and bounces off. Raaid does not move an inch.
            if (cameraRig != null) cameraRig.Shake(shakeStrength * 0.4f, 0.15f);
            Vector3 awayFromRaaid = FlatDirection(raaid.position, thief.position);
            Vector3 recoilStart = thief.position;
            Vector3 recoilEnd = recoilStart + awayFromRaaid * bumpRecoil;
            float progress = 0f;
            while (progress < 1f)
            {
                progress = Mathf.Clamp01(progress + Time.deltaTime / 0.2f);
                thief.position = Vector3.Lerp(recoilStart, recoilEnd, progress);
                yield return null;
            }
            Face(thief, raaid.position);

            // One long, quiet second. Rain only. The thief has just touched him.
            // (Idea for the real model: Raaid looks at his shoulder like he is checking a stain.)
            yield return new WaitForSeconds(afterBumpPause);
        }

        // ---------------------------------------------------------------- beat: story punch 1

        private IEnumerator PlayFirstPunch()
        {
            Face(raaid, thief.position);

            // Fist shoots out.
            yield return MoveLocal(fist, fistRest, fistHit, 0.08f);

            // Impact: freeze for a moment, shake the camera, and the thief goes down.
            yield return HitStop();
            if (punchCounter != null) punchCounter.Register();
            if (cameraRig != null) cameraRig.Shake(shakeStrength, 0.3f);

            // He is thrown backward (the head goes back), away from Raaid.
            Vector3 awayFromRaaid = FlatDirection(raaid.position, thief.position);
            Vector3 slide = awayFromRaaid * knockbackDistance;
            StartCoroutine(FallDown(thief, -thief.right, slide, 0.45f, 0.4f));

            // The purse flies out of his hand and lands on the ground beside him.
            Vector3 purseLanding = thief.position + slide + new Vector3(0.9f, 0f, 0.5f);
            StartCoroutine(DropPurse(purseLanding, 0.5f));

            // Fist comes back.
            yield return MoveLocal(fist, fistHit, fistRest, 0.2f);

            // Let him land and the purse settle before the next beat.
            yield return new WaitForSeconds(1.0f);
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
        // "slide" also moves the feet along the ground while falling (a knockback).
        private IEnumerator FallDown(Transform who, Vector3 axis, Vector3 slide, float lyingHeight, float seconds)
        {
            Quaternion fromRotation = who.rotation;
            Quaternion toRotation = Quaternion.AngleAxis(90f, axis) * fromRotation;
            Vector3 fromPosition = who.position;
            Vector3 toPosition = new Vector3(fromPosition.x + slide.x, lyingHeight, fromPosition.z + slide.z);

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

        // ---------------------------------------------------------------- beat: sit on him, story punch 2

        private IEnumerator PlaySitAndSecondPunch()
        {
            // The CharacterController is only for walking. Switch it off so it cannot fight our scripted moves.
            CharacterController controller = raaid.GetComponent<CharacterController>();
            if (controller != null) controller.enabled = false;

            // The thief lies on his back with his head toward the dead end. Work out which way that is.
            Vector3 bodyDirection = thief.up;
            bodyDirection.y = 0f;
            bodyDirection = bodyDirection.sqrMagnitude < 0.0001f ? Vector3.forward : bodyDirection.normalized;

            // Raaid steps over him and sits on his chest, leaning in, facing his head.
            Vector3 seatPosition = thief.position + bodyDirection * sitAlongBody;
            seatPosition.y = sitHeight;
            Quaternion seatRotation = Quaternion.LookRotation(bodyDirection, Vector3.up) * Quaternion.Euler(sitLeanDegrees, 0f, 0f);

            Vector3 fromPosition = raaid.position;
            Quaternion fromRotation = raaid.rotation;
            float progress = 0f;
            while (progress < 1f)
            {
                progress = Mathf.Clamp01(progress + Time.deltaTime / sitSeconds);
                float eased = progress * progress * (3f - 2f * progress); // smooth start and end
                Vector3 position = Vector3.Lerp(fromPosition, seatPosition, eased);
                position.y += Mathf.Sin(progress * Mathf.PI) * 0.3f; // a small hop over his legs
                raaid.position = position;
                raaid.rotation = Quaternion.Slerp(fromRotation, seatRotation, eased);
                yield return null;
            }

            // She is still on the ground, still calling. Raaid never looks at her.
            Say(womanHelpAgainLine);
            yield return new WaitForSeconds(beforePunch2Pause);

            // Story punch 2.
            yield return PunchFaceFromSeat(1.3f);

            yield return new WaitForSeconds(0.8f);
        }

        // ---------------------------------------------------------------- beat: the player's punch

        private IEnumerator PlayPlayerPunch()
        {
            yield return new WaitForSeconds(beforePromptPause);

            // The counter appears showing 2, and the game waits for the player. Nothing else moves.
            if (punchCounter != null) punchCounter.visible = true;
            if (subtitles != null && punchPromptLine != null) subtitles.ShowPrompt(punchPromptLine.text);

            while (!PunchButtonPressed())
            {
                yield return null;
            }

            if (subtitles != null) subtitles.HidePrompt();

            // The player's punch looks exactly like the story ones, and the counter goes to 3.
            yield return PunchFaceFromSeat(1.0f);

            yield return new WaitForSeconds(1.0f);
        }

        // ---------------------------------------------------------------- beat: the warning

        private IEnumerator PlayWarning()
        {
            yield return new WaitForSeconds(beforeWarningPause);

            // The messenger's bar drops in and stays. It tells the player the limit, which the counter never shows.
            if (notificationBar != null && warningLine != null)
            {
                notificationBar.Show(warningLine.speaker, warningLine.text, warningLine.seconds);
            }

            // A beat to read it before anything else happens.
            yield return new WaitForSeconds(2.0f);
        }

        // Punch the thief's face while sitting on him: the fist flies to the face, impact, fist returns.
        // The fist aims at the face wherever it ended up. shakeScale 1 is a normal hit.
        private IEnumerator PunchFaceFromSeat(float shakeScale)
        {
            Vector3 faceInRaaidSpace = raaid.InverseTransformPoint(thief.TransformPoint(new Vector3(0f, 1.45f, 0.35f)));
            yield return MoveLocal(fist, fistRest, faceInRaaidSpace, 0.08f);
            yield return HitStop();
            if (punchCounter != null) punchCounter.Register();
            if (cameraRig != null) cameraRig.Shake(shakeStrength * shakeScale, 0.35f);
            yield return MoveLocal(fist, faceInRaaidSpace, fistRest, 0.25f);
        }

        // Left mouse button, or the west button on a gamepad (X on an Xbox controller).
        private static bool PunchButtonPressed()
        {
            // A click while the mouse is free only grabs the mouse back (see ThirdPersonCamera). It is not a punch.
            if (Cursor.lockState != CursorLockMode.Locked) return false;

            Mouse mouse = Mouse.current;
            if (mouse != null && mouse.leftButton.wasPressedThisFrame) return true;

            Gamepad pad = Gamepad.current;
            return pad != null && pad.buttonWest.wasPressedThisFrame;
        }

        // The whole game freezes for a split second at the moment of impact. It makes a punch feel heavy.
        private IEnumerator HitStop()
        {
            Time.timeScale = 0f;
            yield return new WaitForSecondsRealtime(hitStopSeconds);
            Time.timeScale = 1f;
        }

        // The purse leaves the thief's hand, flies in a small arc and lands flat on the ground.
        private IEnumerator DropPurse(Vector3 groundPoint, float seconds)
        {
            purse.SetParent(null, true);
            Vector3 from = purse.position;
            Vector3 to = new Vector3(groundPoint.x, 0.05f, groundPoint.z);
            Quaternion fromRotation = purse.rotation;
            Quaternion toRotation = Quaternion.Euler(90f, 35f, 0f); // lying flat

            float progress = 0f;
            while (progress < 1f)
            {
                progress = Mathf.Clamp01(progress + Time.deltaTime / seconds);
                Vector3 position = Vector3.Lerp(from, to, progress);
                position.y += Mathf.Sin(progress * Mathf.PI) * 0.7f; // the arc
                purse.position = position;
                purse.rotation = Quaternion.Slerp(fromRotation, toRotation, progress);
                yield return null;
            }
        }

        // Slides something (the fist) between two positions in its parent's space.
        private static IEnumerator MoveLocal(Transform who, Vector3 from, Vector3 to, float seconds)
        {
            if (who == null) yield break;
            float progress = 0f;
            while (progress < 1f)
            {
                progress = Mathf.Clamp01(progress + Time.deltaTime / seconds);
                who.localPosition = Vector3.Lerp(from, to, progress);
                yield return null;
            }
        }

        // ---------------------------------------------------------------- helpers

        // The flat (ground) direction from one point to another, length 1.
        private static Vector3 FlatDirection(Vector3 from, Vector3 to)
        {
            Vector3 direction = to - from;
            direction.y = 0f;
            return direction.sqrMagnitude < 0.0001f ? Vector3.forward : direction.normalized;
        }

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
            string hint = "R = replay the scene   Esc = free the mouse";
            if (sceneEnded) hint += "\nEnd of what is built so far. Kill or spare comes in the next patch.";
            GUI.Label(new Rect(12f, 8f, Screen.width * 0.8f, hintStyle.fontSize * 4f), hint, hintStyle);
        }
    }
}
