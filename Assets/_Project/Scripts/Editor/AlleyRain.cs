using UnityEngine;
using UnityEngine.Rendering;

namespace ApexSingularity.EditorTools
{
    /// <summary>
    /// The rain (patch 24). The photos show rain as long thin streaks that are easy to see where a lamp lights them and nearly
    /// invisible in the dark, so the rain is built in layers:
    ///   - a faint curtain over the whole alley and the city beyond (RainAlley, RainBeyond),
    ///   - a thicker layer that follows the camera, so streaks cross the lens like in a real storm (RainNear, RainFollow script),
    ///   - bright streaks only inside the light of each lamp (AddLampRain),
    ///   - rings on the big puddles (AddRipples) and drips from awnings and air conditioners (AddDrip).
    /// All of it is Unity particles with the Sprites/Default shader, the same as the old rain, so it is cheap on integrated graphics.
    /// The splash rings on the ground still come from AlleyWetness.
    /// </summary>
    internal static class AlleyRain
    {
        // The wind pushes the rain a little toward +X, so the streaks lean a few degrees, as in the sixth photo.
        private const float Wind = 2.0f;
        private const float FallSpeed = 18f;

        // One number to make all rain thicker or thinner (1 = as designed). Lower it first if the laptop struggles.
        private const float Density = 1f;

        private static Material streakMaterial, rippleMaterial;

        private static void MakeMaterials()
        {
            Texture2D streak = AlleyKit.Picture("T_Look_RainStreak.png", AlleyKit.PictureUse.Sprite, delegate { return AlleyTextureFactory.RainStreak(16, 128); });
            Texture2D ripple = AlleyKit.Picture("T_Look_Ripple.png", AlleyKit.PictureUse.Sprite, delegate { return AlleyTextureFactory.Ripple(128); });
            streakMaterial = AlleyKit.Sprite("M_RainStreak", streak, Color.white);
            rippleMaterial = AlleyKit.Sprite("M_RainRipple", ripple, Color.white);
        }

        private static Gradient FadeInOut(float inAt, float outAt)
        {
            Gradient gradient = new Gradient();
            gradient.SetKeys(
                new GradientColorKey[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new GradientAlphaKey[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, inAt), new GradientAlphaKey(1f, outAt), new GradientAlphaKey(0f, 1f) });
            return gradient;
        }

        // ------------------------------------------------------------------ building blocks

        // A box that spawns falling streaks. "length" is how long a streak is for each metre per second of speed.
        private static ParticleSystem Streaks(string name, Transform parent, Vector3 position, Vector3 boxSize, float rate, int maxParticles,
                                              float lifetime, float width, float length, Color color)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;

            ParticleSystem particles = go.AddComponent<ParticleSystem>();
            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            ParticleSystem.MainModule main = particles.main;
            main.loop = true;
            main.playOnAwake = true;
            main.prewarm = true; // the rain is already falling in the first frame
            main.maxParticles = Mathf.Max(8, Mathf.RoundToInt(maxParticles * Density));
            main.startLifetime = lifetime;
            main.startSpeed = 0f;
            main.startSize = width;
            main.startColor = color;
            main.gravityModifier = 0f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            ParticleSystem.EmissionModule emission = particles.emission;
            emission.rateOverTime = rate * Density;

            ParticleSystem.ShapeModule shape = particles.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = boxSize;

            ParticleSystem.VelocityOverLifetimeModule velocity = particles.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.World;
            velocity.x = Wind;
            velocity.y = -FallSpeed;
            velocity.z = 0f;

            ParticleSystem.ColorOverLifetimeModule fade = particles.colorOverLifetime;
            fade.enabled = true;
            fade.color = new ParticleSystem.MinMaxGradient(FadeInOut(0.06f, 0.85f));

            ParticleSystemRenderer renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Stretch;
            renderer.lengthScale = 1f;
            renderer.velocityScale = length;
            renderer.cameraVelocityScale = 0f;
            renderer.maxParticleSize = 1f;
            renderer.sharedMaterial = streakMaterial;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return particles;
        }

        // ------------------------------------------------------------------ the rain over everything

