using System;
using UnityEngine;

namespace ApexSingularity.EditorTools
{
    /// <summary>
    /// The look pass (patch 24): turns the grey blockout into a wet, lived-in night alley, built from the owner's reference photos.
    ///   - Colour: teal-navy shadows and fog, amber street lamps as the main light, one red lamp and a pink neon as accents,
    ///     cold-white bare bulbs on wires, cyan lights in the far towers. Every light is a visible lamp (a fixture, a bulb that
    ///     glows and a soft halo), never a floating light.
    ///   - Shape: raised wet kerbs, windows (a few lit), doors and roll-up shutters, drainpipes, ducts, zig-zag fire escapes,
    ///     scaffolding, bins and trash bags, orange posts, crates and barrels, wires with bare bulbs across the alley.
    ///   - The wet look: organic puddles, cracked slabs, damp walls, stains, mirror streaks of the lamps, and a reflection probe
    ///     that really sees the props (AlleyKit.MarkStatic).
    ///   - The ends: the far end is a low wall with the lit city behind it, so the alley opens up to a glowing, hazy distance.
    /// It all lives under one object called "Dressing", so it can be switched off in one click to compare.
    /// Nothing here has a collider, and nothing solid stands in the middle lane (|x| below 1.5) where the characters act.
    /// Called by AlleyPrototypeBuilder. Every number can be changed; the cheat sheet is in docs/VISUAL_POLISH.md.
    /// </summary>
    internal static class AlleyDressing
    {
        // ---------- size of the alley (must match AlleyPrototypeBuilder) ----------
        public const float HalfWidth = 3f;
        public const float HalfLength = 12f;
        public const float WallHeight = 12f;
        public const float LowWallHeight = 4.6f;          // the walls at both ends are low, so the lit city shows over them
        public const float CurbWidth = 0.55f;             // the raised strip along each wall
        public const float CurbHeight = 0.1f;
        public const float RoadHalfWidth = HalfWidth - CurbWidth; // 2.45 m: the characters stay inside this

        // One number to make every lamp brighter or darker (1 = as designed).
        private const float LightScale = 1f;

        // Windows: the sill of row k is the top of fire-escape platform k.
        private const float FirstSillY = 3.8f;
        private const float FloorHeight = 2.8f;

        private static System.Random rng;
        private static Transform arch, furniture, lampGroup, wires, backdrop, decals;

        // ------------------------------------------------------------------ materials

        private static class Mat
        {
            public static Material Concrete, Brick, Crate, Curb, CurbEdge, Gutter;
            public static Material DarkMetal, RustMetal, Duct, Pipe, YellowPipe, LampMetal, DoorSteel, Shutter, Cable;
            public static Material BinBlack, BinGrey, BinGreen, Bag, Rubber, Plank, Tarp, PalletWood;
            public static Material Orange, White, Yellow, Cone, ScaffRed, ScaffPole;
            public static Material Frame, Boarded, GlassDark0, GlassDark1, GlassDark2, GlassLit0, GlassLit1, GlassCool;
            public static Material BulbWarm, BulbCool, BulbRed, BulbWhite, NeonPink, NeonCyan, Beacon;
            public static Material Puddle, Damp, Stain, Grime0, Grime1, Grime2, Grime3;
            public static Material SignBar, SignBoard;
        }

        private static Material Existing(string name, Color fallbackColor, float smoothness)
        {
            // The builder has already made these (and AlleyTextures puts pictures on them), so keep them as they are.
            Material material = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>(AlleyKit.MaterialFolder + "/" + name + ".mat");
            return material != null ? material : AlleyKit.Lit(name, fallbackColor, smoothness);
        }

        private static Texture2D Window(string file, int seed, int state)
        {
            return AlleyKit.Picture(file, AlleyKit.PictureUse.Surface, delegate { return AlleyTextureFactory.Window(128, 192, seed, state); });
        }

        private static void MakeMaterials()
        {
            Mat.Concrete = Existing("M_DarkConcrete", new Color(0.09f, 0.09f, 0.1f), 0.2f);
            Mat.Brick = Existing("M_AlleyBrick", new Color(0.16f, 0.12f, 0.11f), 0.25f);
            Mat.Crate = Existing("M_WoodCrate", new Color(0.3f, 0.2f, 0.1f), 0.15f);
            Mat.Curb = AlleyKit.Lit("M_Curb", new Color(0.2f, 0.21f, 0.23f), 0.6f);
            Mat.CurbEdge = AlleyKit.Lit("M_CurbEdge", new Color(0.34f, 0.35f, 0.38f), 0.9f);
            Mat.Gutter = AlleyKit.Lit("M_Gutter", new Color(0.012f, 0.014f, 0.018f), 0.95f);

            Mat.DarkMetal = AlleyKit.Lit("M_DarkMetal", new Color(0.05f, 0.055f, 0.06f), 0.55f, 0.85f);
            Mat.RustMetal = AlleyKit.Lit("M_RustMetal", new Color(0.2f, 0.09f, 0.05f), 0.3f, 0.6f);
            Mat.Duct = AlleyKit.Lit("M_Duct", new Color(0.36f, 0.39f, 0.42f), 0.5f, 0.85f);
            Mat.Pipe = AlleyKit.Lit("M_DarkPipe", new Color(0.12f, 0.13f, 0.15f), 0.5f, 0.8f);
            Mat.YellowPipe = AlleyKit.Lit("M_YellowPipe", new Color(0.7f, 0.5f, 0.04f), 0.45f, 0.4f);
            Mat.LampMetal = AlleyKit.Lit("M_LampMetal", new Color(0.03f, 0.03f, 0.035f), 0.5f, 0.9f);
            Mat.DoorSteel = AlleyKit.Lit("M_DoorSteel", new Color(0.07f, 0.08f, 0.09f), 0.45f, 0.75f);
            Mat.Shutter = AlleyKit.Lit("M_RollShutter", new Color(0.16f, 0.17f, 0.19f), 0.5f, 0.8f);
            Mat.Cable = AlleyKit.Lit("M_Cable", new Color(0.015f, 0.015f, 0.018f), 0.35f);

            Mat.BinBlack = AlleyKit.Lit("M_BinBlack", new Color(0.03f, 0.032f, 0.036f), 0.6f);
            Mat.BinGrey = AlleyKit.Lit("M_BinGrey", new Color(0.17f, 0.18f, 0.19f), 0.55f);
            Mat.BinGreen = AlleyKit.Lit("M_BinGreen", new Color(0.04f, 0.16f, 0.11f), 0.5f);
            Mat.Bag = AlleyKit.Lit("M_TrashBag", new Color(0.012f, 0.012f, 0.016f), 0.85f);
            Mat.Rubber = AlleyKit.Lit("M_Rubber", new Color(0.018f, 0.018f, 0.02f), 0.2f);
            Mat.Plank = AlleyKit.Lit("M_Plank", new Color(0.3f, 0.23f, 0.15f), 0.3f);
            Mat.Tarp = AlleyKit.Lit("M_Tarp", new Color(0.42f, 0.45f, 0.45f), 0.6f);
            Mat.PalletWood = AlleyKit.Lit("M_PalletWood", new Color(0.22f, 0.16f, 0.1f), 0.25f);

            // The orange of the traffic posts glows a little, as if a lamp were catching their reflective paint.
            Mat.Orange = AlleyKit.Lit("M_SafetyOrange", new Color(0.9f, 0.25f, 0.03f), 0.5f, 0f, new Color(0.32f, 0.07f, 0.005f));
            Mat.White = AlleyKit.Lit("M_ReflectiveWhite", new Color(0.8f, 0.82f, 0.85f), 0.65f, 0f, new Color(0.25f, 0.26f, 0.28f));
            Mat.Yellow = AlleyKit.Lit("M_BollardYellow", new Color(0.85f, 0.62f, 0.03f), 0.5f, 0f, new Color(0.2f, 0.13f, 0f));
            Mat.Cone = AlleyKit.Lit("M_TrafficCone", new Color(0.9f, 0.3f, 0.04f), 0.45f, 0f, new Color(0.25f, 0.06f, 0f));
            Mat.ScaffRed = AlleyKit.Lit("M_ScaffoldRed", new Color(0.62f, 0.07f, 0.05f), 0.5f, 0.4f, new Color(0.12f, 0.01f, 0.005f));
            Mat.ScaffPole = AlleyKit.Lit("M_ScaffoldPole", new Color(0.4f, 0.4f, 0.42f), 0.5f, 0.85f);

            // Windows: a painted picture each (frame, muntins, a glint on the glass). Lit ones glow softly, below the bloom threshold.
            Mat.Frame = AlleyKit.Lit("M_WindowFrame", new Color(0.07f, 0.07f, 0.08f), 0.35f, 0.3f);
            Mat.Boarded = AlleyKit.LitMapped("M_WindowBoarded", Color.white, 0.2f, 0f, Window("T_Look_WindowBoard.png", 5, 2), null, null, Vector2.one);
            Mat.GlassDark0 = AlleyKit.LitMapped("M_WindowDark0", Color.white, 0.9f, 0f, Window("T_Look_WindowDark0.png", 3, 0), null, null, Vector2.one);
            Mat.GlassDark1 = AlleyKit.LitMapped("M_WindowDark1", Color.white, 0.9f, 0f, Window("T_Look_WindowDark1.png", 13, 0), null, null, Vector2.one);
            Mat.GlassDark2 = AlleyKit.LitMapped("M_WindowDark2", Color.white, 0.9f, 0f, Window("T_Look_WindowDark2.png", 23, 0), null, null, Vector2.one);
            Texture2D lit0 = Window("T_Look_WindowLit0.png", 4, 1);
            Texture2D lit1 = Window("T_Look_WindowLit1.png", 14, 1);
            Mat.GlassLit0 = AlleyKit.LitMapped("M_WindowLit0", new Color(0.05f, 0.04f, 0.03f), 0.5f, 0f, lit0, lit0, new Color(1.25f, 1.25f, 1.25f), Vector2.one);
            Mat.GlassLit1 = AlleyKit.LitMapped("M_WindowLit1", new Color(0.05f, 0.04f, 0.03f), 0.5f, 0f, lit1, lit1, new Color(1.0f, 0.95f, 0.9f), Vector2.one);
            Mat.GlassCool = AlleyKit.Lit("M_WindowCool", new Color(0.02f, 0.02f, 0.02f), 0.9f, 0f, new Color(0.35f, 0.85f, 1.5f));

            // Bulbs and neon are the hot spots: far above the bloom threshold, so they glow and bleed into the haze.
            Mat.BulbWarm = AlleyKit.Lit("M_BulbWarm", new Color(1f, 0.8f, 0.5f), 0.1f, 0f, new Color(4.5f, 2.7f, 1.0f));
            Mat.BulbCool = AlleyKit.Lit("M_BulbCool", new Color(0.7f, 0.9f, 1f), 0.1f, 0f, new Color(2.0f, 3.2f, 4.5f));
            Mat.BulbRed = AlleyKit.Lit("M_BulbRed", new Color(1f, 0.3f, 0.35f), 0.1f, 0f, new Color(4.5f, 0.35f, 0.7f));
            Mat.BulbWhite = AlleyKit.Lit("M_BulbWhite", new Color(1f, 0.95f, 0.85f), 0.1f, 0f, new Color(3.8f, 3.3f, 2.4f));
            Mat.NeonPink = AlleyKit.Lit("M_NeonSign", new Color(0.9f, 0.2f, 0.6f), 0.1f, 0f, new Color(3f, 0.4f, 1.6f));
            Mat.NeonCyan = AlleyKit.Lit("M_NeonCyan", new Color(0.1f, 0.8f, 0.9f), 0.1f, 0f, new Color(0f, 2.8f, 3.4f));
            Mat.Beacon = AlleyKit.Lit("M_Beacon", new Color(1f, 0.1f, 0.1f), 0.1f, 0f, new Color(8f, 0.3f, 0.3f));
            Mat.SignBoard = AlleyKit.Lit("M_SignBoard", new Color(0.025f, 0.025f, 0.03f), 0.4f, 0.6f);

            // Puddles are nearly black and almost a mirror, so they show the lamps, the neon and the walls.
            Mat.Puddle = AlleyKit.Lit("M_PuddleWater", new Color(0.008f, 0.011f, 0.017f), 0.98f);

            // Marks on walls and ground: dark, see-through, unlit (they only darken what is under them).
            Texture2D damp = AlleyKit.Picture("T_Look_Damp.png", AlleyKit.PictureUse.Decal, delegate { return AlleyTextureFactory.WallStreaks(256, 256, 21, 0.004f, 0.006f, 0.012f, 1.0f); });
            Texture2D stain = AlleyKit.Picture("T_Look_Stain.png", AlleyKit.PictureUse.Decal, delegate { return AlleyTextureFactory.WallStreaks(256, 512, 5, 0.01f, 0.012f, 0.02f, 0.0f); });
            Mat.Damp = AlleyKit.Sprite("M_WallDamp", damp, new Color(1f, 1f, 1f, 0.8f), new Vector2(6f, 1f));
            Mat.Stain = AlleyKit.Sprite("M_WallStain", stain, new Color(1f, 1f, 1f, 0.75f));
            Mat.Grime0 = GrimeMaterial(0, 101);
            Mat.Grime1 = GrimeMaterial(1, 114);
            Mat.Grime2 = GrimeMaterial(2, 127);
            Mat.Grime3 = GrimeMaterial(3, 140);
        }

