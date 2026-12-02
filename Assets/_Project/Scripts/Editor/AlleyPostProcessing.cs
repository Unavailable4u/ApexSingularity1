using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace ApexSingularity.EditorTools
{
    /// <summary>
    /// Visual polish step 1: the film look. Turns on post-processing and anti-aliasing for the camera and adds a
    /// global Volume with tone mapping, a little bloom, colour grading, a vignette and light film grain.
    /// The settings live in a Volume Profile asset (Assets/_Project/Art/Settings/VP_Alley.asset). The script only
    /// FILLS the profile the first time. After that you can tune it by hand in the Inspector and it is never overwritten.
    /// Delete the asset if you want the starting values back.
    /// Menu: Apex Singularity > Add Post-Processing To Open Scene (no rebuild needed).
    /// The scene builder calls Apply too, so a rebuilt scene has it from the start.
    /// </summary>
    public static class AlleyPostProcessing
    {
        private const string ArtFolder = "Assets/_Project/Art";
        private const string SettingsFolder = ArtFolder + "/Settings";
        private const string ProfilePath = SettingsFolder + "/VP_Alley.asset";
        private const string VolumeName = "PostProcessVolume";

        [MenuItem("Apex Singularity/Add Post-Processing To Open Scene")]
        public static void AddToOpenScene()
        {
            Camera cam = Camera.main;
            if (cam == null)
            {
                EditorUtility.DisplayDialog("Post-processing", "No camera tagged MainCamera was found in the open scene. Open Prototype_Alley first.", "OK");
                return;
            }

            Apply(cam);
            EditorSceneManager.MarkSceneDirty(cam.gameObject.scene);
            AssetDatabase.SaveAssets();
            Debug.Log("[Post-processing] Done. The camera now draws post-processing with SMAA, and the scene has a global Volume using " + ProfilePath + ". Save the scene (Ctrl+S).");
        }

        /// <summary>Sets up the camera and makes sure the scene has the global Volume. Safe to call again.</summary>
        public static void Apply(Camera cam)
        {
            // The camera: draw post-processing, and smooth the jagged edges (SMAA is cheap, MSAA is off in the PC quality level).
            UniversalAdditionalCameraData cameraData = cam.GetUniversalAdditionalCameraData();
            cameraData.renderPostProcessing = true;
            cameraData.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            cameraData.antialiasingQuality = AntialiasingQuality.Medium;

            // The global Volume: one object that holds the look for the whole scene.
            Volume volume = FindVolume();
            if (volume == null)
            {
                GameObject volumeObject = new GameObject(VolumeName);
                volumeObject.transform.SetParent(null);
                volume = volumeObject.AddComponent<Volume>();
            }
            volume.isGlobal = true;
            volume.weight = 1f;
            volume.sharedProfile = LoadOrCreateProfile();
        }

        private static Volume FindVolume()
        {
            Volume[] volumes = Object.FindObjectsByType<Volume>(FindObjectsSortMode.None);
            for (int i = 0; i < volumes.Length; i++)
            {
                if (volumes[i].gameObject.name == VolumeName) return volumes[i];
            }
            return null;
        }

        private static VolumeProfile LoadOrCreateProfile()
        {
            VolumeProfile profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(ProfilePath);
            if (profile != null) return profile; // already made: keep the owner's tuning

            if (!AssetDatabase.IsValidFolder(SettingsFolder)) AssetDatabase.CreateFolder(ArtFolder, "Settings");
            profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, ProfilePath);
            FillProfile(profile);
            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();
            return profile;
        }

        // The starting look: a wet, cold night with warm light sources. Every number can be tuned in the Inspector.
        private static void FillProfile(VolumeProfile profile)
        {
            // Tone mapping squeezes the bright and dark ends into a film-like curve. Without it the image looks raw.
            Tonemapping tonemapping = AddComponent<Tonemapping>(profile);
            tonemapping.mode.Override(TonemappingMode.ACES);

            // Bloom: a soft glow around the street lamp, the neon sign and the lit window. Only very bright things glow.
            Bloom bloom = AddComponent<Bloom>(profile);
            bloom.threshold.Override(1.0f);
            bloom.intensity.Override(0.6f);
            bloom.scatter.Override(0.7f);

            // A touch of contrast, a little less colour (it is raining).
            ColorAdjustments colorAdjustments = AddComponent<ColorAdjustments>(profile);
            colorAdjustments.postExposure.Override(0.15f);
            colorAdjustments.contrast.Override(12f);
            colorAdjustments.saturation.Override(-8f);

            // Cold blue shadows, warm highlights: the classic night-city colour split.
            SplitToning splitToning = AddComponent<SplitToning>(profile);
            splitToning.shadows.Override(new Color(0.5f, 0.6f, 0.76f));
            splitToning.highlights.Override(new Color(0.92f, 0.78f, 0.62f));
            splitToning.balance.Override(-15f);

            // Darker corners pull the eye to the middle of the picture.
            Vignette vignette = AddComponent<Vignette>(profile);
            vignette.intensity.Override(0.32f);
            vignette.smoothness.Override(0.45f);

            // Fine film grain hides the clean computer look.
            FilmGrain filmGrain = AddComponent<FilmGrain>(profile);
            filmGrain.type.Override(FilmGrainLookup.Thin1);
            filmGrain.intensity.Override(0.2f);
            filmGrain.response.Override(0.8f);
        }

        private static T AddComponent<T>(VolumeProfile profile) where T : VolumeComponent
        {
            T component = profile.Add<T>(false);
            // The effect must be saved INSIDE the profile asset, or it is lost when Unity restarts.
            if (string.IsNullOrEmpty(AssetDatabase.GetAssetPath(component))) AssetDatabase.AddObjectToAsset(component, profile);
            return component;
        }
    }
}
