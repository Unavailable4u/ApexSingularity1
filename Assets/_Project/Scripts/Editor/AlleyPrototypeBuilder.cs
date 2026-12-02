using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using ApexSingularity.Cinematics;
using ApexSingularity.Combat;
using ApexSingularity.Player;
using ApexSingularity.Systems;
using ApexSingularity.UI;

namespace ApexSingularity.EditorTools
{
    /// <summary>
    /// One-click builder for "The Alley" prototype scene:
    /// T-101 blockout (rainy dead-end alley), T-102 capsule placeholders, the cutscene camera (patch 21: no walking, no mouse look),
    /// and T-104: the woman, the purse and the scene director (the snatch, the bump, both story punches, the player's punch, the messenger's warning bar, kill or spare).
    /// Why a script: it is repeatable, reviewable in Git, and a beginner does not have to place
    /// 30 objects by hand. Run it again any time to rebuild the scene from scratch.
    /// The look is added by small helpers at the end of Build: AlleyPostProcessing (film look), AlleyTextures, AlleyShadows, AlleyWetness.
    /// Menu: Apex Singularity > Build Alley Prototype
    /// </summary>
    public static class AlleyPrototypeBuilder
    {
        private const string SceneFolder = "Assets/_Project/Scenes/Prototype";
        private const string ScenePath = SceneFolder + "/Prototype_Alley.unity";
        private const string MaterialFolder = "Assets/_Project/Art/Materials";
        private const string LineFolder = "Assets/_Project/Data/Alley";
        private const string MaleModelPath = "Assets/ThirdParty/Quaternius/BaseCharacters/Characters/Superhero_Male_FullBody.fbx";
        private const string FemaleModelPath = "Assets/ThirdParty/Quaternius/BaseCharacters/Characters/Superhero_Female_FullBody.fbx";
        private const string AnimationLibraryPath = "Assets/ThirdParty/Quaternius/AnimationLibrary/UAL1_Standard.fbx";
        private const string AnimationFolder = "Assets/_Project/Art/Animations";
        private const string ControllerPath = AnimationFolder + "/AC_Mannequin.controller";
        private const string UpperBodyMaskPath = AnimationFolder + "/Mask_UpperBody.mask";

        // Alley size in metres. The alley runs along Z. Open end is at -Z, dead end at +Z.
        private const float HalfWidth = 3f;
        private const float HalfLength = 12f;

        // Where Raaid starts walking (metres along the alley). About 2.5 m inside the entrance wall, so the shoulder camera
        // that sits 1.5 m behind him is still inside the alley.
        private const float RaaidStartZ = -9.5f;

        [MenuItem("Apex Singularity/Build Alley Prototype")]
        public static void Build()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            Directory.CreateDirectory(SceneFolder);
            Directory.CreateDirectory(MaterialFolder);
            Directory.CreateDirectory(LineFolder);

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // ---------- Materials (saved as assets so they survive in Git) ----------
            Material ground = MakeMaterial("M_WetAsphalt", new Color(0.05f, 0.055f, 0.065f), 0.9f);
            Material brick = MakeMaterial("M_AlleyBrick", new Color(0.16f, 0.12f, 0.11f), 0.25f);
            Material concrete = MakeMaterial("M_DarkConcrete", new Color(0.09f, 0.09f, 0.1f), 0.2f);
            Material metal = MakeMaterial("M_GreenMetal", new Color(0.12f, 0.2f, 0.17f), 0.55f, 0.6f);
            Material crate = MakeMaterial("M_WoodCrate", new Color(0.3f, 0.2f, 0.1f), 0.15f);
            Material pipe = MakeMaterial("M_GreyPipe", new Color(0.3f, 0.3f, 0.33f), 0.5f, 0.7f);
            Material lampGlow = MakeMaterial("M_LampGlow", new Color(1f, 0.8f, 0.5f), 0.1f, 0f, new Color(3f, 2.2f, 1.2f));
            Material neon = MakeMaterial("M_NeonSign", new Color(0.9f, 0.2f, 0.6f), 0.1f, 0f, new Color(3f, 0.4f, 1.6f));
            Material raaidMat = MakeMaterial("M_RaaidPlaceholder", new Color(0.45f, 0.45f, 0.5f), 0.3f);
            Material thiefMat = MakeMaterial("M_ThiefPlaceholder", new Color(0.55f, 0.15f, 0.12f), 0.3f);
            Material markerMat = MakeMaterial("M_FacingMarker", new Color(0.95f, 0.95f, 0.95f), 0.3f);
            Material womanMat = MakeMaterial("M_WomanPlaceholder", new Color(0.55f, 0.4f, 0.75f), 0.3f);
            Material purseMat = MakeMaterial("M_PursePlaceholder", new Color(0.9f, 0.7f, 0.1f), 0.4f, 0f, new Color(0.4f, 0.28f, 0.02f));

