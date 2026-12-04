using System.Collections.Generic;
using UnityEngine;

namespace ApexSingularity.EditorTools
{
    /// <summary>
    /// Patch 26: the street props, done properly. This is the second half of AlleyDressing (a partial class, so it can use the
    /// same materials and helpers).
    ///
    ///   - Traffic cones now look like the owner's photos: a square base with a thick rim, a tall cone with a rounded top and a hole,
    ///     and two reflective bands (a narrow one near the tip, a wide one below it) that follow the slope of the cone.
    ///   - The orange posts copy the tall delineator in the photos: a black octagonal rubber base, a long orange tube, two reflective
    ///     bands high up and a flat handle on top.
    ///   - Trash bags are no longer one sphere shape. Every bag is its own lumpy mesh (wide slumped bottom, round belly, a pinched neck
    ///     with a twisted top), in different sizes, black, grey or blue, some lying on their side. A heap is built like a real heap:
    ///     big bags at the bottom, smaller ones resting on their shoulders.
    ///   - Nothing overlaps any more. Every cone, post, bin, crate, barrel and the scaffold footprint is listed as a keep-out box, and
    ///     a bag that would touch one is moved or dropped. The thief's hiding place by the green skip is kept clear too.
    /// Numbers to tune are at the top of each section.
    /// </summary>
    internal static partial class AlleyDressing
    {
        // ------------------------------------------------------------------ keep-out boxes (so nothing overlaps)

        // x min, x max, z min, z max, in metres. Filled by PlanObstacles before anything is placed.
        private static readonly List<Vector4> keepOut = new List<Vector4>();

        private static void KeepOut(float xA, float xB, float zA, float zB)
        {
            keepOut.Add(new Vector4(Mathf.Min(xA, xB), Mathf.Max(xA, xB), Mathf.Min(zA, zB), Mathf.Max(zA, zB)));
        }

        // True when a round footprint (centre x, z and a radius) would touch a keep-out box.
        private static bool Blocked(float x, float z, float radius)
        {
            for (int i = 0; i < keepOut.Count; i++)
            {
                Vector4 box = keepOut[i];
                float nearestX = Mathf.Clamp(x, box.x, box.y);
                float nearestZ = Mathf.Clamp(z, box.z, box.w);
                float dx = x - nearestX;
                float dz = z - nearestZ;
                if (dx * dx + dz * dz < radius * radius) return true;
            }
            return false;
        }

        // Lists everything solid that stands on the ground. The numbers match BuildBins, BuildScaffolding, BuildCratesAndBarrels and
        // the cone and post tables below. If you move one of those, move its box here too.
        private static void PlanObstacles()
        {
            keepOut.Clear();

            // The right side.
            KeepOut(2.0f, 3.0f, -7.15f, -5.05f);   // Dumpster_R
            KeepOut(2.3f, 3.0f, -4.7f, -2.4f);     // the three wheelie bins
            KeepOut(2.0f, 3.0f, 9.1f, 11.5f);      // pallets and crates at the dead end

            // The left side.
            KeepOut(-3.0f, -1.9f, 4.95f, 6.85f);   // Dumpster_L (the green skip)
            KeepOut(-3.0f, -1.9f, -8.95f, -5.65f); // the scaffold's footprint
            KeepOut(-2.7f, -2.35f, -5.6f, -4.2f);  // the yellow bollards
            KeepOut(-3.0f, -2.1f, 9.9f, 10.9f);    // Crate_D
            KeepOut(-2.95f, -2.2f, 11.0f, 11.65f); // Barrel_A
            KeepOut(-2.45f, -1.75f, 11.15f, 11.85f); // Barrel_B
            KeepOut(-2.95f, -2.2f, 7.85f, 8.55f);  // Barrel_C

            // The thief's hiding place: crouched between the skip and the barrel, next to the red doorway. Keep it clear.
            KeepOut(-2.7f, -1.6f, 6.95f, 8.2f);

            // Cones and posts.
            for (int i = 0; i < ConeSpots.Length; i++)
            {
                Vector3 spot = ConeSpots[i];
                KeepOut(spot.x - 0.3f, spot.x + 0.3f, spot.z - 0.3f, spot.z + 0.3f);
            }
            for (int i = 0; i < PostSpots.Length; i++)
            {
                Vector3 spot = PostSpots[i];
                KeepOut(spot.x - 0.28f, spot.x + 0.28f, spot.z - 0.28f, spot.z + 0.28f);
            }
        }

