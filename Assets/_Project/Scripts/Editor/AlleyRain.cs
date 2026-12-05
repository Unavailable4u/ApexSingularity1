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
    ///
    /// Patch 27 (the owner's second brief: the rain still did not look like the reference stills):
    ///   - Streaks are crisp, bright lines (a new picture, T_Look_RainStreakCrisp). The soft glow of patch 26 was thinner than a pixel at the
    ///     size the Game view is usually shown at, so the rain was nearly invisible. They are a little thicker and brighter too.
    ///   - A landing is now a small event made of parts, like the stills: a thin ring on the water, a crown with a jagged rim, a thin
    ///     rebound jet with a round head (the pin shapes in the third still), a spray of droplets thrown up and out, and a faint mist
    ///     (second still). Each part is a sub-emitter that starts exactly where the drop hit, with its own chance.
    ///   - The ground plane is added with AddPlane (patch 26 used SetPlane on an empty list, which may not register a plane).
    ///   - The big double white rings of AlleyWetness are gone: the thin ring above replaces them.
    /// </summary>
    ///
    /// Patch 28 (the owner's third brief: it rains, but it does not look like the rain lands on Raaid, the thief or the dry road):
    ///   - Splashes no longer depend on a drop hitting a plane. The new runtime script RainSplasher emits them straight into five particle systems
    ///     built here (the "free" parts), over the whole road around the camera, and on the head, shoulders, chest, arms and legs of every person.
    ///     So it splashes on dry road too, and the thief lying on his back gets rain on his face and chest.
    ///   - Droplets are round bright specks with a short tail (a new picture, T_Look_Speck) instead of short lines, like the spray in the second still.
    ///   - The crown is a glassy bowl with a bright rim and teal water, the jet a teal pin with a bright round head, and the ring has a much fainter
    ///     inner ring so it no longer looks like a target (new picture files with a B at the end of the name, so the old ones are not reused).
    ///   - The splashes of the falling drops (the sub-emitters of patch 27) stay, so drops that hit the ground plane still splash too.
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

        // Share of the drops that land with each part of a splash. Lower these first if the laptop struggles.
        private const float DropletChance = 0.20f;
        private const float RingChance = 0.12f;
        private const float CrownChance = 0.10f;
        private const float JetChance = 0.04f;
        private const float MistChance = 0.05f;

        // One number to make all rain thicker or thinner (1 = as designed). Lower it first if the laptop struggles.
        private const float Density = 1f;

        private static Material streakMaterial, rippleMaterial, crownMaterial, jetMaterial, mistMaterial, speckMaterial;
        private static Transform groundPlane; // the plane the falling drops hit (made by Build)

        private static void MakeMaterials()
        {
            // New file names on purpose: AlleyKit.Picture keeps an existing file, so the old soft streak and the old double ring would be reused.
            Texture2D streak = AlleyKit.Picture("T_Look_RainStreakCrisp.png", AlleyKit.PictureUse.Sprite, delegate { return AlleyTextureFactory.RainStreakCrisp(16, 128); });
            // Patch 28: new file names again (the B pictures), because the painters changed and an existing file is kept.
            Texture2D ring = AlleyKit.Picture("T_Look_RingThinB.png", AlleyKit.PictureUse.Sprite, delegate { return AlleyTextureFactory.RingThin(128); });
            Texture2D crown = AlleyKit.Picture("T_Look_SplashCrownB.png", AlleyKit.PictureUse.Sprite, delegate { return AlleyTextureFactory.SplashCrown(128); });
            Texture2D jet = AlleyKit.Picture("T_Look_SplashJetB.png", AlleyKit.PictureUse.Sprite, delegate { return AlleyTextureFactory.SplashJet(32, 128); });
            Texture2D speck = AlleyKit.Picture("T_Look_Speck.png", AlleyKit.PictureUse.Sprite, delegate { return AlleyTextureFactory.Speck(16, 32); });
            Texture2D mist = AlleyKit.Picture("T_Look_GlowSoft.png", AlleyKit.PictureUse.Sprite, delegate { return AlleyTextureFactory.GlowSoft(128); });
            streakMaterial = AlleyKit.Sprite("M_RainStreakCrisp", streak, Color.white);
            rippleMaterial = AlleyKit.Sprite("M_RainRingThinB", ring, Color.white);
            crownMaterial = AlleyKit.Sprite("M_RainCrownB", crown, Color.white);
            jetMaterial = AlleyKit.Sprite("M_RainJetB", jet, Color.white);
            speckMaterial = AlleyKit.Sprite("M_RainSpeck", speck, Color.white);
            mistMaterial = AlleyKit.Sprite("M_RainMist", mist, Color.white);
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
        /// Makes the drops of this system stop at the ground plane and splash there. A splash is made of separate sub-emitters of the
        /// "Collision" kind, which start exactly where a drop landed, each with its own chance: a ring, a crown, a rebound jet, a spray of
        /// droplets and a faint mist.
        /// </summary>
        private static void AddLanding(ParticleSystem rain)
        {
            ParticleSystem.CollisionModule collision = rain.collision;
            collision.enabled = true;
            collision.type = ParticleSystemCollisionType.Planes;
            collision.mode = ParticleSystemCollisionMode.Collision3D;
            while (collision.planeCount > 0) collision.RemovePlane(0);
            collision.AddPlane(groundPlane);
            collision.dampen = 1f;
            collision.bounce = 0f;
            collision.lifetimeLoss = 1f;     // 1 = the drop is gone the moment it hits
            collision.minKillSpeed = 0f;
            collision.sendCollisionMessages = false;

            ParticleSystem.SubEmittersModule subs = rain.subEmitters;
            subs.enabled = true;
            AddPart(subs, MakeSplashDroplets(rain.transform), DropletChance);
            AddPart(subs, MakeSplashRing(rain.transform), RingChance);
            AddPart(subs, MakeSplashCrown(rain.transform), CrownChance);
            AddPart(subs, MakeSplashJet(rain.transform), JetChance);
            AddPart(subs, MakeSplashMist(rain.transform), MistChance);
        }

        private static void AddPart(ParticleSystem.SubEmittersModule subs, ParticleSystem part, float chance)
        {
            if (part != null) subs.AddSubEmitter(part, ParticleSystemSubEmitterType.Collision, ParticleSystemSubEmitterProperties.InheritNothing, chance);
        }

        // A sub-emitter system that emits nothing by itself: it sends the particles of its first burst each time it is triggered.
        private static ParticleSystem NewSplashPart(string name, Transform parent, float lifetimeMin, float lifetimeMax, int maxParticles, short countMin, short countMax)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            ParticleSystem particles = go.AddComponent<ParticleSystem>();
            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            ParticleSystem.MainModule main = particles.main;
            main.loop = false;
            main.playOnAwake = false;
            main.duration = 0.5f;
            main.maxParticles = maxParticles;
            main.startLifetime = new ParticleSystem.MinMaxCurve(lifetimeMin, lifetimeMax);
            main.startSpeed = 0f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            ParticleSystem.EmissionModule emission = particles.emission;
            emission.enabled = true;
            emission.rateOverTime = 0f;
            emission.SetBursts(new ParticleSystem.Burst[] { new ParticleSystem.Burst(0f, countMin, countMax) });

            ParticleSystem.ShapeModule shape = particles.shape;
            shape.enabled = false;
            return particles;
        }

        private static void StyleSplashRenderer(ParticleSystem particles, ParticleSystemRenderMode mode, Material material)
        {
            ParticleSystemRenderer renderer = particles.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = mode;
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        private static AnimationCurve Curve(params float[] timeValuePairs)
        {
            Keyframe[] keys = new Keyframe[timeValuePairs.Length / 2];
            for (int i = 0; i < keys.Length; i++) keys[i] = new Keyframe(timeValuePairs[i * 2], timeValuePairs[i * 2 + 1]);
            AnimationCurve curve = new AnimationCurve(keys);
            for (int i = 0; i < keys.Length; i++) curve.SmoothTangents(i, 0f);
            return curve;
        }

        // Five to nine bright droplets thrown up and out, and back down at once (the spray in the second still).
        private static ParticleSystem MakeSplashDroplets(Transform parent)
        {
            ParticleSystem particles = NewSplashPart("Splash_Droplets", parent, 0.18f, 0.34f, 1200, 5, 9);

            ParticleSystem.MainModule main = particles.main;
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.9f, 2.4f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.016f, 0.036f);
            main.startColor = new Color(0.9f, 0.95f, 1f, 0.9f);
            main.gravityModifier = 2.2f;

            // A cone that opens upward.
            ParticleSystem.ShapeModule shape = particles.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 36f;
            shape.radius = 0.03f;
            shape.rotation = new Vector3(-90f, 0f, 0f);

            StyleSplashRenderer(particles, ParticleSystemRenderMode.Stretch, speckMaterial != null ? speckMaterial : streakMaterial);
            ParticleSystemRenderer renderer = particles.GetComponent<ParticleSystemRenderer>();
            renderer.lengthScale = 1.5f;
            renderer.velocityScale = 0.02f;
            renderer.cameraVelocityScale = 0f;
            return particles;
        }

        // A thin ring that opens and fades where the drop hit the water.
        private static ParticleSystem MakeSplashRing(Transform parent)
        {
            ParticleSystem particles = NewSplashPart("Splash_Ring", parent, 0.45f, 0.6f, 400, 1, 1);

            ParticleSystem.MainModule main = particles.main;
            main.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.22f);
            main.startColor = new Color(0.82f, 0.92f, 1f, 0.55f);

            ParticleSystem.SizeOverLifetimeModule grow = particles.sizeOverLifetime;
            grow.enabled = true;
            grow.size = new ParticleSystem.MinMaxCurve(1f, Curve(0f, 0.3f, 0.5f, 1f, 1f, 1.5f));

            ParticleSystem.ColorOverLifetimeModule fade = particles.colorOverLifetime;
            fade.enabled = true;
            fade.color = new ParticleSystem.MinMaxGradient(FadeInOut(0.08f, 0.35f));

            StyleSplashRenderer(particles, ParticleSystemRenderMode.HorizontalBillboard, rippleMaterial);
            return particles;
        }

        // The crown: a thin bowl of water with a jagged rim that shoots up and opens, standing on the ground. It always faces the camera
        // but stays upright (vertical billboard). The picture uses only its top half, so the base sits on the point of impact.
        private static ParticleSystem MakeSplashCrown(Transform parent)
        {
            ParticleSystem particles = NewSplashPart("Splash_Crown", parent, 0.26f, 0.34f, 300, 1, 1);

            ParticleSystem.MainModule main = particles.main;
            main.startSize3D = true;
            main.startSizeX = new ParticleSystem.MinMaxCurve(0.16f, 0.28f);
            main.startSizeY = new ParticleSystem.MinMaxCurve(0.16f, 0.28f);
            main.startSizeZ = 1f;
            main.startColor = new Color(0.84f, 0.93f, 1f, 0.85f);

            ParticleSystem.SizeOverLifetimeModule grow = particles.sizeOverLifetime;
            grow.enabled = true;
            grow.separateAxes = true;
            grow.x = new ParticleSystem.MinMaxCurve(1f, Curve(0f, 0.55f, 1f, 1f));
            grow.y = new ParticleSystem.MinMaxCurve(1f, Curve(0f, 0.3f, 0.35f, 0.9f, 1f, 1f));   // it shoots up, then eases

            ParticleSystem.ColorOverLifetimeModule fade = particles.colorOverLifetime;
            fade.enabled = true;
            fade.color = new ParticleSystem.MinMaxGradient(FadeInOut(0.05f, 0.4f));

            StyleSplashRenderer(particles, ParticleSystemRenderMode.VerticalBillboard, crownMaterial);
            particles.GetComponent<ParticleSystemRenderer>().flip = new Vector3(0.5f, 0f, 0f);   // half of them mirrored
            return particles;
        }

        // The rebound jet: a thin column of water with a round head that rises from the surface (the pin shapes in the third still).
        private static ParticleSystem MakeSplashJet(Transform parent)
        {
            ParticleSystem particles = NewSplashPart("Splash_Jet", parent, 0.34f, 0.46f, 200, 1, 1);

            ParticleSystem.MainModule main = particles.main;
            main.startSize3D = true;
            main.startSizeX = new ParticleSystem.MinMaxCurve(0.05f, 0.08f);
            main.startSizeY = new ParticleSystem.MinMaxCurve(0.2f, 0.32f);   // the picture is tall: this is twice the height of the jet
            main.startSizeZ = 1f;
            main.startColor = new Color(0.84f, 0.93f, 1f, 0.8f);

            ParticleSystem.SizeOverLifetimeModule grow = particles.sizeOverLifetime;
            grow.enabled = true;
            grow.separateAxes = true;
            grow.x = new ParticleSystem.MinMaxCurve(1f, Curve(0f, 0.8f, 1f, 1f));
            grow.y = new ParticleSystem.MinMaxCurve(1f, Curve(0f, 0.15f, 0.4f, 1f, 1f, 1f));      // it rises, hangs, then fades

            ParticleSystem.ColorOverLifetimeModule fade = particles.colorOverLifetime;
            fade.enabled = true;
            fade.color = new ParticleSystem.MinMaxGradient(FadeInOut(0.05f, 0.55f));

            StyleSplashRenderer(particles, ParticleSystemRenderMode.VerticalBillboard, jetMaterial);
            return particles;
        }

        // A faint puff of spray above the point of impact (the haze in the second still).
        private static ParticleSystem MakeSplashMist(Transform parent)
        {
            ParticleSystem particles = NewSplashPart("Splash_Mist", parent, 0.4f, 0.55f, 200, 1, 1);

            ParticleSystem.MainModule main = particles.main;
            main.startSize = new ParticleSystem.MinMaxCurve(0.18f, 0.3f);
            main.startColor = new Color(0.8f, 0.88f, 1f, 0.16f);

            ParticleSystem.ShapeModule shape = particles.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.01f;
            shape.position = new Vector3(0f, 0.05f, 0f);

            ParticleSystem.SizeOverLifetimeModule grow = particles.sizeOverLifetime;
            grow.enabled = true;
            grow.size = new ParticleSystem.MinMaxCurve(1f, Curve(0f, 0.6f, 1f, 1.6f));

            ParticleSystem.ColorOverLifetimeModule fade = particles.colorOverLifetime;
            fade.enabled = true;
            fade.color = new ParticleSystem.MinMaxGradient(FadeInOut(0.15f, 0.4f));

            StyleSplashRenderer(particles, ParticleSystemRenderMode.Billboard, mistMaterial);
            return particles;
        }

        // ------------------------------------------------------------------ splashes emitted by script (patch 28)

        // A system that never emits by itself. RainSplasher puts particles into it with Emit, wherever rain lands.
        // It works in world space, so RainSplasher moves it to the world origin when the game starts.
        private static ParticleSystem NewFreePart(string name, Transform parent, int maxParticles)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            ParticleSystem particles = go.AddComponent<ParticleSystem>();
            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            ParticleSystem.MainModule main = particles.main;
            main.loop = true;
            main.playOnAwake = true;
            main.prewarm = false;
            main.duration = 1f;
            main.maxParticles = maxParticles;
            main.startLifetime = 0.4f;
            main.startSpeed = 0f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            ParticleSystem.EmissionModule emission = particles.emission;
            emission.enabled = true;
            emission.rateOverTime = 0f;

            ParticleSystem.ShapeModule shape = particles.shape;
            shape.enabled = false;
            return particles;
        }

        private static ParticleSystem FreeSpecks(Transform parent)
        {
            ParticleSystem particles = NewFreePart("Free_Specks", parent, 3500);
            ParticleSystem.MainModule main = particles.main;
            main.gravityModifier = ApexSingularity.Core.RainSplasher.SpeckGravity;
            StyleSplashRenderer(particles, ParticleSystemRenderMode.Stretch, speckMaterial);
            ParticleSystemRenderer renderer = particles.GetComponent<ParticleSystemRenderer>();
            renderer.lengthScale = 1f;
            renderer.velocityScale = 0.02f;   // a short tail: the round head of the speck stays round
            renderer.cameraVelocityScale = 0f;
            return particles;
        }

        private static ParticleSystem FreeRings(Transform parent)
        {
            ParticleSystem particles = NewFreePart("Free_Rings", parent, 700);
            ParticleSystem.SizeOverLifetimeModule grow = particles.sizeOverLifetime;
            grow.enabled = true;
            grow.size = new ParticleSystem.MinMaxCurve(1f, Curve(0f, 0.3f, 0.5f, 1f, 1f, 1.5f));
            ParticleSystem.ColorOverLifetimeModule fade = particles.colorOverLifetime;
            fade.enabled = true;
            fade.color = new ParticleSystem.MinMaxGradient(FadeInOut(0.08f, 0.35f));
            StyleSplashRenderer(particles, ParticleSystemRenderMode.HorizontalBillboard, rippleMaterial);
            return particles;
        }

        private static ParticleSystem FreeCrowns(Transform parent)
        {
            ParticleSystem particles = NewFreePart("Free_Crowns", parent, 900);
            ParticleSystem.MainModule main = particles.main;
            main.startSize3D = true;
            ParticleSystem.SizeOverLifetimeModule grow = particles.sizeOverLifetime;
            grow.enabled = true;
            grow.separateAxes = true;
            grow.x = new ParticleSystem.MinMaxCurve(1f, Curve(0f, 0.55f, 1f, 1f));
            grow.y = new ParticleSystem.MinMaxCurve(1f, Curve(0f, 0.3f, 0.35f, 0.9f, 1f, 1f));
            ParticleSystem.ColorOverLifetimeModule fade = particles.colorOverLifetime;
            fade.enabled = true;
            fade.color = new ParticleSystem.MinMaxGradient(FadeInOut(0.05f, 0.4f));
            StyleSplashRenderer(particles, ParticleSystemRenderMode.VerticalBillboard, crownMaterial);
            particles.GetComponent<ParticleSystemRenderer>().flip = new Vector3(0.5f, 0f, 0f);
            return particles;
        }

        private static ParticleSystem FreeJets(Transform parent)
        {
            ParticleSystem particles = NewFreePart("Free_Jets", parent, 500);
            ParticleSystem.MainModule main = particles.main;
            main.startSize3D = true;
            ParticleSystem.SizeOverLifetimeModule grow = particles.sizeOverLifetime;
            grow.enabled = true;
            grow.separateAxes = true;
            grow.x = new ParticleSystem.MinMaxCurve(1f, Curve(0f, 0.8f, 1f, 1f));
            grow.y = new ParticleSystem.MinMaxCurve(1f, Curve(0f, 0.15f, 0.4f, 1f, 1f, 1f));
            ParticleSystem.ColorOverLifetimeModule fade = particles.colorOverLifetime;
            fade.enabled = true;
            fade.color = new ParticleSystem.MinMaxGradient(FadeInOut(0.05f, 0.55f));
            StyleSplashRenderer(particles, ParticleSystemRenderMode.VerticalBillboard, jetMaterial);
            return particles;
        }

        private static ParticleSystem FreeMist(Transform parent)
        {
            ParticleSystem particles = NewFreePart("Free_Mist", parent, 500);
            ParticleSystem.SizeOverLifetimeModule grow = particles.sizeOverLifetime;
            grow.enabled = true;
            grow.size = new ParticleSystem.MinMaxCurve(1f, Curve(0f, 0.6f, 1f, 1.6f));
            ParticleSystem.ColorOverLifetimeModule fade = particles.colorOverLifetime;
            fade.enabled = true;
            fade.color = new ParticleSystem.MinMaxGradient(FadeInOut(0.15f, 0.4f));
            StyleSplashRenderer(particles, ParticleSystemRenderMode.Billboard, mistMaterial);
            return particles;
        }

        // The script that lands rain on the road and on the people, and the five systems it fills.
        private static void BuildSplasher(Transform root, Transform cameraTransform)
        {
            GameObject go = new GameObject("RainSplasher");
            go.transform.SetParent(root, false);
            ApexSingularity.Core.RainSplasher splasher = go.AddComponent<ApexSingularity.Core.RainSplasher>();
            splasher.viewer = cameraTransform;
            splasher.specks = FreeSpecks(go.transform);
            splasher.crowns = FreeCrowns(go.transform);
            splasher.rings = FreeRings(go.transform);
            splasher.jets = FreeJets(go.transform);
            splasher.mist = FreeMist(go.transform);
            splasher.alleyHalfWidth = AlleyDressing.HalfWidth - 0.05f;
            splasher.alleyHalfLength = AlleyDressing.HalfLength - 0.1f;
            splasher.roadHalfWidth = AlleyDressing.RoadHalfWidth;
            splasher.kerbHeight = AlleyDressing.CurbHeight;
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
            Streaks("RainAlley", root, new Vector3(-0.8f, top, 0f), new Vector3(7.5f, 0.1f, 27f), 3200f, 3700, fall, 0.022f, 0.026f, new Color(0.72f, 0.84f, 1f, 0.34f), true);

            // The curtain over the city behind the dead end, thinner and fainter, so the towers do not stand in dry air. It has no
            // ground to land on, so it just fades out.
            Streaks("RainBeyond", root, new Vector3(0f, 20f, 36f), new Vector3(46f, 0.1f, 42f), 1500f, 1900, 20f / (FallSpeed * (1f - SpeedSpread)) + 0.05f, 0.06f, 0.045f, new Color(0.72f, 0.84f, 1f, 0.16f), false);

            // The thick rain close to the camera. The rig moves with the camera; the drops stay where they were spawned.
            // Thin and short: close to the lens a long, wide streak looked like a glowing pole.
            GameObject rig = new GameObject("RainNear");
            rig.transform.SetParent(root, false);
            Streaks("Streaks", rig.transform, new Vector3(0f, 5f, 4.5f), new Vector3(6f, 0.1f, 6f), 800f, 600, 5f / (FallSpeed * (1f - SpeedSpread)) + 0.1f, 0.016f, 0.034f, new Color(0.82f, 0.9f, 1f, 0.6f), true);
            ApexSingularity.Core.RainFollow follow = rig.AddComponent<ApexSingularity.Core.RainFollow>();
            follow.target = cameraTransform;
            if (cameraTransform != null)
            {
                rig.transform.position = cameraTransform.position;
                rig.transform.rotation = Quaternion.Euler(0f, cameraTransform.eulerAngles.y, 0f);
            }

            // Splashes on the road everywhere, and on the people (patch 28).
            BuildSplasher(root, cameraTransform);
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
            tint.a = 0.75f;
            Streaks(name, parent, top, new Vector3(2.4f, 0.1f, 2.4f), 130f, 150, 0.2f, 0.03f, 0.03f, tint, false);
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
            main.startSize = new ParticleSystem.MinMaxCurve(0.2f, 0.42f);
            main.startColor = new Color(0.82f, 0.92f, 1f, 0.42f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            ParticleSystem.EmissionModule emission = particles.emission;
            emission.rateOverTime = Mathf.Clamp(radiusX * radiusZ * 7f, 4f, 12f) * Density;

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
