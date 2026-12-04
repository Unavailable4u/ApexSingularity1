using System.Collections.Generic;
using UnityEngine;

namespace ApexSingularity.EditorTools
{
    /// <summary>
    /// The woman's purse (patch 26). It was a plain yellow box. It is now built from the owner's design sheet
    /// (the pink wallet drawn from five sides): a long pink patent-leather clutch with diamond quilting and dashed stitching,
    /// a front flap with a thin dark edge and a small gold crown, and a thicker body behind it.
    ///
    /// How it is made (everything by code, nothing to download):
    ///   - Two rounded boxes: the body and the flap. A rounded box is a cube whose points are pushed onto a rounded outline, so the
    ///     edges are soft like folded leather.
    ///   - Two painted pictures: a tiling quilt pattern (body, sides) and one flap picture with the quilting and the crown painted in.
    ///   - Dull-to-glossy pink leather: smoothness 0.55, and a faint glow from the picture itself so the purse can be found in the dark.
    ///
    /// Orientation: local X is the long side, local Y is up, local Z is the thickness. The flap is on the +Z side.
    /// Size: 0.25 x 0.125 x 0.045 m, a little bigger than a real wallet so it reads from the camera. Change Width, Height and Depth to resize.
    /// </summary>
    internal static class AlleyPurse
    {
        public const float Width = 0.25f;
        public const float Height = 0.125f;
        public const float Depth = 0.045f;

        // One quilted diamond is this wide and this tall (metres), like the design: wider than tall.
        private const float DiamondWidth = 0.054f;
        private const float DiamondHeight = 0.036f;

        // How much the pink glows by itself (0 = not at all). It is only a hint, so the purse does not vanish in the dark.
        private const float Glow = 0.1f;

        private static readonly Color Pink = new Color(0.96f, 0.5f, 0.62f);
        private static readonly Color DeepPink = new Color(0.72f, 0.27f, 0.4f);
        private static readonly Color Shine = new Color(1f, 0.86f, 0.9f);
        private static readonly Color Stitch = new Color(0.52f, 0.25f, 0.34f);
        private static readonly Color Gold = new Color(0.95f, 0.78f, 0.46f);
        private static readonly Color GoldDark = new Color(0.62f, 0.42f, 0.16f);

        // ------------------------------------------------------------------ the object

        /// <summary>Builds the purse as a child of "parent" (a root object with a few meshes under it) and returns it.</summary>
        public static GameObject Build(Transform parent)
        {
            Texture2D quilt = AlleyKit.Picture("T_Look_PurseQuilt.png", AlleyKit.PictureUse.Surface, delegate { return PaintQuilt(128); });
            Texture2D flap = AlleyKit.Picture("T_Look_PurseFlap.png", AlleyKit.PictureUse.Decal, delegate { return PaintFlap(512); });

            Color glow = new Color(Glow, Glow, Glow);
            Material leather = AlleyKit.LitMapped("M_PurseLeather", Color.white, 0.55f, 0f, quilt, quilt, glow, Vector2.one);
            Material flapFront = AlleyKit.LitMapped("M_PurseFlap", Color.white, 0.55f, 0f, flap, flap, glow, Vector2.one);
            Material piping = AlleyKit.Matte(AlleyKit.Lit("M_PursePiping", new Color(0.42f, 0.15f, 0.24f), 0.4f), true, false);

            GameObject root = new GameObject("Purse");
            root.transform.SetParent(parent, false);

            // The body: the thick part at the back.
            GameObject body = MakeBox("Purse_Body", new Vector3(Width, Height, Depth), 0.012f, leather, null, root.transform);
            body.transform.localPosition = Vector3.zero;

            // A thin dark edge, a little bigger than the flap, so the flap has the dark outline of the design.
            float flapHeight = Height * 0.84f;
            float flapTop = Height * 0.5f + 0.001f;
            float flapZ = Depth * 0.5f + 0.003f;
            GameObject edge = MakeBox("Purse_FlapEdge", new Vector3(Width + 0.004f, flapHeight + 0.004f, 0.01f), 0.004f, piping, null, root.transform);
            edge.transform.localPosition = new Vector3(0f, flapTop - (flapHeight + 0.004f) * 0.5f, flapZ - 0.0005f);

            // The flap: only its front is the painted picture (quilting and the crown). The rest of it uses the quilt tile.
            GameObject flapObject = MakeBox("Purse_Flap", new Vector3(Width - 0.002f, flapHeight, 0.011f), 0.0045f, leather, flapFront, root.transform);
            flapObject.transform.localPosition = new Vector3(0f, flapTop - flapHeight * 0.5f, flapZ + 0.0005f);
            return root;
        }