        // ------------------------------------------------------------------ traffic cones

        // Cone positions (x, yaw in degrees, z). The three stand in a line just outside the scaffold, about 2.3 m apart, so they read
        // as "keep out" and none touches the scaffold feet, the bollards or a bag heap. The last one lies on its side.
        private static readonly Vector3[] ConeSpots =
        {
            new Vector3(-1.66f, 0f, -10.1f),
            new Vector3(-1.66f, 0f, -6.55f),  // between two scaffold feet, not in front of one
            new Vector3(-1.7f, 0f, -3.6f),    // the knocked-over one
        };

        private const float ConeHeight = 0.62f;   // the body above the base plate
        private const float ConeBaseRadius = 0.123f;
        private const float ConeTopRadius = 0.03f;

        // Radius of the cone body at a height (measured from the top of the base plate), for the bands to follow.
        private static float ConeRadiusAt(float y)
        {
            float straightStart = 0.045f;
            float straightEnd = ConeHeight - 0.025f;
            float t = Mathf.Clamp01((y - straightStart) / (straightEnd - straightStart));
            return Mathf.Lerp(ConeBaseRadius, ConeTopRadius, t);
        }

        private static Mesh ConeBodyMesh()
        {
            float h = ConeHeight;
            Vector2[] profile =
            {
                new Vector2(0.158f, 0.000f),                  // the foot of the cone flares out into the plate
                new Vector2(0.150f, 0.012f),
                new Vector2(0.136f, 0.028f),
                new Vector2(ConeRadiusAt(0.045f), 0.045f),
                new Vector2(ConeRadiusAt(0.2f), 0.2f),
                new Vector2(ConeRadiusAt(0.4f), 0.4f),
                new Vector2(ConeRadiusAt(h - 0.06f), h - 0.06f),
                new Vector2(ConeRadiusAt(h - 0.025f), h - 0.025f),
                new Vector2(0.027f, h - 0.012f),               // the top is rounded, not cut flat
                new Vector2(0.021f, h - 0.004f),
                new Vector2(0.013f, h),
                new Vector2(0.0f, h)
            };
            return AlleyKit.LatheMesh("TrafficConeBody", profile, null, 20, false);
        }

        /// <summary>
        /// One traffic cone. "lyingDegrees" 0 = standing, about 81 = knocked over on its side.
        /// The base plate is a square with a chamfered edge (a 4-sided taper turned 45 degrees).
        /// </summary>
        private static void TrafficCone(Vector3 position, float yaw, float lyingDegrees, string name)
        {
            bool lying = lyingDegrees > 1f;
            GameObject pivot = new GameObject(name);
            pivot.transform.SetParent(furniture, false);
            pivot.transform.localPosition = position + V(0f, lying ? 0.17f : 0f, 0f);
            pivot.transform.localEulerAngles = V(0f, yaw, lying ? lyingDegrees : 0f);
            Transform t = pivot.transform;

            // The square base: a thick plate with a sloped rim, and a thin lip under it.
            AlleyKit.Taper(name + "_Plate", 0.262f, 0.236f, 0.032f, 4, Mat.Cone, t, Vector3.zero, V(0f, 45f, 0f), true);
            AlleyKit.Taper(name + "_PlateTop", 0.205f, 0.176f, 0.012f, 4, Mat.Cone, t, V(0f, 0.032f, 0f), V(0f, 45f, 0f));

            // The body, lifted onto the plate.
            AlleyKit.MeshObject(name + "_Body", ConeBodyMesh(), Mat.Cone, t, V(0f, 0.044f, 0f), Vector3.zero, Vector3.one, true);

            // The two reflective bands. They are measured from the top of the plate, like the body. Fractions of the cone's height:
            // the narrow band near the tip (78 to 90 percent), the wide band below it (50 to 70 percent), as in the photos.
            AddConeBand(t, name + "_BandTop", 0.78f, 0.90f);
            AddConeBand(t, name + "_BandLow", 0.50f, 0.70f);

            // The dark hole in the tip.
            AlleyKit.Cylinder(name + "_Hole", V(0f, 0.044f + ConeHeight + 0.0008f, 0f), 0.011f, 0.003f, Mat.Rubber, t);
        }