        private static Material GrimeMaterial(int index, int seed)
        {
            Texture2D picture = AlleyKit.Picture("T_Look_Grime" + index + ".png", AlleyKit.PictureUse.Decal, delegate { return AlleyTextureFactory.GroundGrime(512, seed); });
            return AlleyKit.Sprite("M_GroundGrime" + index, picture, new Color(1f, 1f, 1f, 0.9f));
        }

        // ------------------------------------------------------------------ entry point

        public static void Build(Transform environment, Transform props, Transform lights)
        {
            rng = new System.Random(11); // fixed seed: the alley looks the same every rebuild
            AlleyKit.ResetCaches();
            MakeMaterials();

            Transform root = AlleyKit.Group("Dressing", props);
            arch = AlleyKit.Group("Architecture", root);
            furniture = AlleyKit.Group("Furniture", root);
            lampGroup = AlleyKit.Group("Lamps", root);
            wires = AlleyKit.Group("Wires", root);
            backdrop = AlleyKit.Group("Backdrop", root);
            decals = AlleyKit.Group("Decals", root);

            BuildGround();
            BuildDampAndStains();
            BuildWindows();
            BuildCornices();
            BuildDoorsAndShutters(lights);
            BuildPipesAndDucts();
            BuildAirConditioners();
            BuildFireEscapes();
            BuildScaffolding();
            BuildBins();
            BuildStreetFurniture();
            BuildCratesAndBarrels();
            BuildLamps(lights);
            BuildSigns(lights);
            BuildWires(lights);
            BuildDeadEnd(lights);
            BuildEntranceEnd();
            BuildBackdrop();

            // After everything exists: batching and the reflection probe need to know these are static.
            AlleyKit.MarkStatic(environment);
            AlleyKit.MarkStatic(props);
        }

        // ------------------------------------------------------------------ small helpers

        // A point at distance "d" from the wall of the given side (-1 left, +1 right), measured into the alley.
        private static float In(int side, float d)
        {
            return side * (HalfWidth - d);
        }

        private static string Tag(int side)
        {
            return side < 0 ? "L" : "R";
        }

        private static Vector3 V(float x, float y, float z)
        {
            return new Vector3(x, y, z);
        }

        private static float Rand(float min, float max)
        {
            return min + (float)rng.NextDouble() * (max - min);
        }

        // ------------------------------------------------------------------ ground: kerbs, gutters, cracks, puddles

        private static void BuildGround()
        {
            for (int s = -1; s <= 1; s += 2)
            {
                string tag = Tag(s);
                float curbCenter = s * (HalfWidth - CurbWidth * 0.5f);
                AlleyKit.Box("Curb_" + tag, V(curbCenter, CurbHeight * 0.5f, 0f), V(CurbWidth, CurbHeight, HalfLength * 2f), Mat.Curb, arch);
                // A pale, wet lip along the kerb edge: it catches the lamp light, like the rim lights in the photos.
                AlleyKit.Box("CurbLip_" + tag, V(s * (RoadHalfWidth + 0.03f), CurbHeight + 0.003f, 0f), V(0.06f, 0.008f, HalfLength * 2f), Mat.CurbEdge, arch);
                // The dark gutter channel on the road side of the kerb.
                AlleyKit.Box("Gutter_" + tag, V(s * (RoadHalfWidth - 0.08f), 0.003f, 0f), V(0.16f, 0.006f, HalfLength * 2f), Mat.Gutter, arch);
            }

            // Cracked slabs and oil stains: four pictures in a row cover the whole floor, each painted differently.
            Material[] grime = { Mat.Grime0, Mat.Grime1, Mat.Grime2, Mat.Grime3 };
            float tile = HalfLength * 2f / 4f; // 6 m
            for (int i = 0; i < 4; i++)
            {
                float z = -HalfLength + tile * (i + 0.5f);
                AlleyKit.GroundDecal("GroundGrime_" + i, 0f, 0.004f + i * 0.0002f, z, new Vector2(RoadHalfWidth * 2f, tile), i % 2 == 0 ? 0f : 180f, grime[i], decals);
            }

            // Storm drains in the gutter, and a manhole in the road.
            DrainGrate("Drain_A", V(-(RoadHalfWidth - 0.12f), 0.008f, -2.2f));
            DrainGrate("Drain_B", V(RoadHalfWidth - 0.12f, 0.008f, 6.4f));
            AlleyKit.Cylinder("Manhole", V(0.9f, 0.006f, -5.6f), 0.42f, 0.014f, Mat.DarkMetal, arch);
            AlleyKit.Cylinder("Manhole_Rim", V(0.9f, 0.004f, -5.6f), 0.47f, 0.01f, Mat.CurbEdge, arch);
            for (int i = -2; i <= 2; i++)
            {
                AlleyKit.Box("Manhole_Rib_" + i, V(0.9f, 0.016f, -5.6f + i * 0.14f), V(0.62f, 0.006f, 0.035f), Mat.Pipe, arch);
            }

            // Puddles: x, z, radius x, radius z, turn. Big ones in the middle where the action is, small ones by the kerbs.
            float[,] puddles =
            {
                { -0.5f, -10.3f, 1.0f, 0.6f, 15f },
                { 0.9f, -8.0f, 0.8f, 1.5f, 5f },
                { -1.0f, -5.0f, 1.2f, 0.8f, -20f },
                { 0.3f, -2.4f, 1.6f, 1.0f, 10f },
                { -1.2f, 0.7f, 0.8f, 1.3f, 30f },
                { 1.1f, 2.9f, 1.4f, 0.9f, -10f },
                { -0.4f, 5.4f, 1.1f, 1.9f, 8f },
                { 1.0f, 8.0f, 0.9f, 0.7f, 40f },
                { -1.2f, 10.0f, 1.4f, 0.8f, -5f },
                { 0.2f, 11.0f, 0.7f, 0.5f, 0f },
                { 1.75f, -0.4f, 0.35f, 0.7f, 0f },
                { -1.8f, 4.1f, 0.3f, 0.55f, 20f },
                { 1.7f, -9.6f, 0.3f, 0.5f, 10f },
                { -0.1f, 7.2f, 0.4f, 0.3f, 60f }
            };
            for (int i = 0; i < puddles.GetLength(0); i++)
            {
                AlleyKit.Puddle("Puddle_" + i, new Vector2(puddles[i, 0], puddles[i, 1]), puddles[i, 2], puddles[i, 3], i * 3.7f + 1f, puddles[i, 4], Mat.Puddle, arch);
                // Raindrops ring the bigger puddles.
                if (puddles[i, 2] * puddles[i, 3] > 0.8f)
                {
                    AlleyRain.AddRipples("Ripples_" + i, V(puddles[i, 0], 0.014f, puddles[i, 1]), puddles[i, 2] * 0.8f, puddles[i, 3] * 0.8f, decals);
                }
            }
        }

        private static void DrainGrate(string name, Vector3 position)
        {
            AlleyKit.Box(name, position, V(0.34f, 0.012f, 0.7f), Mat.DarkMetal, arch);
            for (int i = -2; i <= 2; i++)
            {
                AlleyKit.Box(name + "_Bar_" + i, position + V(0f, 0.008f, i * 0.13f), V(0.3f, 0.008f, 0.03f), Mat.Pipe, arch);
            }
        }

        // ------------------------------------------------------------------ damp walls and stains

        private static void BuildDampAndStains()
        {
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 facing = V(-s, 0f, 0f);
                // Rain water soaked into the foot of the wall, darker at the bottom.
                AlleyKit.Decal("Damp_" + Tag(s), V(s * (HalfWidth - 0.012f), CurbHeight + 1.0f, 0f), new Vector2(HalfLength * 2f, 2.0f), facing, 0f, Mat.Damp, decals);

                // Streaks under the window sills, on some windows.
                float[] zs = WindowZs();
                for (int row = 0; row < 3; row++)
                {
                    for (int i = 0; i < zs.Length; i++)
                    {
                        if (rng.NextDouble() > 0.45) continue;
                        float sillY = FirstSillY + row * FloorHeight;
                        AlleyKit.Decal("Stain_" + Tag(s) + "_" + row + "_" + i, V(s * (HalfWidth - 0.014f), sillY - 0.75f, zs[i] + Rand(-0.12f, 0.12f)),
                            new Vector2(Rand(0.5f, 0.9f), Rand(1.2f, 1.9f)), facing, 0f, Mat.Stain, decals);
                    }
                }
            }
        }

        // ------------------------------------------------------------------ windows

        private static float[] WindowZs()
        {
            return new float[] { -10.5f, -7.5f, -4.5f, -1.5f, 1.5f, 4.5f, 7.5f, 10.5f };
        }

        private static void BuildWindows()
        {
            float[] zs = WindowZs();
            Material[] dark = { Mat.GlassDark0, Mat.GlassDark1, Mat.GlassDark2 };
            for (int s = -1; s <= 1; s += 2)
            {
                for (int row = 0; row < 3; row++)
                {
                    float centerY = FirstSillY + row * FloorHeight + 0.75f;
                    for (int i = 0; i < zs.Length; i++)
                    {
                        float z = zs[i];
                        // Places taken by something else.
                        if (s > 0 && Mathf.Abs(z - 1.5f) < 0.1f) continue;                  // the duct riser
                        if (s > 0 && row == 2 && (Mathf.Abs(z - 4.5f) < 0.1f || Mathf.Abs(z - 7.5f) < 0.1f)) continue; // the long duct
                        if (s < 0 && row == 0 && Mathf.Abs(z + 7.5f) < 0.1f) continue;       // behind the scaffolding sheet

                        double roll = rng.NextDouble();
                        Material glass = dark[rng.Next(dark.Length)];
                        if (roll < 0.1) glass = Mat.GlassLit0;
                        else if (roll < 0.17) glass = Mat.GlassLit1;
                        else if (roll < 0.22) glass = Mat.GlassCool;
                        else if (roll < 0.33) glass = Mat.Boarded;
                        MakeWindow(s, z, centerY, 0.95f, 1.5f, glass, "Window_" + Tag(s) + "_" + row + "_" + i);
                    }
                }
            }
        }

