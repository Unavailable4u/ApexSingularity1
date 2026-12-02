using System;
using UnityEditor;
using UnityEngine;

namespace ApexSingularity.EditorTools
{
    /// <summary>
    /// Prepares the Quaternius files for the game. Menu: Apex Singularity > Setup Quaternius Files.
    /// The alley builder runs the same code by itself, so you rarely need to click this.
    ///
    /// What it does:
    ///  - Characters (Superhero male and female): sets the Rig to Humanoid, so any Humanoid animation fits them.
    ///  - Animation Library: sets the Rig to Humanoid, removes the "Armature|" start from every clip name
    ///    (so a clip is called Idle_Loop, not Armature|Idle_Loop), and makes every clip whose name ends
    ///    in _Loop repeat forever.
    /// It is safe to run again any time: files that are already right are skipped.
    /// </summary>
    public static class QuaterniusSetup
    {
        private const string CharacterFolder = "Assets/ThirdParty/Quaternius/BaseCharacters/Characters";
        private const string AnimationFolder = "Assets/ThirdParty/Quaternius/AnimationLibrary";
        private const string ClipPrefix = "Armature|";
        private const string LoopSuffix = "_Loop";

        [MenuItem("Apex Singularity/Setup Quaternius Files")]
        public static void Run()
        {
            int changed = Apply();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            string message = changed == 0
                ? "Everything was already set up. Nothing changed."
                : "Done. Files updated: " + changed + "\n\nExpand UAL1_Standard in the Project window. The clips should now be called Idle_Loop, Walk_Loop and so on.";
            EditorUtility.DisplayDialog("Apex Singularity", message, "OK");
        }

        /// <summary>Sets up every Quaternius file that needs it. Returns how many files were changed.</summary>
        public static int Apply()
        {
            int changed = 0;
            changed += SetupFolder(CharacterFolder, false);
            changed += SetupFolder(AnimationFolder, true);
            return changed;
        }

        private static int SetupFolder(string folder, bool isAnimationFolder)
        {
            if (!AssetDatabase.IsValidFolder(folder)) return 0;

            int changed = 0;
            string[] guids = AssetDatabase.FindAssets("t:Model", new[] { folder });
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (!path.EndsWith(".fbx", StringComparison.OrdinalIgnoreCase)) continue;

                ModelImporter importer = AssetImporter.GetAtPath(path) as ModelImporter;
                if (importer == null) continue;

                bool dirty = false;

                // Humanoid: Unity builds a standard skeleton map (an "Avatar") from the file.
                if (importer.animationType != ModelImporterAnimationType.Human
                    || importer.avatarSetup != ModelImporterAvatarSetup.CreateFromThisModel)
                {
                    importer.animationType = ModelImporterAnimationType.Human;
                    importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                    importer.SaveAndReimport(); // so the clip list below is read with the Humanoid rig
                    dirty = true;
                }

                if (isAnimationFolder && NeedsClipSetup(importer))
                {
                    SetupClips(importer, path);
                    dirty = true;
                }

                if (dirty) changed++;
            }
            return changed;
        }

        // True if the clips still have their original names or the loop flags are wrong.
        private static bool NeedsClipSetup(ModelImporter importer)
        {
            ModelImporterClipAnimation[] clips = importer.clipAnimations;
            if (clips == null || clips.Length == 0) return true; // still on the file's default clips
            foreach (ModelImporterClipAnimation clip in clips)
            {
                if (clip.name.StartsWith(ClipPrefix)) return true;
                if (clip.name.EndsWith(LoopSuffix) != clip.loopTime) return true;
            }
            return false;
        }

        private static void SetupClips(ModelImporter importer, string path)
        {
            ModelImporterClipAnimation[] clips = importer.defaultClipAnimations;
            if (clips == null || clips.Length == 0)
            {
                Debug.LogWarning("[QuaterniusSetup] No animation found inside " + path + ".");
                return;
            }

            for (int i = 0; i < clips.Length; i++)
            {
                string clipName = clips[i].name;
                if (clipName.StartsWith(ClipPrefix)) clipName = clipName.Substring(ClipPrefix.Length);

                bool loops = clipName.EndsWith(LoopSuffix);
                clips[i].name = clipName;
                clips[i].loopTime = loops;
                clips[i].loopPose = loops;
            }

            importer.clipAnimations = clips;
            importer.SaveAndReimport();
        }
    }
}