        private static void AddConeBand(Transform parent, string name, float fromFraction, float toFraction)
        {
            float y0 = ConeHeight * fromFraction;
            float y1 = ConeHeight * toFraction;
            float lift = 0.004f; // just outside the body, so the band does not flicker against it
            AlleyKit.Taper(name, ConeRadiusAt(y0) + lift, ConeRadiusAt(y1) + lift, y1 - y0, 20, Mat.White, parent, V(0f, 0.044f + y0, 0f));
        }

        // ------------------------------------------------------------------ orange delineator posts

        // x, lean in degrees, z.
        private static readonly Vector3[] PostSpots =
        {
            new Vector3(1.78f, 3f, -9.5f),
            new Vector3(1.92f, -4f, -8.35f),
        };

        /// <summary>
        /// The tall post from the photos: a heavy black octagonal base, an orange tube, two reflective bands high up and a flat
        /// handle with a slot on top. About 1.07 m tall.
        /// </summary>
        private static void DelineatorPost(Vector3 position, float leanDegrees, string name)
        {
            // Octagonal rubber base: two tiers, like a stack of weights.
            AlleyKit.Taper(name + "_Base", 0.215f, 0.2f, 0.045f, 8, Mat.Rubber, furniture, position, V(0f, 22.5f, 0f), true);
            AlleyKit.Taper(name + "_BaseTop", 0.15f, 0.12f, 0.03f, 8, Mat.Rubber, furniture, position + V(0f, 0.045f, 0f), V(0f, 22.5f, 0f));

            GameObject pivot = new GameObject(name);
            pivot.transform.SetParent(furniture, false);
            pivot.transform.localPosition = position + V(0f, 0.075f, 0f);
            pivot.transform.localEulerAngles = V(0f, 0f, leanDegrees);
            Transform t = pivot.transform;

            const float tube = 0.9f;
            AlleyKit.Taper(name + "_Tube", 0.048f, 0.044f, tube, 14, Mat.Orange, t, Vector3.zero, null, true);
            // Two reflective bands in the upper half, with a gap between them.
            AlleyKit.Taper(name + "_BandA", 0.0485f, 0.0485f, 0.1f, 14, Mat.White, t, V(0f, 0.6f, 0f));
            AlleyKit.Taper(name + "_BandB", 0.0475f, 0.0475f, 0.1f, 14, Mat.White, t, V(0f, 0.74f, 0f));

            // The handle: a flat orange paddle with a dark slot cut in it.
            AlleyKit.Box(name + "_Handle", V(0f, tube + 0.07f, 0f), V(0.08f, 0.15f, 0.026f), Mat.Orange, t);
            AlleyKit.Box(name + "_Slot", V(0f, tube + 0.09f, 0f), V(0.04f, 0.06f, 0.03f), Mat.Rubber, t);
        }

        // ------------------------------------------------------------------ trash bags

        // Different sizes, like real heaps: mostly medium bags, some small shopping bags, a few big contractor bags.
        private const float BagLaneLimit = 1.8f;  // the nearest a bag's edge may come to the centre line (nothing solid within 1.5 m)