        private static void MakeWindow(int side, float z, float y, float width, float height, Material glass, string name)
        {
            AlleyKit.Box(name + "_Frame", V(In(side, 0.04f), y, z), V(0.08f, height + 0.22f, width + 0.22f), Mat.Frame, arch);
            AlleyKit.Box(name + "_Glass", V(In(side, 0.09f), y, z), V(0.06f, height, width), glass, arch);
            AlleyKit.Box(name + "_Sill", V(In(side, 0.13f), y - height * 0.5f - 0.1f, z), V(0.26f, 0.08f, width + 0.4f), Mat.Concrete, arch);
            AlleyKit.Box(name + "_Lintel", V(In(side, 0.07f), y + height * 0.5f + 0.15f, z), V(0.14f, 0.1f, width + 0.36f), Mat.Concrete, arch);
        }

        // A stone ledge along the top of both walls, and a low parapet above it: the roofline of the buildings.
        private static void BuildCornices()
        {
            for (int s = -1; s <= 1; s += 2)
            {
                AlleyKit.Box("Cornice_" + Tag(s), V(In(s, 0.2f), WallHeight - 0.15f, 0f), V(0.4f, 0.3f, HalfLength * 2f + 0.2f), Mat.Concrete, arch);
                AlleyKit.Box("Cornice_Under_" + Tag(s), V(In(s, 0.12f), WallHeight - 0.4f, 0f), V(0.24f, 0.2f, HalfLength * 2f), Mat.Concrete, arch);
                AlleyKit.Box("Parapet_" + Tag(s), V(In(s, 0.3f), WallHeight + 0.3f, 0f), V(0.3f, 0.6f, HalfLength * 2f + 0.2f), Mat.Brick, arch);
            }
        }

        // ------------------------------------------------------------------ doors and roll-up shutters

        private static void BuildDoorsAndShutters(Transform lights)
        {
            // The thief's doorway (left, z 7) has a red lamp over it. It is the only red light in the alley.
            Door(-1, 7.0f, 1.1f, 2.2f, "Door_Left_B");
            GameObject red = CagedBulb("DoorBulb_Red", -1, 7.0f, 2.95f, Mat.BulbRed, true);
            Light redLight = AlleyKit.PointLight("Light_RedDoor", V(In(-1, 0.45f), 2.85f, 7.0f), new Color(1f, 0.16f, 0.3f), 5f * LightScale, 8f, lights);
            AlleyKit.Halo("Halo_RedDoor", V(In(-1, 0.45f), 2.95f, 7.0f), new Color(1f, 0.2f, 0.35f, 0.5f), 1.5f, lampGroup);
            AddFlicker(red, redLight, 0.45f, 0.9f);
            RoadReflection("Reflect_RedDoor", -1.15f, 7.0f, new Color(1f, 0.18f, 0.3f, 0.3f), 0.7f, 2.4f);

            // A cool bulb over the door near the scaffolding.
            Door(-1, -4.0f, 1.05f, 2.2f, "Door_Left_A");
            CagedBulb("DoorBulb_Cool", -1, -4.0f, 2.95f, Mat.BulbCool, false);
            AlleyKit.PointLight("Light_CoolDoor", V(In(-1, 0.45f), 2.85f, -4.0f), new Color(0.62f, 0.82f, 1f), 4f * LightScale, 8f, lights);
            AlleyKit.Halo("Halo_CoolDoor", V(In(-1, 0.45f), 2.95f, -4.0f), new Color(0.6f, 0.82f, 1f, 0.42f), 1.3f, lampGroup);
            RoadReflection("Reflect_CoolDoor", -1.15f, -4.0f, new Color(0.6f, 0.82f, 1f, 0.24f), 0.7f, 2.2f);

            // A steel door on the right with a warm bulb (the glow is only paint, no extra light).
            Door(1, 4.0f, 1.1f, 2.2f, "Door_Right_A");
            CagedBulb("DoorBulb_Warm", 1, 4.0f, 2.95f, Mat.BulbWarm, false);
            AlleyKit.Halo("Halo_DoorWarm", V(In(1, 0.45f), 2.95f, 4.0f), new Color(1f, 0.65f, 0.3f, 0.45f), 1.3f, lampGroup);

            Shutter(-1, 3.6f, 2.4f, 2.6f, "Shutter_Left");
            Shutter(1, -1.0f, 2.6f, 2.6f, "Shutter_Right_A");
            Shutter(1, 9.9f, 2.2f, 2.6f, "Shutter_Right_B");

            // Electric meter boxes and a few small details at eye height.
            AlleyKit.Box("MeterBox_L", V(In(-1, 0.09f), 1.55f, 1.6f), V(0.18f, 0.55f, 0.36f), Mat.DarkMetal, arch);
            AlleyKit.Cylinder("Meter_L", V(In(-1, 0.2f), 1.62f, 1.6f), 0.09f, 0.05f, Mat.GlassDark0, arch, V(0f, 0f, 90f));
            AlleyKit.Box("MeterBox_R", V(In(1, 0.09f), 1.5f, 7.6f), V(0.18f, 0.6f, 0.4f), Mat.DarkMetal, arch);
        }

        private static void Door(int side, float z, float width, float height, string name)
        {
            float bottom = CurbHeight;
            float centerY = bottom + height * 0.5f;
            AlleyKit.Box(name + "_Slab", V(In(side, 0.05f), centerY, z), V(0.1f, height, width), Mat.DoorSteel, arch);
            AlleyKit.Box(name + "_FrameTop", V(In(side, 0.075f), bottom + height + 0.06f, z), V(0.15f, 0.12f, width + 0.3f), Mat.Frame, arch);
            AlleyKit.Box(name + "_FrameA", V(In(side, 0.075f), centerY, z - width * 0.5f - 0.1f), V(0.15f, height, 0.1f), Mat.Frame, arch);
            AlleyKit.Box(name + "_FrameB", V(In(side, 0.075f), centerY, z + width * 0.5f + 0.1f), V(0.15f, height, 0.1f), Mat.Frame, arch);
            AlleyKit.Box(name + "_Handle", V(In(side, 0.12f), 1.1f, z + width * 0.33f), V(0.06f, 0.05f, 0.22f), Mat.CurbEdge, arch);
            AlleyKit.Box(name + "_Step", V(In(side, 0.2f), bottom + 0.02f, z), V(0.4f, 0.04f, width + 0.3f), Mat.Concrete, arch);
            AlleyKit.Box(name + "_Awning", V(In(side, 0.3f), bottom + height + 0.38f, z), V(0.6f, 0.05f, width + 0.6f), Mat.DarkMetal, arch, V(0f, 0f, -side * 6f));
            // Water runs off the front edge of the awning.
            AlleyRain.AddDrip(name + "_Drip", V(In(side, 0.58f), bottom + height + 0.3f, z + width * 0.2f), decals);
        }

        private static void Shutter(int side, float z, float width, float height, string name)
        {
            float bottom = CurbHeight;
            AlleyKit.Box(name + "_Slab", V(In(side, 0.06f), bottom + height * 0.5f, z), V(0.1f, height, width), Mat.Shutter, arch);
            for (float y = bottom + 0.15f; y < bottom + height - 0.05f; y += 0.18f)
            {
                AlleyKit.Box(name + "_Slat", V(In(side, 0.12f), y, z), V(0.035f, 0.07f, width), Mat.DoorSteel, arch);
            }
            AlleyKit.Box(name + "_Housing", V(In(side, 0.17f), bottom + height + 0.16f, z), V(0.34f, 0.32f, width + 0.24f), Mat.DarkMetal, arch);
            AlleyKit.Box(name + "_RailA", V(In(side, 0.1f), bottom + height * 0.5f, z - width * 0.5f - 0.07f), V(0.2f, height, 0.08f), Mat.DarkMetal, arch);
            AlleyKit.Box(name + "_RailB", V(In(side, 0.1f), bottom + height * 0.5f, z + width * 0.5f + 0.07f), V(0.2f, height, 0.08f), Mat.DarkMetal, arch);
            AlleyKit.Box(name + "_Lock", V(In(side, 0.15f), bottom + 0.35f, z + width * 0.3f), V(0.06f, 0.1f, 0.14f), Mat.CurbEdge, arch);
        }

        // A bulb in a wire cage on the wall. "flicker" keeps the bulb dynamic so a LampFlicker can change its glow.
        private static GameObject CagedBulb(string name, int side, float z, float y, Material bulb, bool flicker)
        {
            AlleyKit.Box(name + "_Base", V(In(side, 0.05f), y, z), V(0.1f, 0.14f, 0.14f), Mat.LampMetal, lampGroup);
            GameObject sphere = AlleyKit.Sphere(name + (flicker ? AlleyKit.DynamicSuffix : ""), V(In(side, 0.17f), y, z), V(0.15f, 0.15f, 0.15f), bulb, lampGroup);
            AlleyKit.Box(name + "_CageA", V(In(side, 0.17f), y, z), V(0.19f, 0.02f, 0.19f), Mat.LampMetal, lampGroup);
            AlleyKit.Box(name + "_CageB", V(In(side, 0.17f), y, z), V(0.02f, 0.2f, 0.02f), Mat.LampMetal, lampGroup);
            return sphere;
        }

        private static void AddFlicker(GameObject bulb, Light light, float depth, float dropouts)
        {
            if (bulb == null || light == null) return;
            ApexSingularity.Core.LampFlicker flicker = bulb.AddComponent<ApexSingularity.Core.LampFlicker>();
            flicker.lamp = light;
            flicker.bulb = bulb.GetComponent<Renderer>();
            flicker.depth = depth;
            flicker.dropoutsPerSecond = dropouts * 0.25f;
        }

        // ------------------------------------------------------------------ pipes and ducts