            // ---------- Scene-wide look: dark, foggy night ----------
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.07f, 0.08f, 0.12f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.04f, 0.05f, 0.08f);
            RenderSettings.fogDensity = 0.03f;

            Transform environment = new GameObject("Environment").transform;
            Transform props = new GameObject("Props").transform;
            Transform lights = new GameObject("Lights").transform;
            Transform characters = new GameObject("Characters").transform;

            // ---------- T-101: the alley ----------
            // Ground (top surface is at y = 0).
            Box("Ground", new Vector3(0f, -0.25f, 0f), new Vector3(HalfWidth * 2f + 2f, 0.5f, HalfLength * 2f + 2f), ground, environment);
            // Side walls. Their inner faces sit at x = +/-3.
            Box("Wall_Left", new Vector3(-HalfWidth - 0.5f, 4f, 0f), new Vector3(1f, 8f, HalfLength * 2f), brick, environment);
            Box("Wall_Right", new Vector3(HalfWidth + 0.5f, 4f, 0f), new Vector3(1f, 8f, HalfLength * 2f), brick, environment);
            // Dead end, and a blocker at the open end so the prototype has no way out.
            Box("Wall_DeadEnd", new Vector3(0f, 4f, HalfLength + 0.5f), new Vector3(HalfWidth * 2f + 2f, 8f, 1f), brick, environment);
            Box("Wall_EntranceBlock", new Vector3(0f, 4f, -HalfLength - 0.5f), new Vector3(HalfWidth * 2f + 2f, 8f, 1f), concrete, environment);

            // Doors and windows (thin boxes sticking out of the walls).
            Box("Door_Left_A", new Vector3(-HalfWidth + 0.05f, 1.2f, -6f), new Vector3(0.1f, 2.4f, 1.2f), concrete, environment, null, false);
            Box("Door_Left_B", new Vector3(-HalfWidth + 0.05f, 1.2f, 7f), new Vector3(0.1f, 2.4f, 1.2f), concrete, environment, null, false);
            Box("Door_Right_A", new Vector3(HalfWidth - 0.05f, 1.2f, 4f), new Vector3(0.1f, 2.4f, 1.2f), concrete, environment, null, false);
            Box("Window_Left_A", new Vector3(-HalfWidth + 0.05f, 4.5f, -3f), new Vector3(0.1f, 1.2f, 1f), concrete, environment, null, false);
            Box("Window_Left_B", new Vector3(-HalfWidth + 0.05f, 4.5f, 3f), new Vector3(0.1f, 1.2f, 1f), concrete, environment, null, false);
            Box("Window_Right_A", new Vector3(HalfWidth - 0.05f, 4.5f, -7f), new Vector3(0.1f, 1.2f, 1f), concrete, environment, null, false);
            Box("Window_Right_B", new Vector3(HalfWidth - 0.05f, 4.5f, 9f), new Vector3(0.1f, 1.2f, 1f), concrete, environment, null, false);

            // Neon sign on the dead-end wall (adds colour).
            Box("NeonSign", new Vector3(0f, 3.5f, HalfLength - 0.05f), new Vector3(2.4f, 0.5f, 0.1f), neon, environment, null, false);

            // Props: dumpsters, crates, pipes.
            Box("Dumpster_A", new Vector3(-2.1f, 0.55f, 6f), new Vector3(1.6f, 1.1f, 1f), metal, props);
            Box("Dumpster_A_Lid", new Vector3(-2.1f, 1.15f, 6f), new Vector3(1.7f, 0.1f, 1.1f), concrete, props, null, false);
            Box("Dumpster_B", new Vector3(2.2f, 0.55f, -6f), new Vector3(1.2f, 1.1f, 1.8f), metal, props);
            Box("Dumpster_B_Lid", new Vector3(2.2f, 1.15f, -6f), new Vector3(1.3f, 0.1f, 1.9f), concrete, props, null, false);
            Box("Crate_A", new Vector3(2.2f, 0.4f, 8f), new Vector3(0.8f, 0.8f, 0.8f), crate, props);
            Box("Crate_B", new Vector3(2.3f, 1.2f, 8f), new Vector3(0.7f, 0.8f, 0.7f), crate, props, new Vector3(0f, 25f, 0f));
            Box("Crate_C", new Vector3(1.4f, 0.4f, 8.6f), new Vector3(0.8f, 0.8f, 0.8f), crate, props, new Vector3(0f, -15f, 0f));
            Box("Crate_D", new Vector3(-2.3f, 0.4f, -9f), new Vector3(0.8f, 0.8f, 0.8f), crate, props);
            Box("Crate_E", new Vector3(-2.2f, 1.2f, -9f), new Vector3(0.7f, 0.8f, 0.7f), crate, props, new Vector3(0f, 40f, 0f));
            Box("Crate_F", new Vector3(-1.3f, 0.3f, -9.4f), new Vector3(0.6f, 0.6f, 0.6f), crate, props);
            Prim(PrimitiveType.Cylinder, "Pipe_Vertical_A", new Vector3(-2.85f, 3f, 0f), new Vector3(0.18f, 3f, 0.18f), pipe, props, Vector3.zero, false);
            Prim(PrimitiveType.Cylinder, "Pipe_Vertical_B", new Vector3(2.85f, 3f, -2f), new Vector3(0.18f, 3f, 0.18f), pipe, props, Vector3.zero, false);
            Prim(PrimitiveType.Cylinder, "Pipe_Horizontal", new Vector3(-2.85f, 5.5f, 5f), new Vector3(0.14f, 5f, 0.14f), pipe, props, new Vector3(90f, 0f, 0f), false);