        // A rounded box as a mesh object. With "frontMaterial" the +Z face gets its own material and a 0..1 picture (the flap).
        private static GameObject MakeBox(string name, Vector3 size, float radius, Material material, Material frontMaterial, Transform parent)
        {
            Mesh mesh = RoundedBox(name, size, radius, frontMaterial != null);
            GameObject go = AlleyKit.MeshObject(name, mesh, material, parent, Vector3.zero, Vector3.zero, Vector3.one, false);
            if (frontMaterial != null)
            {
                // Submesh 0 = everything but the front, submesh 1 = the front.
                go.GetComponent<MeshRenderer>().sharedMaterials = new Material[] { material, frontMaterial };
            }
            return go;
        }

        // ------------------------------------------------------------------ the rounded box

        // Points along one axis: dense near both ends (where the edge is rounded), sparse in the middle.
        private static float[] Samples(float half, float radius)
        {
            List<float> list = new List<float>();
            float[] near = { 0f, 0.34f, 0.7f, 1f };
            for (int i = 0; i < near.Length; i++) list.Add(-half + radius * near[i]);
            float innerA = -half + radius;
            float innerB = half - radius;
            int pieces = Mathf.Max(1, Mathf.CeilToInt((innerB - innerA) / 0.035f));
            for (int i = 1; i < pieces; i++) list.Add(Mathf.Lerp(innerA, innerB, i / (float)pieces));
            for (int i = near.Length - 1; i >= 0; i--) list.Add(half - radius * near[i]);
            return list.ToArray();
        }

        // A box with rounded edges. Take a cube, then move every point to the nearest point of the rounded outline.
        // With "splitFront" the +Z face is a second submesh whose picture runs 0..1 across the face (the flap).
        private static Mesh RoundedBox(string name, Vector3 size, float radius, bool splitFront)
        {
            Vector3 half = size * 0.5f;
            radius = Mathf.Min(radius, Mathf.Min(half.x, Mathf.Min(half.y, half.z)) * 0.95f);
            Vector3 inner = half - new Vector3(radius, radius, radius);
            float[] sx = Samples(half.x, radius);
            float[] sy = Samples(half.y, radius);
            float[] sz = Samples(half.z, radius);

            List<Vector3> vertices = new List<Vector3>();
            List<Vector3> normals = new List<Vector3>();
            List<Vector2> uvs = new List<Vector2>();
            List<int> mainTriangles = new List<int>();
            List<int> frontTriangles = new List<int>();

            // Six faces: which axes the grid runs over, and which axis is fixed (at plus or minus its half size).
            for (int face = 0; face < 6; face++)
            {
                int fixedAxis = face / 2;
                float sign = face % 2 == 0 ? 1f : -1f;
                float[] a, b;
                int axisA, axisB;
                if (fixedAxis == 0) { axisA = 1; axisB = 2; a = sy; b = sz; }
                else if (fixedAxis == 1) { axisA = 0; axisB = 2; a = sx; b = sz; }
                else { axisA = 0; axisB = 1; a = sx; b = sy; }

                int start = vertices.Count;
                for (int i = 0; i < a.Length; i++)
                {
                    for (int j = 0; j < b.Length; j++)
                    {
                        Vector3 p = Vector3.zero;
                        p[fixedAxis] = sign * half[fixedAxis];
                        p[axisA] = a[i];
                        p[axisB] = b[j];

                        Vector3 clamped = new Vector3(Mathf.Clamp(p.x, -inner.x, inner.x), Mathf.Clamp(p.y, -inner.y, inner.y), Mathf.Clamp(p.z, -inner.z, inner.z));
                        Vector3 normal = (p - clamped).normalized;
                        vertices.Add(clamped + normal * radius);
                        normals.Add(normal);

                        Vector3 q = clamped + normal * radius;
                        Vector2 uv;
                        if (splitFront && fixedAxis == 2 && sign > 0f) uv = new Vector2(q.x / size.x + 0.5f, q.y / size.y + 0.5f);
                        else if (fixedAxis == 2) uv = new Vector2(q.x / DiamondWidth, q.y / DiamondHeight);
                        else if (fixedAxis == 0) uv = new Vector2(q.z / DiamondWidth, q.y / DiamondHeight);
                        else uv = new Vector2(q.x / DiamondWidth, q.z / DiamondHeight);
                        uvs.Add(uv);
                    }
                }

                // Triangles, wound so the outside faces outward. For the grid (i along axis A, j along axis B) the first winding
                // faces -X, +Y or -Z, so the faces that look the other way (+X, -Y, +Z) are turned over.
                bool flip = fixedAxis == 1 ? sign < 0f : sign > 0f;
                List<int> target = (splitFront && fixedAxis == 2 && sign > 0f) ? frontTriangles : mainTriangles;
                for (int i = 0; i < a.Length - 1; i++)
                {
                    for (int j = 0; j < b.Length - 1; j++)
                    {
                        int v00 = start + i * b.Length + j;
                        int v01 = v00 + 1;
                        int v10 = start + (i + 1) * b.Length + j;
                        int v11 = v10 + 1;
                        if (flip == false)
                        {
                            target.Add(v00); target.Add(v01); target.Add(v10);
                            target.Add(v01); target.Add(v11); target.Add(v10);
                        }
                        else
                        {
                            target.Add(v00); target.Add(v10); target.Add(v01);
                            target.Add(v01); target.Add(v10); target.Add(v11);
                        }
                    }
                }
            }

            Mesh mesh = new Mesh();
            mesh.name = name;
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            if (splitFront)
            {
                mesh.subMeshCount = 2;
                mesh.SetTriangles(mainTriangles, 0);
                mesh.SetTriangles(frontTriangles, 1);
            }
            else
            {
                mesh.SetTriangles(mainTriangles, 0);
            }
            mesh.RecalculateBounds();
            return mesh;
        }