        private static void BuildPipesAndDucts()
        {
            // The big ventilation duct on the right wall (a riser, a long run, and a capped stub).
            AlleyKit.Box("DuctRiser", V(In(1, 0.37f), 7.6f, 1.6f), V(0.74f, 8.8f, 0.74f), Mat.Duct, arch);
            for (float y = 3.8f; y < 11.8f; y += 2.6f)
            {
                AlleyKit.Box("DuctRiser_Flange", V(In(1, 0.37f), y, 1.6f), V(0.82f, 0.07f, 0.82f), Mat.DarkMetal, arch);
            }
            AlleyKit.Box("DuctRun", V(In(1, 0.31f), 9.7f, 5.6f), V(0.62f, 0.62f, 7.6f), Mat.Duct, arch);
            for (float z = 2.3f; z < 9.2f; z += 1.6f)
            {
                AlleyKit.Box("DuctRun_Flange", V(In(1, 0.31f), 9.7f, z), V(0.7f, 0.7f, 0.06f), Mat.DarkMetal, arch);
            }
            AlleyKit.Box("DuctStub", V(In(1, 0.27f), 10.7f, 8.6f), V(0.5f, 1.4f, 0.5f), Mat.Duct, arch);
            AlleyKit.Taper("DuctCap", 0.46f, 0.12f, 0.34f, 12, Mat.DarkMetal, arch, V(In(1, 0.27f), 11.4f, 8.6f));

            // Drainpipes up both walls, with clamps.
            float[] rightPipes = { -10.3f, -2.55f, 3.0f, 11.5f };
            float[] leftPipes = { -10.6f, -5.5f, 1.95f, 9.4f, 11.5f };
            for (int i = 0; i < rightPipes.Length; i++) DrainPipe(1, rightPipes[i], "DrainPipe_R_" + i);
            for (int i = 0; i < leftPipes.Length; i++) DrainPipe(-1, leftPipes[i], "DrainPipe_L_" + i);

            // A yellow gas pipe along the right wall with a valve wheel, and thick and thin pipes between the window rows.
            AlleyKit.Cylinder("GasPipe", V(In(1, 0.09f), 2.45f, 7.0f), 0.05f, 9f, Mat.YellowPipe, arch, V(90f, 0f, 0f));
            for (float z = 3.0f; z <= 11f; z += 2f)
            {
                AlleyKit.Box("GasPipe_Clamp", V(In(1, 0.07f), 2.45f, z), V(0.12f, 0.16f, 0.05f), Mat.DarkMetal, arch);
            }
            AlleyKit.Taper("GasValve", 0.1f, 0.1f, 0.03f, 14, Mat.ScaffRed, arch, V(In(1, 0.2f), 2.62f, 5.2f), V(0f, 0f, 90f));
            AlleyKit.Cylinder("GasValve_Stem", V(In(1, 0.12f), 2.53f, 5.2f), 0.02f, 0.14f, Mat.DarkMetal, arch);

            float betweenRows = FirstSillY + 1.55f + 0.35f; // a little above the lintels of row 0
            AlleyKit.Cylinder("PipeLong_R", V(In(1, 0.1f), betweenRows + 0.3f, 0f), 0.07f, HalfLength * 2f, Mat.Pipe, arch, V(90f, 0f, 0f));
            AlleyKit.Cylinder("Conduit_L_A", V(In(-1, 0.06f), betweenRows + 0.3f, 0f), 0.03f, HalfLength * 2f, Mat.Pipe, arch, V(90f, 0f, 0f));
            AlleyKit.Cylinder("Conduit_L_B", V(In(-1, 0.06f), betweenRows + 0.4f, 0f), 0.03f, HalfLength * 2f, Mat.Pipe, arch, V(90f, 0f, 0f));
            for (float z = -10.5f; z <= 10.5f; z += 3f)
            {
                AlleyKit.Box("PipeBracket_R", V(In(1, 0.05f), betweenRows + 0.3f, z), V(0.1f, 0.2f, 0.06f), Mat.DarkMetal, arch);
                AlleyKit.Box("PipeBracket_L", V(In(-1, 0.04f), betweenRows + 0.35f, z), V(0.08f, 0.22f, 0.05f), Mat.DarkMetal, arch);
            }

            // Two pipes bridge the alley high up, as in the photos, with a bracket at each wall.
            float[] bridgeZ = { -3.2f, 5.0f };
            for (int i = 0; i < bridgeZ.Length; i++)
            {
                float y = 10.6f + i * 0.35f;
                AlleyKit.Cylinder("PipeBridge_" + i, V(0f, y, bridgeZ[i]), 0.07f, HalfWidth * 2f, Mat.Pipe, arch, V(0f, 0f, 90f));
                AlleyKit.Box("PipeBridge_BracketL_" + i, V(In(-1, 0.07f), y, bridgeZ[i]), V(0.14f, 0.2f, 0.2f), Mat.DarkMetal, arch);
                AlleyKit.Box("PipeBridge_BracketR_" + i, V(In(1, 0.07f), y, bridgeZ[i]), V(0.14f, 0.2f, 0.2f), Mat.DarkMetal, arch);
            }
        }

        private static void DrainPipe(int side, float z, string name)
        {
            float bottom = CurbHeight;
            AlleyKit.Cylinder(name, V(In(side, 0.09f), (bottom + WallHeight - 0.4f) * 0.5f, z), 0.065f, WallHeight - 0.4f - bottom, Mat.Pipe, arch);
            for (float y = 1.2f; y < WallHeight - 0.5f; y += 3.1f)
            {
                AlleyKit.Box(name + "_Clamp", V(In(side, 0.07f), y, z), V(0.14f, 0.07f, 0.16f), Mat.DarkMetal, arch);
            }
            // The foot bends out over the gutter, and water runs out of it.
            AlleyKit.Cylinder(name + "_Foot", V(In(side, 0.16f), bottom + 0.1f, z), 0.065f, 0.3f, Mat.Pipe, arch, V(0f, 0f, side * 60f));
        }

        private static void BuildAirConditioners()
        {
            AirConditioner(1, 4.9f, 5.95f, "AC_Right");
            AirConditioner(-1, 5.4f, FirstSillY + 2f * FloorHeight - 1.0f + 0.1f, "AC_Left");
        }

        private static void AirConditioner(int side, float z, float y, string name)
        {
            AlleyKit.Box(name + "_Body", V(In(side, 0.26f), y, z), V(0.5f, 0.62f, 0.95f), Mat.Duct, arch, null, true);
            AlleyKit.Box(name + "_Grille", V(In(side, 0.52f), y, z), V(0.03f, 0.5f, 0.82f), Mat.Frame, arch);
            AlleyKit.Taper(name + "_Fan", 0.2f, 0.2f, 0.02f, 16, Mat.DarkMetal, arch, V(In(side, 0.535f), y, z), V(0f, 0f, side * 90f));
            AlleyKit.Box(name + "_Bracket", V(In(side, 0.15f), y - 0.4f, z), V(0.3f, 0.05f, 0.7f), Mat.DarkMetal, arch);
            AlleyKit.Cylinder(name + "_DripPipe", V(In(side, 0.3f), y - 0.7f, z + 0.3f), 0.015f, 0.8f, Mat.Pipe, arch);
            AlleyRain.AddDrip(name + "_Drip", V(In(side, 0.3f), y - 1.08f, z + 0.3f), decals);
        }

        // ------------------------------------------------------------------ fire escapes

        private static void BuildFireEscapes()
        {
            float[] tops = { FirstSillY, FirstSillY + FloorHeight, FirstSillY + 2f * FloorHeight };
            FireEscape(-1, -2.6f, 0.8f, tops, "FireEscape_L", true);
            FireEscape(1, 6.2f, 9.2f, new float[] { tops[1], tops[2] }, "FireEscape_R", false);
        }

        // Platforms at each level with a railing, zig-zag stairs between them, braces under them, and a ladder hanging from the lowest.
        private static void FireEscape(int side, float z0, float z1, float[] tops, string name, bool withLadder)
        {
            float length = z1 - z0;
            float zCenter = (z0 + z1) * 0.5f;
            const float depth = 1.15f;

            for (int k = 0; k < tops.Length; k++)
            {
                float top = tops[k];
                bool hasStairBelow = k > 0;
                // The stair from level k-1 arrives at the end that alternates, so the stairs zig-zag.
                bool stairNearEnd = (k - 1) % 2 == 0;

                if (hasStairBelow)
                {
                    float holeStart, holeEnd; // along z, on the alley side of the platform
                    if (stairNearEnd) { holeEnd = z1 - 0.05f; holeStart = holeEnd - 2.4f; }
                    else { holeStart = z0 + 0.05f; holeEnd = holeStart + 2.4f; }
                    // Two strips and one narrow strip along the wall between them, leaving a hole for the stair.
                    float aLen = holeStart - z0;
                    float bLen = z1 - holeEnd;
                    if (aLen > 0.02f) AlleyKit.Box(name + "_Floor_A" + k, V(In(side, depth * 0.5f), top - 0.03f, z0 + aLen * 0.5f), V(depth, 0.06f, aLen), Mat.DarkMetal, arch, null, true);
                    if (bLen > 0.02f) AlleyKit.Box(name + "_Floor_B" + k, V(In(side, depth * 0.5f), top - 0.03f, holeEnd + bLen * 0.5f), V(depth, 0.06f, bLen), Mat.DarkMetal, arch, null, true);
                    AlleyKit.Box(name + "_Floor_C" + k, V(In(side, 0.2f), top - 0.03f, (holeStart + holeEnd) * 0.5f), V(0.4f, 0.06f, holeEnd - holeStart), Mat.DarkMetal, arch, null, true);
                }
                else
                {
                    AlleyKit.Box(name + "_Floor" + k, V(In(side, depth * 0.5f), top - 0.03f, zCenter), V(depth, 0.06f, length), Mat.DarkMetal, arch, null, true);
                }

                // Grating lines across the floor.
                for (float z = z0 + 0.3f; z < z1; z += 0.6f)
                {
                    AlleyKit.Box(name + "_Grate", V(In(side, depth * 0.5f), top + 0.003f, z), V(depth * 0.96f, 0.008f, 0.04f), Mat.Pipe, arch);
                }

                // Railing on the open edge and both ends.
                float outer = In(side, depth - 0.03f);
                int posts = Mathf.CeilToInt(length / 0.9f);
                for (int i = 0; i <= posts; i++)
                {
                    AlleyKit.Box(name + "_Post", V(outer, top + 0.5f, z0 + length * i / posts), V(0.04f, 1f, 0.04f), Mat.DarkMetal, arch);
                }
                AlleyKit.Box(name + "_RailTop" + k, V(outer, top + 1f, zCenter), V(0.05f, 0.05f, length), Mat.DarkMetal, arch);
                AlleyKit.Box(name + "_RailMid" + k, V(outer, top + 0.5f, zCenter), V(0.03f, 0.03f, length), Mat.DarkMetal, arch);
                AlleyKit.Box(name + "_RailEndA" + k, V(In(side, depth * 0.5f), top + 1f, z0), V(depth, 0.04f, 0.04f), Mat.DarkMetal, arch);
                AlleyKit.Box(name + "_RailEndB" + k, V(In(side, depth * 0.5f), top + 1f, z1), V(depth, 0.04f, 0.04f), Mat.DarkMetal, arch);

                // Braces under the platform, from the wall to the outer edge.
                AlleyKit.Beam(name + "_BraceA" + k, V(In(side, 0.06f), top - 0.9f, z0 + 0.25f), V(outer, top - 0.06f, z0 + 0.25f), 0.04f, 0.05f, Mat.DarkMetal, arch);
                AlleyKit.Beam(name + "_BraceB" + k, V(In(side, 0.06f), top - 0.9f, z1 - 0.25f), V(outer, top - 0.06f, z1 - 0.25f), 0.04f, 0.05f, Mat.DarkMetal, arch);

                // The stair that climbs from the level below up to this one.
                if (hasStairBelow)
                {
                    float rise = top - tops[k - 1];
                    float zStart = stairNearEnd ? z1 - 0.15f : z0 + 0.15f;
                    float zEnd = stairNearEnd ? zStart - 2.2f : zStart + 2.2f;
                    Stair(name + "_Stair" + k, side, tops[k - 1], rise, zStart, zEnd);
                }
            }

            if (withLadder)
            {
                // A drop ladder hangs from the lowest platform, ending well above the ground so nobody climbs it from the street.
                float ladderTop = tops[0];
                float ladderZ = z0 + 0.5f;
                float x = In(side, depth - 0.12f);
                AlleyKit.Box(name + "_LadderRailA", V(x, ladderTop - 1.2f, ladderZ - 0.2f), V(0.04f, 2.6f, 0.04f), Mat.DarkMetal, arch);
                AlleyKit.Box(name + "_LadderRailB", V(x, ladderTop - 1.2f, ladderZ + 0.2f), V(0.04f, 2.6f, 0.04f), Mat.DarkMetal, arch);
                for (int i = 0; i < 9; i++)
                {
                    AlleyKit.Box(name + "_Rung", V(x, ladderTop - 0.2f - i * 0.27f, ladderZ), V(0.03f, 0.03f, 0.4f), Mat.DarkMetal, arch);
                }
            }
        }

