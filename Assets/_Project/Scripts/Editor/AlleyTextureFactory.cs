using UnityEngine;

namespace ApexSingularity.EditorTools
{
    /// <summary>
    /// Paints the small textures the alley dressing needs (puddles, cracks, grime streaks, windows, neon text, posters and so on).
    /// Why code and not downloads: every picture here is made by us, so there is nothing to license, nothing to download and nothing
    /// big to put in Git. Each function returns plain pixel arrays and knows nothing about Unity assets, so it is easy to test.
    /// AlleyMaterials turns the pixels into PNG files and materials.
    /// Pixel rows go from the BOTTOM up, like Unity textures (index = y * width + x).
    /// </summary>
    public static class AlleyTextureFactory
    {
        public struct Image
        {
            public int width;
            public int height;
            public Color32[] pixels;
        }

        // ------------------------------------------------------------------ tiny toolbox

        private static float Sat(float v)
        {
            return v < 0f ? 0f : (v > 1f ? 1f : v);
        }

        private static float Mix(float a, float b, float t)
        {
            return a + (b - a) * t;
        }

        /// <summary>Smooth 0 to 1 ramp between two edges (the shader "smoothstep").</summary>
        private static float Ramp(float edge0, float edge1, float v)
        {
            float t = Sat((v - edge0) / (edge1 - edge0));
            return t * t * (3f - 2f * t);
        }

        private static byte B(float v)
        {
            return (byte)Mathf.RoundToInt(Sat(v) * 255f);
        }

        private static Color32 C(float r, float g, float b, float a)
        {
            return new Color32(B(r), B(g), B(b), B(a));
        }

