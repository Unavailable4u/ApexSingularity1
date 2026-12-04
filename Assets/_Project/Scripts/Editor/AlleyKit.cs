using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace ApexSingularity.EditorTools
{
    /// <summary>
    /// Small building blocks shared by the alley look scripts (AlleyDressing, AlleyRain, AlleyAtmosphere):
    /// materials, boxes and cylinders, round shapes made by spinning a profile (lathe), organic puddles, soft light halos,
    /// flat decals, and the pictures the look needs. Every picture is painted by code (AlleyTextureFactory) the first time and
    /// saved under Assets/_Project/Art/Textures/Look, so nothing is downloaded. Delete a picture to make it again, or use
    /// the menu Apex Singularity > Re-make Alley Look Pictures.
    /// </summary>
    internal static class AlleyKit
    {
        public const string MaterialFolder = "Assets/_Project/Art/Materials";
        public const string TextureFolder = "Assets/_Project/Art/Textures/Look";

        // Static batching merges the many small props into a few draw calls (the laptop has integrated graphics).
        // Reflection Probe Static is what lets the baked reflection probe SEE the props. Without it the probe bakes an empty room
        // and the wet ground reflects nothing.
        private const StaticEditorFlags StaticFlags = StaticEditorFlags.BatchingStatic | StaticEditorFlags.ReflectionProbeStatic;

        /// <summary>Anything whose name ends with this stays dynamic (a flickering bulb changes its material while the game runs).</summary>
        public const string DynamicSuffix = "_Flicker";

        public enum PictureUse { Surface, Decal, Sprite, Emission, Sky }

        // ------------------------------------------------------------------ groups and flags

        public static Transform Group(string name, Transform parent)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            return go.transform;
        }

        /// <summary>Marks every mesh under the root as static, so batching and the reflection probe pick them up.</summary>
        public static void MarkStatic(Transform root)
        {
            if (root == null) return;
            MeshRenderer[] renderers = root.GetComponentsInChildren<MeshRenderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                GameObject go = renderers[i].gameObject;
                if (go.name.EndsWith(DynamicSuffix)) continue;
                if (go.GetComponent<ParticleSystem>() != null) continue;
                GameObjectUtility.SetStaticEditorFlags(go, StaticFlags);
            }
        }

        // ------------------------------------------------------------------ materials

        private static Material LoadOrCreate(string name, string shaderName, string fallbackShaderName, out bool isNew)
        {
            string path = MaterialFolder + "/" + name + ".mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            isNew = material == null;
            if (isNew)
            {
                Shader shader = Shader.Find(shaderName);
                if (shader == null && fallbackShaderName != null) shader = Shader.Find(fallbackShaderName);
                if (shader == null) return null;
                material = new Material(shader);
            }
            return material;
        }

        private static void Save(Material material, string name, bool isNew)
        {
            if (isNew) AssetDatabase.CreateAsset(material, MaterialFolder + "/" + name + ".mat");
            else EditorUtility.SetDirty(material);
        }

        /// <summary>A URP Lit material saved as an asset. Reuses and refreshes the asset when it exists.</summary>
        public static Material Lit(string name, Color color, float smoothness, float metallic = 0f, Color? emission = null)
        {
            return LitMapped(name, color, smoothness, metallic, null, null, emission, Vector2.one);
        }

        /// <summary>
        /// A Lit material with optional colour and emission pictures. "tiling" repeats both pictures. With an emission picture the
        /// emission colour multiplies it (use values above 1 for glow that blooms).
        /// </summary>
        public static Material LitMapped(string name, Color color, float smoothness, float metallic, Texture2D baseMap, Texture2D emissionMap, Color? emission, Vector2 tiling)
        {
            bool isNew;
            Material material = LoadOrCreate(name, "Universal Render Pipeline/Lit", "Standard", out isNew);
            if (material == null) return null;

            SetColor(material, "_BaseColor", color);
            SetColor(material, "_Color", color);
            SetFloat(material, "_Smoothness", smoothness);
            SetFloat(material, "_Glossiness", smoothness);
            SetFloat(material, "_Metallic", metallic);

            if (material.HasProperty("_BaseMap"))
            {
                material.SetTexture("_BaseMap", baseMap);
                material.SetTextureScale("_BaseMap", tiling);
            }
            if (material.HasProperty("_MainTex") && !material.HasProperty("_BaseMap"))
            {
                material.SetTexture("_MainTex", baseMap);
                material.SetTextureScale("_MainTex", tiling);
            }

            if (emission.HasValue)
            {
                material.EnableKeyword("_EMISSION");
                SetColor(material, "_EmissionColor", emission.Value);
                if (material.HasProperty("_EmissionMap"))
                {
                    material.SetTexture("_EmissionMap", emissionMap);
                    material.SetTextureScale("_EmissionMap", tiling);
                }
                // Without this flag a material made by script is saved as "emission is black", and Unity switches the glow off the
                // next time it re-imports the material (that is what happened to M_NeonSign and M_LampGlow).
                material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            else
            {
                material.DisableKeyword("_EMISSION");
                SetColor(material, "_EmissionColor", Color.black);
                if (material.HasProperty("_EmissionMap")) material.SetTexture("_EmissionMap", null);
                material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.EmissiveIsBlack;
            }

            Save(material, name, isNew);
            return material;
        }

        /// <summary>
        /// Takes the glints off a Lit material (patch 26). "highlights" = the sharp spots a lamp makes on a surface, "reflections" = the
        /// mirror-like picture of the lamps and neon from the reflection probe. Switching them off makes a dull plastic or cloth that
        /// cannot sparkle. Returns the same material, so it can wrap a Lit call. Call it right after Lit (Lit does not touch these switches).
        /// </summary>
        public static Material Matte(Material material, bool highlights, bool reflections)
        {
            if (material == null) return null;
            SetFloat(material, "_SpecularHighlights", highlights ? 1f : 0f);
            SetFloat(material, "_EnvironmentReflections", reflections ? 1f : 0f);
            if (highlights) material.DisableKeyword("_SPECULARHIGHLIGHTS_OFF"); else material.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
            if (reflections) material.DisableKeyword("_ENVIRONMENTREFLECTIONS_OFF"); else material.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
            EditorUtility.SetDirty(material);
            return material;
        }

        /// <summary>An unlit see-through material (the same Sprites/Default shader the rain uses, known to work in this project).</summary>
        public static Material Sprite(string name, Texture2D texture, Color color, Vector2? tiling = null)
        {
            bool isNew;
            Material material = LoadOrCreate(name, "Sprites/Default", null, out isNew);
            if (material == null)
            {
                Debug.LogWarning("[AlleyKit] Sprites/Default shader not found: " + name + " is skipped.");
                return null;
            }
            material.mainTexture = texture;
            material.color = color;
            material.mainTextureScale = tiling.HasValue ? tiling.Value : Vector2.one;
            Save(material, name, isNew);
            return material;
        }

        private static void SetColor(Material material, string property, Color value)
        {
            if (material.HasProperty(property)) material.SetColor(property, value);
        }

        private static void SetFloat(Material material, string property, float value)
        {
            if (material.HasProperty(property)) material.SetFloat(property, value);
        }

        // ------------------------------------------------------------------ boxes, cylinders, beams

        private static GameObject Finish(GameObject go, string name, Vector3 position, Vector3 scale, Vector3 euler, Material material, Transform parent, bool castShadows)
        {
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localScale = scale;
            go.transform.localEulerAngles = euler;
            Collider collider = go.GetComponent<Collider>();
            if (collider != null) UnityEngine.Object.DestroyImmediate(collider); // decoration: nothing collides with it
            Renderer renderer = go.GetComponent<Renderer>();
            if (renderer != null)
            {
                renderer.sharedMaterial = material;
                renderer.shadowCastingMode = castShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            }
            return go;
        }

        public static GameObject Box(string name, Vector3 position, Vector3 size, Material material, Transform parent, Vector3? euler = null, bool castShadows = false)
        {
            return Finish(GameObject.CreatePrimitive(PrimitiveType.Cube), name, position, size, euler ?? Vector3.zero, material, parent, castShadows);
        }

        /// <summary>A cylinder standing on the Y axis. "length" is its height, "radius" its radius.</summary>
        public static GameObject Cylinder(string name, Vector3 position, float radius, float length, Material material, Transform parent, Vector3? euler = null, bool castShadows = false)
        {
            return Finish(GameObject.CreatePrimitive(PrimitiveType.Cylinder), name, position, new Vector3(radius * 2f, length * 0.5f, radius * 2f), euler ?? Vector3.zero, material, parent, castShadows);
        }

        public static GameObject Sphere(string name, Vector3 position, Vector3 diameters, Material material, Transform parent, Vector3? euler = null, bool castShadows = false)
        {
            return Finish(GameObject.CreatePrimitive(PrimitiveType.Sphere), name, position, diameters, euler ?? Vector3.zero, material, parent, castShadows);
        }

        /// <summary>A thin box that runs from point a to point b (a stair stringer, a brace).</summary>
        public static GameObject Beam(string name, Vector3 a, Vector3 b, float thickness, float depth, Material material, Transform parent, bool castShadows = false)
        {
            Vector3 direction = b - a;
            float length = direction.magnitude;
            if (length < 0.0001f) return null;
            GameObject go = Box(name, (a + b) * 0.5f, new Vector3(thickness, depth, length), material, parent, null, castShadows);
            go.transform.localRotation = Quaternion.LookRotation(direction.normalized, Vector3.up);
            return go;
        }

        /// <summary>A round wire from a to b.</summary>
        public static GameObject Wire(string name, Vector3 a, Vector3 b, float radius, Material material, Transform parent)
        {
            Vector3 direction = b - a;
            float length = direction.magnitude;
            if (length < 0.0001f) return null;
            GameObject go = Cylinder(name, (a + b) * 0.5f, radius, length, material, parent);
            go.transform.localRotation = Quaternion.FromToRotation(Vector3.up, direction.normalized);
            return go;
        }

        /// <summary>A hanging cable: a few straight pieces that follow a parabola, so it sags in the middle.</summary>
        public static void SaggingWire(string name, Vector3 a, Vector3 b, float sag, int pieces, float radius, Material material, Transform parent)
        {
            Vector3 previous = a;
            for (int i = 1; i <= pieces; i++)
            {
                float t = i / (float)pieces;
                Vector3 point = Vector3.Lerp(a, b, t);
                point.y -= sag * (1f - (2f * t - 1f) * (2f * t - 1f));
                Wire(name + "_" + i, previous, point, radius, material, parent);
                previous = point;
            }
        }

        // ------------------------------------------------------------------ lathe: round shapes from a profile

        /// <summary>
        /// Spins a profile (radius, height) around the Y axis. Pass normals for hard edges (caps), or null for smooth shading.
        /// "doubleSided" also draws the inside, for thin open shells such as a lamp shade.
        /// </summary>
        public static Mesh LatheMesh(string name, Vector2[] profile, Vector2[] normals, int segments, bool doubleSided)
        {
            int rings = profile.Length;
            int columns = segments + 1;
            Vector3[] vertices = new Vector3[rings * columns];
            Vector3[] meshNormals = new Vector3[rings * columns];
            Vector2[] uv = new Vector2[rings * columns];

            for (int i = 0; i < rings; i++)
            {
                Vector2 n;
                if (normals != null) n = normals[i];
                else
                {
                    // Smooth: the normal is at right angles to the profile's direction at this point.
                    Vector2 before = profile[Mathf.Max(0, i - 1)];
                    Vector2 after = profile[Mathf.Min(rings - 1, i + 1)];
                    Vector2 tangent = after - before;
                    n = new Vector2(tangent.y, -tangent.x);
                    if (n.sqrMagnitude < 0.000001f) n = Vector2.right;
                    n.Normalize();
                }

                for (int j = 0; j < columns; j++)
                {
                    float angle = j / (float)segments * Mathf.PI * 2f;
                    float cos = Mathf.Cos(angle);
                    float sin = Mathf.Sin(angle);
                    int index = i * columns + j;
                    vertices[index] = new Vector3(profile[i].x * cos, profile[i].y, profile[i].x * sin);
                    meshNormals[index] = new Vector3(n.x * cos, n.y, n.x * sin);
                    uv[index] = new Vector2(j / (float)segments, i / (float)Mathf.Max(1, rings - 1));
                }
            }

            List<int> triangles = new List<int>();
            for (int i = 0; i < rings - 1; i++)
            {
                for (int j = 0; j < segments; j++)
                {
                    int v00 = i * columns + j;
                    int v01 = v00 + 1;
                    int v10 = (i + 1) * columns + j;
                    int v11 = v10 + 1;
                    triangles.Add(v00); triangles.Add(v10); triangles.Add(v01);
                    triangles.Add(v01); triangles.Add(v10); triangles.Add(v11);
                }
            }

            if (doubleSided)
            {
                // The inside: the same triangles the other way round, with the normals turned over.
                int baseCount = vertices.Length;
                Vector3[] allVertices = new Vector3[baseCount * 2];
                Vector3[] allNormals = new Vector3[baseCount * 2];
                Vector2[] allUv = new Vector2[baseCount * 2];
                for (int i = 0; i < baseCount; i++)
                {
                    allVertices[i] = vertices[i];
                    allNormals[i] = meshNormals[i];
                    allUv[i] = uv[i];
                    allVertices[baseCount + i] = vertices[i];
                    allNormals[baseCount + i] = -meshNormals[i];
                    allUv[baseCount + i] = uv[i];
                }
                int triangleCount = triangles.Count;
                for (int t = 0; t < triangleCount; t += 3)
                {
                    triangles.Add(baseCount + triangles[t]);
                    triangles.Add(baseCount + triangles[t + 2]);
                    triangles.Add(baseCount + triangles[t + 1]);
                }
                vertices = allVertices;
                meshNormals = allNormals;
                uv = allUv;
            }

            Mesh mesh = new Mesh();
            mesh.name = name;
            mesh.vertices = vertices;
            mesh.normals = meshNormals;
            mesh.uv = uv;
            mesh.triangles = triangles.ToArray();
            mesh.RecalculateBounds();
            return mesh;
        }

        public static GameObject MeshObject(string name, Mesh mesh, Material material, Transform parent, Vector3 position, Vector3 euler, Vector3 scale, bool castShadows)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localEulerAngles = euler;
            go.transform.localScale = scale;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = castShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            return go;
        }

        // The same shape is used many times (every bollard, every bulb socket), so each shape is made once per build.
        private static readonly Dictionary<string, Mesh> shapeCache = new Dictionary<string, Mesh>();

        /// <summary>Forget the cached shapes. Called at the start of every build, because a new scene destroys the old meshes.</summary>
        public static void ResetCaches()
        {
            shapeCache.Clear();
        }

        /// <summary>A solid tapered cylinder with flat caps (a cone, a post, a drum, a wheel). The base sits at y = 0.</summary>
        public static GameObject Taper(string name, float bottomRadius, float topRadius, float height, int segments, Material material, Transform parent, Vector3 position, Vector3? euler = null, bool castShadows = false)
        {
            string key = "taper_" + bottomRadius.ToString("F3") + "_" + topRadius.ToString("F3") + "_" + height.ToString("F3") + "_" + segments;
            Mesh mesh;
            if (!shapeCache.TryGetValue(key, out mesh))
            {
                Vector2[] profile =
                {
                    new Vector2(0f, 0f), new Vector2(bottomRadius, 0f),
                    new Vector2(bottomRadius, 0f), new Vector2(topRadius, height),
                    new Vector2(topRadius, height), new Vector2(0f, height)
                };
                Vector2 side = new Vector2(height, bottomRadius - topRadius).normalized; // outward and slightly up
                Vector2[] normals =
                {
                    new Vector2(0f, -1f), new Vector2(0f, -1f),
                    side, side,
                    new Vector2(0f, 1f), new Vector2(0f, 1f)
                };
                mesh = LatheMesh("Taper", profile, normals, segments, false);
                shapeCache[key] = mesh;
            }
            return MeshObject(name, mesh, material, parent, position, euler ?? Vector3.zero, Vector3.one, castShadows);
        }

        /// <summary>An open dome, like a lamp shade. Its rim is at y = 0 and the top at y = height.</summary>
        public static GameObject Dome(string name, float radius, float height, Material material, Transform parent, Vector3 position, Vector3? euler = null)
        {
            string key = "dome_" + radius.ToString("F3") + "_" + height.ToString("F3");
            Mesh mesh;
            if (!shapeCache.TryGetValue(key, out mesh))
            {
                const int steps = 8;
                Vector2[] profile = new Vector2[steps + 1];
                for (int i = 0; i <= steps; i++)
                {
                    float angle = i / (float)steps * Mathf.PI * 0.5f;
                    profile[i] = new Vector2(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * height);
                }
                mesh = LatheMesh("Dome", profile, null, 16, true);
                shapeCache[key] = mesh;
            }
            return MeshObject(name, mesh, material, parent, position, euler ?? Vector3.zero, Vector3.one, false);
        }

        // ------------------------------------------------------------------ organic puddle

        /// <summary>A flat blob with a wobbly edge, so it reads as water on the ground and not as a square tile.</summary>
        public static GameObject Puddle(string name, Vector2 centerXZ, float radiusX, float radiusZ, float seed, float yaw, Material material, Transform parent)
        {
            const int points = 36;
            float p1 = seed * 1.7f, p2 = seed * 2.9f, p3 = seed * 4.3f;
            Vector3[] vertices = new Vector3[points + 1];
            Vector3[] normals = new Vector3[points + 1];
            Vector2[] uv = new Vector2[points + 1];
            vertices[0] = Vector3.zero;
            normals[0] = Vector3.up;
            uv[0] = new Vector2(0.5f, 0.5f);

            for (int i = 0; i < points; i++)
            {
                float angle = i / (float)points * Mathf.PI * 2f;
                // Three waves of different size, so the edge has bays and tongues.
                float wobble = 1f + 0.16f * Mathf.Sin(2f * angle + p1) + 0.11f * Mathf.Sin(3f * angle + p2) + 0.06f * Mathf.Sin(5f * angle + p3);
                float x = Mathf.Cos(angle) * radiusX * wobble;
                float z = Mathf.Sin(angle) * radiusZ * wobble;
                vertices[i + 1] = new Vector3(x, 0f, z);
                normals[i + 1] = Vector3.up;
                uv[i + 1] = new Vector2(0.5f + Mathf.Cos(angle) * 0.5f, 0.5f + Mathf.Sin(angle) * 0.5f);
            }

            int[] triangles = new int[points * 3];
            for (int i = 0; i < points; i++)
            {
                int a = i + 1;
                int b = (i + 1) % points + 1;
                // Clockwise seen from above, so the top is the front.
                triangles[i * 3] = 0;
                triangles[i * 3 + 1] = b;
                triangles[i * 3 + 2] = a;
            }

            Mesh mesh = new Mesh();
            mesh.name = name;
            mesh.vertices = vertices;
            mesh.normals = normals;
            mesh.uv = uv;
            mesh.triangles = triangles;
            mesh.RecalculateBounds();
            return MeshObject(name, mesh, material, parent, new Vector3(centerXZ.x, 0.007f, centerXZ.y), new Vector3(0f, yaw, 0f), Vector3.one, false);
        }

        // ------------------------------------------------------------------ lights and halos

        public static Light PointLight(string name, Vector3 position, Color color, float intensity, float range, Transform parent)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            Light light = go.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = color;
            light.intensity = intensity;
            light.range = range;
            light.shadows = LightShadows.None; // AlleyShadows gives the one hero lamp its shadows
            return light;
        }

        /// <summary>
        /// A soft glow around a lamp that always faces the camera. It is one particle that never dies, which is the cheapest
        /// way to get a camera-facing sprite without a script. "star" adds the thin cross of light a camera lens draws.
        /// </summary>
        public static GameObject Halo(string name, Vector3 position, Color color, float size, Transform parent, bool star = false)
        {
            Material material = Sprite(star ? "M_HaloStar" : "M_Halo", star ? Picture("T_Look_GlowStar.png", PictureUse.Sprite, delegate { return AlleyTextureFactory.GlowStar(256); })
                                                                               : Picture("T_Look_GlowSoft.png", PictureUse.Sprite, delegate { return AlleyTextureFactory.GlowSoft(128); }), Color.white);
            if (material == null) return null;

            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;

            ParticleSystem particles = go.AddComponent<ParticleSystem>();
            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ParticleSystem.MainModule main = particles.main;
            main.duration = 1f;
            main.loop = false;
            main.playOnAwake = true;
            main.startLifetime = 100000f;
            main.startSpeed = 0f;
            main.startSize = size;
            main.startColor = color;
            main.maxParticles = 1;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;

            ParticleSystem.EmissionModule emission = particles.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new ParticleSystem.Burst[] { new ParticleSystem.Burst(0f, 1) });

            ParticleSystem.ShapeModule shape = particles.shape;
            shape.enabled = false;

            ParticleSystemRenderer renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return go;
        }

        /// <summary>A flat picture on a wall (damp marks, stains, glow). It faces along "facing" (the way the wall looks into the alley).</summary>
        public static GameObject Decal(string name, Vector3 position, Vector2 size, Vector3 facing, float roll, Material material, Transform parent)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            // A Unity quad shows its picture toward -Z, so look the opposite way to the wall's facing.
            go.transform.localRotation = Quaternion.LookRotation(-facing, Vector3.up) * Quaternion.Euler(0f, 0f, roll);
            go.transform.localScale = new Vector3(size.x, size.y, 1f);
            StripDecal(go, material);
            return go;
        }

        /// <summary>A flat picture lying on the ground. "yaw" turns it around the vertical axis. Its picture's top edge points along +Z at yaw 0.</summary>
        public static GameObject GroundDecal(string name, float x, float y, float z, Vector2 sizeXZ, float yaw, Material material, Transform parent)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(x, y, z);
            go.transform.localRotation = Quaternion.Euler(90f, yaw, 0f);
            go.transform.localScale = new Vector3(sizeXZ.x, sizeXZ.y, 1f);
            StripDecal(go, material);
            return go;
        }

        private static void StripDecal(GameObject go, Material material)
        {
            Collider collider = go.GetComponent<Collider>();
            if (collider != null) UnityEngine.Object.DestroyImmediate(collider);
            Renderer renderer = go.GetComponent<Renderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        // ------------------------------------------------------------------ pictures made by code

        /// <summary>
        /// A painted picture as a PNG asset. The first call paints it and saves it, later calls load the saved file.
        /// "paint" returns the pixels (see AlleyTextureFactory).
        /// </summary>
        public static Texture2D Picture(string fileName, PictureUse use, Func<AlleyTextureFactory.Image> paint)
        {
            string path = TextureFolder + "/" + fileName;
            Texture2D existing = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (existing != null) return existing;

            AlleyTextureFactory.Image image = paint();
            Directory.CreateDirectory(TextureFolder);
            Texture2D texture = new Texture2D(image.width, image.height, TextureFormat.RGBA32, false);
            texture.SetPixels32(image.pixels);
            texture.Apply();
            File.WriteAllBytes(path, texture.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(texture);

            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Default;
                importer.sRGBTexture = true;
                importer.alphaSource = TextureImporterAlphaSource.FromInput;
                importer.alphaIsTransparency = use == PictureUse.Decal || use == PictureUse.Sprite;
                importer.filterMode = FilterMode.Bilinear;
                importer.maxTextureSize = 1024;
                switch (use)
                {
                    case PictureUse.Surface:
                    case PictureUse.Emission:
                        importer.mipmapEnabled = true;
                        importer.wrapMode = TextureWrapMode.Repeat;
                        importer.textureCompression = TextureImporterCompression.CompressedHQ;
                        break;
                    case PictureUse.Decal:
                        importer.mipmapEnabled = true;
                        importer.wrapMode = TextureWrapMode.Clamp;
                        importer.textureCompression = TextureImporterCompression.CompressedHQ;
                        break;
                    case PictureUse.Sprite:
                        importer.mipmapEnabled = false;
                        importer.wrapMode = TextureWrapMode.Clamp;
                        importer.textureCompression = TextureImporterCompression.Uncompressed;
                        break;
                    case PictureUse.Sky:
                        importer.mipmapEnabled = false;
                        importer.wrapModeU = TextureWrapMode.Repeat;
                        importer.wrapModeV = TextureWrapMode.Clamp;
                        importer.textureCompression = TextureImporterCompression.Uncompressed;
                        break;
                }
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        /// <summary>Deletes every picture made by code, so the next build paints them again.</summary>
        [MenuItem("Apex Singularity/Re-make Alley Look Pictures")]
        public static void DeletePictures()
        {
            if (!EditorUtility.DisplayDialog("Alley look pictures", "This deletes the pictures in " + TextureFolder + " so they are painted again at the next build. Continue?", "Delete", "Cancel")) return;
            if (AssetDatabase.IsValidFolder(TextureFolder)) AssetDatabase.DeleteAsset(TextureFolder);
            AssetDatabase.Refresh();
            Debug.Log("[Alley look] Pictures deleted. Run Apex Singularity > Build Alley Prototype to paint them again.");
        }
    }
}