        public static void Build(Transform environment, Transform cameraTransform)
        {
            MakeMaterials();
            Transform root = AlleyKit.Group("Rain", environment);

            float top = AlleyDressing.WallHeight + 3f;
            float fall = top / FallSpeed + 0.05f;

            // The curtain over the alley itself: faint, thin and long.
            Streaks("RainAlley", root, new Vector3(-0.8f, top, 0f), new Vector3(7.5f, 0.1f, 27f), 3000f, 3200, fall, 0.022f, 0.05f, new Color(0.68f, 0.8f, 1f, 0.2f));

            // The curtain over the city behind the dead end, thinner and fainter, so the towers do not stand in dry air.
            Streaks("RainBeyond", root, new Vector3(0f, 20f, 36f), new Vector3(46f, 0.1f, 42f), 1500f, 1900, 20f / FallSpeed + 0.05f, 0.05f, 0.05f, new Color(0.68f, 0.8f, 1f, 0.12f));

            // The thick rain close to the camera. The rig moves with the camera; the drops stay where they were spawned.
            GameObject rig = new GameObject("RainNear");
            rig.transform.SetParent(root, false);
            Streaks("Streaks", rig.transform, new Vector3(0f, 5f, 4.5f), new Vector3(6f, 0.1f, 6f), 560f, 420, 0.62f, 0.032f, 0.085f, new Color(0.78f, 0.88f, 1f, 0.3f));
            ApexSingularity.Core.RainFollow follow = rig.AddComponent<ApexSingularity.Core.RainFollow>();
            follow.target = cameraTransform;
            if (cameraTransform != null)
            {
                rig.transform.position = cameraTransform.position;
                rig.transform.rotation = Quaternion.Euler(0f, cameraTransform.eulerAngles.y, 0f);
            }
        }

        // ------------------------------------------------------------------ rain in the light of a lamp

        /// <summary>
        /// Bright streaks in a column under a lamp. Rain is only really visible where light hits it, so every lamp gets one.
        /// "top" is the point just under the lamp.
        /// </summary>
        public static void AddLampRain(string name, Vector3 top, Color lightColor, Transform parent)
        {
            if (streakMaterial == null) MakeMaterials();
            Color tint = Color.Lerp(lightColor, Color.white, 0.5f);
            tint.a = 0.6f;
            Streaks(name, parent, top, new Vector3(2.4f, 0.1f, 2.4f), 110f, 130, 0.2f, 0.034f, 0.065f, tint);
        }

        // ------------------------------------------------------------------ rings on puddles

        /// <summary>Rings that open and fade on a puddle. "center" is on the water, the radii are half the puddle's size.</summary>
        public static void AddRipples(string name, Vector3 center, float radiusX, float radiusZ, Transform parent)
        {
            if (rippleMaterial == null) MakeMaterials();
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = center;

            ParticleSystem particles = go.AddComponent<ParticleSystem>();
            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            ParticleSystem.MainModule main = particles.main;
            main.loop = true;
            main.playOnAwake = true;
            main.prewarm = true;
            main.maxParticles = 24;
            main.startLifetime = 0.9f;
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.28f, 0.6f);
            main.startColor = new Color(0.8f, 0.9f, 1f, 0.5f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            ParticleSystem.EmissionModule emission = particles.emission;
            emission.rateOverTime = Mathf.Clamp(radiusX * radiusZ * 9f, 5f, 16f) * Density;

            ParticleSystem.ShapeModule shape = particles.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(radiusX * 2f, 0.01f, radiusZ * 2f);

            ParticleSystem.SizeOverLifetimeModule grow = particles.sizeOverLifetime;
            grow.enabled = true;
            grow.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.2f, 1f, 1f));

            ParticleSystem.ColorOverLifetimeModule fade = particles.colorOverLifetime;
            fade.enabled = true;
            fade.color = new ParticleSystem.MinMaxGradient(FadeInOut(0.1f, 0.3f));

            ParticleSystemRenderer renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.HorizontalBillboard;
            renderer.sharedMaterial = rippleMaterial;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        // ------------------------------------------------------------------ drips

        /// <summary>A slow drip that falls from a point (the edge of an awning, an air conditioner).</summary>
        public static void AddDrip(string name, Vector3 position, Transform parent)
        {
            if (streakMaterial == null) MakeMaterials();
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;

            ParticleSystem particles = go.AddComponent<ParticleSystem>();
            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            ParticleSystem.MainModule main = particles.main;
            main.loop = true;
            main.playOnAwake = true;
            main.prewarm = true;
            main.maxParticles = 6;
            main.startLifetime = 0.5f;
            main.startSpeed = 0f;
            main.startSize = 0.03f;
            main.startColor = new Color(0.85f, 0.92f, 1f, 0.75f);
            main.gravityModifier = 1f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            ParticleSystem.EmissionModule emission = particles.emission;
            emission.rateOverTime = 1.6f;

            ParticleSystem.ShapeModule shape = particles.shape;
            shape.enabled = false;

            ParticleSystemRenderer renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Stretch;
            renderer.lengthScale = 1f;
            renderer.velocityScale = 0.08f;
            renderer.sharedMaterial = streakMaterial;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }
    }
}
