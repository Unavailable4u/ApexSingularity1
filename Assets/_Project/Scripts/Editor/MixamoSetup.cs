using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace ApexSingularity.EditorTools
{
    /// <summary>
    /// One click that prepares the Mixamo files for Unity, so you do not have to click through
    /// the Inspector for every file. Menu: Apex Singularity > Setup Mixamo Files.
    ///
    /// What it does to every .fbx file it finds:
    ///  - Characters folder: sets the Rig to Humanoid (so any humanoid animation fits any humanoid body).
    ///  - Animations folder: sets the Rig to Humanoid, names the clip after the file (Mixamo calls every
    ///    clip "mixamo.com", which is useless), makes Idle, Walk and Run loop, and "bakes" the root motion
    ///    so the body stays where our scripts put it instead of drifting away on its own.
    /// It is safe to run again any time (for example after adding a new animation).
    /// </summary>
    public static class MixamoSetup
    {
        private const string CharacterFolder = "Assets/_Project/Art/Characters";
        private const string AnimationFolder = "Assets/_Project/Art/Animations";

        [MenuItem("Apex Singularity/Setup Mixamo Files")]
        public static void Run()
        {
            int characters = SetupFolder(CharacterFolder, false);
            int animations = SetupFolder(AnimationFolder, true);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            string message;
            if (characters + animations == 0)
            {
                message = "No .fbx files found.\n\n" +
                          "Put the character in:\n" + CharacterFolder + "\n\n" +
                          "and the animations in:\n" + AnimationFolder;
            }
            else
            {
                message = "Done.\n\nCharacters set up: " + characters + "\nAnimations set up: " + animations +
                          "\n\nSelect a file in the Project window and look at the Rig tab in the Inspector. It should say Humanoid.";
            }
            EditorUtility.DisplayDialog("Apex Singularity", message, "OK");
        }

        private static int SetupFolder(string folder, bool isAnimationFolder)
        {
            if (!AssetDatabase.IsValidFolder(folder)) return 0;

            int done = 0;
            string[] guids = AssetDatabase.FindAssets("t:Model", new[] { folder });
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (!path.EndsWith(".fbx", StringComparison.OrdinalIgnoreCase)) continue;

                ModelImporter importer = AssetImporter.GetAtPath(path) as ModelImporter;
                if (importer == null) continue;

                // Humanoid: Unity builds a standard skeleton map (an "Avatar") from the file.
                importer.animationType = ModelImporterAnimationType.Human;
                importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                importer.importAnimation = isAnimationFolder;
                importer.SaveAndReimport();

                if (isAnimationFolder)
                {
                    SetupClips(importer, path);
                }
                done++;
            }
            return done;
        }

        // Renames the clip, makes loops loop, and bakes root motion into the pose.
        private static void SetupClips(ModelImporter importer, string path)
        {
            ModelImporterClipAnimation[] clips = importer.defaultClipAnimations;
            if (clips == null || clips.Length == 0)
            {
                Debug.LogWarning("[MixamoSetup] No animation found inside " + path + ". Was it downloaded WITHOUT skin from the Animations tab?");
                return;
            }

            string baseName = Path.GetFileNameWithoutExtension(path);
            bool loops = baseName.IndexOf("Idle", StringComparison.OrdinalIgnoreCase) >= 0
                      || baseName.IndexOf("Walk", StringComparison.OrdinalIgnoreCase) >= 0
                      || baseName.IndexOf("Run", StringComparison.OrdinalIgnoreCase) >= 0;

            for (int i = 0; i < clips.Length; i++)
            {
                clips[i].name = i == 0 ? baseName : baseName + "_" + i;
                clips[i].loopTime = loops;
                clips[i].loopPose = loops;

                // Bake into pose: the animation does not move or turn the character's root by itself.
                // Our scripts do the moving, the animation only moves the limbs.
                clips[i].lockRootRotation = true;
                clips[i].lockRootHeightY = true;
                clips[i].lockRootPositionXZ = true;
            }

            importer.clipAnimations = clips;
            importer.SaveAndReimport();
        }
    }
}