        // ------------------------------------------------------------------ the pictures

        private static float Smooth(float edge0, float edge1, float v)
        {
            float t = Mathf.Clamp01((v - edge0) / (edge1 - edge0));
            return t * t * (3f - 2f * t);
        }

        private static float Frac(float v)
        {
            return v - Mathf.Floor(v);
        }

        /// <summary>
        /// The quilting at a point, in metres on the leather. Diamonds with soft puffy middles, dark seams, a glint on the upper left
        /// of each diamond and dashed stitches beside the seams. It repeats every diamond, so it tiles.
        /// </summary>
        private static Color QuiltAt(float xMetres, float yMetres)
        {
            float u = xMetres / DiamondWidth;
            float v = yMetres / DiamondHeight;
            float fp = Frac(u + v);
            float fq = Frac(u - v);
            float dp = Mathf.Min(fp, 1f - fp);
            float dq = Mathf.Min(fq, 1f - fq);
            bool seamIsP = dp < dq;
            float d = Mathf.Min(dp, dq);   // 0 on a seam, up to 0.5 in the middle of a diamond

            float puff = Smooth(0f, 0.22f, d);
            Color colour = Color.Lerp(DeepPink, Pink, puff);

            // The glint: a soft spot on the upper-left of each pillow.
            float gx = fp - 0.5f;
            float gy = fq - 0.3f;
            float glint = Mathf.Exp(-(gx * gx + gy * gy * 0.8f) / 0.03f) * 0.55f * puff;
            colour = Color.Lerp(colour, Shine, glint);

            // Dashed stitches a little inside each seam.
            float along = seamIsP ? fq : fp;
            float line = 1f - Smooth(0f, 0.022f, Mathf.Abs(d - 0.085f));
            float dash = Frac(along * 6f) < 0.58f ? 1f : 0f;
            colour = Color.Lerp(colour, Stitch, line * dash * 0.75f);
            colour.a = 1f;
            return colour;
        }

        private static AlleyTextureFactory.Image NewImage(int width, int height)
        {
            AlleyTextureFactory.Image image = new AlleyTextureFactory.Image();
            image.width = width;
            image.height = height;
            image.pixels = new Color32[width * height];
            return image;
        }

