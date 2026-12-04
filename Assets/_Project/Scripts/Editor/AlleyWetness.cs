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
    ///   2. Rain splashes: small rings that open and fade on the ground, as drops hit it.
    /// Menu: Apex Singularity > Add Wet Look To Open Scene. It re-bakes the probe every time, so run it again after the
    /// textures or the lights change. The scene builder calls Apply too, as its very last step.
    /// </summary>
    public static class AlleyWetness
    {
        private const string ProbeFolder = "Assets/_Project/Art/Environment";
        private const string ProbePath = ProbeFolder + "/RP_Alley.exr";
        private const string ProbeName = "ReflectionProbe_Alley";
        private const string SplashName = "RainSplashes";
        private const string RingTexturePath = "Assets/_Project/Art/Textures/T_RainRing.png";
        private const string SplashMaterialPath = "Assets/_Project/Art/Materials/M_RainSplash.mat";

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

        private static void AddRainSplashes()
        {
            // Already there: leave it alone so tuning done in the Inspector survives.
            if (GameObject.Find(SplashName) != null) return;

            GameObject splashObject = new GameObject(SplashName);
            GameObject environment = GameObject.Find("Environment");
            if (environment != null) splashObject.transform.SetParent(environment.transform, false);
            splashObject.transform.position = new Vector3(0f, 0.03f, 0f); // above the ground and the puddles

            ParticleSystem particles = splashObject.AddComponent<ParticleSystem>();

            ParticleSystem.MainModule main = particles.main;
            main.loop = true;
            main.playOnAwake = true;
            main.maxParticles = 400;
            main.startLifetime = 0.4f;
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.25f, 0.5f);
            main.startColor = new Color(0.8f, 0.88f, 1f, 0.55f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            ParticleSystem.EmissionModule emission = particles.emission;
            // Patch 26: half as many. The drops themselves now splash where they land (AlleyRain), so these rings only add to that.
            emission.rateOverTime = 80f;

            // A thin flat box over the whole floor of the alley.
            ParticleSystem.ShapeModule shape = particles.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(RoadWidth - 0.1f, 0.01f, AlleyLength - 1f);

            // Each ring opens up as it fades: small at first, then wider.
            ParticleSystem.SizeOverLifetimeModule size = particles.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.3f), new Keyframe(1f, 1f)));

            ParticleSystem.ColorOverLifetimeModule colour = particles.colorOverLifetime;
            colour.enabled = true;
            Gradient fade = new Gradient();
            fade.SetKeys(
                new GradientColorKey[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new GradientAlphaKey[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.1f), new GradientAlphaKey(0f, 1f) });
            colour.color = new ParticleSystem.MinMaxGradient(fade);

            ParticleSystemRenderer particleRenderer = splashObject.GetComponent<ParticleSystemRenderer>();
            particleRenderer.renderMode = ParticleSystemRenderMode.HorizontalBillboard; // lies flat on the ground
            particleRenderer.sharedMaterial = LoadOrCreateSplashMaterial();
            particleRenderer.shadowCastingMode = ShadowCastingMode.Off;
            particleRenderer.receiveShadows = false;
        }

        private static Material LoadOrCreateSplashMaterial()
        {
            Material material = AssetDatabase.LoadAssetAtPath<Material>(SplashMaterialPath);
            if (material == null)
            {
                Shader shader = Shader.Find("Sprites/Default"); // the same see-through shader as the rain
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, SplashMaterialPath);
            }
            material.mainTexture = LoadOrCreateRingTexture();
            material.color = Color.white; // the colour and see-through amount come from the particle's start colour
            EditorUtility.SetDirty(material);
            return material;
        }

        private static Texture2D LoadOrCreateRingTexture()
        {
            Texture2D existing = AssetDatabase.LoadAssetAtPath<Texture2D>(RingTexturePath);
            if (existing != null) return existing;

            const int size = 64;
            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color32[] pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f) / size * 2f - 1f;
                    float dy = (y + 0.5f) / size * 2f - 1f;
                    float distance = Mathf.Sqrt(dx * dx + dy * dy);
                    // A thin soft ring at 70 percent of the radius.
                    float alpha = 1f - AlleyTextures.Ramp(0f, 0.2f, Mathf.Abs(distance - 0.7f));
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(alpha * 255f));
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply();
            return AlleyTextures.SaveSpriteTexture(RingTexturePath, texture);
        }
    }
}