        // A bag mesh. Its centre is the origin, it is 1 wide and 1 tall, and it is built for scaling. Every bag gets its own lumps.
        private static Mesh BagMesh(string name, int seed)
        {
            System.Random random = new System.Random(seed);
            float[] phase = new float[5];
            for (int i = 0; i < phase.Length; i++) phase[i] = (float)random.NextDouble() * Mathf.PI * 2f;
            float lean = ((float)random.NextDouble() * 2f - 1f) * 0.12f;      // the top leans to one side
            float stretchX = 0.9f + (float)random.NextDouble() * 0.25f;
            float stretchZ = 0.85f + (float)random.NextDouble() * 0.25f;
            float lumpiness = 0.7f + (float)random.NextDouble() * 0.7f;

            // The outline of a tied bag, as (height 0..1, radius): a flat-ish slumped base, a wide belly, shoulders that fall in to a
            // narrow tied neck, and a small frill above the knot that closes to a tuft.
            float[,] outline =
            {
                { 0.00f, 0.00f }, { 0.01f, 0.24f }, { 0.04f, 0.40f }, { 0.10f, 0.495f }, { 0.28f, 0.53f }, { 0.48f, 0.5f },
                { 0.62f, 0.4f }, { 0.73f, 0.24f }, { 0.80f, 0.115f }, { 0.86f, 0.07f }, { 0.90f, 0.085f }, { 0.935f, 0.15f },
                { 0.965f, 0.11f }, { 0.985f, 0.05f }, { 1.00f, 0.00f }
            };

            const int rings = 30;   // from the bottom pole to the top pole
            const int segments = 20;
            int vertexCount = 2 + (rings - 1) * segments;
            Vector3[] vertices = new Vector3[vertexCount];
            Vector2[] uv = new Vector2[vertexCount];

            vertices[0] = V(0f, -0.5f, 0f);
            vertices[vertexCount - 1] = V(lean * 0.9f, 0.5f, 0f);
            for (int ring = 1; ring < rings; ring++)
            {
                float height01 = ring / (float)rings;

                // Read the radius off the outline.
                float radius = 0f;
                for (int k = 0; k < outline.GetLength(0) - 1; k++)
                {
                    if (height01 >= outline[k, 0] && height01 <= outline[k + 1, 0])
                    {
                        float u = (height01 - outline[k, 0]) / Mathf.Max(0.0001f, outline[k + 1, 0] - outline[k, 0]);
                        u = u * u * (3f - 2f * u);
                        radius = Mathf.Lerp(outline[k, 1], outline[k + 1, 1], u);
                        break;
                    }
                }

                // Lumps and creases are strong on the belly and fade out toward the tied neck.
                float body = 1f - Mathf.Clamp01((height01 - 0.6f) / 0.2f);
                for (int seg = 0; seg < segments; seg++)
                {
                    float angle = seg / (float)segments * Mathf.PI * 2f;
                    float lumps = lumpiness * (0.07f * Mathf.Sin(2f * angle + phase[0] + 5f * height01)
                                              + 0.05f * Mathf.Sin(3f * angle + phase[1] - 4f * height01)
                                              + 0.03f * Mathf.Sin(5f * angle + phase[2] + 9f * height01))
                                + 0.018f * Mathf.Sin(7f * angle + phase[3] + 13f * height01);
                    float r = radius * (1f + lumps * body);
                    float x = r * Mathf.Cos(angle) * stretchX + lean * height01 * height01;
                    float z = r * Mathf.Sin(angle) * stretchZ;
                    float y = height01 - 0.5f - 0.04f * Mathf.Sin(height01 * Mathf.PI) * (1f - height01); // the belly sags a little
                    int index = 1 + (ring - 1) * segments + seg;
                    vertices[index] = V(x, y, z);
                    uv[index] = new Vector2(seg / (float)segments, height01);
                }
            }

            List<int> triangles = new List<int>();
            for (int seg = 0; seg < segments; seg++)
            {
                int next = (seg + 1) % segments;
                // The bottom fan.
                triangles.Add(0);
                triangles.Add(1 + next);
                triangles.Add(1 + seg);
                // The top fan.
                int last = 1 + (rings - 2) * segments;
                triangles.Add(vertexCount - 1);
                triangles.Add(last + seg);
                triangles.Add(last + next);
            }
            for (int ring = 0; ring < rings - 2; ring++)
            {
                int a = 1 + ring * segments;
                int b = 1 + (ring + 1) * segments;
                for (int seg = 0; seg < segments; seg++)
                {
                    int next = (seg + 1) % segments;
                    triangles.Add(a + seg); triangles.Add(a + next); triangles.Add(b + seg);
                    triangles.Add(a + next); triangles.Add(b + next); triangles.Add(b + seg);
                }
            }

            // The fans and strips above are wound the other way round (checked by measuring the faces), so turn every triangle over.
            for (int t = 0; t < triangles.Count; t += 3)
            {
                int swap = triangles[t + 1];
                triangles[t + 1] = triangles[t + 2];
                triangles[t + 2] = swap;
            }

            Mesh mesh = new Mesh();
            mesh.name = name;
            mesh.vertices = vertices;
            mesh.uv = uv;
            mesh.triangles = triangles.ToArray();
            mesh.RecalculateNormals(); // the vertices are shared around the bag, so the shading has no seam
            mesh.RecalculateBounds();
            return mesh;
        }