        private static void Stair(string name, int side, float bottomY, float rise, float zStart, float zEnd)
        {
            const int treads = 10;
            float x = In(side, 0.8f);
            float treadDepth = Mathf.Abs(zEnd - zStart) / treads + 0.05f;
            for (int i = 0; i < treads; i++)
            {
                float t = (i + 0.5f) / treads;
                AlleyKit.Box(name + "_Tread", V(x, bottomY + (i + 1) * rise / treads - 0.02f, Mathf.Lerp(zStart, zEnd, t)), V(0.7f, 0.04f, treadDepth), Mat.DarkMetal, arch);
            }
            for (int e = -1; e <= 1; e += 2)
            {
                float sx = x + e * 0.35f;
                AlleyKit.Beam(name + "_Stringer", V(sx, bottomY - 0.05f, zStart), V(sx, bottomY + rise - 0.05f, zEnd), 0.04f, 0.2f, Mat.DarkMetal, arch);
            }
            // A handrail on the open side.
            float outerX = In(side, 1.12f);
            AlleyKit.Beam(name + "_Handrail", V(outerX, bottomY + 0.95f, zStart), V(outerX, bottomY + rise + 0.95f, zEnd), 0.04f, 0.04f, Mat.DarkMetal, arch);
        }

        // ------------------------------------------------------------------ scaffolding (left, near the entrance)

        private static void BuildScaffolding()
        {
            const int side = -1;
            float xIn = In(side, 0.05f); // against the wall
            float xOut = In(side, 1.0f);
            float zA = -8.8f, zB = -5.8f;
            float zMid = (zA + zB) * 0.5f;
            float baseY = CurbHeight;
            float height = 6.2f;
            float[] posts = { zA, zMid, zB };

            for (int i = 0; i < posts.Length; i++)
            {
                AlleyKit.Box("Scaffold_PostIn", V(xIn, baseY + height * 0.5f, posts[i]), V(0.06f, height, 0.06f), Mat.ScaffRed, furniture);
                AlleyKit.Box("Scaffold_PostOut", V(xOut, baseY + height * 0.5f, posts[i]), V(0.06f, height, 0.06f), Mat.ScaffRed, furniture, null, true);
                AlleyKit.Box("Scaffold_Foot", V(xOut, baseY + 0.02f, posts[i]), V(0.2f, 0.04f, 0.2f), Mat.DarkMetal, furniture);
            }

            float[] levels = { 2.1f, 4.1f, 6.1f };
            for (int k = 0; k < levels.Length; k++)
            {
                float y = baseY + levels[k];
                AlleyKit.Box("Scaffold_LedgerIn", V(xIn, y, zMid), V(0.05f, 0.05f, zB - zA), Mat.ScaffPole, furniture);
                AlleyKit.Box("Scaffold_LedgerOut", V(xOut, y, zMid), V(0.05f, 0.05f, zB - zA), Mat.ScaffPole, furniture);
                for (int i = 0; i < posts.Length; i++)
                {
                    AlleyKit.Box("Scaffold_Transom", V((xIn + xOut) * 0.5f, y, posts[i]), V(Mathf.Abs(xOut - xIn), 0.05f, 0.05f), Mat.ScaffPole, furniture);
                }
                if (k < 2)
                {
                    // A plank deck, a guard rail and a toe board on the open side.
                    AlleyKit.Box("Scaffold_Deck", V((xIn + xOut) * 0.5f, y + 0.04f, zMid), V(Mathf.Abs(xOut - xIn), 0.05f, zB - zA), Mat.Plank, furniture, null, true);
                    AlleyKit.Box("Scaffold_GuardTop", V(xOut, y + 1f, zMid), V(0.04f, 0.04f, zB - zA), Mat.ScaffPole, furniture);
                    AlleyKit.Box("Scaffold_GuardMid", V(xOut, y + 0.5f, zMid), V(0.04f, 0.04f, zB - zA), Mat.ScaffPole, furniture);
                    AlleyKit.Box("Scaffold_Toe", V(xOut, y + 0.14f, zMid), V(0.03f, 0.14f, zB - zA), Mat.Plank, furniture);
                }
            }

            // Diagonal braces on the open side.
            AlleyKit.Beam("Scaffold_BraceA", V(xOut, baseY, zA), V(xOut, baseY + 2.1f, zMid), 0.04f, 0.04f, Mat.ScaffPole, furniture);
            AlleyKit.Beam("Scaffold_BraceB", V(xOut, baseY + 2.1f, zMid), V(xOut, baseY + 4.1f, zB), 0.04f, 0.04f, Mat.ScaffPole, furniture);

            // Wrapped sheeting on the upper bay, a little torn at the bottom edge.
            AlleyKit.Box("Scaffold_Sheet", V(xOut + 0.04f, baseY + 5.2f, zMid), V(0.02f, 2.1f, zB - zA - 0.1f), Mat.Tarp, furniture, null, true);
            AlleyKit.Box("Scaffold_SheetTear", V(xOut + 0.045f, baseY + 4.05f, zMid + 0.7f), V(0.02f, 0.25f, 0.8f), Mat.Tarp, furniture);
        }

        // ------------------------------------------------------------------ bins and trash

        private static void BuildBins()
        {
            // The big dumpster on the right with one lid open, like the photo.
            Dumpster(1, -6.1f, 2.0f, 0.95f, 1.2f, Mat.BinBlack, true, "Dumpster_R");
            // Three wheelie bins beside it.
            WheelieBin(1, -4.3f, Mat.BinGrey, 0f, "Wheelie_R_A");
            WheelieBin(1, -3.55f, Mat.BinGreen, 18f, "Wheelie_R_B");
            WheelieBin(1, -2.8f, Mat.BinBlack, 0f, "Wheelie_R_C");
            // A green skip on the left, next to where the thief lurks.
            Dumpster(-1, 5.9f, 1.9f, 1.05f, 1.1f, Mat.BinGreen, false, "Dumpster_L");

            // Trash bags in heaps.
            BagHeap(1, -1.9f, 6, 0.6f, "Bags_R_A");
            BagHeap(-1, -5.1f, 7, 0.65f, "Bags_L_A");
            BagHeap(-1, 3.0f, 5, 0.55f, "Bags_L_B");
            BagHeap(1, 11.0f, 5, 0.55f, "Bags_R_B");
            BagHeap(-1, 8.8f, 4, 0.5f, "Bags_L_C");
        }

        private static void Dumpster(int side, float z, float length, float depth, float height, Material body, bool lidOpen, string name)
        {
            float bottom = CurbHeight + 0.14f; // it stands on small wheels
            float x = In(side, depth * 0.5f + 0.03f);
            float centerY = bottom + height * 0.5f;
            AlleyKit.Box(name + "_Body", V(x, centerY, z), V(depth, height, length), body, furniture, null, true);

            // Horizontal ribs on the front, a rim and two dark hand slots.
            for (int i = 0; i < 4; i++)
            {
                AlleyKit.Box(name + "_Rib", V(In(side, depth + 0.045f), bottom + 0.25f + i * 0.27f, z), V(0.03f, 0.07f, length - 0.1f), body, furniture);
            }
            AlleyKit.Box(name + "_Rim", V(x, bottom + height + 0.02f, z), V(depth + 0.06f, 0.05f, length + 0.06f), Mat.Rubber, furniture);
            AlleyKit.Box(name + "_SlotA", V(In(side, depth + 0.01f), bottom + height - 0.2f, z - length * 0.3f), V(0.03f, 0.1f, 0.32f), Mat.Rubber, furniture);
            AlleyKit.Box(name + "_SlotB", V(In(side, depth + 0.01f), bottom + height - 0.2f, z + length * 0.3f), V(0.03f, 0.1f, 0.32f), Mat.Rubber, furniture);

            // Four wheels.
            for (int i = 0; i < 2; i++)
            {
                for (int j = -1; j <= 1; j += 2)
                {
                    AlleyKit.Cylinder(name + "_Wheel", V(x + (i == 0 ? -1 : 1) * depth * 0.3f, CurbHeight + 0.08f, z + j * length * 0.4f), 0.08f, 0.06f, Mat.Rubber, furniture, V(0f, 0f, 90f));
                }
            }

            // The lid: one half closed, one half open and leaning on the wall (or both closed).
            float lidY = bottom + height + 0.06f;
            float half = length * 0.5f;
            AlleyKit.Box(name + "_LidA", V(x, lidY, z - half * 0.5f), V(depth + 0.04f, 0.06f, half - 0.02f), body, furniture, null, true);
            if (lidOpen)
            {
                // Hinged at the wall side. Leans up and back at about 65 degrees.
                float angle = 65f * Mathf.Deg2Rad;
                Vector3 hinge = V(In(side, 0.02f), lidY, z + half * 0.5f);
                float lidLength = depth + 0.04f;
                Vector3 center = hinge + V(-side * Mathf.Cos(angle) * lidLength * 0.5f, Mathf.Sin(angle) * lidLength * 0.5f, 0f);
                AlleyKit.Box(name + "_LidOpen", center, V(lidLength, 0.06f, half - 0.02f), body, furniture, V(0f, 0f, side * 65f));
                // Rubbish piled up inside shows over the rim.
                AlleyKit.Sphere(name + "_Pile", V(x, bottom + height + 0.1f, z + half * 0.5f), V(0.8f, 0.35f, 0.9f), Mat.Bag, furniture);
            }
            else
            {
                AlleyKit.Box(name + "_LidB", V(x, lidY + 0.03f, z + half * 0.5f), V(depth + 0.04f, 0.06f, half - 0.02f), body, furniture, V(side * 4f, 0f, 0f));
            }
        }

        private static void WheelieBin(int side, float z, Material body, float lidOpenDegrees, string name)
        {
            float depth = 0.62f;
            float width = 0.58f;
            float height = 0.98f;
            float bottom = CurbHeight + 0.05f;
            float x = In(side, depth * 0.5f + 0.04f);
            AlleyKit.Box(name + "_Body", V(x, bottom + height * 0.5f, z), V(depth, height, width), body, furniture, null, true);
            AlleyKit.Box(name + "_Taper", V(x, bottom + 0.12f, z), V(depth * 0.9f, 0.24f, width * 0.88f), body, furniture);

            float lidY = bottom + height + 0.03f;
            float lidLength = depth + 0.06f;
            if (lidOpenDegrees > 0.5f)
            {
                float angle = lidOpenDegrees * Mathf.Deg2Rad;
                Vector3 hinge = V(In(side, 0.04f), lidY, z);
                Vector3 center = hinge + V(-side * Mathf.Cos(angle) * lidLength * 0.5f, Mathf.Sin(angle) * lidLength * 0.5f, 0f);
                AlleyKit.Box(name + "_Lid", center, V(lidLength, 0.05f, width + 0.04f), body, furniture, V(0f, 0f, side * lidOpenDegrees));
            }
            else
            {
                AlleyKit.Box(name + "_Lid", V(x, lidY, z), V(lidLength, 0.05f, width + 0.04f), body, furniture);
            }
            AlleyKit.Box(name + "_Handle", V(In(side, 0.06f), bottom + height - 0.05f, z), V(0.05f, 0.05f, width * 0.9f), Mat.Rubber, furniture);
            AlleyKit.Cylinder(name + "_Wheel", V(In(side, 0.1f), CurbHeight + 0.06f, z), 0.07f, width * 0.95f, Mat.Rubber, furniture, V(90f, 0f, 0f));
        }

