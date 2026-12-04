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
    ///
    /// Patch 26, how a drop falls (the owner's brief: look at the drops in the reference stills and fix the way ours fall):
    ///   - Every drop has its own speed and thickness, so the rain no longer moves like one sheet in lock step.
    ///   - The streaks are short and thin (about half a metre), not long rods. Close to the lens they used to read as glowing poles.
    ///   - A drop no longer fades out in the air or sinks into the floor. It hits the ground (a particle collision plane) and dies
    ///     there, and a share of the hits throw up a few tiny droplets and a small ring, like the splashes in the stills.
    ///   - The wind is a gentle sideways push, so the streaks lean the same way everywhere.
    /// The random splash rings on the road still come from AlleyWetness (fewer of them now).
    /// </summary>
    internal static class AlleyRain
    {
        // The wind pushes the rain a little toward +X, so the streaks lean a few degrees, as in the sixth photo.
        // It is a force, so a drop leans more the longer it has been falling (about 7 degrees at the ground).
        private const float WindForce = 2.4f;
        private const float FallSpeed = 18f;

        // Each drop falls at FallSpeed plus or minus this share, so the drops do not all move together.
        private const float SpeedSpread = 0.22f;

        // Height of the collision plane (metres). Just above the road decals, so a splash is not hidden inside the road.
        private const float GroundY = 0.03f;

        // Share of the drops that land with a splash. Lower these first if the laptop struggles.
        private const float SplashChance = 0.14f;
        private const float RingChance = 0.05f;

        // One number to make all rain thicker or thinner (1 = as designed). Lower it first if the laptop struggles.
        private const float Density = 1f;

        private static Material streakMaterial, rippleMaterial;
        private static Transform groundPlane; // the plane the falling drops hit (made by Build)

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

        // Fades in over the first part of the life and then stays solid (a drop that lands is not faded out, it hits the ground).
        private static Gradient FadeIn(float inAt)
        {
            Gradient gradient = new Gradient();
            gradient.SetKeys(
                new GradientColorKey[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new GradientAlphaKey[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, inAt), new GradientAlphaKey(1f, 1f) });
            return gradient;
        }

        // ------------------------------------------------------------------ building blocks

        // A box that spawns falling streaks. "length" is how long a streak is for each metre per second of speed.
        // "landsOnGround" = the drops hit the ground plane and splash there. Without it they fade out after "lifetime" (lamp light, far rain).
        private static ParticleSystem Streaks(string name, Transform parent, Vector3 position, Vector3 boxSize, float rate, int maxParticles,
                                              float lifetime, float width, float length, Color color, bool landsOnGround)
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
            // Each drop gets its own speed. The emitter points straight down (see the shape below), so this is the fall speed.
            main.startSpeed = new ParticleSystem.MinMaxCurve(FallSpeed * (1f - SpeedSpread), FallSpeed * (1f + SpeedSpread));
            // Each drop gets its own thickness and a slightly different brightness.
            main.startSize = new ParticleSystem.MinMaxCurve(width * 0.6f, width * 1.3f);
            Color dim = color;
            dim.a = color.a * 0.65f;
            Color bright = color;
            bright.a = Mathf.Min(1f, color.a * 1.25f);
            main.startColor = new ParticleSystem.MinMaxGradient(dim, bright);
            main.gravityModifier = 0f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            ParticleSystem.EmissionModule emission = particles.emission;
            emission.rateOverTime = rate * Density;

            // A flat box that throws the drops straight down. The shape is turned 90 degrees around X: its length (local Z) then
            // points down, and its local Y lies along the world Z axis. So the size is given as (x, z, thickness).
            ParticleSystem.ShapeModule shape = particles.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.rotation = new Vector3(90f, 0f, 0f);
            shape.scale = new Vector3(boxSize.x, boxSize.z, Mathf.Max(0.01f, boxSize.y));

            // The wind: a steady push toward +X in world space (the near rain moves with the camera, so it must not be a local one).
            ParticleSystem.ForceOverLifetimeModule wind = particles.forceOverLifetime;
            wind.enabled = true;
            wind.space = ParticleSystemSimulationSpace.World;
            wind.x = WindForce;
            wind.y = 0f;
            wind.z = 0f;

            ParticleSystem.ColorOverLifetimeModule fade = particles.colorOverLifetime;
            fade.enabled = true;
            fade.color = new ParticleSystem.MinMaxGradient(landsOnGround ? FadeIn(0.05f) : FadeInOut(0.06f, 0.85f));

            ParticleSystemRenderer renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Stretch;
            renderer.lengthScale = 1f;
            renderer.velocityScale = length;
            renderer.cameraVelocityScale = 0f;
            renderer.maxParticleSize = 1f;
            renderer.sharedMaterial = streakMaterial;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;

            if (landsOnGround && groundPlane != null) AddLanding(particles);
            return particles;
        }

        // ------------------------------------------------------------------ the landing

        /// <summary>
        /// Makes the drops of this system stop at the ground plane, and makes some of them splash there: a few tiny droplets that jump
        /// up and fall back, and a small ring. The splash is a sub-emitter of the "Collision" kind, so it starts exactly where a drop landed.
        /// </summary>
        private static void AddLanding(ParticleSystem rain)
        {
            ParticleSystem.CollisionModule collision = rain.collision;
            collision.enabled = true;
            collision.type = ParticleSystemCollisionType.Planes;
            collision.mode = ParticleSystemCollisionMode.Collision3D;
            collision.SetPlane(0, groundPlane);
            collision.dampen = 1f;
            collision.bounce = 0f;
            collision.lifetimeLoss = 1f;     // 1 = the drop is gone the moment it hits
            collision.minKillSpeed = 0f;
            collision.sendCollisionMessages = false;

            ParticleSystem drops = MakeSplashDroplets(rain.transform);
            ParticleSystem ring = MakeSplashRing(rain.transform);

            ParticleSystem.SubEmittersModule subs = rain.subEmitters;
            subs.enabled = true;
            if (drops != null) subs.AddSubEmitter(drops, ParticleSystemSubEmitterType.Collision, ParticleSystemSubEmitterProperties.InheritNothing, SplashChance);
            if (ring != null) subs.AddSubEmitter(ring, ParticleSystemSubEmitterType.Collision, ParticleSystemSubEmitterProperties.InheritNothing, RingChance);
        }

        // Two to four tiny droplets that spring up from the point of impact and fall back at once (the spray in the third still).
        private static ParticleSystem MakeSplashDroplets(Transform parent)
        {
            GameObject go = new GameObject("Splash_Droplets");
            go.transform.SetParent(parent, false);
            ParticleSystem particles = go.AddComponent<ParticleSystem>();
            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            ParticleSystem.MainModule main = particles.main;
            main.loop = false;
            main.playOnAwake = false;
            main.duration = 0.5f;
            main.maxParticles = 600;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.16f, 0.32f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.6f, 1.7f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.008f, 0.018f);
            main.startColor = new Color(0.86f, 0.93f, 1f, 0.7f);
            main.gravityModifier = 1.8f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            // A sub-emitter sends the particles of its first burst every time it is triggered.
            ParticleSystem.EmissionModule emission = particles.emission;
            emission.enabled = true;
            emission.rateOverTime = 0f;
            emission.SetBursts(new ParticleSystem.Burst[] { new ParticleSystem.Burst(0f, (short)2, (short)4) });

            // A narrow cone that opens upward.
            ParticleSystem.ShapeModule shape = particles.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 28f;
            shape.radius = 0.02f;
            shape.rotation = new Vector3(-90f, 0f, 0f);

            ParticleSystemRenderer renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Stretch;
            renderer.lengthScale = 1.5f;
            renderer.velocityScale = 0.05f;
            renderer.cameraVelocityScale = 0f;
            renderer.sharedMaterial = streakMaterial;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return particles;
        }

        // A small ring that opens and fades where a drop hit the water.
        private static ParticleSystem MakeSplashRing(Transform parent)
        {
            GameObject go = new GameObject("Splash_Ring");
            go.transform.SetParent(parent, false);
            ParticleSystem particles = go.AddComponent<ParticleSystem>();
            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            ParticleSystem.MainModule main = particles.main;
            main.loop = false;
            main.playOnAwake = false;
            main.duration = 0.5f;
            main.maxParticles = 200;
            main.startLifetime = 0.35f;
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.2f, 0.38f);
            main.startColor = new Color(0.8f, 0.9f, 1f, 0.45f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            ParticleSystem.EmissionModule emission = particles.emission;
            emission.enabled = true;
            emission.rateOverTime = 0f;
            emission.SetBursts(new ParticleSystem.Burst[] { new ParticleSystem.Burst(0f, (short)1, (short)1) });

            ParticleSystem.ShapeModule shape = particles.shape;
            shape.enabled = false;

            ParticleSystem.SizeOverLifetimeModule grow = particles.sizeOverLifetime;
            grow.enabled = true;
            grow.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.15f, 1f, 1f));

            ParticleSystem.ColorOverLifetimeModule fade = particles.colorOverLifetime;
            fade.enabled = true;
            fade.color = new ParticleSystem.MinMaxGradient(FadeInOut(0.1f, 0.3f));

            ParticleSystemRenderer renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.HorizontalBillboard;
            renderer.sharedMaterial = rippleMaterial;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return particles;
        }

        // ------------------------------------------------------------------ the rain over everything

        public static void Build(Transform environment, Transform cameraTransform)
        {
            MakeMaterials();
            Transform root = AlleyKit.Group("Rain", environment);

            // The plane the falling drops hit. Its up direction is the plane's normal.
            GameObject ground = new GameObject("RainGround");
            ground.transform.SetParent(root, false);
            ground.transform.position = new Vector3(0f, GroundY, 0f);
            ground.transform.rotation = Quaternion.identity;
            groundPlane = ground.transform;

            float top = AlleyDressing.WallHeight + 3f;
            // Long enough for the slowest drop to get from the top to the ground. The drops that land die there before this is up.
            float fall = top / (FallSpeed * (1f - SpeedSpread)) + 0.1f;

            // The curtain over the alley itself: faint, thin and short, so it reads as rain and not as wires.
            Streaks("RainAlley", root, new Vector3(-0.8f, top, 0f), new Vector3(7.5f, 0.1f, 27f), 3000f, 3200, fall, 0.016f, 0.022f, new Color(0.68f, 0.8f, 1f, 0.2f), true);

            // The curtain over the city behind the dead end, thinner and fainter, so the towers do not stand in dry air. It has no
            // ground to land on, so it just fades out.
            Streaks("RainBeyond", root, new Vector3(0f, 20f, 36f), new Vector3(46f, 0.1f, 42f), 1500f, 1900, 20f / (FallSpeed * (1f - SpeedSpread)) + 0.05f, 0.05f, 0.04f, new Color(0.68f, 0.8f, 1f, 0.12f), false);

            // The thick rain close to the camera. The rig moves with the camera; the drops stay where they were spawned.
            // Thin and short: close to the lens a long, wide streak looked like a glowing pole.
            GameObject rig = new GameObject("RainNear");
            rig.transform.SetParent(root, false);
            Streaks("Streaks", rig.transform, new Vector3(0f, 5f, 4.5f), new Vector3(6f, 0.1f, 6f), 560f, 420, 5f / (FallSpeed * (1f - SpeedSpread)) + 0.1f, 0.016f, 0.03f, new Color(0.78f, 0.88f, 1f, 0.28f), true);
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
            Streaks(name, parent, top, new Vector3(2.4f, 0.1f, 2.4f), 110f, 130, 0.2f, 0.03f, 0.03f, tint, false);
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