        // The same name always gives the same number (string.GetHashCode can change from run to run), so a rebuilt alley looks the same.
        private static int StableSeed(string text)
        {
            int seed = 17;
            for (int i = 0; i < text.Length; i++) seed = seed * 31 + text[i];
            return seed;
        }

        private struct PlacedBag
        {
            public float x, z, radius, bottomY, height;
        }

        private static Material BagMaterial()
        {
            float roll = Rand(0f, 1f);
            if (roll < 0.62f) return Mat.Bag;
            if (roll < 0.82f) return Mat.BagGrey;
            return Mat.BagBlue;
        }

        /// <summary>
        /// A heap of trash bags against a wall. "z" is the middle of the heap and "spread" how far it reaches along the alley.
        /// Bags that would touch a keep-out box (a cone, a bin, a crate, the scaffold) are moved or left out, and the bags rest
        /// on each other, so the heap has a real shape.
        /// </summary>
        private static void BagHeap(int side, float z, int count, float spread, string name)
        {
            List<PlacedBag> placed = new List<PlacedBag>();
            int made = 0;
            int tries = 0;
            while (made < count && tries < count * 16)
            {
                tries++;

                // Mostly medium bags, some small ones and a few big ones.
                float roll = Rand(0f, 1f);
                float width = roll < 0.5f ? Rand(0.42f, 0.56f) : (roll < 0.82f ? Rand(0.3f, 0.4f) : Rand(0.62f, 0.78f));
                float height = width * Rand(0.85f, 1.25f);
                float radius = width * 0.5f;

                float x = In(side, Rand(0.32f, 0.85f));
                float bagZ = z + Rand(-spread, spread);
                if (Mathf.Abs(x) - radius < BagLaneLimit) continue;   // keep the middle lane clear
                if (Blocked(x, bagZ, radius + 0.04f)) continue;       // do not touch a cone, a bin or the scaffold

                // Where does it rest? On the kerb or the road, or on the shoulder of a bag it overlaps.
                float bottomY = Mathf.Abs(x) >= RoadHalfWidth - 0.05f ? CurbHeight : 0f;
                float ground = bottomY;
                bool buried = false;
                for (int i = 0; i < placed.Count; i++)
                {
                    PlacedBag other = placed[i];
                    float distance = Mathf.Sqrt((x - other.x) * (x - other.x) + (bagZ - other.z) * (bagZ - other.z));
                    float reach = radius + other.radius;
                    if (distance < reach * 0.28f) { buried = true; break; }  // right inside another bag
                    if (distance < reach * 0.78f)
                    {
                        float onShoulder = other.bottomY + other.height * 0.52f;
                        if (onShoulder > bottomY) bottomY = onShoulder;
                    }
                }
                if (buried || bottomY - ground > 0.75f) continue;          // no towers

                bool lying = width > 0.38f && Rand(0f, 1f) < 0.22f;
                float centreY = lying ? bottomY + width * 0.45f : bottomY + height * 0.5f - height * 0.04f; // sunk a little, so the bottom is flat on the floor
                float yaw = Rand(0f, 360f);
                Vector3 euler = lying ? V(Rand(-10f, 10f), yaw, Rand(0f, 1f) < 0.5f ? Rand(72f, 92f) : -Rand(72f, 92f))
                                      : V(Rand(-9f, 9f), yaw, Rand(-9f, 9f));
                Vector3 scale = V(width, height, width * Rand(0.85f, 1.12f));

                Mesh mesh = BagMesh(name + "_BagMesh" + made, StableSeed(name) + made * 977 + 13);
                AlleyKit.MeshObject(name + "_Bag" + made, mesh, BagMaterial(), furniture, V(x, centreY, bagZ), euler, scale, true);

                placed.Add(new PlacedBag { x = x, z = bagZ, radius = radius, bottomY = bottomY, height = lying ? width : height });
                made++;
            }

            // A flattened carton lying by the heap, if there is room for it.
            float cartonX = In(side, Rand(0.45f, 0.7f));
            float cartonZ = z + Rand(-spread, spread);
            if (Mathf.Abs(cartonX) - 0.3f >= BagLaneLimit && !Blocked(cartonX, cartonZ, 0.35f))
            {
                AlleyKit.Box(name + "_Carton", V(cartonX, CurbHeight + 0.12f, cartonZ), V(0.44f, 0.24f, 0.34f), Mat.Cardboard, furniture, V(0f, Rand(0f, 90f), 0f));
            }
        }