            // A simple fire-escape platform with two supports.
            Box("FireEscape_Platform", new Vector3(2.3f, 3.4f, -3f), new Vector3(1.4f, 0.1f, 3f), concrete, props, null, false);
            Prim(PrimitiveType.Cylinder, "FireEscape_Support_A", new Vector3(1.7f, 1.7f, -4.4f), new Vector3(0.06f, 1.7f, 0.06f), pipe, props, Vector3.zero, false);
            Prim(PrimitiveType.Cylinder, "FireEscape_Support_B", new Vector3(1.7f, 1.7f, -1.6f), new Vector3(0.06f, 1.7f, 0.06f), pipe, props, Vector3.zero, false);

            // Lamp post: pole, glowing bulb, and the light itself.
            Prim(PrimitiveType.Cylinder, "Lamp_Pole", new Vector3(2.6f, 2.5f, 3f), new Vector3(0.12f, 2.5f, 0.12f), pipe, props, Vector3.zero, false);
            Prim(PrimitiveType.Sphere, "Lamp_Bulb", new Vector3(2.6f, 5.1f, 3f), new Vector3(0.45f, 0.45f, 0.45f), lampGlow, props, Vector3.zero, false);

            // ---------- Lights ----------
            GameObject moon = new GameObject("Moonlight");
            moon.transform.SetParent(lights, false);
            moon.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
            Light moonLight = moon.AddComponent<Light>();
            moonLight.type = LightType.Directional;
            moonLight.color = new Color(0.45f, 0.55f, 0.8f);
            moonLight.intensity = 0.5f;
            moonLight.shadows = LightShadows.Soft;
            RenderSettings.sun = moonLight;

            AddPointLight("Light_Lamp", new Vector3(2.2f, 4.9f, 3f), new Color(1f, 0.78f, 0.5f), 8f, 12f, lights);
            AddPointLight("Light_Neon", new Vector3(0f, 3.3f, HalfLength - 1.2f), new Color(0.95f, 0.25f, 0.65f), 4f, 9f, lights);
            AddPointLight("Light_Entrance", new Vector3(0f, 3f, -HalfLength + 1.5f), new Color(0.4f, 0.55f, 1f), 3f, 9f, lights);

            // ---------- Rain ----------
            BuildRain(environment);

            // ---------- T-113: the mannequin's animation controller (Idle, Walk, Run, Punch) ----------
            // If the Quaternius files are missing, mannequinController stays null and the old capsules are used.
            AnimatorController mannequinController = BuildMannequinController();

            // ---------- T-102: placeholders ----------
            GameObject raaid = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            raaid.name = "Raaid_Placeholder";
            raaid.tag = "Player";
            raaid.layer = 2; // "Ignore Raycast": the camera must not collide with the player.
            raaid.transform.SetParent(characters, false);
            // Raaid starts at the street end of the alley, facing the dead end (+Z). The director makes him walk down the
            // alley by himself (patch 21), and the thief runs at him. The player cannot move him: no CharacterController.
            raaid.transform.localPosition = new Vector3(0f, 1.05f, RaaidStartZ);
            raaid.GetComponent<Renderer>().sharedMaterial = raaidMat;
            UnityEngine.Object.DestroyImmediate(raaid.GetComponent<CapsuleCollider>());