        // A heap of glossy black bags: squashed spheres with a twisted top.
        private static void BagHeap(int side, float z, int count, float spread, string name)
        {
            float baseX = In(side, 0.45f);
            for (int i = 0; i < count; i++)
            {
                float dx = Rand(-0.15f, 0.6f) * -side;
                float dz = Rand(-spread, spread);
                float size = Rand(0.4f, 0.62f);
                bool onTop = i > 2;
                float y = CurbHeight + size * 0.38f + (onTop ? Rand(0.22f, 0.38f) : 0f);
                Vector3 position = V(baseX + dx * (onTop ? 0.4f : 1f), y, z + dz * (onTop ? 0.5f : 1f));
                AlleyKit.Sphere(name + "_Bag" + i, position, V(size, size * 0.78f, size * 0.9f), Mat.Bag, furniture, V(Rand(-12f, 12f), Rand(0f, 180f), Rand(-12f, 12f)), true);
                AlleyKit.Sphere(name + "_Knot" + i, position + V(0f, size * 0.38f, 0f), V(0.09f, 0.12f, 0.09f), Mat.Bag, furniture);
            }
        }

        // ------------------------------------------------------------------ orange posts, bollards, cones

        private static void BuildStreetFurniture()
        {
            // Two orange delineator posts in the foreground on the right, like the first photo. They lean a little.
            DelineatorPost(V(1.78f, 0f, -9.5f), 3f, "Post_A");
            DelineatorPost(V(1.92f, 0f, -8.35f), -4f, "Post_B");

            // Yellow bollards on the left kerb edge, and cones by the scaffolding.
            for (int i = 0; i < 3; i++)
            {
                float z = -5.4f + i * 0.5f;
                float x = -(RoadHalfWidth + 0.08f);
                AlleyKit.Taper("Bollard_" + i, 0.085f, 0.085f, 1.05f, 12, Mat.Yellow, furniture, V(x, CurbHeight, z), null, true);
                AlleyKit.Sphere("Bollard_Cap_" + i, V(x, CurbHeight + 1.05f, z), V(0.17f, 0.1f, 0.17f), Mat.Yellow, furniture);
                AlleyKit.Taper("Bollard_Band_" + i, 0.088f, 0.088f, 0.06f, 12, Mat.White, furniture, V(x, CurbHeight + 0.82f, z));
            }
            TrafficCone(V(-1.75f, 0f, -9.9f), 0f, "Cone_A");
            TrafficCone(V(-1.55f, 0f, -6.6f), 0f, "Cone_B");
            TrafficCone(V(-1.9f, 0f, -4.9f), 80f, "Cone_C"); // knocked over
        }

        private static void DelineatorPost(Vector3 position, float leanDegrees, string name)
        {
            AlleyKit.Taper(name + "_Base", 0.2f, 0.17f, 0.04f, 14, Mat.Rubber, furniture, position);
            GameObject pivot = new GameObject(name);
            pivot.transform.SetParent(furniture, false);
            pivot.transform.localPosition = position + V(0f, 0.04f, 0f);
            pivot.transform.localEulerAngles = V(0f, 0f, leanDegrees);
            AlleyKit.Taper(name + "_Post", 0.05f, 0.04f, 1.0f, 12, Mat.Orange, pivot.transform, Vector3.zero, null, true);
            for (int i = 0; i < 2; i++)
            {
                AlleyKit.Taper(name + "_Band" + i, 0.052f, 0.052f, 0.07f, 12, Mat.White, pivot.transform, V(0f, 0.6f + i * 0.13f, 0f));
            }
            AlleyKit.Taper(name + "_Top", 0.045f, 0.03f, 0.05f, 12, Mat.Orange, pivot.transform, V(0f, 1.0f, 0f));
        }

        private static void TrafficCone(Vector3 position, float tiltDegrees, string name)
        {
            GameObject pivot = new GameObject(name);
            pivot.transform.SetParent(furniture, false);
            pivot.transform.localPosition = position + V(0f, tiltDegrees > 1f ? 0.14f : 0f, 0f);
            pivot.transform.localEulerAngles = V(0f, 0f, tiltDegrees);
            AlleyKit.Box(name + "_Plate", V(0f, 0.015f, 0f), V(0.34f, 0.03f, 0.34f), Mat.Cone, pivot.transform);
            AlleyKit.Taper(name + "_Body", 0.13f, 0.03f, 0.62f, 14, Mat.Cone, pivot.transform, V(0f, 0.03f, 0f), null, true);
            AlleyKit.Taper(name + "_Stripe", 0.088f, 0.075f, 0.1f, 14, Mat.White, pivot.transform, V(0f, 0.33f, 0f));
        }

        // ------------------------------------------------------------------ crates, pallets, barrels (near the dead end)

        private static void BuildCratesAndBarrels()
        {
            // Pallets and crates against the right wall by the dead end.
            Pallet(V(In(1, 0.6f), CurbHeight, 10.9f), "Pallet_A");
            Pallet(V(In(1, 0.6f), CurbHeight + 0.14f, 10.9f), "Pallet_B");
            AlleyKit.Box("Crate_A", V(In(1, 0.5f), CurbHeight + 0.28f + 0.4f, 10.9f), V(0.8f, 0.8f, 0.8f), Mat.Crate, furniture, V(0f, 8f, 0f), true);
            AlleyKit.Box("Crate_B", V(In(1, 0.5f), CurbHeight + 1.18f, 10.85f), V(0.7f, 0.7f, 0.7f), Mat.Crate, furniture, V(0f, 35f, 0f), true);
            AlleyKit.Box("Crate_C", V(In(1, 0.5f), CurbHeight + 0.4f, 9.6f), V(0.75f, 0.75f, 0.75f), Mat.Crate, furniture, V(0f, -12f, 0f), true);

            // Crates and a few steel drums on the left, just before the dead end.
            AlleyKit.Box("Crate_D", V(In(-1, 0.5f), CurbHeight + 0.4f, 10.4f), V(0.8f, 0.8f, 0.8f), Mat.Crate, furniture, V(0f, 20f, 0f), true);
            Barrel(V(In(-1, 0.45f), CurbHeight, 11.3f), Mat.RustMetal, "Barrel_A");
            Barrel(V(In(-1, 0.9f), CurbHeight, 11.5f), Mat.DarkMetal, "Barrel_B");
            Barrel(V(In(-1, 0.45f), CurbHeight, 8.2f), Mat.DarkMetal, "Barrel_C");
        }

        private static void Pallet(Vector3 position, string name)
        {
            for (int i = -1; i <= 1; i++)
            {
                AlleyKit.Box(name + "_Runner", position + V(0f, 0.06f, i * 0.45f), V(1.0f, 0.1f, 0.12f), Mat.PalletWood, furniture);
            }
            for (int i = -3; i <= 3; i++)
            {
                AlleyKit.Box(name + "_Slat", position + V(0f, 0.13f, i * 0.17f), V(1.0f, 0.03f, 0.14f), Mat.PalletWood, furniture);
            }
        }

        private static void Barrel(Vector3 position, Material material, string name)
        {
            AlleyKit.Taper(name, 0.29f, 0.29f, 0.88f, 18, material, furniture, position, null, true);
            for (int i = 0; i < 3; i++)
            {
                AlleyKit.Taper(name + "_Ring" + i, 0.3f, 0.3f, 0.035f, 18, Mat.Pipe, furniture, position + V(0f, 0.12f + i * 0.32f, 0f));
            }
        }

        // ------------------------------------------------------------------ the lamps: the real light sources of the alley

        private static void BuildLamps(Transform lights)
        {
            // Hero lamp (right wall, by the middle of the action): warm amber. This is the one lamp that casts real shadows
            // (AlleyShadows finds it by the names Light_Lamp and Lamp_Bulb).
            WallLamp("Hero", 1, 2.6f, 4.3f, Mat.BulbWarm, "Lamp_Bulb", "Light_Lamp", new Color(1f, 0.66f, 0.3f), 8.5f, 11f, 2.4f, new Color(1f, 0.7f, 0.35f, 0.55f), lights);
            RoadReflection("Reflect_Hero", 1.25f, 2.6f, new Color(1f, 0.66f, 0.3f, 0.3f), 0.8f, 3.2f);
            // Entrance lamp (right wall near the start): a second sodium lamp, a little weaker.
            WallLamp("Entrance", 1, -7.6f, 4.0f, Mat.BulbWarm, "Lamp_Bulb_Entrance", "Light_Lamp_Entrance", new Color(1f, 0.7f, 0.34f), 5.5f, 10f, 2.1f, new Color(1f, 0.72f, 0.4f, 0.5f), lights);
            RoadReflection("Reflect_Entrance", 1.25f, -7.6f, new Color(1f, 0.7f, 0.34f, 0.26f), 0.8f, 3.0f);
            // A cool-white lamp on the left, high over the fire escape: the teal against all the orange.
            WallLamp("Cool", -1, -0.6f, 8.4f, Mat.BulbCool, "Lamp_Bulb_Cool", "Light_Lamp_Cool", new Color(0.6f, 0.82f, 1f), 5.5f, 10f, 2.0f, new Color(0.55f, 0.8f, 1f, 0.55f), lights);
        }

        private static void WallLamp(string id, int side, float z, float y, Material bulbMaterial, string bulbName, string lightName, Color lightColor, float intensity, float range, float haloSize, Color haloColor, Transform lights)
        {
            string tag = "Lamp_" + id;
            AlleyKit.Box(tag + "_Plate", V(In(side, 0.03f), y + 0.08f, z), V(0.05f, 0.24f, 0.18f), Mat.LampMetal, lampGroup);
            AlleyKit.Box(tag + "_Arm", V(In(side, 0.3f), y + 0.17f, z), V(0.55f, 0.05f, 0.05f), Mat.LampMetal, lampGroup);
            AlleyKit.Beam(tag + "_Strut", V(In(side, 0.05f), y - 0.05f, z), V(In(side, 0.38f), y + 0.15f, z), 0.03f, 0.03f, Mat.LampMetal, lampGroup);
            float bulbX = In(side, 0.56f);
            AlleyKit.Dome(tag + "_Shade", 0.25f, 0.13f, Mat.LampMetal, lampGroup, V(bulbX, y + 0.04f, z));
            AlleyKit.Sphere(bulbName, V(bulbX, y, z), V(0.14f, 0.14f, 0.14f), bulbMaterial, lampGroup);
            AlleyKit.Taper(tag + "_Socket", 0.035f, 0.035f, 0.07f, 10, Mat.LampMetal, lampGroup, V(bulbX, y + 0.05f, z));

            AlleyKit.PointLight(lightName, V(bulbX, y - 0.12f, z), lightColor, intensity * LightScale, range, lights);
            AlleyKit.Halo("Halo_" + id, V(In(side, 0.66f), y, z), haloColor, haloSize, lampGroup, true);
            // Rain shows up in the lamp light (the streaks are brightest in the cone of light under the lamp).
            AlleyRain.AddLampRain(tag + "_Rain", V(bulbX - side * 0.3f, y - 0.2f, z), lightColor, lampGroup);

            // Soot above the lamp, on the wall behind it.
            AlleyKit.Decal(tag + "_Soot", V(side * (HalfWidth - 0.016f), y + 1.3f, z), new Vector2(0.9f, 2.2f), V(-side, 0f, 0f), 180f, Mat.Stain, decals);
        }