        // ------------------------------------------------------------------ the layout

        private static void BuildTrashHeaps()
        {
            // The anchors were chosen so a heap has a free stretch of kerb: not on the bollards, the cones, the crates or the barrels.
            BagHeap(1, -1.0f, 6, 0.6f, "Bags_R_A");
            BagHeap(-1, -1.3f, 7, 0.65f, "Bags_L_A");
            BagHeap(-1, 2.9f, 5, 0.5f, "Bags_L_B");
            BagHeap(1, 7.8f, 5, 0.55f, "Bags_R_B");
            BagHeap(-1, 9.25f, 3, 0.3f, "Bags_L_C");
        }

        private static void BuildStreetFurniture()
        {
            // Two tall orange posts in the foreground on the right, like the first photo. They lean a little.
            for (int i = 0; i < PostSpots.Length; i++)
            {
                DelineatorPost(V(PostSpots[i].x, 0f, PostSpots[i].z), PostSpots[i].y, "Post_" + (char)('A' + i));
            }

            // Yellow bollards on the left kerb edge.
            for (int i = 0; i < 3; i++)
            {
                float z = -5.4f + i * 0.5f;
                float x = -(RoadHalfWidth + 0.08f);
                AlleyKit.Taper("Bollard_" + i, 0.085f, 0.085f, 1.05f, 12, Mat.Yellow, furniture, V(x, CurbHeight, z), null, true);
                AlleyKit.Sphere("Bollard_Cap_" + i, V(x, CurbHeight + 1.05f, z), V(0.17f, 0.1f, 0.17f), Mat.Yellow, furniture);
                AlleyKit.Taper("Bollard_Band_" + i, 0.088f, 0.088f, 0.06f, 12, Mat.White, furniture, V(x, CurbHeight + 0.82f, z));
            }

            // Cones in a line outside the scaffold. The last one has been knocked over.
            for (int i = 0; i < ConeSpots.Length; i++)
            {
                bool knockedOver = i == ConeSpots.Length - 1;
                TrafficCone(V(ConeSpots[i].x, 0f, ConeSpots[i].z), knockedOver ? 85f : Rand(0f, 90f), knockedOver ? 81f : 0f, "Cone_" + (char)('A' + i));
            }
        }
    }
}