            // The mannequin stands on the ground (his root is at waist height, 1.05 m up).
            GameObject raaidBody = MakeMannequin(MaleModelPath, raaid.transform, 1.85f, null, mannequinController);
            if (raaidBody != null)
            {
                // The capsule's own mesh is not needed any more.
                UnityEngine.Object.DestroyImmediate(raaid.GetComponent<MeshRenderer>());
                UnityEngine.Object.DestroyImmediate(raaid.GetComponent<MeshFilter>());
                LocomotionAnimator raaidAnimation = raaid.AddComponent<LocomotionAnimator>();
                raaidAnimation.animator = raaidBody.GetComponent<Animator>();
                HeadTurn raaidHead = raaid.AddComponent<HeadTurn>();
                raaidHead.animator = raaidBody.GetComponent<Animator>();

                // Raaid's hand-made sit-and-punch pose (spine, knees, lean). It does the bending over, so the automatic
                // spine bend of LocomotionAnimator is switched off for him. The arm still aims at the thief's face.
                raaidBody.AddComponent<SeatPunchPose>();
                raaidAnimation.seatPunchBendDegrees = 0f;
            }
            else
            {
                // A small white block on the front so you can see which way he faces.
                GameObject facing = Prim(PrimitiveType.Cube, "FacingMarker", new Vector3(0f, 0.5f, 0.45f), new Vector3(0.35f, 0.2f, 0.25f), markerMat, raaid.transform, Vector3.zero, false);
                facing.layer = 2;
            }

            // The woman starts near the dead end and walks toward the street. The thief lurks in a doorway
            // (the door on the left wall) and she walks past him. Roots sit at the characters' feet.
            Transform woman = MakeCapsuleCharacter("Woman_Placeholder", FemaleModelPath, false, womanMat, markerMat, 0.85f, new Vector3(0.6f, 0f, 10.5f), 180f, characters, mannequinController);
            Transform thief = MakeCapsuleCharacter("Thief_Placeholder", MaleModelPath, true, thiefMat, markerMat, 0.9f, new Vector3(-2.1f, 0f, 7.6f), 0f, characters, mannequinController);
            // Lets him squirm, snap his head at each punch and go still after the last one. Idle until the director wakes it.
            thief.gameObject.AddComponent<ThiefReactions>();

            // Her purse hangs at her side until the thief grabs it.
            GameObject purse = Prim(PrimitiveType.Cube, "Purse_Placeholder", new Vector3(0.4f, 0.85f, 0.1f), new Vector3(0.3f, 0.22f, 0.1f), purseMat, woman, Vector3.zero, false);