        // The mirror image of a lamp in the wet road: a soft streak on the ground that points down the alley.
        // x and z are where the lamp stands. The streak starts under the lamp and runs toward the entrance (the way the camera looks from).
        private static void RoadReflection(string name, float x, float z, Color color, float width, float length)
        {
            Texture2D picture = AlleyKit.Picture("T_Look_Reflection.png", AlleyKit.PictureUse.Sprite, delegate { return AlleyTextureFactory.ReflectionStreak(64, 256, 3); });
            Material material = AlleyKit.Sprite("M_Reflect_" + name, picture, color);
            if (material == null) return;
            // The picture is brightest at its top edge (+Z at yaw 0), so the bright end sits at the lamp and the streak runs toward -Z.
            AlleyKit.GroundDecal(name, x, 0.012f, z - length * 0.5f, new Vector2(width, length), 0f, material, decals);
        }

        // ------------------------------------------------------------------ signs

        private static void BuildSigns(Transform lights)
        {
            // A blade sign on the right wall: a glowing amber board that sticks out over the alley, seen edge-on from the entrance
            // and flat from the other side. Same idea as the hanging sign in the first photo.
            const float z = 6.0f;
            const float y = 3.55f;
            float x = In(1, 0.95f);
            AlleyKit.Box("Sign_Bracket", V(In(1, 0.55f), y + 0.55f, z), V(1.1f, 0.05f, 0.05f), Mat.LampMetal, lampGroup);
            AlleyKit.Beam("Sign_Brace", V(In(1, 0.08f), y + 0.2f, z), V(In(1, 0.8f), y + 0.55f, z), 0.04f, 0.04f, Mat.LampMetal, lampGroup);
            AlleyKit.Wire("Sign_ChainA", V(x, y + 0.55f, z - 0.2f), V(x, y + 0.3f, z - 0.2f), 0.012f, Mat.LampMetal, lampGroup);
            AlleyKit.Wire("Sign_ChainB", V(x, y + 0.55f, z + 0.2f), V(x, y + 0.3f, z + 0.2f), 0.012f, Mat.LampMetal, lampGroup);
            // The board stands across the alley (thin along z), so both big faces point along the alley.
            AlleyKit.Box("Sign_Board", V(x, y, z), V(0.95f, 0.55f, 0.1f), Mat.SignBoard, lampGroup);
            Material blade = NeonSignMaterial("M_Sign_Grill", "GRILL", 256, 96, new Color(1f, 0.6f, 0.2f), 2.4f);
            AlleyKit.Decal("Sign_Face_A", V(x, y, z - 0.052f), new Vector2(0.9f, 0.5f), V(0f, 0f, -1f), 0f, blade, lampGroup);
            AlleyKit.Decal("Sign_Face_B", V(x, y, z + 0.052f), new Vector2(0.9f, 0.5f), V(0f, 0f, 1f), 0f, blade, lampGroup);
            AlleyKit.PointLight("Light_Sign", V(x, y - 0.1f, z - 0.9f), new Color(1f, 0.58f, 0.24f), 3f * LightScale, 5.5f, lights);
            AlleyKit.Halo("Halo_Sign", V(x, y, z - 0.3f), new Color(1f, 0.58f, 0.22f, 0.4f), 2.0f, lampGroup);
        }

        // A dark board with glowing letters. The letters are an emission picture, so they bloom.
        private static Material NeonSignMaterial(string materialName, string text, int w, int h, Color color, float glow)
        {
            string file = "T_Look_Neon_" + text.Replace(" ", "") + ".png";
            Texture2D picture = AlleyKit.Picture(file, AlleyKit.PictureUse.Emission, delegate { return AlleyTextureFactory.NeonText(text, w, h, color.r, color.g, color.b); });
            return AlleyKit.LitMapped(materialName, new Color(0.02f, 0.02f, 0.025f), 0.3f, 0.5f, null, picture, new Color(glow, glow, glow), Vector2.one);
        }

        // ------------------------------------------------------------------ wires and string bulbs

        private static void BuildWires(Transform lights)
        {
            // Cables across the alley, with a sag, at different heights.
            float[,] cross =
            {
                { -9.0f, 8.6f, 8.9f },
                { -6.0f, 8.2f, 8.0f },
                { 0.5f, 9.0f, 9.3f },
                { 8.5f, 8.4f, 8.1f },
                { 11.2f, 7.4f, 7.6f }
            };
            for (int i = 0; i < cross.GetLength(0); i++)
            {
                AlleyKit.SaggingWire("Cable_" + i, V(In(-1, 0.1f), cross[i, 1], cross[i, 0]), V(In(1, 0.1f), cross[i, 2], cross[i, 0] + 0.4f), 0.45f, 8, 0.012f, Mat.Cable, wires);
            }
            // Two long cables running down the alley along the walls.
            AlleyKit.SaggingWire("CableAlong_L", V(In(-1, 0.08f), 8.1f, -HalfLength), V(In(-1, 0.08f), 8.1f, HalfLength), 0.5f, 12, 0.015f, Mat.Cable, wires);
            AlleyKit.SaggingWire("CableAlong_R", V(In(1, 0.08f), 8.7f, -HalfLength), V(In(1, 0.08f), 8.7f, HalfLength), 0.5f, 12, 0.015f, Mat.Cable, wires);

            // Two bare bulbs hanging from wires across the alley (the 7th photo): cold white, high above the action.
            StringBulb("StringBulb_A", -3.6f, 6.9f, 7.1f, new Color(0.78f, 0.9f, 1f), lights, true);
            StringBulb("StringBulb_B", 5.8f, 6.6f, 6.8f, new Color(1f, 0.82f, 0.58f), lights, false);
        }

        private static void StringBulb(string name, float z, float yLeft, float yRight, Color lightColor, Transform lights, bool cool)
        {
            Material bulbMaterial = cool ? Mat.BulbCool : Mat.BulbWhite;
            Vector3 left = V(In(-1, 0.1f), yLeft, z);
            Vector3 right = V(In(1, 0.1f), yRight, z);
            const float sag = 0.55f;
            const int pieces = 10;
            AlleyKit.SaggingWire(name + "_Wire", left, right, sag, pieces, 0.014f, Mat.Cable, wires);

            // The lowest point of the sag is in the middle; the bulb hangs from there.
            Vector3 middle = Vector3.Lerp(left, right, 0.5f);
            middle.y -= sag;
            AlleyKit.Wire(name + "_Drop", middle, middle + V(0f, -0.4f, 0f), 0.01f, Mat.Cable, wires);
            AlleyKit.Taper(name + "_Socket", 0.035f, 0.035f, 0.1f, 10, Mat.LampMetal, wires, middle + V(0f, -0.5f, 0f));
            GameObject bulb = AlleyKit.Sphere(name + AlleyKit.DynamicSuffix, middle + V(0f, -0.58f, 0f), V(0.17f, 0.2f, 0.17f), bulbMaterial, wires);
            Light light = AlleyKit.PointLight("Light_" + name, middle + V(0f, -0.62f, 0f), lightColor, 3.6f * LightScale, 9f, lights);
            AlleyKit.Halo("Halo_" + name, middle + V(0f, -0.58f, 0f), new Color(lightColor.r, lightColor.g, lightColor.b, 0.65f), 2.2f, lampGroup, true);
            AlleyRain.AddLampRain(name + "_Rain", middle + V(0f, -0.7f, 0f), lightColor, lampGroup);
            AddFlicker(bulb, light, cool ? 0.25f : 0.12f, cool ? 0.5f : 0.1f);
            RoadReflection("Reflect_" + name, 0f, z + 0.6f, new Color(lightColor.r, lightColor.g, lightColor.b, 0.26f), 0.8f, 3.0f);
        }

        // ------------------------------------------------------------------ the dead end: a low wall, a sign, and the city behind it

        private static void BuildDeadEnd(Transform lights)
        {
            float wallFace = HalfLength;

            // Cap and fence on top of the low wall.
            AlleyKit.Box("DeadEnd_Cap", V(0f, LowWallHeight + 0.06f, wallFace + 0.45f), V(HalfWidth * 2f, 0.12f, 1.1f), Mat.Concrete, arch);
            for (float x = -2.8f; x <= 2.81f; x += 1.12f)
            {
                AlleyKit.Box("Fence_Post", V(x, LowWallHeight + 0.75f, wallFace + 0.4f), V(0.05f, 1.3f, 0.05f), Mat.DarkMetal, arch);
            }
            for (int i = 0; i < 4; i++)
            {
                AlleyKit.Box("Fence_Wire", V(0f, LowWallHeight + 0.35f + i * 0.28f, wallFace + 0.4f), V(HalfWidth * 2f, 0.015f, 0.015f), Mat.Pipe, arch);
            }
            // Side walls end in a pilaster at the dead end.
            AlleyKit.Box("DeadEnd_PilasterL", V(In(-1, 0.25f), WallHeight * 0.5f, wallFace - 0.25f), V(0.5f, WallHeight, 0.5f), Mat.Brick, arch);
            AlleyKit.Box("DeadEnd_PilasterR", V(In(1, 0.25f), WallHeight * 0.5f, wallFace - 0.25f), V(0.5f, WallHeight, 0.5f), Mat.Brick, arch);

            // The roll-up gate in the middle of the wall.
            ShutterOnDeadEnd();

            // Neon: a pink "BAR" sign above the gate and a small cyan "OPEN" beside it, each a dark board with glowing tube letters.
            float signZ = wallFace - 0.05f;
            AlleyKit.Box("NeonBar_Board", V(0f, 3.65f, signZ), V(2.2f, 0.9f, 0.08f), Mat.SignBoard, arch);
            AlleyKit.Decal("NeonBar_Face", V(0f, 3.65f, signZ - 0.042f), new Vector2(2.1f, 0.8f), V(0f, 0f, -1f), 0f, NeonSignMaterial("M_Neon_Bar", "BAR", 192, 96, new Color(1f, 0.2f, 0.6f), 2.6f), arch);
            AlleyKit.Box("NeonOpen_Board", V(-2.05f, 2.35f, signZ), V(1.3f, 0.55f, 0.08f), Mat.SignBoard, arch);
            AlleyKit.Decal("NeonOpen_Face", V(-2.05f, 2.35f, signZ - 0.042f), new Vector2(1.25f, 0.5f), V(0f, 0f, -1f), 0f, NeonSignMaterial("M_Neon_Open", "OPEN", 256, 96, new Color(0.15f, 0.85f, 1f), 2.4f), arch);
            AlleyKit.PointLight("Light_Neon", V(0f, 3.4f, signZ - 1.1f), new Color(0.95f, 0.25f, 0.65f), 4.5f * LightScale, 10f, lights);
            AlleyKit.PointLight("Light_NeonCyan", V(-1.9f, 2.5f, signZ - 1.2f), new Color(0.15f, 0.8f, 1f), 2.6f * LightScale, 7f, lights);
            AlleyKit.Halo("Halo_Neon", V(0f, 3.65f, signZ - 0.3f), new Color(1f, 0.3f, 0.7f, 0.55f), 4.6f, lampGroup);
            AlleyKit.Halo("Halo_NeonCyan", V(-2.05f, 2.35f, signZ - 0.3f), new Color(0.2f, 0.85f, 1f, 0.45f), 2.8f, lampGroup);
            RoadReflection("Reflect_Neon", 0f, signZ - 1.0f, new Color(1f, 0.25f, 0.65f, 0.26f), 1.4f, 3.6f);
        }

