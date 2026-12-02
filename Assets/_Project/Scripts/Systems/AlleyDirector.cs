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
    /// messenger's warning bar, and the choice: keep punching until he dies, or let go.
    /// Both endings are built. The player gets control back at the very end.
    ///
    /// All characters are Quaternius Superhero models (or a capsule if the files are missing). Their root object sits at their FEET.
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
        public PunchCounter punchCounter;
        public NotificationBar notificationBar;
        public ChoicePrompt choicePrompt;

        [Header("Story lines")]
        public StoryLine womanHelpLine;
        public StoryLine womanHelpAgainLine;
        [Tooltip("The tutorial prompt, for example: Left click to punch.")]
        public StoryLine punchPromptLine;
        [Tooltip("The messenger's warning. The speaker field is the small header on the bar, for example NOTIFICATION.")]
        public StoryLine warningLine;
        [Tooltip("Choice option, for example: Left click: Punch")]
        public StoryLine punchChoiceLine;
        [Tooltip("Choice option, for example: E: Let go")]
        public StoryLine letGoChoiceLine;
        [Tooltip("Ending: kill. The messenger's line (shown on the notification bar).")]
        public StoryLine messengerKillLine;
        [Tooltip("Ending: kill. Raaid's cold reply.")]
        public StoryLine raaidKillLine;
        [Tooltip("Ending: spare. The messenger's line (shown on the notification bar).")]
        public StoryLine messengerSpareLine;
        [Tooltip("Ending: spare. Raaid's cold reply.")]
        public StoryLine raaidSpareLine;

        [Header("The snatch")]
        [Tooltip("Seconds of quiet rain before the woman starts walking.")]
        public float startDelay = 1.5f;
        [Tooltip("Where the woman stops walking if nobody grabs her (metres, ground level).")]
        public Vector3 womanWalkTarget = new Vector3(0.6f, 0f, 4f);
        public float womanWalkSpeed = 1.4f;
        [Tooltip("How long the thief waits in the doorway after she passes him.")]
        public float lurkSeconds = 2.4f;
        [Tooltip("Keep this at or above the Run speed in AC_Mannequin (5), or the legs mix the Walk and Run clips and look wrong.")]
        public float thiefChaseSpeed = 5.2f;
        public float thiefRunSpeed = 5.2f;
        [Tooltip("How far (degrees) the thief turns his head to look back at the woman while he runs.")]
        public float lookBackDegrees = 70f;
        [Tooltip("How close behind her the thief must get to grab the purse.")]
        public float grabDistance = 0.9f;

        [Header("The bump and story punch 1")]
        [Tooltip("Centre-to-centre distance when the thief hits Raaid. About 1 means the capsules touch.")]
        public float bumpDistance = 1.0f;
        [Tooltip("How far the bump knocks the thief back, in metres.")]
        public float bumpRecoil = 0.4f;
        [Tooltip("Silent seconds after the bump, before Raaid reacts.")]
        public float afterBumpPause = 1.0f;
        [Tooltip("When the fist lands, as a fraction of the punch clip (0 = start, 1 = end). Raise it if the freeze-frame comes too early, lower it if too late.")]
        [Range(0.05f, 0.95f)]
        public float punchImpactFraction = 0.4f;
        [Tooltip("How close Raaid steps to the thief for the first punch (centre to centre, metres).")]
        public float punchStandDistance = 0.9f;
        [Tooltip("Seconds the whole game freezes at the moment of impact. Makes the punch feel heavy.")]
        public float hitStopSeconds = 0.07f;
        public float shakeStrength = 0.15f;
        [Tooltip("How far the punch throws the thief across the ground, in metres.")]
        public float knockbackDistance = 0.6f;

        [Header("Sitting on the thief and story punch 2")]
        [Tooltip("How far Raaid leans forward over him, in degrees. 0 = upright, 90 = flat.")]
        public float sitLeanDegrees = 60f;
        [Tooltip("Height of Raaid's centre (his waist) while he sits. The mannequin thief lies about 0.3 m high.")]
        public float sitHeight = 0.65f;
        [Tooltip("Where he sits, in metres from the thief's feet toward his head.")]
        public float sitAlongBody = 1.0f;
        public float sitSeconds = 0.6f;
        [Tooltip("Pause after he sits, before the second punch.")]
        public float beforePunch2Pause = 0.6f;

        [Header("Bodies")]
        [Tooltip("Height of a knocked-down character's centre above the ground. A mannequin lying down is about this thick.")]
        public float lyingHeight = 0.28f;

        [Header("The player's punch (tutorial)")]
        [Tooltip("Seconds of quiet after story punch 2, before the prompt appears.")]
        public float beforePromptPause = 0.7f;

        [Header("The messenger's warning")]
        [Tooltip("Quiet seconds after the player's punch, before the notification bar drops in.")]
        public float beforeWarningPause = 0.6f;

        [Header("Kill or spare")]
        [Tooltip("Total punches that kill the thief. 5 = two more after the player's first (see GamePlan, rule math).")]
        public int killPunches = 5;
        [Tooltip("Seconds Raaid takes to get up off the thief.")]
        public float standUpSeconds = 0.5f;
        [Tooltip("Where the thief runs to when he is spared (ground level).")]
        public Vector3 thiefEscapeTarget = new Vector3(0f, 0f, -11f);

        // Inner half-width of the alley (the builder uses 3). Keeps Raaid from standing inside a wall.
        private const float HalfAlleyWidth = 2.3f;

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
        private Vector3 purseStartLocalScale;
        private Coroutine womanWalk;
        private GUIStyle hintStyle;
        private bool sceneEnded;
        private bool thiefKilled;

        private void Awake()
        {
            // Remember where everyone starts, so R can put them back and play the scene again.
            womanStartPose = Save(woman);
            thiefStartPose = Save(thief);
            raaidStartPose = Save(raaid);
            purseStartParent = purse.parent;
            purseStartLocalPosition = purse.localPosition;
            purseStartLocalRotation = purse.localRotation;
            purseStartLocalScale = purse.localScale;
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
            if (choicePrompt != null) choicePrompt.Hide();
            thief.gameObject.SetActive(true); // a spared thief is switched off when he escapes

            Restore(woman, womanStartPose);
            Restore(thief, thiefStartPose);
            Restore(raaid, raaidStartPose);
            UnfreezeAnimation(woman);
            UnfreezeAnimation(thief);
            UnfreezeAnimation(raaid);
            Time.timeScale = 1f;
            sceneEnded = false;
            if (punchCounter != null) punchCounter.ResetCount();
            ReleaseHeadTurn(thief);
            purse.SetParent(purseStartParent, false);
            purse.localPosition = purseStartLocalPosition;
            purse.localRotation = purseStartLocalRotation;
            purse.localScale = purseStartLocalScale; // it was resized while parented to a hand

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
            yield return PlayChoice();
            yield return PlayEnding();

            // The scene is over. The player has control again and can walk around the empty alley.
            sceneEnded = true;
            Debug.Log("[AlleyDirector] Ending reached: " + (thiefKilled ? "KILL" : "SPARE") + ". Punches counted: " + (punchCounter != null ? punchCounter.Landed : -1) + ". Press R to watch it again.");
        }

        // ---------------------------------------------------------------- beat: the snatch

        private IEnumerator PlaySnatch()
        {
            // Raaid just stands there and watches. The player cannot move him during the cutscene.
            raaidMotor.enabled = false;
            // The CharacterController is only for walking. Off, so it cannot fight our scripted moves (the step before the first punch).
            CharacterController raaidController = raaid.GetComponent<CharacterController>();
            if (raaidController != null) raaidController.enabled = false;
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
            HoldPurse(thief);

            // She tips over onto her side, toward the right wall and away from the thief's escape line.
            StartCoroutine(FallDown(woman, woman.forward, Vector3.zero, lyingHeight, 0.45f));
            Say(womanHelpLine);

            // The thief runs straight at Raaid and does not slow down. Once he is past her he looks back over
            // his shoulder at the woman, and that is why he does not see Raaid.
            Vector3 bumpPoint = new Vector3(raaid.position.x, 0f, raaid.position.z + bumpDistance);
            bool lookingBack = false;
            while (FlatDistance(thief.position, bumpPoint) > 0.05f)
            {
                MoveToward(thief, bumpPoint, thiefRunSpeed);
                if (!lookingBack && FlatDistance(thief.position, woman.position) > 1.6f)
                {
                    lookingBack = true;
                    LookBackAtWoman();
                }
                yield return null;
            }
        }

        // ---------------------------------------------------------------- beat: the bump

        private IEnumerator PlayBump()
        {
            // He hits Raaid and bounces off. Raaid does not move an inch.
            ReleaseHeadTurn(thief);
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

            // One step in, so the punch can reach him.
            yield return StepToward(raaid, thief.position, punchStandDistance, 0.2f);
            Face(raaid, thief.position);

            // The real punch animation. Wait until the fist should land.
            float punchLength = StartPunch(raaid);
            yield return new WaitForSeconds(punchLength * punchImpactFraction);

            // Impact: freeze for a moment, shake the camera, and the thief goes down.
            yield return HitStop();
            if (punchCounter != null) punchCounter.Register();
            if (cameraRig != null) cameraRig.Shake(shakeStrength, 0.3f);

            // He is thrown backward (the head goes back), away from Raaid.
            Vector3 awayFromRaaid = FlatDirection(raaid.position, thief.position);
            Vector3 slide = awayFromRaaid * knockbackDistance;
            StartCoroutine(FallDown(thief, -thief.right, slide, lyingHeight, 0.4f));

            // The purse flies out of his hand and lands on the ground beside him.
            Vector3 purseLanding = thief.position + slide + new Vector3(0.9f, 0f, 0.5f);
            StartCoroutine(DropPurse(purseLanding, 0.5f));

            // Let the punch finish, then let him land and the purse settle before the next beat.
            yield return new WaitForSeconds(Mathf.Max(0.2f, punchLength * (1f - punchImpactFraction)));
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
        private IEnumerator FallDown(Transform who, Vector3 axis, Vector3 slide, float lyingY, float seconds)
        {
            // Until there are real fall animations, a knocked-down character is a stiff body in whatever pose it was in.
            FreezeAnimation(who);
            Quaternion fromRotation = who.rotation;
            Quaternion toRotation = Quaternion.AngleAxis(90f, axis) * fromRotation;
            Vector3 fromPosition = who.position;
            Vector3 toPosition = new Vector3(fromPosition.x + slide.x, lyingY, fromPosition.z + slide.z);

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

            // A beat to read it (it is typed out first) before the choice appears.
            yield return new WaitForSeconds(2.5f);
        }

        // ---------------------------------------------------------------- beat: kill or spare

        // The player decides again and again: punch (the counter goes up) or let go. At killPunches he dies.
        private IEnumerator PlayChoice()
        {
            thiefKilled = false;
            while (true)
            {
                if (choicePrompt != null && punchChoiceLine != null && letGoChoiceLine != null)
                {
                    choicePrompt.Show(punchChoiceLine.text, letGoChoiceLine.text);
                }

                // Wait here, doing nothing, until one of the two buttons is pressed.
                bool punch = false;
                while (true)
                {
                    if (PunchButtonPressed()) { punch = true; break; }
                    if (LetGoPressed()) break;
                    yield return null;
                }
                if (choicePrompt != null) choicePrompt.Hide();

                if (!punch) yield break; // spared

                int landedAfterThisPunch = (punchCounter != null ? punchCounter.Landed : 0) + 1;
                bool killing = landedAfterThisPunch >= killPunches;
                yield return PunchFaceFromSeat(killing ? 2.0f : 1.2f); // the killing blow shakes the camera harder
                yield return new WaitForSeconds(0.5f);

                if (killing)
                {
                    thiefKilled = true;
                    yield break;
                }
            }
        }

        // The two endings. Both end with the messenger's line, then Raaid's cold reply.
        private IEnumerator PlayEnding()
        {
            if (thiefKilled)
            {
                // He stays down and does not move again. A long quiet beat first.
                yield return new WaitForSeconds(1.2f);
                yield return MessengerSays(messengerKillLine);
                yield return RaaidSays(raaidKillLine);
                yield return StandUpRaaid();
            }
            else
            {
                yield return StandUpRaaid();
                yield return ThiefEscapes();
                yield return new WaitForSeconds(0.6f);
                yield return MessengerSays(messengerSpareLine);
                yield return RaaidSays(raaidSpareLine);
            }

            if (notificationBar != null) notificationBar.Hide();
            GiveControlBack();
        }

        // The notification bar is now her voice: the same bar, new words.
        private IEnumerator MessengerSays(StoryLine line)
        {
            if (line == null) yield break;
            if (notificationBar != null) notificationBar.Show(line.speaker, line.text, 0f);
            yield return new WaitForSeconds(line.seconds);
        }

        private IEnumerator RaaidSays(StoryLine line)
        {
            if (line == null) yield break;
            Say(line);
            yield return new WaitForSeconds(line.seconds + 0.4f);
        }

        // Raaid gets off the thief and stands beside him, facing him.
        private IEnumerator StandUpRaaid()
        {
            Vector3 body = thief.up;
            body.y = 0f;
            body = body.sqrMagnitude < 0.0001f ? Vector3.forward : body.normalized;

            // Stand on whichever side of the body is nearer the middle of the alley.
            Vector3 side = Vector3.Cross(Vector3.up, body).normalized;
            if (Mathf.Abs((thief.position + side).x) > Mathf.Abs((thief.position - side).x)) side = -side;

            Vector3 standPosition = thief.position + body * sitAlongBody + side * 1.3f;
            standPosition.x = Mathf.Clamp(standPosition.x, -HalfAlleyWidth, HalfAlleyWidth);
            standPosition.y = raaidStartPose.position.y;
            Quaternion standRotation = Quaternion.LookRotation(FlatDirection(standPosition, thief.position), Vector3.up);

            Vector3 fromPosition = raaid.position;
            Quaternion fromRotation = raaid.rotation;
            float progress = 0f;
            while (progress < 1f)
            {
                progress = Mathf.Clamp01(progress + Time.deltaTime / standUpSeconds);
                float eased = progress * progress * (3f - 2f * progress);
                raaid.position = Vector3.Lerp(fromPosition, standPosition, eased);
                raaid.rotation = Quaternion.Slerp(fromRotation, standRotation, eased);
                yield return null;
            }
        }

        // The spared thief scrambles to his feet and runs out of the alley, never looking back.
        private IEnumerator ThiefEscapes()
        {
            UnfreezeAnimation(thief); // he can run again
            Quaternion fromRotation = thief.rotation;
            Quaternion toRotation = Quaternion.LookRotation(FlatDirection(thief.position, thiefEscapeTarget), Vector3.up);
            Vector3 fromPosition = thief.position;
            Vector3 toPosition = new Vector3(fromPosition.x, 0f, fromPosition.z);

            // Back up onto his feet.
            float progress = 0f;
            while (progress < 1f)
            {
                progress = Mathf.Clamp01(progress + Time.deltaTime / 0.6f);
                float eased = progress * progress * (3f - 2f * progress);
                thief.rotation = Quaternion.Slerp(fromRotation, toRotation, eased);
                thief.position = Vector3.Lerp(fromPosition, toPosition, eased);
                yield return null;
            }

            // Then run.
            while (FlatDistance(thief.position, thiefEscapeTarget) > 0.1f)
            {
                MoveToward(thief, thiefEscapeTarget, thiefRunSpeed);
                yield return null;
            }
            thief.gameObject.SetActive(false);
        }

        // The cutscene is over. Put the walking controls back, so the player can look around and move.
        private void GiveControlBack()
        {
            CharacterController controller = raaid.GetComponent<CharacterController>();
            if (controller != null) controller.enabled = true;
            raaidMotor.enabled = true;
        }

        // Punch the thief while sitting on him: the real punch animation, impact, then the rest of the swing.
        // shakeScale 1 is a normal hit.
        private IEnumerator PunchFaceFromSeat(float shakeScale)
        {
            float punchLength = StartPunch(raaid);
            yield return new WaitForSeconds(punchLength * punchImpactFraction);
            yield return HitStop();
            if (punchCounter != null) punchCounter.Register();
            if (cameraRig != null) cameraRig.Shake(shakeStrength * shakeScale, 0.35f);
            yield return new WaitForSeconds(Mathf.Max(0.15f, punchLength * (1f - punchImpactFraction)));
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

        // E on the keyboard, or the south button on a gamepad (A on an Xbox controller).
        private static bool LetGoPressed()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard.eKey.wasPressedThisFrame) return true;

            Gamepad pad = Gamepad.current;
            return pad != null && pad.buttonSouth.wasPressedThisFrame;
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

        // ---------------------------------------------------------------- helpers

        // Starts the punch clip on a character and returns how long it lasts, in seconds.
        private static float StartPunch(Transform who)
        {
            LocomotionAnimator animation = who.GetComponent<LocomotionAnimator>();
            return animation != null ? animation.PlayPunch() : 0.8f;
        }

        // Walks a character along the ground until they are "distance" metres from a point (never backwards).
        private static IEnumerator StepToward(Transform who, Vector3 point, float distance, float seconds)
        {
            Vector3 from = who.position;
            float gap = FlatDistance(from, point);
            if (gap <= distance) yield break;

            Vector3 to = from + FlatDirection(from, point) * (gap - distance);
            float progress = 0f;
            while (progress < 1f)
            {
                progress = Mathf.Clamp01(progress + Time.deltaTime / seconds);
                who.position = Vector3.Lerp(from, to, progress);
                yield return null;
            }
        }

        // The purse goes into the character's right hand and stays there (it follows the arm while he runs).
        private void HoldPurse(Transform holder)
        {
            Animator animator = holder.GetComponentInChildren<Animator>();
            Transform hand = animator != null ? animator.GetBoneTransform(HumanBodyBones.RightHand) : null;
            if (hand == null)
            {
                // No skeleton (capsule fallback): hang it at his side.
                purse.SetParent(holder, false);
                purse.localPosition = new Vector3(0.35f, 1.0f, 0.5f);
                purse.localRotation = Quaternion.identity;
                return;
            }

            // "true" keeps its size and place in the scene while it becomes a child of the hand bone.
            purse.SetParent(hand, true);
            purse.position = hand.position - holder.up * 0.12f + holder.forward * 0.05f;
            purse.rotation = holder.rotation;
        }

        // The thief turns his head over the shoulder the woman is on. The side is chosen once, so it never flips.
        private void LookBackAtWoman()
        {
            HeadTurn head = thief.GetComponent<HeadTurn>();
            if (head == null) return;
            float side = Vector3.Dot(thief.right, woman.position - thief.position) >= 0f ? 1f : -1f;
            head.LookOverShoulder(side * lookBackDegrees);
        }

        private static void ReleaseHeadTurn(Transform who)
        {
            HeadTurn head = who.GetComponent<HeadTurn>();
            if (head != null) head.Release();
        }

        private static void FreezeAnimation(Transform who)
        {
            LocomotionAnimator animation = who.GetComponent<LocomotionAnimator>();
            if (animation != null) animation.Freeze();
        }

        private static void UnfreezeAnimation(Transform who)
        {
            LocomotionAnimator animation = who.GetComponent<LocomotionAnimator>();
            if (animation != null) animation.Unfreeze();
        }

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
            if (sceneEnded) hint += "\nThe Alley prototype is complete: both endings are in. WASD to walk around.";
            GUI.Label(new Rect(12f, 8f, Screen.width * 0.8f, hintStyle.fontSize * 4f), hint, hintStyle);
        }
    }
}