            // ---------- T-103: camera and control ----------
            GameObject cameraObject = new GameObject("Main Camera");
            cameraObject.tag = "MainCamera";
            // CutsceneCamera puts the camera over Raaid's right shoulder by itself on the first frame; this is only a placeholder.
            cameraObject.transform.position = new Vector3(0.55f, 1.9f, RaaidStartZ - 1.5f);
            cameraObject.transform.rotation = Quaternion.identity;
            Camera cam = cameraObject.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.02f, 0.025f, 0.04f);
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 80f;
            cam.fieldOfView = 52f;
            cameraObject.AddComponent<AudioListener>();
            AlleyPostProcessing.Apply(cam); // the film look: post-processing and anti-aliasing (visual polish step 1)

            // The cutscene camera: over Raaid's shoulder, then his eyes during the beating. The player cannot move it.
            CutsceneCamera cutsceneCamera = cameraObject.AddComponent<CutsceneCamera>();
            cutsceneCamera.subject = raaid.transform;

            // ---------- T-104 (part 1): the scene director ----------
            GameObject directorObject = new GameObject("AlleyDirector");
            SubtitleBox subtitles = directorObject.AddComponent<SubtitleBox>();
            PunchCounter punchCounter = directorObject.AddComponent<PunchCounter>();
            NotificationBar notificationBar = directorObject.AddComponent<NotificationBar>();
            ChoicePrompt choicePrompt = directorObject.AddComponent<ChoicePrompt>();
            AlleyDirector director = directorObject.AddComponent<AlleyDirector>();
            director.raaid = raaid.transform;
            director.cameraRig = cutsceneCamera;
            director.woman = woman;
            director.thief = thief;
            director.purse = purse.transform;
            director.subtitles = subtitles;
            director.punchCounter = punchCounter;
            director.notificationBar = notificationBar;
            director.choicePrompt = choicePrompt;
            director.womanHelpLine = MakeLine("Line_Woman_Help", "Woman", "Help!", 2.5f);
            director.womanHelpAgainLine = MakeLine("Line_Woman_Help_Again", "Woman", "Somebody, please! Help!", 3f);
            director.punchPromptLine = MakeLine("Line_Prompt_Punch", "", "Left click to punch", 0f);
            // Seconds 0 = the bar stays on screen. The speaker is the small header on the bar.
            director.warningLine = MakeLine("Line_Warning_Two_More", "NOTIFICATION", "Warning: two more punches and he will die.", 0f);
            director.punchChoiceLine = MakeLine("Line_Choice_Punch", "", "Left click: Punch", 0f);
            director.letGoChoiceLine = MakeLine("Line_Choice_Let_Go", "", "E: Let go", 0f);
            // Endings (GamePlan section 5). Seconds = how long the scene waits after the line appears.
            director.messengerKillLine = MakeLine("Line_Messenger_Kill", "MESSENGER", "Now you have to wash your hands again.", 3f);
            director.raaidKillLine = MakeLine("Line_Raaid_Kill", "Raaid", "Annoying.", 1.5f);
            director.messengerSpareLine = MakeLine("Line_Messenger_Spare", "MESSENGER", "What got into you today that you spared him?", 3f);
            director.raaidSpareLine = MakeLine("Line_Raaid_Spare", "Raaid", "Nothing.", 1.5f);
            // What the thief begs while he is beaten. One data file per line, so each can be reworded in the Inspector.
            string[] pleas = AlleyDirector.DefaultThiefPleas;
            director.thiefPleaLines = new StoryLine[pleas.Length];
            for (int i = 0; i < pleas.Length; i++)
            {
                director.thiefPleaLines[i] = MakeLine("Line_Thief_Plea_" + (i + 1).ToString("00"), "Thief", pleas[i], 2.4f);
            }

            // ---------- Visual polish steps 2 and 3: shadows, textures, wet look ----------
            // Everything is built by now, so these can find their objects by name. Each step skips itself politely when its
            // ingredients are missing (for example the textures, until they are downloaded), so the builder never breaks.
            AlleyTextures.Apply();  // CC0 textures and correct tiling on the asphalt, brick and concrete
            AlleyShadows.Apply();   // soft shadows from the lamp, contact shadows under the characters
            AlleyWetness.Apply();   // reflection probe (baked last so it sees the textures) and rain splashes

            // ---------- Save ----------
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Selection.activeGameObject = raaid;

            EditorUtility.DisplayDialog(
                "Apex Singularity",
                "Prototype_Alley is built and saved.\n\n" +
                "Press the Play button at the top of Unity to try it.\n" +
                "The scene starts by itself: Raaid walks down the alley, the thief bumps into him, and you watch the beating from his eyes.\n" +
                "Then click to throw your own punch, and choose: left click = punch again (5 total kills him), E = let go.\n" +
                "There is no walking and no mouse look. R = replay, Esc = free the mouse.",
                "OK");
        }

        // ---------- helpers ----------

        // A person. The ROOT is at the feet, so turning the root makes them fall over their feet.
        // "size" is half the height (0.9 = 1.8 m tall). It is a Quaternius character if the files exist,
        // otherwise the old capsule (a default Unity capsule is 2 m tall and 1 m wide; size scales it).
        private static Transform MakeCapsuleCharacter(string name, string modelPath, bool tintBody, Material material, Material markerMaterial, float size, Vector3 feetPosition, float yawDegrees, Transform parent, AnimatorController mannequinController)
        {
            GameObject root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.position = feetPosition;
            root.transform.rotation = Quaternion.Euler(0f, yawDegrees, 0f);

            GameObject mannequin = MakeMannequin(modelPath, root.transform, size * 2f, tintBody ? material : null, mannequinController);
            if (mannequin != null)
            {
                // The mannequin has no collider of its own, so the root gets one that hugs the body.
                // It falls over together with the root.
                CapsuleCollider hull = root.AddComponent<CapsuleCollider>();
                hull.center = new Vector3(0f, size, 0f);
                hull.height = size * 2f;
                hull.radius = 0.3f;

                LocomotionAnimator animation = root.AddComponent<LocomotionAnimator>();
                animation.animator = mannequin.GetComponent<Animator>();
                HeadTurn headTurn = root.AddComponent<HeadTurn>();
                headTurn.animator = mannequin.GetComponent<Animator>();
                return root.transform;
            }

            Prim(PrimitiveType.Capsule, "Body", new Vector3(0f, size, 0f), new Vector3(size, size, size), material, root.transform, Vector3.zero, true);
            // The small white block shows which way they face.
            Prim(PrimitiveType.Cube, "FacingMarker", new Vector3(0f, size * 1.5f, size * 0.5f), new Vector3(0.3f, 0.18f, 0.22f), markerMaterial, root.transform, Vector3.zero, false);
            return root.transform;
        }

        // Puts a Quaternius character under a character root, scaled to the wanted height with its feet on the ground (y = 0).
        // Returns null if the model file is not in the project, so the caller can fall back to a capsule.
        private static GameObject MakeMannequin(string modelPath, Transform parent, float height, Material tint, AnimatorController controller)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
            if (prefab == null)
            {
                Debug.LogWarning("[Builder] " + modelPath + " not found. Using capsules instead.");
                return null;
            }

            GameObject body = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            body.name = "Body_" + Path.GetFileNameWithoutExtension(modelPath);
            body.transform.SetParent(parent, false);
            body.transform.localPosition = Vector3.zero;
            body.transform.localRotation = Quaternion.identity;
            body.transform.localScale = Vector3.one;

            // The Animator comes with a Humanoid file. If it is missing, add one and give it the file's Avatar.
            Animator animator = body.GetComponent<Animator>();
            if (animator == null) animator = body.AddComponent<Animator>();
            if (animator.avatar == null)
            {
                foreach (UnityEngine.Object asset in AssetDatabase.LoadAllAssetsAtPath(modelPath))
                {
                    Avatar avatar = asset as Avatar;
                    if (avatar != null) animator.avatar = avatar;
                }
            }

            // A skeleton-only file (downloaded from Mixamo without the mesh) has nothing to draw, so the
            // characters would be invisible. Give it simple blocks on the bones. A real mesh skips this.
            if (body.GetComponentsInChildren<Renderer>().Length == 0)
            {
                Debug.LogWarning("[Builder] " + modelPath + " has no mesh (skeleton only). Using a simple block body instead.");
                if (!MannequinBlockBody.Add(body, animator))
                {
                    UnityEngine.Object.DestroyImmediate(body);
                    return null; // the caller falls back to capsules
                }
            }

            // Fit the size: the file may come in at any scale, so measure it and scale to the wanted height.
            Bounds bounds = MeasureBounds(body);
            if (bounds.size.y > 0.01f)
            {
                body.transform.localScale = Vector3.one * (height / bounds.size.y);
                bounds = MeasureBounds(body);
                // Feet on the ground.
                body.transform.position += Vector3.up * (0f - bounds.min.y);
            }

            // A tint paints the whole body one flat colour (used for the thief, so he can be told apart from Raaid,
            // who has the same body). No tint keeps the character's own materials and textures.
            if (tint != null)
            {
                foreach (Renderer renderer in body.GetComponentsInChildren<Renderer>())
                {
                    Material[] materials = new Material[renderer.sharedMaterials.Length];
                    for (int i = 0; i < materials.Length; i++) materials[i] = tint;
                    renderer.sharedMaterials = materials;
                }
            }

            animator.runtimeAnimatorController = controller;
            animator.applyRootMotion = false; // our scripts move the character, the animation only moves the limbs
            return body;
        }

        private static Bounds MeasureBounds(GameObject body)
        {
            Renderer[] renderers = body.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0) return new Bounds(body.transform.position, Vector3.zero);
            Bounds bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
            return bounds;
        }

        // The characters' brain: one blend tree (the Speed number, in metres per second, blends Idle_Loop, Walk_Loop and Sprint_Loop) and a Punch state.
        // Rebuilt in place every time, so a changed clip is picked up and the file keeps its identity in Git.
        private static AnimatorController BuildMannequinController()
        {
            // Makes sure the Quaternius files are Humanoid and their clips have plain names and loop (see QuaterniusSetup).
            QuaterniusSetup.Apply();

            AnimationClip idle = LoadAnimationClip("Idle_Loop");
            AnimationClip walk = LoadAnimationClip("Walk_Loop");
            AnimationClip run = LoadAnimationClip("Sprint_Loop");
            if (idle == null || walk == null || run == null)
            {
                Debug.LogWarning("[Builder] Idle_Loop, Walk_Loop or Sprint_Loop not found in " + AnimationLibraryPath + ". Did the Quaternius files import? Try Apex Singularity > Setup Quaternius Files.");
                return null;
            }

            AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
            if (controller == null)
            {
                controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            }

            bool hasSpeed = false;
            bool hasPunch = false;
            bool hasSeatPunch = false;
            foreach (AnimatorControllerParameter parameter in controller.parameters)
            {
                if (parameter.name == "Speed") hasSpeed = true;
                if (parameter.name == "Punch") hasPunch = true;
                if (parameter.name == "SeatPunch") hasSeatPunch = true;
            }
            if (!hasSpeed) controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
            if (!hasPunch) controller.AddParameter("Punch", AnimatorControllerParameterType.Trigger);
            if (!hasSeatPunch) controller.AddParameter("SeatPunch", AnimatorControllerParameterType.Trigger);

            AnimatorStateMachine machine = controller.layers[0].stateMachine;
            foreach (ChildAnimatorState child in machine.states)
            {
                machine.RemoveState(child.state);
            }
            foreach (AnimatorStateTransition anyTransition in machine.anyStateTransitions)
            {
                machine.RemoveAnyStateTransition(anyTransition);
            }

            BlendTree tree;
            AnimatorState locomotion = controller.CreateBlendTreeInController("Locomotion", out tree);
            tree.blendParameter = "Speed";
            tree.useAutomaticThresholds = false;
            tree.AddChild(idle, 0f);
            tree.AddChild(walk, 1.5f);
            tree.AddChild(run, 5f);
            machine.defaultState = locomotion;

            // The punch: the Punch trigger plays the clip from anywhere, then it blends back to Locomotion.
            AnimationClip punch = LoadAnimationClip("Punch_Cross");
            if (punch != null)
            {
                AnimatorState punchState = machine.AddState("Punch");
                punchState.motion = punch;

                AnimatorStateTransition toPunch = machine.AddAnyStateTransition(punchState);
                toPunch.AddCondition(AnimatorConditionMode.If, 0f, "Punch");
                toPunch.hasExitTime = false;
                toPunch.duration = 0.05f;
                toPunch.canTransitionToSelf = false;

                AnimatorStateTransition back = punchState.AddTransition(locomotion);
                back.hasExitTime = true;
                back.exitTime = 0.85f;
                back.duration = 0.15f;
            }
            else
            {
                Debug.LogWarning("[Builder] Punch_Cross not found in " + AnimationLibraryPath + ". The punches will not play an animation.");
            }

            // Poses. These states have no arrows in or out: the scripts switch to them by name
            // (LocomotionAnimator.PlayFall, PlaySit, PlayStandUp), so the Animator stays simple.
            AnimationClip fall = LoadAnimationClip("Death01");
            AnimationClip sit = LoadAnimationClip("Sitting_Idle_Loop");
            AnimationClip standUp = LoadAnimationClip("Sitting_Exit");
            if (fall != null) machine.AddState("Fall").motion = fall;
            else Debug.LogWarning("[Builder] Death01 not found in " + AnimationLibraryPath + ". Falls will tip the body over like before.");
            if (sit != null) machine.AddState("Sit").motion = sit;
            else Debug.LogWarning("[Builder] Sitting_Idle_Loop not found in " + AnimationLibraryPath + ". Raaid will not sit.");
            if (standUp != null) machine.AddState("StandUp").motion = standUp;

            // A second layer that only moves the arms and head, so Raaid can punch while the legs stay seated.
            while (controller.layers.Length > 1) controller.RemoveLayer(controller.layers.Length - 1);
            if (punch != null)
            {
                controller.AddLayer("UpperBody");
                AnimatorControllerLayer[] layers = controller.layers;
                layers[1].avatarMask = LoadOrMakeUpperBodyMask();
                layers[1].defaultWeight = 1f;
                layers[1].blendingMode = AnimatorLayerBlendingMode.Override;
                controller.layers = layers;

                AnimatorStateMachine upper = controller.layers[1].stateMachine;
                AnimatorState none = upper.AddState("None");
                upper.defaultState = none;
                AnimatorState seatPunch = upper.AddState("SeatPunch");
                seatPunch.motion = punch;

                AnimatorStateTransition toSeatPunch = upper.AddAnyStateTransition(seatPunch);
                toSeatPunch.AddCondition(AnimatorConditionMode.If, 0f, "SeatPunch");
                toSeatPunch.hasExitTime = false;
                toSeatPunch.duration = 0.05f;
                toSeatPunch.canTransitionToSelf = false;

                AnimatorStateTransition seatBack = seatPunch.AddTransition(none);
                seatBack.hasExitTime = true;
                seatBack.exitTime = 0.85f;
                seatBack.duration = 0.15f;
            }

            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
            return controller;
        }

        // The arms, fingers and head only. The hips and spine are left out on purpose: the punch clip stands the
        // hips up, which would pull a sitting body up off the seat.
        private static AvatarMask LoadOrMakeUpperBodyMask()
        {
            AvatarMask mask = AssetDatabase.LoadAssetAtPath<AvatarMask>(UpperBodyMaskPath);
            bool isNew = mask == null;
            if (isNew) mask = new AvatarMask();

            for (int i = 0; i < (int)AvatarMaskBodyPart.LastBodyPart; i++)
            {
                mask.SetHumanoidBodyPartActive((AvatarMaskBodyPart)i, false);
            }
            mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.Head, true);
            mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.LeftArm, true);
            mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.RightArm, true);
            mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.LeftFingers, true);
            mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.RightFingers, true);

            if (isNew) AssetDatabase.CreateAsset(mask, UpperBodyMaskPath);
            else EditorUtility.SetDirty(mask);
            return mask;
        }

        // Finds a clip inside the Quaternius Animation Library by its name, for example Idle_Loop.
        // (Unity names them "Armature|Idle_Loop" until QuaterniusSetup has run, so both spellings are accepted.)
        private static AnimationClip LoadAnimationClip(string clipName)
        {
            foreach (UnityEngine.Object asset in AssetDatabase.LoadAllAssetsAtPath(AnimationLibraryPath))
            {
                AnimationClip clip = asset as AnimationClip;
                if (clip == null || clip.name.StartsWith("__preview__")) continue;
                if (clip.name == clipName || clip.name == "Armature|" + clipName) return clip;
            }
            return null;
        }

        // Creates a story line file the first time only, so wording you edit in the Inspector survives a rebuild.
        private static StoryLine MakeLine(string name, string speaker, string text, float seconds)
        {
            string path = LineFolder + "/" + name + ".asset";
            StoryLine line = AssetDatabase.LoadAssetAtPath<StoryLine>(path);
            if (line == null)
            {
                line = ScriptableObject.CreateInstance<StoryLine>();
                line.speaker = speaker;
                line.text = text;
                line.seconds = seconds;
                AssetDatabase.CreateAsset(line, path);
            }
            return line;
        }

        private static GameObject Box(string name, Vector3 position, Vector3 scale, Material material, Transform parent, Vector3? eulerAngles = null, bool keepCollider = true)
        {
            return Prim(PrimitiveType.Cube, name, position, scale, material, parent, eulerAngles ?? Vector3.zero, keepCollider);
        }

        private static GameObject Prim(PrimitiveType type, string name, Vector3 position, Vector3 scale, Material material, Transform parent, Vector3 eulerAngles, bool keepCollider)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localScale = scale;
            go.transform.localEulerAngles = eulerAngles;
            go.GetComponent<Renderer>().sharedMaterial = material;
            if (!keepCollider)
            {
                UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
            }
            return go;
        }

        private static void AddPointLight(string name, Vector3 position, Color color, float intensity, float range, Transform parent)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            Light light = go.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = color;
            light.intensity = intensity;
            light.range = range;
            light.shadows = LightShadows.None; // cheap on the laptop. AlleyShadows switches shadows on for the street lamp, the one light that earns them.
        }

        private static Material MakeMaterial(string name, Color color, float smoothness, float metallic = 0f, Color? emission = null)
        {
            string path = MaterialFolder + "/" + name + ".mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            bool isNew = material == null;
            if (isNew)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Lit");
                if (shader == null)
                {
                    shader = Shader.Find("Standard");
                }
                material = new Material(shader);
            }

            // URP Lit uses _BaseColor / _Smoothness; the old Standard shader uses _Color / _Glossiness.
            SetColorIfExists(material, "_BaseColor", color);
            SetColorIfExists(material, "_Color", color);
            SetFloatIfExists(material, "_Smoothness", smoothness);
            SetFloatIfExists(material, "_Glossiness", smoothness);
            SetFloatIfExists(material, "_Metallic", metallic);

            if (emission.HasValue)
            {
                material.EnableKeyword("_EMISSION");
                SetColorIfExists(material, "_EmissionColor", emission.Value);
            }

            if (isNew)
            {
                AssetDatabase.CreateAsset(material, path);
            }
            else
            {
                EditorUtility.SetDirty(material);
            }
            return material;
        }

        private static void SetColorIfExists(Material material, string property, Color value)
        {
            if (material.HasProperty(property))
            {
                material.SetColor(property, value);
            }
        }

        private static void SetFloatIfExists(Material material, string property, float value)
        {
            if (material.HasProperty(property))
            {
                material.SetFloat(property, value);
            }
        }

        private static void BuildRain(Transform parent)
        {
            Shader shader = Shader.Find("Sprites/Default");
            if (shader == null)
            {
                Debug.LogWarning("Rain skipped: could not find the Sprites/Default shader.");
                return;
            }

            string materialPath = MaterialFolder + "/M_Rain.mat";
            Material rainMaterial = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if (rainMaterial == null)
            {
                rainMaterial = new Material(shader);
                AssetDatabase.CreateAsset(rainMaterial, materialPath);
            }
            rainMaterial.color = new Color(0.75f, 0.85f, 1f, 0.45f);

            GameObject rain = new GameObject("Rain");
            rain.transform.SetParent(parent, false);
            rain.transform.localPosition = new Vector3(0f, 10f, 0f);

            ParticleSystem particles = rain.AddComponent<ParticleSystem>();

            ParticleSystem.MainModule main = particles.main;
            main.loop = true;
            main.playOnAwake = true;
            main.maxParticles = 3000;
            main.startLifetime = 0.7f;
            main.startSpeed = 0f;
            main.startSize = 0.03f;
            main.startColor = new Color(0.75f, 0.85f, 1f, 0.45f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            ParticleSystem.EmissionModule emission = particles.emission;
            emission.rateOverTime = 900f;

            ParticleSystem.ShapeModule shape = particles.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(HalfWidth * 2f, 0.1f, HalfLength * 2f);

            ParticleSystem.VelocityOverLifetimeModule velocity = particles.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.World;
            velocity.x = new ParticleSystem.MinMaxCurve(0f);
            velocity.y = new ParticleSystem.MinMaxCurve(-20f);
            velocity.z = new ParticleSystem.MinMaxCurve(0f);

            ParticleSystemRenderer particleRenderer = rain.GetComponent<ParticleSystemRenderer>();
            particleRenderer.renderMode = ParticleSystemRenderMode.Stretch;
            particleRenderer.lengthScale = 2f;
            particleRenderer.velocityScale = 0.015f;
            particleRenderer.sharedMaterial = rainMaterial;
        }
    }
}