        // One tile of quilting: it spans exactly one diamond in both directions, so it joins up when repeated.
        private static AlleyTextureFactory.Image PaintQuilt(int size)
        {
            AlleyTextureFactory.Image image = NewImage(size, size);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float mx = (x + 0.5f) / size * DiamondWidth;
                    float my = (y + 0.5f) / size * DiamondHeight;
                    image.pixels[y * size + x] = QuiltAt(mx, my);
                }
            }
            return image;
        }

        // The flap: the quilting across the whole front, and the gold crown in the middle.
        private static AlleyTextureFactory.Image PaintFlap(int width)
        {
            float flapWidth = Width - 0.002f;
            float flapHeight = Height * 0.84f;
            int height = Mathf.RoundToInt(width * flapHeight / flapWidth);
            AlleyTextureFactory.Image image = NewImage(width, height);
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    float mx = (x + 0.5f) / width * flapWidth;
                    float my = (y + 0.5f) / height * flapHeight;
                    Color colour = QuiltAt(mx, my);

                    // The crown sits in the middle of the flap, a little above the centre.
                    float cx = mx - flapWidth * 0.5f;
                    float cy = my - flapHeight * 0.56f;
                    Color crown = CrownAt(cx, cy, colour);
                    image.pixels[y * width + x] = crown;
                }
            }
            return image;
        }

        // ------------------------------------------------------------------ the gold crown

        private const float CrownSize = 0.042f; // the crown is this wide (metres)

        // The outline of the crown, in units where the crown is 1 wide: a band at the bottom and five points with balls on their tips.
        private static readonly Vector2[] CrownOutline =
        {
            new Vector2(-0.5f, -0.30f), new Vector2(0.5f, -0.30f), new Vector2(0.5f, 0.0f),
            new Vector2(0.46f, 0.30f), new Vector2(0.345f, 0.05f), new Vector2(0.23f, 0.22f), new Vector2(0.115f, 0.05f),
            new Vector2(0.0f, 0.40f), new Vector2(-0.115f, 0.05f), new Vector2(-0.23f, 0.22f), new Vector2(-0.345f, 0.05f),
            new Vector2(-0.46f, 0.30f), new Vector2(-0.5f, 0.0f)
        };

        private static bool Inside(Vector2 point, Vector2[] polygon)
        {
            bool inside = false;
            for (int i = 0, j = polygon.Length - 1; i < polygon.Length; j = i++)
            {
                bool crosses = (polygon[i].y > point.y) != (polygon[j].y > point.y);
                if (crosses && point.x < (polygon[j].x - polygon[i].x) * (point.y - polygon[i].y) / (polygon[j].y - polygon[i].y) + polygon[i].x) inside = !inside;
            }
            return inside;
        }

        private static bool OnCrown(Vector2 p, out bool outline, out bool gem)
        {
            outline = false;
            gem = false;

            // The tip balls.
            float[] tipX = { -0.46f, -0.23f, 0f, 0.23f, 0.46f };
            float[] tipY = { 0.30f, 0.22f, 0.40f, 0.22f, 0.30f };
            bool onBall = false;
            for (int i = 0; i < tipX.Length; i++)
            {
                float dx = p.x - tipX[i];
                float dy = p.y - tipY[i];
                if (dx * dx + dy * dy < 0.055f * 0.055f) onBall = true;
            }

            bool onBody = Inside(p, CrownOutline);
            if (!onBody && !onBall) return false;

            // The outline is the part of the crown that is not in a slightly shrunken copy of it.
            Vector2 centre = new Vector2(0f, 0.04f);
            Vector2 shrunk = centre + (p - centre) / 0.88f;
            outline = !(Inside(shrunk, CrownOutline) || (onBall && (p - new Vector2(0f, 0.4f)).sqrMagnitude < 0.04f * 0.04f));

            // Three small round gems on the band.
            float[] gemX = { -0.3f, 0f, 0.3f };
            for (int i = 0; i < gemX.Length; i++)
            {
                float dx = p.x - gemX[i];
                float dy = p.y + 0.15f;
                if (dx * dx + dy * dy < 0.05f * 0.05f) gem = true;
            }
            return true;
        }

        // The colour of the flap at a point, with the crown painted over the quilting. 3 x 3 samples per pixel keep its edge smooth.
        private static Color CrownAt(float xMetres, float yMetres, Color background)
        {
            float pixel = 0.0006f; // metres per pixel, roughly
            float unit = 1f / CrownSize;
            Color result = background;
            float coverage = 0f;
            Color paint = Color.black;
            for (int sy = -1; sy <= 1; sy++)
            {
                for (int sx = -1; sx <= 1; sx++)
                {
                    float px = (xMetres + sx * pixel * 0.33f) * unit;
                    float py = (yMetres + sy * pixel * 0.33f) * unit;
                    bool outline, gem;
                    if (!OnCrown(new Vector2(px, py), out outline, out gem)) continue;
                    coverage += 1f / 9f;
                    Color colour = Color.Lerp(Gold, new Color(1f, 0.93f, 0.72f), Mathf.Clamp01(py + 0.3f));   // lighter toward the tips
                    if (outline) colour = GoldDark;
                    if (gem) colour = new Color(0.82f, 0.36f, 0.5f);
                    paint += colour / 9f;
                }
            }
            if (coverage > 0.001f)
            {
                Color average = paint / coverage;
                result = Color.Lerp(background, average, coverage);
            }
            result.a = 1f;
            return result;
        }
    }
}
