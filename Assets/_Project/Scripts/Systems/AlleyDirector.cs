using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using ApexSingularity.Cinematics;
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
    /// Both endings are built.
    ///
    /// The whole scene is a directed cutscene. The player's only input is the click (punch) and E (let go).
    /// Raaid walks down the alley by himself. The camera (CutsceneCamera) starts over his right shoulder, cuts to
    /// his eyes at the bump and stays there for the whole beating, and comes back over his shoulder once he stands up.
    ///
    /// All characters are Quaternius Superhero models (or a capsule if the files are missing). Their root object sits at their FEET.
    /// </summary>
    [DisallowMultipleComponent]
    public class AlleyDirector : MonoBehaviour
    {
        [Header("Cast (filled in by the builder)")]
        public Transform raaid;
        public CutsceneCamera cameraRig;
        public Transform woman;
        public Transform thief;
        public Transform purse;
        public SubtitleBox subtitles;
        public PunchCounter punchCounter;
        public NotificationBar notificationBar;
        public ChoicePrompt choicePrompt;

        [Header("Story lines")]
        [Tooltip("What the thief says while he is beaten: begging, apologising. Shown one after another, and again and again while the game waits for the player. Filled in by the builder (Line_Thief_Plea_01 and so on). If it is empty the director uses its own built-in list, so the scene still works before you rebuild.")]
        public StoryLine[] thiefPleaLines;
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

        [Header("Raaid's walk")]
        [Tooltip("Raaid walks along the alley by himself until the thief bumps into him. Metres per second. About 1.5 matches the Walk_Loop clip, so his feet do not slide.")]
        public float raaidWalkSpeed = 1.5f;

        [Header("Camera")]
        [Tooltip("Seconds the camera takes to move from over his shoulder to his eyes at the bump. 0 = a hard cut.")]
        public float toFirstPersonSeconds = 0.12f;
        [Tooltip("Seconds the camera takes to come back over his shoulder when he has stood up.")]
        public float toThirdPersonSeconds = 0.8f;
        [Tooltip("Spare ending: how fast (degrees per second) Raaid turns to watch the thief leave. The shoulder camera turns with him, so he stays in the shot.")]
        public float watchTurnSpeed = 240f;
        [Tooltip("Kill ending: seconds the camera stays on the scene after he has stood up, before it ends.")]
        public float endHoldSeconds = 2.5f;

        [Header("The snatch")]
        [Tooltip("Seconds of quiet rain before the woman starts walking.")]
        public float startDelay = 1.5f;
        [Tooltip("Where the woman stops walking if nobody grabs her (metres, ground level).")]
        public Vector3 womanWalkTarget = new Vector3(0.6f, 0f, 4f);
        public float womanWalkSpeed = 1.4f;
        [Tooltip("The least time (seconds, counted from when she starts walking) the thief stays hidden. He also waits until she has walked past him, so he never jumps out in front of her.")]
        public float lurkSeconds = 2.4f;
        [Tooltip("Patch 26: the thief waits crouched in the doorway, watching her come, instead of standing there. Untick to make him stand.")]
        public bool thiefHidesCrouched = true;
        [Tooltip("How far past him (metres along her path) she must be before he comes out.")]
        public float passDistance = 0.45f;
        [Tooltip("Seconds he takes to come up out of the crouch before he starts to run.")]
        public float riseSeconds = 0.4f;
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

        [Header("Lying on the ground")]
        [Tooltip("Height of the ground's top surface (metres). After a fall, the body is lowered or raised until its lowest point touches this.")]
        public float groundLevel = 0f;
        [Tooltip("Seconds the body takes to settle onto the ground after the fall is held.")]
        public float settleSeconds = 0.25f;

        [Header("Sitting on the thief and story punch 2")]
        [Tooltip("How far Raaid leans forward over him, in degrees. 0 = upright, 90 = flat. The sitting pose is upright, so a small lean points the punch at his face.")]
        public float sitLeanDegrees = 20f;
        [Tooltip("Capsule fallback only: height of Raaid's hips above the ground while he sits.")]
        public float sitHeight = 0.35f;
        [Tooltip("Where Raaid sits, in metres along the thief's body, measured from the middle between his hips and his chest. Positive = toward his head, negative = toward his feet.")]
        public float sitOffsetAlongBody = 0f;
        [Tooltip("How high Raaid's hips are above the thief's chest while he sits. Raise it if Raaid floats, lower it if he sinks into the thief.")]
        public float sitAboveBody = 0.2f;
        [Tooltip("Capsule fallback only (no skeleton to measure): metres from the thief's feet toward his head.")]
        public float sitAlongBody = 1.0f;
        public float sitSeconds = 0.6f;
        [Tooltip("Pause after he sits, before the second punch.")]
        public float beforePunch2Pause = 0.6f;

        [Header("The thief pleads and moves")]
        [Tooltip("While the game waits for the player (to punch, or to choose), the thief pleads again after this many seconds of quiet.")]
        public float pleaPauseSeconds = 3.2f;

        [Header("Slow motion while sitting on him")]
        [Tooltip("Game speed during every punch Raaid throws from the seat. 1 = normal, 0.45 = a bit slow, 0.2 = very slow. The thief's head snap slows down with it.")]
        [Range(0.1f, 1f)]
        public float seatPunchTimeScale = 0.45f;
        [Tooltip("Real seconds the game takes to speed back up to normal after the punch.")]
        public float slowMotionEaseSeconds = 0.25f;

        [Header("Falls (the Death01 clip)")]
        [Tooltip("Death01 goes from standing to lying down and then carries on. This is how far into the clip the thief is held (0 = still standing, 1 = the whole clip). Raise it if he is not down yet, lower it if the body has gone past lying.")]
        [Range(0.05f, 1f)]
        public float thiefFallHoldFraction = 0.5f;
        [Tooltip("The same for the woman. Lower than the thief's, so she ends up crumpled instead of flat.")]
        [Range(0.05f, 1f)]
        public float womanFallHoldFraction = 0.4f;
        [Tooltip("Does Death01 make the body fall backwards (head ends up behind him)? Untick it if he falls onto his face. Raaid sits on the side of his head.")]
        public bool deathFallsBackward = true;
        [Tooltip("Seconds the punch takes to throw the thief across the ground (the knockback slide).")]
        public float thiefKnockbackSeconds = 0.4f;

        [Header("Bodies (capsule fallback only)")]
        [Tooltip("Height of a tipped-over capsule's centre above the ground. Only used if the Quaternius files are missing.")]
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
        [Tooltip("The spared thief gets up by playing Death01 backwards (the library has no get-up clip). 1 = the clip's own speed, higher = quicker.")]
        public float getUpPlaybackSpeed = 1f;
        [Tooltip("Seconds the spared thief stands still after getting up, before he turns and runs.")]
        public float afterGetUpPause = 0.25f;

        /// <summary>
        /// The thief's lines. The builder turns each one into a data file (Line_Thief_Plea_01 and so on) that you can reword
        /// in the Inspector. They are only used directly if the director has no data files yet.
        /// </summary>
        public static readonly string[] DefaultThiefPleas =
        {
            "Ugh... wait... please, stop!",
            "I'm sorry! Please, don't beat me!",
            "Aargh! Stop! I'll give it back!",
            "Sorry, sorry, sorry... please!",
            "Take the purse! Just let me go!",
            "I'll never do it again, I swear!",
            "Please... no more..."
        };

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
        private Coroutine raaidWalk;
        private GUIStyle hintStyle;
        private bool sceneEnded;
        private bool thiefKilled;
        private Vector3 thiefHeadDirection = Vector3.forward; // flat; where his head points once he is down (a first guess, replaced by a measurement)
        private Vector3 raaidSeatPoint;                       // where Raaid's hips sit on the thief (set when he sits)
        private ThiefReactions thiefReactions;                // the thief's squirming and head snaps
        private bool thiefPleading;                           // he is down and still allowed to speak
        private int pleaCursor;                               // which plea comes next
        private float nextPleaTime;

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

            // The thief's squirming. The builder puts the component on him; if the scene was built before this existed, add it now.
            thiefReactions = thief.GetComponent<ThiefReactions>();
            if (thiefReactions == null) thiefReactions = thief.gameObject.AddComponent<ThiefReactions>();

            // Same idea for his lines: no data files yet means use the built-in ones.
            if (thiefPleaLines == null || thiefPleaLines.Length == 0)
            {
                thiefPleaLines = new StoryLine[DefaultThiefPleas.Length];
                for (int i = 0; i < DefaultThiefPleas.Length; i++)
                {
                    StoryLine line = ScriptableObject.CreateInstance<StoryLine>();
                    line.speaker = "Thief";
                    line.text = DefaultThiefPleas[i];
                    line.seconds = 2.4f;
                    thiefPleaLines[i] = line;
                }
                Debug.Log("[AlleyDirector] No thief lines in the scene yet, using the built-in ones. Run Apex Singularity > Build Alley Prototype to make them editable data files.");
            }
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
            raaidWalk = null;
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
            ResetPose(woman);
            ResetPose(thief);
            ResetPose(raaid);
            Time.timeScale = 1f;
            sceneEnded = false;
            if (punchCounter != null) punchCounter.ResetCount();
            ReleaseHeadTurn(thief);
            if (thiefReactions != null) thiefReactions.Release();
            thiefPleading = false;
            pleaCursor = 0;
            purse.SetParent(purseStartParent, false);
            purse.localPosition = purseStartLocalPosition;
            purse.localRotation = purseStartLocalRotation;
            purse.localScale = purseStartLocalScale; // it was resized while parented to a hand

            if (cameraRig != null) cameraRig.ResetShot();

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

            // The scene is over. There is no walking: the camera stays over Raaid's shoulder until R replays it.
            sceneEnded = true;
            Debug.Log("[AlleyDirector] Ending reached: " + (thiefKilled ? "KILL" : "SPARE") + ". Punches counted: " + (punchCounter != null ? punchCounter.Landed : -1) + ". Press R to watch it again.");
        }

        // ---------------------------------------------------------------- beat: the snatch

        private IEnumerator PlaySnatch()
        {
            // Raaid walks down the alley by himself (the player cannot move him) and does not look at what happens ahead.
            // The camera starts over his right shoulder. LocomotionAnimator turns his real speed into the walk animation.
            if (cameraRig != null)
            {
                cameraRig.SetFocus(null, 0f);
                cameraRig.CutTo(CutsceneCamera.Shot.ThirdPerson, 0f);
            }
            raaidWalk = StartCoroutine(WalkRaaid());

            // The purse is in her right hand from the first frame (patch 26). The thief is already hiding: crouched in the doorway.
            HoldPurse(woman);
            HideThief();
            yield return null;
            if (purse.IsChildOf(woman)) HoldPurse(woman); // once more, now that the Animator has run a frame
            yield return new WaitForSeconds(Mathf.Max(0f, startDelay - Time.deltaTime));

            // The woman walks toward the open end of the alley. The thief watches her from the doorway, crouched, and only
            // comes out once she has walked past him.
            womanWalk = StartCoroutine(WalkWoman());
            yield return LurkUntilSheHasPassed();
            yield return ThiefRises();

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

            // She collapses to the ground (the Death01 clip, held part of the way).
            StartCoroutine(FallDown(woman, woman.forward, Vector3.zero, 0.45f, womanFallHoldFraction));
            Say(womanHelpLine);

            // The thief runs straight at Raaid and does not slow down. Once he is past her he looks back over
            // his shoulder at the woman, and that is why he does not see Raaid. Raaid is still walking toward him,
            // so the thief aims at where Raaid is NOW, every frame, and the bump comes when they are bumpDistance apart.
            bool lookingBack = false;
            while (FlatDistance(thief.position, raaid.position) > bumpDistance)
            {
                MoveToward(thief, raaid.position, thiefRunSpeed);
                if (!lookingBack && FlatDistance(thief.position, woman.position) > 1.6f)
                {
                    lookingBack = true;
                    LookBackAtWoman();
                }
                yield return null;
            }
        }

        // ---------------------------------------------------------------- the thief hides, then comes out

        // He crouches in the doorway and looks toward her. If there is no crouch clip he just stands, as before.
        private void HideThief()
        {
            if (!thiefHidesCrouched) return;
            LocomotionAnimator animation = thief.GetComponent<LocomotionAnimator>();
            if (animation != null) animation.PlayCrouch();
        }

        // Crouched, he follows her with his eyes: his head turns toward her as she comes and goes past. He stays at least
        // lurkSeconds, and until she is passDistance metres past him along her path. (The 8 second cap is only a safety.)
        private IEnumerator LurkUntilSheHasPassed()
        {
            Vector3 walkDirection = FlatDirection(womanStartPose.position, womanWalkTarget);
            HeadTurn head = thief.GetComponent<HeadTurn>();
            float waited = 0f;
            while (waited < 8f)
            {
                float passed = Vector3.Dot(woman.position - thief.position, walkDirection);
                if (waited >= lurkSeconds && passed > passDistance) break;

                if (head != null)
                {
                    Vector3 toWoman = woman.position - thief.position;
                    toWoman.y = 0f;
                    if (toWoman.sqrMagnitude > 0.01f) head.LookOverShoulder(Vector3.SignedAngle(thief.forward, toWoman, Vector3.up));
                }
                waited += Time.deltaTime;
                yield return null;
            }
        }

        // He comes up out of the crouch, one short beat, and then the chase starts.
        private IEnumerator ThiefRises()
        {
            LocomotionAnimator animation = thief.GetComponent<LocomotionAnimator>();
            if (animation != null && thiefHidesCrouched) animation.EndPose(riseSeconds);
            if (thiefHidesCrouched) yield return new WaitForSeconds(riseSeconds * 0.7f);
            ReleaseHeadTurn(thief);
        }

        // ---------------------------------------------------------------- beat: the bump

        private IEnumerator PlayBump()
        {
            // He hits Raaid and bounces off. Raaid stops dead, as if a wall had touched him.
            if (raaidWalk != null)
            {
                StopCoroutine(raaidWalk);
                raaidWalk = null;
            }
            ReleaseHeadTurn(thief);

            // The camera moves into Raaid's eyes at the moment of the bump and stays there until he stands up again.
            ShowFirstPerson();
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
            thiefHeadDirection = deathFallsBackward ? -FlatDirection(Vector3.zero, thief.forward) : FlatDirection(Vector3.zero, thief.forward);
            Coroutine thiefFall = StartCoroutine(FallDown(thief, -thief.right, slide, thiefKnockbackSeconds, thiefFallHoldFraction));

            // The purse flies out of his hand and lands on the ground beside him.
            Vector3 purseLanding = thief.position + slide + new Vector3(0.9f, 0f, 0.5f);
            StartCoroutine(DropPurse(purseLanding, 0.5f));

            // Let the punch finish, then let him land and the purse settle before the next beat.
            yield return new WaitForSeconds(Mathf.Max(0.2f, punchLength * (1f - punchImpactFraction)));
            yield return new WaitForSeconds(1.0f);

            // Raaid measures where the thief lies, so make sure the fall has finished first.
            yield return thiefFall;

            // He is down, but not out: he groans, squirms and starts to plead.
            thiefReactions.Begin(ThiefReactions.Mode.Dazed);
            thiefPleading = true;
            ThiefSpeaks();
        }

        // Raaid walks straight ahead (the way he faces) until the bump stops this coroutine.
        private IEnumerator WalkRaaid()
        {
            while (true)
            {
                Vector3 forward = raaid.forward;
                forward.y = 0f;
                if (forward.sqrMagnitude > 0.0001f) raaid.position += forward.normalized * raaidWalkSpeed * Time.deltaTime;
                yield return null;
            }
        }

        // ---------------------------------------------------------------- camera shots

        // First person: Raaid's eyes, looking at the thief's head. Used from the bump until he stands up again.
        private void ShowFirstPerson()
        {
            if (cameraRig == null) return;
            FocusCameraOn(thief);
            cameraRig.CutTo(CutsceneCamera.Shot.FirstPerson, toFirstPersonSeconds);
        }

        // Third person: close over Raaid's right shoulder, turned toward the thief's body.
        private void ShowThirdPerson()
        {
            if (cameraRig == null) return;
            FocusCameraOn(thief);
            cameraRig.CutTo(CutsceneCamera.Shot.ThirdPerson, toThirdPersonSeconds);
        }

        // Aim the camera at a character's head bone. Without a skeleton (capsule fallback) it aims at a point above his feet.
        private void FocusCameraOn(Transform who)
        {
            LocomotionAnimator animation = who.GetComponent<LocomotionAnimator>();
            Transform bone = animation != null ? animation.GetBone(HumanBodyBones.Head) : null;
            if (bone != null) cameraRig.SetFocus(bone, 0.06f);
            else cameraRig.SetFocus(who, 1.0f);
        }

        private IEnumerator WalkWoman()
        {
            while (FlatDistance(woman.position, womanWalkTarget) > 0.05f)
            {
                MoveToward(woman, womanWalkTarget, womanWalkSpeed);
                yield return null;
            }
        }

        // The body collapses with the Death01 clip. The clip is held when it has played "holdFraction" of its length,
        // which is the moment the body is down. "slide" also moves the character along the ground (a knockback).
        // Without the Quaternius files (capsule fallback) the capsule tips over instead.
        private IEnumerator FallDown(Transform who, Vector3 fallbackAxis, Vector3 slide, float slideSeconds, float holdFraction)
        {
            LocomotionAnimator animation = who.GetComponent<LocomotionAnimator>();
            float clipSeconds = animation != null ? animation.PlayFall() : 0f;
            if (clipSeconds <= 0f)
            {
                yield return TipOver(who, fallbackAxis, slide, lyingHeight, 0.4f);
                yield break;
            }

            slideSeconds = Mathf.Max(slideSeconds, 0.01f);
            float holdAt = clipSeconds * holdFraction;
            float total = Mathf.Max(slideSeconds, holdAt);
            Vector3 fromPosition = who.position;
            Vector3 toPosition = new Vector3(fromPosition.x + slide.x, fromPosition.y, fromPosition.z + slide.z);

            bool held = false;
            float elapsed = 0f;
            while (elapsed < total)
            {
                elapsed += Time.deltaTime;
                if (!held && elapsed >= holdAt)
                {
                    animation.Freeze();
                    held = true;
                }
                float progress = Mathf.Clamp01(elapsed / slideSeconds);
                float eased = 1f - (1f - progress) * (1f - progress); // fast start, then slows: a knockback
                who.position = Vector3.Lerp(fromPosition, toPosition, eased);
                yield return null;
            }
            if (!held) animation.Freeze();

            // The clip is held part of the way, so the body may still hang above the floor. Lower it onto the ground.
            yield return SettleOnGround(who, settleSeconds);
        }

        // Measures the lowest point of a fallen body and moves it until that point touches the ground. Raaid sits on the
        // thief by measuring his bones afterwards, so he lands on the ground too.
        private IEnumerator SettleOnGround(Transform who, float seconds)
        {
            LocomotionAnimator animation = who.GetComponent<LocomotionAnimator>();
            float lowest;
            if (animation == null || !animation.TryGetLowestPoint(out lowest)) yield break;

            float drop = lowest - groundLevel;
            // Only correct a believable gap. A huge number means the measurement is wrong, so leave the body alone.
            if (Mathf.Abs(drop) < 0.01f || Mathf.Abs(drop) > 1.5f) yield break;

            Vector3 from = who.position;
            Vector3 to = from + Vector3.down * drop;
            seconds = Mathf.Max(seconds, 0.01f);
            float elapsed = 0f;
            while (elapsed < seconds)
            {
                elapsed += Time.deltaTime;
                who.position = Vector3.Lerp(from, to, Mathf.SmoothStep(0f, 1f, elapsed / seconds));
                yield return null;
            }
            who.position = to;
        }

        // The old fall, for capsules: the body tips over its feet (turning around the given axis) and ends up lying on the ground.
        private IEnumerator TipOver(Transform who, Vector3 axis, Vector3 slide, float lyingY, float seconds)
        {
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
            // Where the thief really lies is MEASURED from his skeleton: his head is the way he points, and
            // Raaid sits between his hips and his chest. (The root object stays where he stood, so it cannot tell.)
            Vector3 bodyDirection = thiefHeadDirection;
            Vector3 seatPoint = thief.position + bodyDirection * sitAlongBody;
            seatPoint.y = sitHeight;
            LocomotionAnimator thiefAnimation = thief.GetComponent<LocomotionAnimator>();
            Vector3 thiefHips, thiefChest, thiefHead;
            if (thiefAnimation != null
                && thiefAnimation.TryGetBonePosition(HumanBodyBones.Hips, out thiefHips)
                && thiefAnimation.TryGetBonePosition(HumanBodyBones.Chest, out thiefChest)
                && thiefAnimation.TryGetBonePosition(HumanBodyBones.Head, out thiefHead))
            {
                Vector3 towardHead = thiefHead - thiefHips;
                towardHead.y = 0f;
                if (towardHead.sqrMagnitude > 0.01f) bodyDirection = towardHead.normalized;
                thiefHeadDirection = bodyDirection; // the stand-up later uses it too

                Vector3 middle = Vector3.Lerp(thiefHips, thiefChest, 0.5f);
                seatPoint = middle + bodyDirection * sitOffsetAlongBody;
                seatPoint.y = Mathf.Max(thiefHips.y, thiefChest.y) + sitAboveBody;
            }
            raaidSeatPoint = seatPoint;

            // Raaid steps over him and sits, facing his head, leaning in a little.
            // "seatPoint" is where Raaid's HIPS go. The feet are wherever the sitting pose puts them.
            Quaternion seatRotation = Quaternion.LookRotation(bodyDirection, Vector3.up) * Quaternion.Euler(sitLeanDegrees, 0f, 0f);

            LocomotionAnimator raaidAnimation = raaid.GetComponent<LocomotionAnimator>();
            bool sitPose = raaidAnimation != null && raaidAnimation.PlaySit();

            Vector3 fromPosition = raaid.position;
            Quaternion fromRotation = raaid.rotation;
            float progress = 0f;
            while (progress < 1f)
            {
                progress = Mathf.Clamp01(progress + Time.deltaTime / sitSeconds);
                float eased = progress * progress * (3f - 2f * progress); // smooth start and end
                raaid.rotation = Quaternion.Slerp(fromRotation, seatRotation, eased);

                // The root object is at the feet, but what must land on the seat are the hips. Measure where the hips
                // are compared with the root right now and shift the root by that much, so no number needs guessing.
                Vector3 rootTarget = seatPoint;
                if (sitPose) rootTarget = seatPoint - (raaidAnimation.HipsPosition - raaid.position);

                Vector3 position = Vector3.Lerp(fromPosition, rootTarget, eased);
                position.y += Mathf.Sin(progress * Mathf.PI) * 0.3f; // a small hop over his legs
                raaid.position = position;
                yield return null;
            }

            // He feels the weight land on him. He looks straight at Raaid, raises his hands and begs him to stop (ThiefReactions).
            // (His line is on its own subtitle strip, so hers stays up.)
            thiefReactions.lookTarget = raaidAnimation != null && raaidAnimation.GetBone(HumanBodyBones.Head) != null ? raaidAnimation.GetBone(HumanBodyBones.Head) : raaid;
            thiefReactions.Begin(ThiefReactions.Mode.Struggling);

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

            // The game waits for the player. Nothing else moves.
            if (subtitles != null && punchPromptLine != null) subtitles.ShowPrompt(punchPromptLine.text);

            while (!PunchButtonPressed())
            {
                TickThiefPleas();
                yield return null;
            }

            if (subtitles != null) subtitles.HidePrompt();

            // The player's punch looks exactly like the story ones (it is the third one counted).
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

        // The player decides again and again: punch or let go. At killPunches he dies.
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
                    TickThiefPleas();
                    yield return null;
                }
                if (choicePrompt != null) choicePrompt.Hide();

                if (!punch)
                {
                    thiefPleading = false; // he has stopped begging, he is let go
                    yield break; // spared
                }

                int landedAfterThisPunch = (punchCounter != null ? punchCounter.Landed : 0) + 1;
                bool killing = landedAfterThisPunch >= killPunches;
                yield return PunchFaceFromSeat(killing ? 2.0f : 1.2f, killing); // the killing blow shakes the camera harder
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
                ShowThirdPerson();
                yield return new WaitForSeconds(endHoldSeconds);
            }
            else
            {
                yield return StandUpRaaid();
                Coroutine watch = StartCoroutine(WatchThief());
                ShowThirdPerson(); // he is standing again: back over his shoulder to watch the thief run
                yield return ThiefEscapes();
                StopCoroutine(watch);
                yield return new WaitForSeconds(0.6f);
                yield return MessengerSays(messengerSpareLine);
                yield return RaaidSays(raaidSpareLine);
            }

            if (notificationBar != null) notificationBar.Hide();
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

        // Raaid gets off the thief and stands beside him, facing him (the Sitting_Exit clip plays while he moves).
        private IEnumerator StandUpRaaid()
        {
            Vector3 body = thiefHeadDirection;

            // Stand on whichever side of the body is nearer the middle of the alley.
            Vector3 side = Vector3.Cross(Vector3.up, body).normalized;
            if (Mathf.Abs((raaidSeatPoint + side).x) > Mathf.Abs((raaidSeatPoint - side).x)) side = -side;

            Vector3 standPosition = raaidSeatPoint + side * 1.3f;
            standPosition.x = Mathf.Clamp(standPosition.x, -HalfAlleyWidth, HalfAlleyWidth);
            standPosition.y = raaidStartPose.position.y;
            Quaternion standRotation = Quaternion.LookRotation(FlatDirection(standPosition, thief.position), Vector3.up);

            LocomotionAnimator raaidAnimation = raaid.GetComponent<LocomotionAnimator>();
            float exitSeconds = raaidAnimation != null ? raaidAnimation.PlayStandUp() : 0f;
            float seconds = Mathf.Max(standUpSeconds, exitSeconds);

            Vector3 fromPosition = raaid.position;
            Quaternion fromRotation = raaid.rotation;
            float progress = 0f;
            while (progress < 1f)
            {
                progress = Mathf.Clamp01(progress + Time.deltaTime / seconds);
                float eased = progress * progress * (3f - 2f * progress);
                raaid.position = Vector3.Lerp(fromPosition, standPosition, eased);
                raaid.rotation = Quaternion.Slerp(fromRotation, standRotation, eased);
                yield return null;
            }

            if (raaidAnimation != null) raaidAnimation.EndPose(); // back to standing and walking
        }

        // Raaid keeps turning to face the thief. The shoulder camera sits behind the way Raaid faces, so if he stood
        // still while the camera followed the thief, he would slide out of the frame.
        private IEnumerator WatchThief()
        {
            LocomotionAnimator thiefAnimation = thief.GetComponent<LocomotionAnimator>();
            Transform head = thiefAnimation != null ? thiefAnimation.GetBone(HumanBodyBones.Head) : null;
            Transform target = head != null ? head : thief;
            while (true)
            {
                Quaternion look = Quaternion.LookRotation(FlatDirection(raaid.position, target.position), Vector3.up);
                raaid.rotation = Quaternion.RotateTowards(raaid.rotation, look, watchTurnSpeed * Time.deltaTime);
                yield return null;
            }
        }

        // The spared thief gets to his feet, then turns and runs out of the alley, never looking back.
        private IEnumerator ThiefEscapes()
        {
            // He stops squirming: the get-up sets the bones frame by frame and must have them back.
            if (thiefReactions != null) thiefReactions.Release();
            LocomotionAnimator thiefAnimation = thief.GetComponent<LocomotionAnimator>();
            float heldFraction = 0f;
            float clipSeconds = 0f;
            if (thiefAnimation != null && thiefAnimation.TryBeginGetUp(out heldFraction, out clipSeconds))
            {
                yield return ReverseFall(thiefAnimation, heldFraction, clipSeconds);
                thiefAnimation.EndPose();
            }
            else
            {
                yield return TipUp(thief, 0.6f);
            }

            yield return new WaitForSeconds(afterGetUpPause);

            // Turn on the spot first, so he does not run off in a curve.
            Quaternion toExit = Quaternion.LookRotation(FlatDirection(thief.position, thiefEscapeTarget), Vector3.up);
            while (Quaternion.Angle(thief.rotation, toExit) > 1f)
            {
                thief.rotation = Quaternion.RotateTowards(thief.rotation, toExit, 720f * Time.deltaTime);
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

        // Death01 backwards, from the frame he is lying in to the first (standing) frame. Each frame is set by hand,
        // because an Animator cannot play with a negative speed. Whatever part of him is lowest stays on the ground,
        // so he can never float.
        private IEnumerator ReverseFall(LocomotionAnimator animation, float heldFraction, float clipSeconds)
        {
            float seconds = Mathf.Max(0.1f, clipSeconds * heldFraction / Mathf.Max(0.1f, getUpPlaybackSpeed));
            float progress = 0f;
            while (progress < 1f)
            {
                progress = Mathf.Clamp01(progress + Time.deltaTime / seconds);
                animation.ShowFallFrame(Mathf.Lerp(heldFraction, 0f, progress));

                float lowest;
                // A huge gap means the measurement is wrong, so leave the body alone (as SettleOnGround does).
                if (animation.TryGetLowestPoint(out lowest) && Mathf.Abs(lowest - groundLevel) < 1.5f)
                {
                    thief.position += Vector3.down * (lowest - groundLevel);
                }
                yield return null;
            }

            // Standing again: his root goes back to the height it started at.
            thief.position = new Vector3(thief.position.x, thiefStartPose.position.y, thief.position.z);
        }

        // Capsule fallback only: the tipped-over body swings back upright.
        private IEnumerator TipUp(Transform who, float seconds)
        {
            Quaternion fromRotation = who.rotation;
            Quaternion toRotation = Quaternion.LookRotation(FlatDirection(who.position, thiefEscapeTarget), Vector3.up);
            Vector3 fromPosition = who.position;
            Vector3 toPosition = new Vector3(fromPosition.x, 0f, fromPosition.z);

            float progress = 0f;
            while (progress < 1f)
            {
                progress = Mathf.Clamp01(progress + Time.deltaTime / seconds);
                float eased = progress * progress * (3f - 2f * progress);
                who.rotation = Quaternion.Slerp(fromRotation, toRotation, eased);
                who.position = Vector3.Lerp(fromPosition, toPosition, eased);
                yield return null;
            }
        }

        // Punch the thief while sitting on him: the real punch animation, impact, then the rest of the swing.
        // shakeScale 1 is a normal hit. The whole game runs in slow motion for the swing (seatPunchTimeScale), because the
        // punch clip is very fast, and it speeds back up afterwards. killingBlow = the fifth punch: he dies and never moves again.
        private IEnumerator PunchFaceFromSeat(float shakeScale, bool killingBlow = false)
        {
            // The seated punch clip is straight ahead. Tell Raaid where the thief's face is, so he bends over and punches DOWN at it.
            LocomotionAnimator raaidAnimation = raaid.GetComponent<LocomotionAnimator>();
            LocomotionAnimator thiefAnimation = thief.GetComponent<LocomotionAnimator>();
            if (raaidAnimation != null && thiefAnimation != null)
            {
                raaidAnimation.SetSeatPunchTarget(thiefAnimation.GetBone(HumanBodyBones.Head), punchImpactFraction);
            }

            // Slow motion from the start of the swing. The waits below count in game time, so they stretch with it and the
            // animation, the impact and the head snap all stay in step.
            Time.timeScale = seatPunchTimeScale;

            float punchLength = StartPunch(raaid);
            yield return new WaitForSeconds(punchLength * punchImpactFraction);
            yield return HitStop();
            if (punchCounter != null) punchCounter.Register();
            if (cameraRig != null) cameraRig.Shake(shakeStrength * shakeScale, 0.35f);
            ThiefTakesHit(killingBlow);
            yield return new WaitForSeconds(Mathf.Max(0.15f, punchLength * (1f - punchImpactFraction)));

            // Back to normal speed.
            yield return EaseTimeScale(1f, slowMotionEaseSeconds);
        }

        // The thief feels the punch: his head snaps, his body jolts, and he cries out. The killing punch ends it all.
        private void ThiefTakesHit(bool killingBlow)
        {
            Vector3 fist = raaid.position;
            if (killingBlow)
            {
                // One last jolt, then he goes limp and does not move again. No more lines either.
                thiefPleading = false;
                if (subtitles != null) subtitles.Clear();
                thiefReactions.groundLevel = groundLevel; // the limp arms and legs come to rest on the road
                thiefReactions.Die(fist);
                LocomotionAnimator thiefAnimation = thief.GetComponent<LocomotionAnimator>();
                if (thiefAnimation != null) thiefAnimation.Freeze(); // the fall pose stays held, nothing else can move him
                return;
            }

            thiefReactions.Hit(fist, 1f);
            ThiefSpeaks();
        }

        // The next line from the thief, on the second subtitle strip. They go round in a circle.
        private void ThiefSpeaks()
        {
            if (!thiefPleading || subtitles == null || thiefPleaLines == null || thiefPleaLines.Length == 0) return;
            StoryLine line = thiefPleaLines[pleaCursor % thiefPleaLines.Length];
            pleaCursor++;
            if (line == null) return;
            subtitles.ShowSecondary(line.speaker, line.text, line.seconds);
            nextPleaTime = Time.unscaledTime + line.seconds + pleaPauseSeconds;
        }

        // While the game waits for the player, the thief keeps begging every now and then.
        private void TickThiefPleas()
        {
            if (thiefPleading && Time.unscaledTime >= nextPleaTime) ThiefSpeaks();
        }

        // Changes the game speed smoothly. Uses real time, so it does not slow itself down.
        private static IEnumerator EaseTimeScale(float target, float realSeconds)
        {
            float from = Time.timeScale;
            float elapsed = 0f;
            while (elapsed < realSeconds)
            {
                elapsed += Time.unscaledDeltaTime;
                Time.timeScale = Mathf.Lerp(from, target, Mathf.SmoothStep(0f, 1f, elapsed / realSeconds));
                yield return null;
            }
            Time.timeScale = target;
        }

        // Left mouse button, or the west button on a gamepad (X on an Xbox controller).
        private static bool PunchButtonPressed()
        {
            // A click while the mouse is free only grabs the mouse back (see CutsceneCamera). It is not a punch.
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
            // Give back the speed the game had (slow motion during a seated punch), not always 1.
            float before = Time.timeScale;
            Time.timeScale = 0f;
            yield return new WaitForSecondsRealtime(hitStopSeconds);
            Time.timeScale = before;
        }

        // The purse leaves the thief's hand, flies in a small arc and lands flat on the ground.
        private IEnumerator DropPurse(Vector3 groundPoint, float seconds)
        {
            purse.SetParent(null, true);
            Vector3 from = purse.position;
            Vector3 to = new Vector3(groundPoint.x, 0.035f, groundPoint.z);
            Quaternion fromRotation = purse.rotation;
            Quaternion toRotation = Quaternion.Euler(-90f, 35f, 0f); // lying flat, the flap with the crown facing up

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

        // The purse goes into the character's right hand and stays there (it follows the arm while she walks and he runs).
        // Patch 26: it used to float beside her (it was fixed to her body, not her hand). Now it is held like a clutch:
        // the long side along the way she faces, the flap turned outward, the lower edge in the fist.
        // The hand is measured (the middle of the palm, between the wrist and the first knuckle of the middle finger), so no number
        // depends on the model's size or on which way its bones point.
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

            // Pose the bones now, so the hand is where the animation puts it this very frame.
            LocomotionAnimator animation = holder.GetComponent<LocomotionAnimator>();
            if (animation != null) animation.PoseNow();

            Transform knuckle = animator.GetBoneTransform(HumanBodyBones.RightMiddleProximal);
            Vector3 palm = knuckle != null ? Vector3.Lerp(hand.position, knuckle.position, 0.55f) : hand.position;

            // The flap faces away from the body (to the right of the holder); up stays up; the long side runs front to back.
            Vector3 outward = holder.right;
            outward.y = 0f;
            if (outward.sqrMagnitude < 0.0001f) outward = Vector3.right;
            // Let go of whatever it was on, so its size is the real size again (a bone can carry a scale), then place it.
            purse.SetParent(null, false);
            purse.localScale = Vector3.one;
            purse.rotation = Quaternion.LookRotation(outward.normalized, Vector3.up);
            // The fist closes on the lower part of the purse, so its middle sits a little above the palm.
            purse.position = palm + Vector3.up * (AlleyPurseHeight * 0.36f);

            // "true" keeps its size and place in the scene while it becomes a child of the hand bone.
            purse.SetParent(hand, true);
        }

        // The purse is 0.125 m tall (AlleyPurse.Height in the Editor folder, which the game code cannot see).
        private const float AlleyPurseHeight = 0.125f;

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

        // Back to standing, ready to walk (used when the scene is replayed).
        private static void ResetPose(Transform who)
        {
            LocomotionAnimator animation = who.GetComponent<LocomotionAnimator>();
            if (animation != null) animation.ResetPose();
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
            who.SetPositionAndRotation(pose.position, pose.rotation);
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
            if (sceneEnded) hint += "\nThe Alley prototype is complete: both endings are in. Press R to watch it again.";
            GUI.Label(new Rect(12f, 8f, Screen.width * 0.8f, hintStyle.fontSize * 4f), hint, hintStyle);
        }
    }
}