        private static void ShutterOnDeadEnd()
        {
            float z = HalfLength - 0.04f;
            const float width = 2.6f;
            const float height = 2.6f;
            float bottom = CurbHeight;
            AlleyKit.Box("DeadEndGate_Slab", V(0f, bottom + height * 0.5f, z), V(width, height, 0.1f), Mat.Shutter, arch);
            for (float y = bottom + 0.15f; y < bottom + height - 0.05f; y += 0.18f)
            {
                AlleyKit.Box("DeadEndGate_Slat", V(0f, y, z - 0.05f), V(width, 0.07f, 0.035f), Mat.DoorSteel, arch);
            }
            AlleyKit.Box("DeadEndGate_Housing", V(0f, bottom + height + 0.16f, z - 0.1f), V(width + 0.24f, 0.32f, 0.34f), Mat.DarkMetal, arch);
            AlleyKit.Box("DeadEndGate_RailA", V(-width * 0.5f - 0.07f, bottom + height * 0.5f, z - 0.05f), V(0.08f, height, 0.2f), Mat.DarkMetal, arch);
            AlleyKit.Box("DeadEndGate_RailB", V(width * 0.5f + 0.07f, bottom + height * 0.5f, z - 0.05f), V(0.08f, height, 0.2f), Mat.DarkMetal, arch);
            // A caged bulb beside the gate.
            AlleyKit.Box("DeadEndBulb_Base", V(1.9f, 3.0f, z - 0.05f), V(0.14f, 0.14f, 0.1f), Mat.LampMetal, lampGroup);
            AlleyKit.Sphere("DeadEndBulb", V(1.9f, 3.0f, z - 0.17f), V(0.15f, 0.15f, 0.15f), Mat.BulbWarm, lampGroup);
            AlleyKit.Halo("Halo_DeadEndBulb", V(1.9f, 3.0f, z - 0.3f), new Color(1f, 0.7f, 0.35f, 0.5f), 1.3f, lampGroup);
        }

        // The entrance end (behind the camera at the start, in view when the spared thief runs away): a low wall and the glow of a street.
        private static void BuildEntranceEnd()
        {
            float wallFace = -HalfLength;
            AlleyKit.Box("Entrance_Cap", V(0f, LowWallHeight + 0.06f, wallFace - 0.45f), V(HalfWidth * 2f, 0.12f, 1.1f), Mat.Concrete, arch);
            AlleyKit.Box("Entrance_PilasterL", V(In(-1, 0.25f), WallHeight * 0.5f, wallFace + 0.25f), V(0.5f, WallHeight, 0.5f), Mat.Brick, arch);
            AlleyKit.Box("Entrance_PilasterR", V(In(1, 0.25f), WallHeight * 0.5f, wallFace + 0.25f), V(0.5f, WallHeight, 0.5f), Mat.Brick, arch);

            // A hazy night street: bokeh lights and a bright haze, painted onto a big flat sheet standing behind the wall.
            Texture2D street = AlleyKit.Picture("T_Look_StreetGlow.png", AlleyKit.PictureUse.Sprite, delegate { return AlleyTextureFactory.StreetGlow(256, 256, 77); });
            Material streetMaterial = AlleyKit.Sprite("M_StreetGlow", street, new Color(1f, 1f, 1f, 1f));
            AlleyKit.Decal("StreetBackdrop", V(0f, 13f, wallFace - 20f), new Vector2(110f, 44f), V(0f, 0f, 1f), 0f, streetMaterial, backdrop);
            AlleyKit.Halo("StreetLamp_HaloA", V(-2.2f, LowWallHeight + 1.4f, wallFace - 9f), new Color(1f, 0.7f, 0.35f, 0.7f), 3.6f, backdrop, true);
            AlleyKit.Halo("StreetLamp_HaloB", V(2.6f, LowWallHeight + 3.2f, wallFace - 14f), new Color(0.6f, 0.82f, 1f, 0.6f), 3.0f, backdrop, true);
        }

        // ------------------------------------------------------------------ the city behind the dead end

        private static void BuildBackdrop()
        {
            // The coloured window pictures: warm, cool and mixed. Each is a 16 by 20 pixel grid of glass cells, some of them lit.
            AlleyTextureFactory.Image colorA, emissionA, colorB, emissionB, colorC, emissionC;
            AlleyTextureFactory.CurtainWall(256, 512, 31, out colorA, out emissionA);
            AlleyTextureFactory.CurtainWall(256, 512, 47, out colorB, out emissionB);
            AlleyTextureFactory.CurtainWall(256, 512, 63, out colorC, out emissionC);
            Texture2D[] skin =
            {
                AlleyKit.Picture("T_Look_Tower0_Color.png", AlleyKit.PictureUse.Surface, delegate { return colorA; }),
                AlleyKit.Picture("T_Look_Tower1_Color.png", AlleyKit.PictureUse.Surface, delegate { return colorB; }),
                AlleyKit.Picture("T_Look_Tower2_Color.png", AlleyKit.PictureUse.Surface, delegate { return colorC; })
            };
            Texture2D[] glow =
            {
                AlleyKit.Picture("T_Look_Tower0_Glow.png", AlleyKit.PictureUse.Emission, delegate { return emissionA; }),
                AlleyKit.Picture("T_Look_Tower1_Glow.png", AlleyKit.PictureUse.Emission, delegate { return emissionB; }),
                AlleyKit.Picture("T_Look_Tower2_Glow.png", AlleyKit.PictureUse.Emission, delegate { return emissionC; })
            };

            // x, z (centre), width, height, depth, picture, cyan LED edges (0 or 1), red beacon on top (0 or 1)
            float[,] towers =
            {
                { -5.5f, 17.5f, 8.0f, 14.0f, 6f, 0f, 0f, 0f },
                { 5.5f, 18.0f, 9.0f, 11.0f, 6f, 2f, 0f, 0f },
                { -16.0f, 22.0f, 12.0f, 24.0f, 8f, 1f, 1f, 0f },
                { 15.0f, 24.0f, 12.0f, 30.0f, 8f, 0f, 0f, 1f },
                { -2.0f, 34.0f, 14.0f, 52.0f, 10f, 1f, 1f, 1f },
                { 12.0f, 42.0f, 16.0f, 68.0f, 12f, 2f, 1f, 0f },
                { -24.0f, 40.0f, 14.0f, 44.0f, 10f, 0f, 0f, 0f },
                { 0.0f, 64.0f, 34.0f, 96.0f, 14f, 1f, 0f, 1f }
            };

            for (int i = 0; i < towers.GetLength(0); i++)
            {
                float x = towers[i, 0], z = towers[i, 1], w = towers[i, 2], h = towers[i, 3], d = towers[i, 4];
                int pic = (int)towers[i, 5];
                // One picture is 256 by 512 pixels = 21 by 32 cells; a cell is about 1.2 m wide and 1.2 m tall, so a window looks like a window.
                Material tower = AlleyKit.LitMapped("M_Backdrop_" + i, new Color(0.75f, 0.82f, 1f), 0.45f, 0f, skin[pic], glow[pic], new Color(0.85f, 0.85f, 0.85f), new Vector2(w / 25.6f, h / 38f));
                AlleyKit.Box("Tower_" + i, V(x, h * 0.5f, z), V(w, h, d), tower, backdrop);

                float frontZ = z - d * 0.5f - 0.05f;
                if (towers[i, 6] > 0.5f)
                {
                    // Cyan LED strips up the front edges, like the tower in the second photo.
                    AlleyKit.Box("Tower_LedA_" + i, V(x - w * 0.5f + 0.25f, h * 0.5f, frontZ), V(0.3f, h, 0.1f), Mat.NeonCyan, backdrop);
                    AlleyKit.Box("Tower_LedB_" + i, V(x + w * 0.5f - 0.25f, h * 0.5f, frontZ), V(0.3f, h, 0.1f), Mat.NeonCyan, backdrop);
                    AlleyKit.Box("Tower_LedTop_" + i, V(x, h - 0.3f, frontZ), V(w, 0.25f, 0.1f), Mat.NeonCyan, backdrop);
                }
                if (towers[i, 7] > 0.5f)
                {
                    AlleyKit.Sphere("Tower_Beacon_" + i, V(x + w * 0.3f, h + 0.5f, z), V(0.6f, 0.6f, 0.6f), Mat.Beacon, backdrop);
                    AlleyKit.Halo("Tower_BeaconHalo_" + i, V(x + w * 0.3f, h + 0.5f, z - 0.5f), new Color(1f, 0.15f, 0.12f, 0.75f), 4.5f, backdrop);
                }
            }

            // The nearest building shows a lit shop sign just behind the wall.
            AlleyKit.Box("Shop_Sign_Board", V(-5.5f, 6.5f, 14.45f), V(3.8f, 1.05f, 0.1f), Mat.SignBoard, backdrop);
            AlleyKit.Decal("Shop_Sign_Face", V(-5.5f, 6.5f, 14.395f), new Vector2(3.6f, 0.95f), V(0f, 0f, -1f), 0f, NeonSignMaterial("M_Neon_Cafe", "CAFE", 256, 96, new Color(1f, 0.42f, 0.14f), 3f), backdrop);
            AlleyKit.Halo("Shop_Sign_Halo", V(-5.5f, 6.5f, 14.0f), new Color(1f, 0.6f, 0.25f, 0.5f), 7f, backdrop);

            // The glow of the street beyond: big soft sprites standing behind the dead end. They are the lit haze that makes the far
            // end of the alley brighter than the near end. Unlit, so they stay put whatever the camera does.
            Texture2D soft = AlleyKit.Picture("T_Look_GlowSoft.png", AlleyKit.PictureUse.Sprite, delegate { return AlleyTextureFactory.GlowSoft(128); });
            AlleyKit.Decal("StreetGlow_Warm", V(-3f, 7f, 15.5f), new Vector2(26f, 14f), V(0f, 0f, -1f), 0f, AlleyKit.Sprite("M_HazeGlowWarm", soft, new Color(1f, 0.62f, 0.3f, 0.3f)), backdrop);
            AlleyKit.Decal("StreetGlow_Cyan", V(4f, 9f, 16f), new Vector2(24f, 18f), V(0f, 0f, -1f), 0f, AlleyKit.Sprite("M_HazeGlowCyan", soft, new Color(0.2f, 0.7f, 1f, 0.26f)), backdrop);
            // A veil of mist inside the alley itself, near the far end, so the end looks hazier than the middle.
            AlleyKit.Decal("EndMist", V(0f, 4.2f, HalfLength - 1.4f), new Vector2(9f, 11f), V(0f, 0f, -1f), 0f, AlleyKit.Sprite("M_EndMist", soft, new Color(0.3f, 0.6f, 0.75f, 0.28f)), backdrop);
            AlleyKit.Decal("StreetGlow_Floor", V(0f, 1.2f, 13.2f), new Vector2(7f, 5f), V(0f, 0f, -1f), 0f, AlleyKit.Sprite("M_HazeGlowLow", soft, new Color(0.45f, 0.75f, 0.9f, 0.3f)), backdrop);

            // A cool light at the entrance end washes the first metres of wall.
            AlleyKit.PointLight("Light_Entrance", V(0f, 3f, -HalfLength + 1.5f), new Color(0.4f, 0.55f, 1f), 3f * LightScale, 9f, backdrop);
        }
    }
}