        private static float Hash01(int x, int y, int seed)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + y * 668265263 + seed * 1274126177);
                h = (h ^ (h >> 13)) * 1274126177u;
                h ^= h >> 16;
                return (h & 0xFFFFFFu) / 16777216f;
            }
        }

        private static int Wrap(int v, int period)
        {
            if (period <= 0) return v;
            int r = v % period;
            return r < 0 ? r + period : r;
        }

        /// <summary>Smooth value noise, 0 to 1. With a period above 0 the pattern repeats seamlessly every "period" lattice cells.</summary>
        public static float Noise(float x, float y, int seed, int period)
        {
            int xi = Mathf.FloorToInt(x);
            int yi = Mathf.FloorToInt(y);
            float tx = x - xi;
            float ty = y - yi;
            tx = tx * tx * (3f - 2f * tx);
            ty = ty * ty * (3f - 2f * ty);
            float a = Hash01(Wrap(xi, period), Wrap(yi, period), seed);
            float b = Hash01(Wrap(xi + 1, period), Wrap(yi, period), seed);
            float c = Hash01(Wrap(xi, period), Wrap(yi + 1, period), seed);
            float d = Hash01(Wrap(xi + 1, period), Wrap(yi + 1, period), seed);
            return Mix(Mix(a, b, tx), Mix(c, d, tx), ty);
        }

        /// <summary>Layered noise, 0 to 1 (about). Tiles seamlessly when basePeriod is above 0 (the period doubles with every layer).</summary>
        public static float Fbm(float x, float y, int octaves, int seed, int basePeriod)
        {
            float sum = 0f;
            float amp = 0.5f;
            float norm = 0f;
            float fx = x;
            float fy = y;
            int period = basePeriod;
            for (int i = 0; i < octaves; i++)
            {
                sum += amp * Noise(fx, fy, seed + i * 31, period);
                norm += amp;
                amp *= 0.5f;
                fx *= 2f;
                fy *= 2f;
                if (period > 0) period *= 2;
            }
            return sum / norm;
        }

        private static Image NewImage(int w, int h)
        {
            Image image = new Image();
            image.width = w;
            image.height = h;
            image.pixels = new Color32[w * h];
            return image;
        }

        private static void Fill(Image image, Color32 color)
        {
            for (int i = 0; i < image.pixels.Length; i++) image.pixels[i] = color;
        }

        private static void FillRect(Image image, int x0, int y0, int x1, int y1, Color32 color)
        {
            if (x0 < 0) x0 = 0;
            if (y0 < 0) y0 = 0;
            if (x1 > image.width) x1 = image.width;
            if (y1 > image.height) y1 = image.height;
            for (int y = y0; y < y1; y++)
            {
                for (int x = x0; x < x1; x++) image.pixels[y * image.width + x] = color;
            }
        }

        // Same as FillRect but the rectangle wraps around the edges, so a tile stays seamless.
        private static void FillRectWrapped(Image image, int x0, int y0, int x1, int y1, Color32 color)
        {
            for (int y = y0; y < y1; y++)
            {
                for (int x = x0; x < x1; x++) image.pixels[Wrap(y, image.height) * image.width + Wrap(x, image.width)] = color;
            }
        }

        // ------------------------------------------------------------------ glows (sprites)

        /// <summary>A soft round glow. White, only the alpha changes. Tinted by the material.</summary>
        public static Image GlowSoft(int size)
        {
            Image image = NewImage(size, size);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f) / size * 2f - 1f;
                    float dy = (y + 0.5f) / size * 2f - 1f;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Pow(Sat(1f - d), 2.2f);
                    image.pixels[y * size + x] = C(1f, 1f, 1f, a);
                }
            }
            return image;
        }

        /// <summary>A glow with a bright core and four thin streaks, the "star" a camera lens draws around a bright lamp.</summary>
        public static Image GlowStar(int size)
        {
            Image image = NewImage(size, size);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f) / size * 2f - 1f;
                    float dy = (y + 0.5f) / size * 2f - 1f;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float core = Mathf.Pow(Sat(1f - d * 1.5f), 2.4f);
                    float halo = 0.28f * Mathf.Pow(Sat(1f - d), 2.0f);
                    float streakH = Mathf.Pow(Sat(1f - Mathf.Abs(dx)), 1.7f) * Mathf.Exp(-Mathf.Abs(dy) * 46f);
                    float streakV = Mathf.Pow(Sat(1f - Mathf.Abs(dy)), 1.7f) * Mathf.Exp(-Mathf.Abs(dx) * 46f);
                    float rx = (dx + dy) * 0.7071f;
                    float ry = (dx - dy) * 0.7071f;
                    float diag = 0.35f * (Mathf.Pow(Sat(1f - Mathf.Abs(rx)), 3f) * Mathf.Exp(-Mathf.Abs(ry) * 45f)
                                         + Mathf.Pow(Sat(1f - Mathf.Abs(ry)), 3f) * Mathf.Exp(-Mathf.Abs(rx) * 45f));
                    float a = Sat(Mathf.Max(Mathf.Max(core, halo), Mathf.Max(0.55f * Mathf.Max(streakH, streakV), diag)));
                    image.pixels[y * size + x] = C(1f, 1f, 1f, a);
                }
            }
            return image;
        }


        // ------------------------------------------------------------------ rain and water

        /// <summary>One rain streak: thin, soft at the sides, fading in and out along its length (a drop caught in motion blur). White, alpha only.</summary>
        public static Image RainStreak(int w, int h)
        {
            Image image = NewImage(w, h);
            for (int y = 0; y < h; y++)
            {
                float v = (y + 0.5f) / h;
                float along = Mathf.Pow(Mathf.Sin(Mathf.PI * v), 0.7f);
                // The head of the streak (the falling end, the bottom of the picture) is a little brighter than the tail.
                along *= 0.55f + 0.45f * (1f - v);
                for (int x = 0; x < w; x++)
                {
                    float u = (x + 0.5f) / w;
                    float across = Mathf.Exp(-Mathf.Pow((u - 0.5f) / 0.17f, 2f));
                    image.pixels[y * w + x] = C(1f, 1f, 1f, across * along);
                }
            }
            return image;
        }

        /// <summary>
        /// A rain streak with a hard bright core (patch 27). The old streak was a soft glow that all but vanished at normal screen sizes.
        /// This one has a crisp thin line that fades along its length and ends in a rounded, brighter head at the bottom, like the
        /// streaks in the reference stills. White, alpha only.
        /// </summary>
        public static Image RainStreakCrisp(int w, int h)
        {
            Image image = NewImage(w, h);
            for (int y = 0; y < h; y++)
            {
                float v = (y + 0.5f) / h;                       // 0 = head (the falling end), 1 = tail
                float tail = Ramp(1f, 0.3f, v);                 // fades in over most of the length
                float cap = Ramp(0f, 0.05f, v);                 // rounded head
                float brightness = 0.7f + 0.3f * (1f - v);
                for (int x = 0; x < w; x++)
                {
                    float u = Mathf.Abs((x + 0.5f) / w - 0.5f) / 0.2f;
                    float across = Mathf.Exp(-u * u * u);       // flat top, quick edge: a line, not a glow
                    image.pixels[y * w + x] = C(1f, 1f, 1f, across * tail * cap * brightness);
                }
            }
            return image;
        }

        /// <summary>
        /// A droplet thrown up by a splash (patch 28): a bright round head at the bottom of the picture with a short fading tail above it.
        /// In a stretched particle the bottom is the end that leads, so a flying droplet is a round dot with a little streak behind it, like
        /// the white specks in the second reference still. White, alpha only.
        /// </summary>
        public static Image Speck(int w, int h)
        {
            Image image = NewImage(w, h);
            float cx = w * 0.5f;
            float headY = w * 0.5f;
            float radius = w * 0.42f;
            for (int y = 0; y < h; y++)
            {
                float py = y + 0.5f;
                for (int x = 0; x < w; x++)
                {
                    float dx = x + 0.5f - cx;
                    float dy = py - headY;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float dot = 1f - Ramp(radius * 0.55f, radius, d);
                    float tailAlong = py > headY ? 1f - Ramp(headY, h, py) : 0f;
                    float tailAcross = 1f - Ramp(0f, radius * 0.6f, Mathf.Abs(dx));
                    float tail = 0.5f * tailAlong * tailAcross;
                    image.pixels[y * w + x] = C(1f, 1f, 1f, Mathf.Max(dot, tail));
                }
            }
            return image;
        }

        /// <summary>
        /// One thin ripple ring where a drop hit the water (patch 27). A single ring, broken up so some stretches are bright and some
        /// nearly gone, with a faint second ring inside. The old picture was two even rings and looked like a target. White, alpha only.
        /// </summary>
        public static Image RingThin(int size)
        {
            Image image = NewImage(size, size);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f) / size * 2f - 1f;
                    float dy = (y + 0.5f) / size * 2f - 1f;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float angle = Mathf.Atan2(dy, dx);
                    float broken = 0.55f + 0.25f * Mathf.Sin(3f * angle + 1f) + 0.2f * Mathf.Sin(5f * angle + 2.3f);
                    float outer = (1f - Ramp(0f, 0.05f, Mathf.Abs(d - 0.84f))) * broken;
                    float broken2 = 0.5f + 0.3f * Mathf.Sin(2f * angle + 4f) + 0.2f * Mathf.Sin(6f * angle);
                    float inner = 0.16f * (1f - Ramp(0f, 0.04f, Mathf.Abs(d - 0.56f))) * broken2 * broken;   // patch 28: fainter and broken up, so it no longer reads as a target
                    float edge = 1f - Ramp(0.92f, 1f, d);
                    image.pixels[y * size + x] = C(1f, 1f, 1f, Mathf.Max(outer, inner) * edge);
                }
            }
            return image;
        }

        /// <summary>
        /// A drop landing on wet ground, seen from the side (patch 27): a thin bowl of water thrown up with a jagged rim, a bright base and
        /// a few droplets above the points, like the crowns in the third reference still. The splash stands on the middle line of the
        /// picture and uses only the TOP half, so a billboard centred on the point of impact has its base on the ground. White, alpha only.
        /// </summary>
        public static Image SplashCrown(int size)
        {
            Image image = NewImage(size, size);
            const int spikes = 7;
            float[] sx = new float[spikes];
            float[] sh = new float[spikes];
            for (int k = 0; k < spikes; k++)
            {
                sx[k] = ((k + 0.5f) / spikes * 2f - 1f) * 0.8f + (Hash01(k, 3, 11) - 0.5f) * 0.08f;
                sh[k] = 0.16f + 0.24f * Hash01(k, 9, 11);
            }

            for (int y = 0; y < size; y++)
            {
                float ny = ((y + 0.5f) - size * 0.5f) / (size * 0.5f);   // 0 at the ground, 1 at the top of the picture
                if (ny < 0f) continue;
                for (int x = 0; x < size; x++)
                {
                    float nx = (x + 0.5f) / size * 2f - 1f;
                    float ax = Mathf.Abs(nx);

                    // The rim: level, with a point at every spike.
                    float rim = 0.4f;
                    for (int k = 0; k < spikes; k++)
                    {
                        float tri = Mathf.Max(0f, 1f - Mathf.Abs(nx - sx[k]) / 0.12f);
                        tri = Mathf.Sqrt(tri);   // chunky teeth with a rounded point, not hair-thin needles
                        rim = Mathf.Max(rim, 0.4f + sh[k] * tri);
                    }

                    // The bowl is narrow at the ground and opens out toward the top.
                    float halfWidth = Mathf.Min(0.9f, 0.3f + 0.62f * Mathf.Pow(Mathf.Min(1f, ny / 0.9f), 0.7f));
                    float alpha = 0f;
                    if (ny <= rim && ax <= halfWidth) alpha = 0.12f;                                   // the thin sheet (patch 28: much fainter, it was a grey slab)
                    if (ny <= rim) alpha = Mathf.Max(alpha, 0.85f * Mathf.Exp(-Mathf.Pow((ax - halfWidth) / 0.05f, 2f)));   // the walls, seen edge on
                    if (ax <= halfWidth + 0.04f) alpha = Mathf.Max(alpha, 0.8f * Mathf.Exp(-Mathf.Pow((ny - rim) / 0.03f, 2f)));  // the jagged rim
                    if (ny < 0.06f) alpha = Mathf.Max(alpha, 0.5f * (1f - ny / 0.06f) * (1f - Ramp(0.4f, 0.62f, ax)));  // where it meets the water (soft)

                    // Droplets thrown off the points.
                    for (int k = 0; k < spikes; k++)
                    {
                        if ((k & 1) == 1) continue;
                        float top = 0.4f + sh[k] + 0.08f + 0.1f * Hash01(k, 5, 11);
                        float ddx = nx - sx[k] * 1.05f;
                        float ddy = (ny - top) * 1f;
                        float dd = Mathf.Sqrt(ddx * ddx + ddy * ddy);
                        alpha = Mathf.Max(alpha, 1f - Ramp(0.02f, 0.045f, dd));
                    }
                    alpha *= 1f - Ramp(0.93f, 1f, ax);
                    alpha *= 1f - Ramp(0.96f, 1f, ny);
                    // Patch 28: the thin sheet is teal like the water in the third still, the rim and the walls are white.
                    float white = Sat((alpha - 0.18f) / 0.6f);
                    image.pixels[y * size + x] = C(Mix(0.42f, 1f, white), Mix(0.74f, 1f, white), Mix(0.78f, 1f, white), alpha);
                }
            }
            return image;
        }

        /// <summary>
        /// The thin jet of water that jumps up after a drop hits a puddle, with a round head on top and a small drop above it (the pin
        /// shapes in the third reference still). Only the TOP half is painted (the base is on the middle line), like SplashCrown.
        /// The picture is tall and narrow so that it is not stretched when it is used. White, alpha only.
        /// </summary>
        public static Image SplashJet(int w, int h)
        {
            Image image = NewImage(w, h);
            float baseline = h * 0.5f;
            float cx = w * 0.5f;
            float headY = baseline + (h * 0.5f) * 0.72f;      // centre of the round head, in pixels
            float headR = w * 0.26f;
            float topDropY = baseline + (h * 0.5f) * 0.93f;
            float topDropR = w * 0.07f;
            for (int y = 0; y < h; y++)
            {
                if (y < baseline) continue;
                float up = (y + 0.5f - baseline) / (h * 0.5f);     // 0 at the ground, 1 at the top
                for (int x = 0; x < w; x++)
                {
                    float px = x + 0.5f - cx;
                    float alpha = 0f;

                    // The stem: thin, a little wider at the foot.
                    if (y + 0.5f < headY)
                    {
                        float stem = w * (0.07f + 0.1f * Mathf.Pow(1f - up, 4f));
                        alpha = 0.75f * (1f - Ramp(stem * 0.7f, stem, Mathf.Abs(px)));
                    }

                    // The round head, brighter on one side like a wet highlight.
                    float hx = px, hy = y + 0.5f - headY;
                    float hd = Mathf.Sqrt(hx * hx + hy * hy);
                    float ball = 1f - Ramp(headR - 1.2f, headR, hd);
                    float light = 0.8f + 0.2f * Mathf.Clamp01(1f - Mathf.Sqrt((hx + headR * 0.35f) * (hx + headR * 0.35f) + (hy - headR * 0.35f) * (hy - headR * 0.35f)) / headR);
                    alpha = Mathf.Max(alpha, 0.95f * ball * light);

                    // A small drop above it.
                    float tx = px - w * 0.04f, ty = y + 0.5f - topDropY;
                    alpha = Mathf.Max(alpha, 1f - Ramp(topDropR - 1f, topDropR, Mathf.Sqrt(tx * tx + ty * ty)));

                    // The water gathering at the foot: a thin flat disc.
                    float fx = px / (w * 0.42f), fy = (y + 0.5f - baseline) / (h * 0.5f * 0.07f);
                    float fd = Mathf.Sqrt(fx * fx + fy * fy);
                    alpha = Mathf.Max(alpha, 0.7f * (1f - Ramp(0.7f, 1f, fd)));

                    // Patch 28: teal stem, white highlight on the head and the small drop.
                    float tone = 0.3f + 0.7f * Mathf.Max(ball * light > 0.05f ? light * light : 0f, 1f - Ramp(topDropR - 1f, topDropR, Mathf.Sqrt(tx * tx + ty * ty)));
                    image.pixels[y * w + x] = C(Mix(0.42f, 1f, tone), Mix(0.74f, 1f, tone), Mix(0.78f, 1f, tone), alpha);
                }
            }
            return image;
        }

        /// <summary>A double ripple ring for puddles: two thin soft rings. White, alpha only.</summary>
        public static Image Ripple(int size)
        {
            Image image = NewImage(size, size);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f) / size * 2f - 1f;
                    float dy = (y + 0.5f) / size * 2f - 1f;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float outer = 1f - Ramp(0f, 0.09f, Mathf.Abs(d - 0.8f));
                    float inner = 0.7f * (1f - Ramp(0f, 0.08f, Mathf.Abs(d - 0.5f)));
                    float edge = 1f - Ramp(0.9f, 1f, d);
                    image.pixels[y * size + x] = C(1f, 1f, 1f, Mathf.Max(outer, inner) * edge);
                }
            }
            return image;
        }

        /// <summary>
        /// The mirror image of a lamp in a wet road: a soft spot that is long in one direction (the way you look down the alley).
        /// Brightest at the top (v = 1, the lamp end), fading to nothing, with a little broken-up shimmer. White, alpha only.
        /// </summary>
        public static Image ReflectionStreak(int w, int h, int seed)
        {
            Image image = NewImage(w, h);
            for (int y = 0; y < h; y++)
            {
                float v = (y + 0.5f) / h;
                for (int x = 0; x < w; x++)
                {
                    float u = (x + 0.5f) / w;
                    float across = Mathf.Exp(-Mathf.Pow((u - 0.5f) / 0.2f, 2f));
                    float along = Mathf.Pow(v, 1.3f) * (1f - Ramp(0.9f, 1f, v));
                    // The ripples break the mirror into short bright dashes.
                    float shimmer = 0.55f + 0.45f * Noise(x * 0.35f, y * 0.09f, seed, 0);
                    image.pixels[y * w + x] = C(1f, 1f, 1f, across * along * shimmer);
                }
            }
            return image;
        }

        /// <summary>
        /// The night sky as a lat-long panorama (for a Panoramic skybox): navy overhead, a teal city glow at the horizon, and
        /// stormy clouds lit from below, like the sky in the references. The left and right edges meet without a seam.
        /// </summary>
        public static Image SkyPanorama(int w, int h, int seed)
        {
            Image image = NewImage(w, h);
            for (int y = 0; y < h; y++)
            {
                float v = (y + 0.5f) / h;
                float elevation = (v - 0.5f) * Mathf.PI;                 // radians, 0 = the horizon
                float up = Sat(elevation / (Mathf.PI * 0.5f));           // 0 at the horizon, 1 straight up
                for (int x = 0; x < w; x++)
                {
                    float u = (x + 0.5f) / w;
                    float rt = Mix(0.012f, 0.004f, Mathf.Pow(up, 0.5f));
                    float gt = Mix(0.05f, 0.012f, Mathf.Pow(up, 0.45f));
                    float bt = Mix(0.1f, 0.034f, Mathf.Pow(up, 0.4f));
                    float glow = 0.75f * Mathf.Pow(1f - up, 4.5f);
                    float r = rt + 0.05f * glow + 0.1f * glow;
                    float g = gt + 0.15f * glow;
                    float b = bt + 0.22f * glow;

                    // Clouds: noise sampled on a circle so the picture wraps around.
                    float angle = u * 6.2831853f;
                    float ca = Mathf.Cos(angle) * 2.4f + up * 5.5f + 10f;
                    float cb = Mathf.Sin(angle) * 2.4f + up * 3.4f + 20f;
                    float n = Noise(ca, cb, seed, 0) * 0.5f + Noise(ca * 2.1f + 7f, cb * 2.1f + 3f, seed + 1, 0) * 0.3f + Noise(ca * 4.3f, cb * 4.3f + 11f, seed + 2, 0) * 0.2f;
                    float cloud = Ramp(0.42f, 0.72f, n) * (0.4f + 0.6f * (1f - up));
                    // Cloud tops are dark, the undersides catch the glow of the city.
                    float lit = 0.35f + 0.65f * Mathf.Pow(1f - up, 1.4f);
                    r = Mix(r, 0.035f + 0.07f * lit, cloud * 0.8f);
                    g = Mix(g, 0.075f + 0.15f * lit, cloud * 0.8f);
                    b = Mix(b, 0.125f + 0.2f * lit, cloud * 0.8f);
                    if (elevation < 0f) { r *= 0.5f; g *= 0.5f; b *= 0.5f; }
                    image.pixels[y * w + x] = C(r, g, b, 1f);
                }
            }
            return image;
        }

        // ------------------------------------------------------------------ ground

        /// <summary>
        /// An irregular puddle: a few overlapping lobes with a wobbly edge. White, only the alpha is the shape.
        /// The material makes it dark and glossy, and the gloss is what reflects the lamps.
        /// </summary>
        public static Image PuddleMask(int size, int seed)
        {
            Image image = NewImage(size, size);
            float[] cx = new float[4];
            float[] cy = new float[4];
            float[] cr = new float[4];
            for (int i = 0; i < 4; i++)
            {
                cx[i] = (Hash01(i, 1, seed) - 0.5f) * 0.55f;
                cy[i] = (Hash01(i, 2, seed) - 0.5f) * 0.55f;
                cr[i] = 0.34f + 0.26f * Hash01(i, 3, seed);
            }

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = (x + 0.5f) / size * 2f - 1f;
                    float v = (y + 0.5f) / size * 2f - 1f;
                    // Warp the position a little so the edge is never a clean oval.
                    float wu = u + (Fbm(u * 2.3f + 11f, v * 2.3f + 5f, 3, seed + 7, 0) - 0.5f) * 0.45f;
                    float wv = v + (Fbm(u * 2.3f + 3f, v * 2.3f + 19f, 3, seed + 9, 0) - 0.5f) * 0.45f;
                    float best = 0f;
                    for (int i = 0; i < 4; i++)
                    {
                        float dx = wu - cx[i];
                        float dy = wv - cy[i];
                        float d = Mathf.Sqrt(dx * dx + dy * dy) / cr[i];
                        best = Mathf.Max(best, 1f - Ramp(0.55f, 1.0f, d));
                    }
                    // Fade to nothing at the border of the picture so no square edge can show.
                    float border = 1f - Ramp(0.78f, 0.98f, Mathf.Max(Mathf.Abs(u), Mathf.Abs(v)));
                    float a = Sat(best) * border;
                    image.pixels[y * size + x] = C(1f, 1f, 1f, a);
                }
            }
            return image;
        }

        /// <summary>
        /// Dirt for the ground: slab joints, cracks, oily stains and grit. Dark colour, the alpha holds the pattern.
        /// One picture covers a square of the alley floor (the dressing puts four of them in a row).
        /// </summary>
        public static Image GroundGrime(int size, int seed)
        {
            Image image = NewImage(size, size);
            float[] alpha = new float[size * size];

            // Oily stains and darker patches.
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float n1 = Fbm(x / (float)size * 3.2f + 4f, y / (float)size * 3.2f + 9f, 4, seed + 1, 0);
                    float n2 = Fbm(x / (float)size * 6.5f + 13f, y / (float)size * 6.5f + 2f, 3, seed + 2, 0);
                    float stain = Ramp(0.56f, 0.78f, n1) * 0.26f + Ramp(0.63f, 0.74f, n2) * 0.16f;
                    float grit = Hash01(x, y, seed + 3) > 0.985f ? 0.22f : 0f;
                    alpha[y * size + x] = Sat(stain + grit);
                }
            }

            // Slab joints: straight seams that are broken in places and never perfectly even.
            int seamsX = 2;
            int seamsY = 2;
            for (int i = 0; i < seamsX; i++)
            {
                float sx = size * (0.18f + 0.5f * i + 0.18f * Hash01(i, 11, seed));
                DrawSeam(alpha, size, sx, 0f, 0f, 1f, seed + 20 + i, 0.62f);
            }
            for (int i = 0; i < seamsY; i++)
            {
                float sy = size * (0.12f + 0.5f * i + 0.2f * Hash01(i, 12, seed));
                DrawSeam(alpha, size, 0f, sy, 1f, 0f, seed + 30 + i, 0.62f);
            }

            // Cracks: short wandering lines that sometimes branch.
            for (int i = 0; i < 7; i++)
            {
                float px = Hash01(i, 21, seed) * size;
                float py = Hash01(i, 22, seed) * size;
                float angle = Hash01(i, 23, seed) * 6.2831853f;
                int length = 50 + (int)(Hash01(i, 24, seed) * 150f);
                DrawCrack(alpha, size, px, py, angle, length, seed + 40 + i, 0.7f, 2);
            }

            for (int i = 0; i < alpha.Length; i++)
            {
                image.pixels[i] = C(0.012f, 0.014f, 0.022f, alpha[i]);
            }
            return image;
        }

        private static void Plot(float[] alpha, int size, int x, int y, float strength)
        {
            if (x < 0 || y < 0 || x >= size || y >= size) return;
            int index = y * size + x;
            if (strength > alpha[index]) alpha[index] = strength;
        }

        // A seam runs across the whole picture along (dirX, dirY), starting from (startX, startY).
        private static void DrawSeam(float[] alpha, int size, float startX, float startY, float dirX, float dirY, int seed, float strength)
        {
            for (int t = 0; t < size; t++)
            {
                float wobble = (Noise(t * 0.03f, 3f, seed, 0) - 0.5f) * 10f;
                float broken = Noise(t * 0.05f, 7f, seed + 1, 0);
                if (broken < 0.22f) continue; // a gap in the seam
                float x = startX + dirX * t + (dirX == 0f ? wobble : 0f);
                float y = startY + dirY * t + (dirY == 0f ? wobble : 0f);
                float width = 1.5f + 1.5f * Noise(t * 0.1f, 5f, seed + 2, 0);
                int ix = Mathf.RoundToInt(x);
                int iy = Mathf.RoundToInt(y);
                for (int k = -2; k <= 2; k++)
                {
                    float fall = 1f - Mathf.Abs(k) / (width + 0.5f);
                    if (fall <= 0f) continue;
                    if (dirX == 0f) Plot(alpha, size, ix + k, iy, strength * fall);
                    else Plot(alpha, size, ix, iy + k, strength * fall);
                }
            }
        }

        private static void DrawCrack(float[] alpha, int size, float x, float y, float angle, int length, int seed, float strength, int branchesLeft)
        {
            // The direction wanders around the starting direction but can never turn back on itself, so a crack never curls into a loop.
            float baseAngle = angle;
            for (int i = 0; i < length; i++)
            {
                float a = baseAngle + (Noise(i * 0.05f, 1f, seed, 0) - 0.5f) * 1.3f + (Noise(i * 0.4f, 9f, seed + 3, 0) - 0.5f) * 0.35f;
                x += Mathf.Cos(a) * 1.6f;
                y += Mathf.Sin(a) * 1.6f;
                float fade = 1f - i / (float)length * 0.6f;
                Plot(alpha, size, Mathf.RoundToInt(x), Mathf.RoundToInt(y), strength * fade);
                if (Hash01(i, 77, seed) > 0.5f) Plot(alpha, size, Mathf.RoundToInt(x) + 1, Mathf.RoundToInt(y), strength * fade * 0.5f);
                if (branchesLeft > 0 && i > 8 && Hash01(i, 88, seed) > 0.985f)
                {
                    float side = Hash01(i, 99, seed) > 0.5f ? 0.8f : -0.8f;
                    DrawCrack(alpha, size, x, y, a + side, (length - i) / 2 + 6, seed + i + 5, strength * 0.85f, branchesLeft - 1);
                }
            }
        }

        // ------------------------------------------------------------------ walls

        /// <summary>
        /// Dirty water streaks that run down a wall from a source (a window sill, a pipe bracket) and damp near the ground.
        /// Dark colour with an alpha pattern, laid over the brick as a decal.
        /// </summary>
        public static Image WallStreaks(int w, int h, int seed, float r, float g, float b, float damp)
        {
            Image image = NewImage(w, h);
            for (int y = 0; y < h; y++)
            {
                float down = 1f - y / (float)h; // 1 at the top of the picture, 0 at the bottom (y counts from the bottom)
                for (int x = 0; x < w; x++)
                {
                    float column = Ramp(0.46f, 0.82f, Noise(x * 0.09f, 0.5f, seed, 0)) * (0.35f + 0.65f * Noise(x * 0.55f, 4f, seed + 3, 0));
                    float vary = 0.55f + 0.45f * Noise(x * 0.3f, y * 0.025f + seed, seed + 5, 0);
                    float streak = column * Mathf.Pow(down, 0.8f) * vary;
                    float top = y > h - h / 14 ? 1.6f : 1f; // the source is darkest
                    float wet = Ramp(0.7f, 1.0f, 1f - down) * damp * (0.4f + 0.6f * Fbm(x * 0.03f, y * 0.03f, 3, seed + 8, 0));
                    float a = Sat(streak * top * 0.75f + wet);
                    // Fade at the left and right borders so the decal has no hard side edges.
                    float side = Ramp(0f, 0.08f, x / (float)w) * (1f - Ramp(0.92f, 1f, x / (float)w));
                    image.pixels[y * w + x] = C(r, g, b, a * side);
                }
            }
            return image;
        }

        /// <summary>One window picture: frame, glass and muntins. state 0 = dark reflective glass, 1 = warm lit, 2 = boarded up.</summary>
        public static Image Window(int w, int h, int seed, int state)
        {
            Image image = NewImage(w, h);
            Color32 frame = C(0.075f, 0.072f, 0.07f, 1f);
            Fill(image, frame);
            int fb = Mathf.Max(3, w / 14);
            int mullion = Mathf.Max(2, w / 28);
            int railY = (int)(h * 0.58f);
            for (int y = fb; y < h - fb; y++)
            {
                for (int x = fb; x < w - fb; x++)
                {
                    bool bar = Mathf.Abs(x - w / 2) < mullion || Mathf.Abs(y - railY) < mullion;
                    if (bar) continue;
                    float u = x / (float)w;
                    float v = y / (float)h;
                    float rn = Fbm(x * 0.05f, y * 0.05f, 3, seed, 0);
                    if (state == 1)
                    {
                        // Warm room light, a curtain on one side, a darker lower pane.
                        float curtain = u < 0.34f ? 0.45f + 0.2f * Mathf.Sin(x * 0.9f) : 1f;
                        float lum = (0.62f + 0.38f * rn) * curtain * (v < 0.58f ? 0.78f : 1f);
                        image.pixels[y * w + x] = C(1f * lum, 0.7f * lum, 0.38f * lum, 1f);
                    }
                    else if (state == 2)
                    {
                        float plank = (y / Mathf.Max(4, h / 9)) % 2 == 0 ? 0.9f : 1.1f;
                        float lum = (0.5f + 0.5f * rn) * plank;
                        image.pixels[y * w + x] = C(0.17f * lum, 0.115f * lum, 0.07f * lum, 1f);
                    }
                    else
                    {
                        // Dark glass with a cold sheen and a diagonal glint, like a window that reflects the neon.
                        float baseR = Mix(0.02f, 0.05f, v);
                        float baseG = Mix(0.035f, 0.1f, v);
                        float baseB = Mix(0.06f, 0.15f, v);
                        float glint = Sat(1f - Mathf.Abs((u - v * 0.7f) - 0.3f) / 0.13f) * 0.42f;
                        glint += Sat(1f - Mathf.Abs((u - v * 0.7f) - 0.62f) / 0.05f) * 0.2f;
                        float smudge = 0.8f + 0.4f * rn;
                        image.pixels[y * w + x] = C((baseR + glint * 0.35f) * smudge, (baseG + glint * 0.85f) * smudge, (baseB + glint) * smudge, 1f);
                    }
                }
            }
            return image;
        }

        /// <summary>
        /// A tile of building front for the high floors (6 m wide, 6 m tall, repeats seamlessly): brick or plaster with two floors of windows.
        /// Returns the colour picture and the emission picture (only the lit windows glow).
        /// </summary>
        public static void FacadeTile(int seed, float tintR, float tintG, float tintB, bool brick, float litChance, out Image color, out Image emission)
        {
            const int size = 512;
            color = NewImage(size, size);
            emission = NewImage(size, size);
            Fill(emission, C(0f, 0f, 0f, 1f));

            // The wall itself.
            for (int y = 0; y < size; y++)
            {
                int row = y / 8;
                for (int x = 0; x < size; x++)
                {
                    float soot = 0.62f + 0.5f * Fbm(x * (6f / size), y * (6f / size), 4, seed, 6);
                    float lum;
                    if (brick)
                    {
                        int offset = (row % 2) * 8;
                        int bx = (x + offset) / 16;
                        bool mortar = (y % 8 == 0) || ((x + offset) % 16 == 0);
                        float shade = 0.7f + 0.55f * Hash01(bx, row, seed + 2);
                        lum = mortar ? 0.38f : shade;
                    }
                    else
                    {
                        float fine = 0.88f + 0.24f * Noise(x * 0.4f, y * 0.4f, seed + 4, 0);
                        bool seam = (y % 128 == 0) || (x % 128 == 0);
                        lum = seam ? 0.7f : fine;
                    }
                    lum *= soot;
                    color.pixels[y * size + x] = C(tintR * lum, tintG * lum, tintB * lum, 1f);
                }
            }

            // Two floors, three windows each.
            const int winW = 86;
            const int winH = 140;
            for (int floor = 0; floor < 2; floor++)
            {
                for (int col = 0; col < 3; col++)
                {
                    int cx = (int)((col + 0.5f) * (size / 3f));
                    int x0 = cx - winW / 2;
                    int y0 = floor * 256 + 62;
                    // Sill and lintel (pale concrete), then the dark frame.
                    FillRectWrapped(color, x0 - 8, y0 - 10, x0 + winW + 8, y0, C(0.34f, 0.33f, 0.31f, 1f));
                    FillRectWrapped(color, x0 - 8, y0 + winH, x0 + winW + 8, y0 + winH + 12, C(0.34f, 0.33f, 0.31f, 1f));
                    FillRectWrapped(color, x0 - 4, y0 - 2, x0 + winW + 4, y0 + winH + 2, C(0.04f, 0.04f, 0.045f, 1f));

                    float roll = Hash01(col, floor, seed + 50);
                    int kind = roll < litChance ? 1 : (roll < litChance * 1.35f ? 2 : 0); // 1 = warm lit, 2 = cool lit
                    for (int y = y0 + 3; y < y0 + winH - 3; y++)
                    {
                        for (int x = x0 + 3; x < x0 + winW - 3; x++)
                        {
                            bool bar = Mathf.Abs(x - cx) < 2 || Mathf.Abs(y - (y0 + (int)(winH * 0.58f))) < 2;
                            float v = (y - y0) / (float)winH;
                            float u = (x - x0) / (float)winW;
                            float n = Fbm(x * 0.06f, y * 0.06f, 2, seed + 60, 0);
                            Color32 pc;
                            Color32 ec = C(0f, 0f, 0f, 1f);
                            if (bar)
                            {
                                pc = C(0.04f, 0.04f, 0.045f, 1f);
                            }
                            else if (kind == 1)
                            {
                                float lum = 0.6f + 0.4f * n;
                                pc = C(1f * lum, 0.72f * lum, 0.4f * lum, 1f);
                                ec = pc;
                            }
                            else if (kind == 2)
                            {
                                float lum = 0.55f + 0.45f * n;
                                pc = C(0.55f * lum, 0.85f * lum, 1f * lum, 1f);
                                ec = pc;
                            }
                            else
                            {
                                float glint = Sat(1f - Mathf.Abs((u - v * 0.7f) - 0.3f) / 0.14f) * 0.35f;
                                pc = C(0.02f + glint * 0.3f, 0.04f + glint * 0.8f, 0.07f + glint, 1f);
                            }
                            int px = Wrap(x, size);
                            int py = Wrap(y, size);
                            color.pixels[py * size + px] = pc;
                            emission.pixels[py * size + px] = ec;
                        }
                    }
                }
            }
        }

        /// <summary>
        /// A glass tower for the far background: a grid of glass cells, some floors lit, a few single lit rooms.
        /// Returns the colour picture and the emission picture.
        /// </summary>
        public static void CurtainWall(int w, int h, int seed, out Image color, out Image emission)
        {
            color = NewImage(w, h);
            emission = NewImage(w, h);
            const int cellW = 12;
            const int cellH = 16;
            for (int y = 0; y < h; y++)
            {
                int row = y / cellH;
                // A few whole floors are lit (an office at night), most are dark.
                float floorLit = Hash01(row, 5, seed) > 0.8f ? 1f : 0f;
                float floorTone = 0.55f + 0.45f * Hash01(row, 6, seed);
                for (int x = 0; x < w; x++)
                {
                    int col = x / cellW;
                    bool mullion = (x % cellW < 2) || (y % cellH < 2);
                    float cellRoll = Hash01(col, row, seed + 1);
                    float lit = floorLit > 0f ? (cellRoll > 0.45f ? 1f : 0f) : (cellRoll > 0.965f ? 1f : 0f);
                    float tone = (0.6f + 0.4f * Hash01(col, row, seed + 2)) * floorTone;
                    float vgrad = 0.75f + 0.25f * (y / (float)h);
                    if (mullion)
                    {
                        color.pixels[y * w + x] = C(0.012f, 0.016f, 0.024f, 1f);
                        emission.pixels[y * w + x] = C(0f, 0f, 0f, 1f);
                    }
                    else if (lit > 0f)
                    {
                        bool cool = Hash01(col, row, seed + 3) > 0.72f;
                        Color32 lc = cool ? C(0.55f * tone, 0.85f * tone, 1f * tone, 1f) : C(1f * tone, 0.76f * tone, 0.46f * tone, 1f);
                        color.pixels[y * w + x] = lc;
                        emission.pixels[y * w + x] = lc;
                    }
                    else
                    {
                        float glint = 0.5f + 0.5f * Noise(x * 0.05f, y * 0.02f, seed + 9, 0);
                        color.pixels[y * w + x] = C((0.02f * tone) * vgrad, (0.05f * tone * glint + 0.015f) * vgrad, (0.09f * tone * glint + 0.025f) * vgrad, 1f);
                        emission.pixels[y * w + x] = C(0f, 0f, 0f, 1f);
                    }
                }
            }
        }

        // ------------------------------------------------------------------ neon signs

        // A small 5 by 7 letter shape for each character, one string of 5 bits per row, top row first.
        // Letters and digits only. A space is empty.
        private static readonly string[] GlyphKeys =
        {
            "A", "B", "C", "D", "E", "F", "G", "H", "I", "J", "K", "L", "M", "N", "O", "P", "Q", "R", "S", "T", "U", "V", "W", "X", "Y", "Z",
            "0", "1", "2", "3", "4", "5", "6", "7", "8", "9", "&", "-"
        };

        private static readonly string[] GlyphRows =
        {
            "01110,10001,10001,11111,10001,10001,10001",
            "11110,10001,10001,11110,10001,10001,11110",
            "01110,10001,10000,10000,10000,10001,01110",
            "11110,10001,10001,10001,10001,10001,11110",
            "11111,10000,10000,11110,10000,10000,11111",
            "11111,10000,10000,11110,10000,10000,10000",
            "01110,10001,10000,10111,10001,10001,01111",
            "10001,10001,10001,11111,10001,10001,10001",
            "01110,00100,00100,00100,00100,00100,01110",
            "00111,00010,00010,00010,00010,10010,01100",
            "10001,10010,10100,11000,10100,10010,10001",
            "10000,10000,10000,10000,10000,10000,11111",
            "10001,11011,10101,10101,10001,10001,10001",
            "10001,11001,10101,10011,10001,10001,10001",
            "01110,10001,10001,10001,10001,10001,01110",
            "11110,10001,10001,11110,10000,10000,10000",
            "01110,10001,10001,10001,10101,10010,01101",
            "11110,10001,10001,11110,10100,10010,10001",
            "01111,10000,10000,01110,00001,00001,11110",
            "11111,00100,00100,00100,00100,00100,00100",
            "10001,10001,10001,10001,10001,10001,01110",
            "10001,10001,10001,10001,10001,01010,00100",
            "10001,10001,10001,10101,10101,10101,01010",
            "10001,10001,01010,00100,01010,10001,10001",
            "10001,10001,01010,00100,00100,00100,00100",
            "11111,00001,00010,00100,01000,10000,11111",
            "01110,10001,10011,10101,11001,10001,01110",
            "00100,01100,00100,00100,00100,00100,01110",
            "01110,10001,00001,00010,00100,01000,11111",
            "11110,00001,00001,01110,00001,00001,11110",
            "00010,00110,01010,10010,11111,00010,00010",
            "11111,10000,11110,00001,00001,10001,01110",
            "00110,01000,10000,11110,10001,10001,01110",
            "11111,00001,00010,00100,01000,01000,01000",
            "01110,10001,10001,01110,10001,10001,01110",
            "01110,10001,10001,01111,00001,00010,01100",
            "01100,10010,10100,01000,10101,10010,01101",
            "00000,00000,00000,01110,00000,00000,00000"
        };

        private static string[] GlyphFor(char c)
        {
            char upper = char.ToUpperInvariant(c);
            for (int i = 0; i < GlyphKeys.Length; i++)
            {
                if (GlyphKeys[i][0] == upper) return GlyphRows[i].Split(',');
            }
            return null; // a space or anything unknown draws nothing
        }

        /// <summary>
        /// The picture for a neon sign: glowing tube letters with a soft halo, black everywhere else.
        /// It is used as an EMISSION map on a dark sign board, so black simply means "no light".
        /// </summary>
        public static Image NeonText(string text, int w, int h, float r, float g, float b)
        {
            Image image = NewImage(w, h);
            float[] mask = new float[w * h];
            int count = text.Length;
            float cell = Mathf.Min(h / 9f, w / (count * 6f + 1f));
            float totalWidth = count * 6f * cell - cell;
            float startX = (w - totalWidth) * 0.5f;
            float startY = (h - 7f * cell) * 0.5f;
            float radius = cell * 0.36f;

            for (int ci = 0; ci < count; ci++)
            {
                string[] rows = GlyphFor(text[ci]);
                if (rows == null) continue;
                float originX = startX + ci * 6f * cell;
                for (int row = 0; row < 7; row++)
                {
                    for (int col = 0; col < 5; col++)
                    {
                        if (rows[row][col] != '1') continue;
                        float px = originX + (col + 0.5f) * cell;
                        float py = startY + (6 - row + 0.5f) * cell; // row 0 is the top of the letter, y counts from the bottom
                        DrawDot(mask, w, h, px, py, radius);
                        // Join neighbouring dots so the letter reads as one continuous tube.
                        if (col < 4 && rows[row][col + 1] == '1') DrawBar(mask, w, h, px, py, px + cell, py, radius);
                        if (row < 6 && rows[row + 1][col] == '1') DrawBar(mask, w, h, px, py, px, py - cell, radius);
                    }
                }
            }

            float[] soft = Blur(mask, w, h, Mathf.Max(1, Mathf.RoundToInt(cell * 0.35f)));
            float[] halo = Blur(mask, w, h, Mathf.Max(2, Mathf.RoundToInt(cell * 1.5f)));
            float coreR = Mix(r, 1f, 0.55f);
            float coreG = Mix(g, 1f, 0.55f);
            float coreB = Mix(b, 1f, 0.55f);
            for (int i = 0; i < mask.Length; i++)
            {
                float core = Sat(soft[i] * 1.6f);
                float glow = Sat(halo[i] * 2.2f) * 0.55f;
                image.pixels[i] = C(coreR * core + r * glow, coreG * core + g * glow, coreB * core + b * glow, 1f);
            }
            return image;
        }

        private static void DrawDot(float[] mask, int w, int h, float cx, float cy, float radius)
        {
            int x0 = Mathf.Max(0, Mathf.FloorToInt(cx - radius - 1f));
            int x1 = Mathf.Min(w - 1, Mathf.CeilToInt(cx + radius + 1f));
            int y0 = Mathf.Max(0, Mathf.FloorToInt(cy - radius - 1f));
            int y1 = Mathf.Min(h - 1, Mathf.CeilToInt(cy + radius + 1f));
            for (int y = y0; y <= y1; y++)
            {
                for (int x = x0; x <= x1; x++)
                {
                    float dx = x + 0.5f - cx;
                    float dy = y + 0.5f - cy;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = 1f - Ramp(radius - 1f, radius + 0.5f, d);
                    if (a > mask[y * w + x]) mask[y * w + x] = a;
                }
            }
        }

        private static void DrawBar(float[] mask, int w, int h, float ax, float ay, float bx, float by, float radius)
        {
            int steps = Mathf.Max(2, Mathf.CeilToInt(Mathf.Max(Mathf.Abs(bx - ax), Mathf.Abs(by - ay))));
            for (int i = 1; i < steps; i++)
            {
                float t = i / (float)steps;
                DrawDot(mask, w, h, Mix(ax, bx, t), Mix(ay, by, t), radius);
            }
        }

        // Two passes of a box blur look like a soft gaussian blur and are cheap to write.
        private static float[] Blur(float[] source, int w, int h, int radius)
        {
            float[] a = (float[])source.Clone();
            float[] b = new float[a.Length];
            for (int pass = 0; pass < 2; pass++)
            {
                for (int y = 0; y < h; y++)
                {
                    for (int x = 0; x < w; x++)
                    {
                        float sum = 0f;
                        int n = 0;
                        for (int k = -radius; k <= radius; k++)
                        {
                            int xx = x + k;
                            if (xx < 0 || xx >= w) continue;
                            sum += a[y * w + xx];
                            n++;
                        }
                        b[y * w + x] = sum / n;
                    }
                }
                for (int y = 0; y < h; y++)
                {
                    for (int x = 0; x < w; x++)
                    {
                        float sum = 0f;
                        int n = 0;
                        for (int k = -radius; k <= radius; k++)
                        {
                            int yy = y + k;
                            if (yy < 0 || yy >= h) continue;
                            sum += b[yy * w + x];
                            n++;
                        }
                        a[y * w + x] = sum / n;
                    }
                }
            }
            return a;
        }

        // ------------------------------------------------------------------ small props

        /// <summary>A torn wheat-paste poster: bold colour blocks, strips that look like text, a ragged edge. Alpha cut out at the tears.</summary>
        public static Image Poster(int w, int h, int seed)
        {
            Image image = NewImage(w, h);
            float[][] palette =
            {
                new float[] { 0.78f, 0.16f, 0.14f }, new float[] { 0.92f, 0.78f, 0.2f }, new float[] { 0.12f, 0.42f, 0.62f },
                new float[] { 0.9f, 0.88f, 0.82f }, new float[] { 0.1f, 0.1f, 0.12f }
            };
            int baseIndex = Mathf.FloorToInt(Hash01(1, 1, seed) * palette.Length) % palette.Length;
            int accentIndex = (baseIndex + 1 + Mathf.FloorToInt(Hash01(2, 2, seed) * 3f)) % palette.Length;
            float[] bg = palette[baseIndex];
            float[] ac = palette[accentIndex];

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float u = x / (float)w;
                    float v = y / (float)h;
                    float[] c = bg;
                    // A big shape (a circle or a diagonal band) in the accent colour.
                    float dx = u - 0.5f;
                    float dy = v - 0.62f;
                    bool circle = Hash01(3, 3, seed) > 0.5f;
                    bool inShape = circle ? (dx * dx + dy * dy < 0.07f) : (Mathf.Abs(u - v * 0.8f - 0.1f) < 0.18f);
                    if (inShape) c = ac;
                    // Strips that look like lines of text in the lower part.
                    bool strip = v < 0.3f && ((int)(v * 40f) % 3 == 0) && u > 0.1f && u < 0.9f - 0.3f * Hash01((int)(v * 40f), 4, seed);
                    float lum = 0.75f + 0.25f * Fbm(x * 0.08f, y * 0.08f, 3, seed + 2, 0);
                    float cr = strip ? 0.06f : c[0];
                    float cg = strip ? 0.06f : c[1];
                    float cb = strip ? 0.07f : c[2];
                    // A crease and a ragged edge.
                    float crease = Mathf.Abs(v - 0.5f) < 0.006f ? 0.7f : 1f;
                    float edge = Mathf.Min(Mathf.Min(u, 1f - u), Mathf.Min(v, 1f - v));
                    float tear = 0.025f + 0.07f * Fbm(x * 0.07f + 5f, y * 0.07f + 8f, 3, seed + 9, 0);
                    float cutout = edge < tear ? 0f : 1f;
                    // A torn corner.
                    if (u + (1f - v) > 1.78f + 0.1f * Noise(x * 0.1f, 2f, seed + 4, 0)) cutout = 0f;
                    image.pixels[y * w + x] = C(cr * lum * crease, cg * lum * crease, cb * lum * crease, cutout);
                }
            }
            return image;
        }

        /// <summary>Construction wrap (the white building paper on scaffolding): seams, creases, printed blue blocks, torn holes. Alpha cut out at the holes.</summary>
        public static Image ConstructionWrap(int size, int seed)
        {
            Image image = NewImage(size, size);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float crease = Fbm(x * 0.02f, y * 0.06f, 4, seed, 0);
                    float lum = 0.66f + 0.3f * crease;
                    // Horizontal seams every quarter of the sheet.
                    if (y % (size / 4) < 2) lum *= 0.72f;
                    float cr = 0.76f * lum;
                    float cg = 0.79f * lum;
                    float cb = 0.8f * lum;
                    // A printed band of blue blocks, like a product logo repeated along the sheet.
                    int band = (int)(size * 0.46f);
                    if (y > band && y < band + size / 12 && ((x / (size / 10)) % 3 != 2))
                    {
                        cr = 0.12f * lum;
                        cg = 0.3f * lum;
                        cb = 0.62f * lum;
                    }
                    // Holes where the paper has torn.
                    float hole = Fbm(x * 0.012f + 9f, y * 0.012f + 2f, 3, seed + 11, 0);
                    float a = 1f - Ramp(0.64f, 0.7f, hole);
                    image.pixels[y * size + x] = C(cr, cg, cb, a);
                }
            }
            return image;
        }

        /// <summary>A drain grate seen from above: pale bars on black slots.</summary>
        public static Image Grate(int w, int h)
        {
            Image image = NewImage(w, h);
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    bool frame = x < w / 16 || x >= w - w / 16 || y < h / 8 || y >= h - h / 8;
                    bool bar = (x / Mathf.Max(2, w / 24)) % 2 == 0;
                    float v = (frame || bar) ? 0.2f + 0.08f * Noise(x * 0.3f, y * 0.3f, 4, 0) : 0.01f;
                    image.pixels[y * w + x] = C(v, v * 0.98f, v * 0.95f, 1f);
                }
            }
            return image;
        }

        /// <summary>A round manhole cover seen from above: rings and a raised diamond pattern.</summary>
        public static Image Manhole(int size)
        {
            Image image = NewImage(size, size);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f) / size * 2f - 1f;
                    float dy = (y + 0.5f) / size * 2f - 1f;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float v = 0.13f;
                    if (d > 0.9f) v = 0.06f; // the dark gap around the cover
                    else if (d > 0.82f) v = 0.2f;
                    else if (d < 0.12f) v = 0.2f;
                    else
                    {
                        float diamond = (Mathf.Abs(Mathf.Sin((dx + dy) * 14f)) > 0.6f && Mathf.Abs(Mathf.Sin((dx - dy) * 14f)) > 0.6f) ? 1.4f : 1f;
                        v = 0.12f * diamond;
                    }
                    v *= 0.85f + 0.3f * Noise(x * 0.2f, y * 0.2f, 6, 0);
                    float a = 1f - Ramp(0.96f, 1f, d);
                    image.pixels[y * size + x] = C(v, v * 0.95f, v * 0.9f, a);
                }
            }
            return image;
        }

        /// <summary>
        /// A hazy night street, used as the glow at the open end of the alley: dark sky on top, a bright haze near the ground,
        /// soft round lights (bokeh) in warm, cold and red, and streaks of light on the wet road.
        /// </summary>
        public static Image StreetGlow(int w, int h, int seed)
        {
            Image image = NewImage(w, h);
            float[] lightX = new float[44];
            float[] lightY = new float[44];
            float[] lightR = new float[44];
            float[][] lightC = new float[44][];
            for (int i = 0; i < 44; i++)
            {
                lightX[i] = Hash01(i, 1, seed) * w;
                lightY[i] = (0.1f + 0.5f * Hash01(i, 2, seed)) * h;
                lightR[i] = (0.008f + 0.026f * Hash01(i, 3, seed)) * w;
                float pick = Hash01(i, 4, seed);
                lightC[i] = pick < 0.45f ? new float[] { 1f, 0.62f, 0.3f } : (pick < 0.8f ? new float[] { 0.35f, 0.75f, 1f } : new float[] { 1f, 0.25f, 0.2f });
            }

            for (int y = 0; y < h; y++)
            {
                float v = y / (float)h;
                for (int x = 0; x < w; x++)
                {
                    float haze = Mathf.Pow(Sat(1f - v * 1.35f), 1.8f);
                    float r = 0.02f + 0.55f * haze * 0.8f;
                    float g = 0.035f + 0.5f * haze * 0.85f;
                    float b = 0.08f + 0.62f * haze;
                    for (int i = 0; i < 44; i++)
                    {
                        float dx = x - lightX[i];
                        float dy = y - lightY[i];
                        float d = Mathf.Sqrt(dx * dx + dy * dy) / lightR[i];
                        float a = (1f - Ramp(0.65f, 1f, d)) * 0.7f;
                        // Bokeh discs are brighter at the rim.
                        a *= 0.6f + 0.4f * Ramp(0.2f, 0.9f, d);
                        r += lightC[i][0] * a;
                        g += lightC[i][1] * a;
                        b += lightC[i][2] * a;
                    }
                    // Wet road at the bottom: vertical streaks of the light above.
                    if (v < 0.22f)
                    {
                        float streak = Noise(x * 0.06f, y * 0.02f, seed + 5, 0);
                        float road = (1f - v / 0.22f) * 0.5f * Ramp(0.5f, 0.85f, streak);
                        r += road * 0.8f;
                        g += road * 0.55f;
                        b += road * 0.45f;
                    }
                    image.pixels[y * w + x] = C(r, g, b, 1f);
                }
            }
            return image;
        }

        /// <summary>A grey dirt picture (about 0.55 to 1) with streaks. Multiplied onto props so painted metal looks used.</summary>
        public static Image DirtMask(int size, int seed)
        {
            Image image = NewImage(size, size);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float blotch = Fbm(x * 0.02f, y * 0.02f, 4, seed, 0);
                    float streak = Noise(x * 0.25f, y * 0.012f, seed + 3, 0);
                    float scratch = Hash01(x / 3, y, seed + 6) > 0.992f ? 0.18f : 0f;
                    float v = 0.62f + 0.3f * blotch + 0.14f * streak + scratch;
                    image.pixels[y * size + x] = C(v, v, v, 1f);
                }
            }
            return image;
        }
    }
}
