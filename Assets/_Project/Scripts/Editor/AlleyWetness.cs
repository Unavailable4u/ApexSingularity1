using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace ApexSingularity.EditorTools
{
    /// <summary>
    /// Visual polish step 3 (wet look): the glossy asphalt had nothing to reflect, so it never read as wet.
    ///   1. A reflection probe is baked once in the middle of the alley. The ground and the puddles then mirror the walls,
    ///      the lamp glow and the neon. It only sees objects marked Reflection Probe Static, which AlleyDressing does (patch 25). It is baked (not live), because live probes cost too much on the laptop.
    ///   2. (Patch 27) The rain splashes are made by AlleyRain, where the drops land. The old random rings were removed.
    /// Menu: Apex Singularity > Add Wet Look To Open Scene. It re-bakes the probe every time, so run it again after the
    /// textures or the lights change. The scene builder calls Apply too, as its very last step.
    /// </summary>
    public static class AlleyWetness
    {
        private const string ProbeFolder = "Assets/_Project/Art/Environment";
        private const string ProbePath = ProbeFolder + "/RP_Alley.exr";
        private const string ProbeName = "ReflectionProbe_Alley";
        private const string SplashName = "RainSplashes";

        // The alley is 6 m wide and 24 m long (see AlleyPrototypeBuilder), with walls 12 m high (patch 25).
        private const float AlleyWidth = 6f;
        private const float AlleyLength = 24f;
        private const float WallHeight = AlleyDressing.WallHeight;
        private const float RoadWidth = AlleyDressing.RoadHalfWidth * 2f; // between the two raised kerbs

        [MenuItem("Apex Singularity/Add Wet Look To Open Scene")]
        public static void AddToOpenScene()
        {
            if (GameObject.Find("Environment") == null)
            {
                EditorUtility.DisplayDialog("Wet look", "No Environment object was found in the open scene. Open Prototype_Alley first.", "OK");
                return;
            }

            Apply();
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            AssetDatabase.SaveAssets();
            Debug.Log("[Wet look] Done. Save the scene (Ctrl+S).");
        }

        public static void Apply()
        {
            BakeReflectionProbe();
            AddRainSplashes();
        }

        private static void BakeReflectionProbe()
        {
            GameObject probeObject = GameObject.Find(ProbeName);
            ReflectionProbe probe = probeObject != null ? probeObject.GetComponent<ReflectionProbe>() : null;
            if (probe == null)
            {
                probeObject = new GameObject(ProbeName);
                GameObject lights = GameObject.Find("Lights");
                if (lights != null) probeObject.transform.SetParent(lights.transform, false);
                probe = probeObject.AddComponent<ReflectionProbe>();
            }

            // The probe sits at head height in the middle. Its box is the whole alley, and box projection bends the reflections
            // to match the walls, so a puddle near a wall shows that wall in the right place.
            probeObject.transform.position = new Vector3(0f, 3f, 0f);
            probe.mode = ReflectionProbeMode.Custom;
            probe.center = new Vector3(0f, WallHeight * 0.5f - 3f, 0f);
            probe.size = new Vector3(AlleyWidth + 0.4f, WallHeight, AlleyLength + 0.4f);
            probe.boxProjection = true;
            probe.resolution = 256; // sharper mirror streaks of the lamps in the puddles
            probe.hdr = true;
            probe.intensity = 1f;
            probe.importance = 1;
            probe.farClipPlane = 90f; // far enough to see the towers behind the dead end
            probe.shadowDistance = 30f;
            probe.clearFlags = ReflectionProbeClearFlags.SolidColor;
            probe.backgroundColor = new Color(0.02f, 0.04f, 0.08f);

            // The people walk around, so they must not be frozen into the reflection. Hide them (and their contact shadows) for the bake.
            GameObject characters = GameObject.Find("Characters");
            GameObject shadows = GameObject.Find("Shadows");
            if (characters != null) characters.SetActive(false);
            if (shadows != null) shadows.SetActive(false);

            bool baked;
            try
            {
                Directory.CreateDirectory(ProbeFolder);
                baked = Lightmapping.BakeReflectionProbe(probe, ProbePath);
            }
            finally
            {
                if (characters != null) characters.SetActive(true);
                if (shadows != null) shadows.SetActive(true);
            }

            if (!baked)
            {
                Debug.LogWarning("[Wet look] The reflection probe did not bake, so the ground has nothing to reflect yet. Try Apex Singularity > Add Wet Look To Open Scene again.");
                return;
            }

            AssetDatabase.ImportAsset(ProbePath, ImportAssetOptions.ForceUpdate);
            Texture bakedTexture = AssetDatabase.LoadAssetAtPath<Texture>(ProbePath);
            if (bakedTexture != null) probe.customBakedTexture = bakedTexture;
            else Debug.LogWarning("[Wet look] The probe baked, but " + ProbePath + " could not be loaded.");
        }

        // Patch 27: the random big double rings are gone. They were drawn on the road at random places, not where drops land, and the
        // picture was two even white rings, which looked like targets. The drops now splash where they land (AlleyRain). If an older scene
        // still has the old emitter, take it away.
        private static void AddRainSplashes()
        {
            GameObject old = GameObject.Find(SplashName);
            if (old != null) UnityEngine.Object.DestroyImmediate(old);
        }
    }
}
