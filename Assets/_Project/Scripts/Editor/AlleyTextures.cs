using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.SceneManagement;

namespace ApexSingularity.EditorTools
{
    /// <summary>
    /// Visual polish step 3 (textures): real surface textures on the asphalt, brick and concrete of the alley.
    /// The textures are free CC0 packs from ambientCG.com (public domain, no credit needed, see docs/ASSET_LOG.md).
    ///
    /// Two menu items:
    ///   Apex Singularity > Download Alley Textures (CC0)        gets the packs and wires them into the materials.
    ///   Apex Singularity > Apply Alley Textures To Open Scene   re-wires materials and fixes the tiling in the open scene.
    /// The scene builder calls Apply too. If the textures are not downloaded yet, Apply does nothing and the
    /// old flat colours stay, so the builder never breaks.
    ///
    /// To use a different pack, change the ambientCG id in the Sets table below and run the download again.
    /// Browse packs at https://ambientcg.com/list?type=material (the id is the name, for example Asphalt031).
    /// </summary>
    public static class AlleyTextures
    {
        private const string TexturesRoot = "Assets/_Project/Art/Textures";
        private const string AlleyFolder = TexturesRoot + "/Alley";
        private const string MaterialFolder = "Assets/_Project/Art/Materials";
        private const string DownloadUrlFormat = "https://ambientcg.com/get?file={0}_1K-JPG.zip";

        private class TextureSet
        {
            public readonly string Name;           // used in file names: T_<Name>_BaseColor
            public readonly string MaterialName;   // the material the builder makes
            public readonly string AmbientCgId;
            public readonly float MetersPerTile;   // size of one picture in the world. Bigger number = bigger bricks.
            public readonly Color Tint;            // multiplies the photo. Keeps the night mood and the old brightness.
            public readonly float MinSmoothness;   // shine of the roughest spots
            public readonly float MaxSmoothness;   // shine of the smoothest spots

            public TextureSet(string name, string materialName, string ambientCgId, float metersPerTile, Color tint, float minSmoothness, float maxSmoothness)
            {
                Name = name;
                MaterialName = materialName;
                AmbientCgId = ambientCgId;
                MetersPerTile = metersPerTile;
                Tint = tint;
                MinSmoothness = minSmoothness;
                MaxSmoothness = maxSmoothness;
            }
        }

        // The photo of dry asphalt is rough, so the smoothness is remapped to a wet range. That is what makes the ground read as wet.
        private static readonly TextureSet[] Sets =
        {
            new TextureSet("WetAsphalt", "M_WetAsphalt", "Asphalt031", 3f, new Color(0.35f, 0.37f, 0.42f), 0.45f, 0.90f),
            new TextureSet("AlleyBrick", "M_AlleyBrick", "Bricks097", 1.5f, new Color(0.60f, 0.50f, 0.48f), 0.05f, 0.45f),
            new TextureSet("DarkConcrete", "M_DarkConcrete", "Concrete034", 2f, new Color(0.30f, 0.31f, 0.34f), 0.10f, 0.50f),
        };

        private enum MapKind { Color, Normal, Data }

        // ---------- menu items ----------

        [MenuItem("Apex Singularity/Download Alley Textures (CC0)")]
        public static void DownloadAndApply()
        {
            bool go = EditorUtility.DisplayDialog(
                "Alley textures",
                "This downloads three free CC0 texture packs (about 10 MB) from ambientCG.com and puts them on the asphalt, brick and concrete.\n\n" +
                "It needs an internet connection. Continue?",
                "Download", "Cancel");
            if (!go) return;

            string tempFolder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Temp", "AlleyTextureDownloads"));
            Directory.CreateDirectory(tempFolder);

            int done = 0;
            string problems = "";
            try
            {
                for (int i = 0; i < Sets.Length; i++)
                {
                    TextureSet set = Sets[i];
                    string zipPath = Path.Combine(tempFolder, set.AmbientCgId + "_1K-JPG.zip");

                    // A zip already in the temp folder is reused. That is also the way around a blocked download:
                    // save the zip from the pack's page on ambientCG.com into that folder by hand, then run this again.
                    bool haveZip = File.Exists(zipPath) && new FileInfo(zipPath).Length > 10000;
                    if (!haveZip)
                    {
                        string url = string.Format(DownloadUrlFormat, set.AmbientCgId);
                        string error;
                        if (!Download(url, zipPath, set.AmbientCgId + " (" + (i + 1) + " of " + Sets.Length + ")", out error))
                        {
                            problems += "- " + set.AmbientCgId + ": download failed (" + error + ")\n";
                            Debug.LogError("[Textures] Download failed for " + set.AmbientCgId + ": " + error + " (" + url + ")");
                            continue;
                        }
                    }

                    string message;
                    if (ImportFromZip(set, zipPath, out message)) done++;
                    else
                    {
                        problems += "- " + set.AmbientCgId + ": " + message + "\n";
                        Debug.LogError("[Textures] " + set.AmbientCgId + ": " + message);
                    }
                }
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Apply();

            string summary = done + " of " + Sets.Length + " texture packs are in " + AlleyFolder + ".\n\n";
            if (problems.Length > 0) summary += "Problems:\n" + problems + "\nThe Console has the details. Packs that failed keep their flat colour.\n\n";
            if (done > 0) summary += "Next: Apex Singularity > Build Alley Prototype, or Add Wet Look To Open Scene to refresh the reflections. Then commit the new files (they go through Git LFS).";
            EditorUtility.DisplayDialog("Alley textures", summary, "OK");
        }

        [MenuItem("Apex Singularity/Apply Alley Textures To Open Scene")]
        public static void ApplyToOpenScene()
        {
            int materials = Apply();
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            AssetDatabase.SaveAssets();
            Debug.Log("[Textures] " + materials + " material(s) textured. Save the scene (Ctrl+S).");
        }

        // ---------- applying ----------

        /// <summary>
        /// Puts the downloaded textures on the three materials and fixes the tiling of the boxes in the open scene.
        /// Sets that have no textures yet are skipped (flat colour stays). Returns how many materials got textures.
        /// </summary>
        public static int Apply()
        {
            int textured = ApplyToMaterials();
            if (textured == 0)
            {
                Debug.Log("[Textures] No alley textures found yet. Run Apex Singularity > Download Alley Textures (CC0), then build again. The flat colours are used until then.");
                return 0;
            }
            int boxes = FixBoxUvsInOpenScene();
            Debug.Log("[Textures] " + textured + " material(s) textured, " + boxes + " box(es) retiled.");
            return textured;
        }

        private static int ApplyToMaterials()
        {
            int count = 0;
            foreach (TextureSet set in Sets)
            {
                Material material = AssetDatabase.LoadAssetAtPath<Material>(MaterialFolder + "/" + set.MaterialName + ".mat");
                Texture2D color = AssetDatabase.LoadAssetAtPath<Texture2D>(AlleyFolder + "/T_" + set.Name + "_BaseColor.jpg");
                if (material == null) continue;
                if (color == null)
                {
                    // No pictures (not downloaded, or deleted): make sure no stale map or keyword is left on the material.
                    ClearTextures(material);
                    continue;
                }

                Texture normal = LoadFirst(AlleyFolder + "/T_" + set.Name + "_Normal.jpg", AlleyFolder + "/T_" + set.Name + "_Normal.png");
                Texture metalSmooth = AssetDatabase.LoadAssetAtPath<Texture2D>(AlleyFolder + "/T_" + set.Name + "_MetalSmooth.png");
                Texture occlusion = AssetDatabase.LoadAssetAtPath<Texture2D>(AlleyFolder + "/T_" + set.Name + "_AO.jpg");

                // Tiling stays 1: the box UVs are already in "pictures", one picture per MetersPerTile metres (see FixBoxUvsInOpenScene).
                SetTexture(material, "_BaseMap", color);
                SetColor(material, "_BaseColor", set.Tint);

                SetTexture(material, "_BumpMap", normal);
                SetFloat(material, "_BumpScale", 1f);
                SetKeyword(material, "_NORMALMAP", normal != null);

                // URP reads smoothness from the alpha of the metallic map, and the slider then multiplies it, so it stays at 1.
                SetTexture(material, "_MetallicGlossMap", metalSmooth);
                SetFloat(material, "_Smoothness", 1f);
                SetKeyword(material, "_METALLICSPECGLOSSMAP", metalSmooth != null);

                SetTexture(material, "_OcclusionMap", occlusion);
                SetFloat(material, "_OcclusionStrength", 1f);
                SetKeyword(material, "_OCCLUSIONMAP", occlusion != null);

                EditorUtility.SetDirty(material);
                count++;
            }
            AssetDatabase.SaveAssets();
            return count;
        }

        private static void ClearTextures(Material material)
        {
            SetTexture(material, "_BaseMap", null);
            SetTexture(material, "_BumpMap", null);
            SetTexture(material, "_MetallicGlossMap", null);
            SetTexture(material, "_OcclusionMap", null);
            SetKeyword(material, "_NORMALMAP", false);
            SetKeyword(material, "_METALLICSPECGLOSSMAP", false);
            SetKeyword(material, "_OCCLUSIONMAP", false);
            EditorUtility.SetDirty(material);
        }

        // A Unity cube has a 0 to 1 picture on every face, whatever its size. A wall 24 metres long would show ONE brick
        // picture stretched over the whole wall. So the UVs are rebuilt from the real size: one picture per MetersPerTile
        // metres on every face. Only cube meshes (24 vertices) on the three alley materials are touched.
        private static int FixBoxUvsInOpenScene()
        {
            Dictionary<Material, float> tiles = new Dictionary<Material, float>();
            foreach (TextureSet set in Sets)
            {
                Material material = AssetDatabase.LoadAssetAtPath<Material>(MaterialFolder + "/" + set.MaterialName + ".mat");
                if (material != null && material.HasProperty("_BaseMap") && material.GetTexture("_BaseMap") != null) tiles[material] = set.MetersPerTile;
            }

            int fixedCount = 0;
            MeshRenderer[] renderers = UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None);
            foreach (MeshRenderer renderer in renderers)
            {
                float metersPerTile;
                Material material = renderer.sharedMaterial;
                if (material == null || !tiles.TryGetValue(material, out metersPerTile)) continue;

                MeshFilter filter = renderer.GetComponent<MeshFilter>();
                if (filter == null || filter.sharedMesh == null || filter.sharedMesh.vertexCount != 24) continue;

                // The built-in cube is shared by every box, so each box gets its own copy before its UVs change.
                Mesh mesh = filter.sharedMesh;
                if (mesh.name != "Cube WorldUV")
                {
                    mesh = UnityEngine.Object.Instantiate(mesh);
                    mesh.name = "Cube WorldUV";
                    filter.sharedMesh = mesh;
                }

                Vector3[] vertices = mesh.vertices;
                Vector3[] normals = mesh.normals;
                Vector3 scale = renderer.transform.lossyScale;
                Vector2[] uv = new Vector2[vertices.Length];
                for (int i = 0; i < vertices.Length; i++)
                {
                    Vector3 p = Vector3.Scale(vertices[i], scale) / metersPerTile;
                    Vector3 n = new Vector3(Mathf.Abs(normals[i].x), Mathf.Abs(normals[i].y), Mathf.Abs(normals[i].z));
                    if (n.x >= n.y && n.x >= n.z) uv[i] = new Vector2(p.z, p.y);       // a side wall (faces left or right)
                    else if (n.y >= n.z) uv[i] = new Vector2(p.x, p.z);                  // a top or bottom
                    else uv[i] = new Vector2(p.x, p.y);                                  // a front or back
                }
                mesh.uv = uv;
                mesh.RecalculateTangents(); // the normal map needs tangents that match the new UVs
                fixedCount++;
            }
            return fixedCount;
        }

        // ---------- downloading and importing ----------

        private static bool Download(string url, string destination, string label, out string error)
        {
            using (UnityWebRequest request = UnityWebRequest.Get(url))
            {
                DownloadHandlerFile handler = new DownloadHandlerFile(destination);
                handler.removeFileOnAbort = true;
                request.downloadHandler = handler;
                request.timeout = 120;

                UnityWebRequestAsyncOperation operation = request.SendWebRequest();
                while (!operation.isDone)
                {
                    if (EditorUtility.DisplayCancelableProgressBar("Downloading alley textures", label, operation.progress))
                    {
                        request.Abort();
                        error = "cancelled";
                        return false;
                    }
                    System.Threading.Thread.Sleep(50);
                }

                if (request.result != UnityWebRequest.Result.Success)
                {
                    error = request.error;
                    return false;
                }
            }
            error = null;
            return true;
        }

        private static bool ImportFromZip(TextureSet set, string zipPath, out string message)
        {
            byte[] color = null, normalGl = null, normalDx = null, roughness = null, metalness = null, occlusion = null;
            List<string> names = new List<string>();

            try
            {
                using (FileStream stream = File.OpenRead(zipPath))
                using (ZipArchive archive = new ZipArchive(stream, ZipArchiveMode.Read))
                {
                    foreach (ZipArchiveEntry entry in archive.Entries)
                    {
                        string n = entry.Name;
                        names.Add(n);
                        if (Ends(n, "_Color.jpg")) color = ReadAll(entry);
                        else if (Ends(n, "_NormalGL.jpg")) normalGl = ReadAll(entry);
                        else if (Ends(n, "_NormalDX.jpg")) normalDx = ReadAll(entry);
                        else if (Ends(n, "_Roughness.jpg")) roughness = ReadAll(entry);
                        else if (Ends(n, "_Metalness.jpg")) metalness = ReadAll(entry);
                        else if (Ends(n, "_AmbientOcclusion.jpg")) occlusion = ReadAll(entry);
                    }
                }
            }
            catch (Exception exception)
            {
                // A bad zip is deleted so the next run downloads it again instead of reusing it.
                try { File.Delete(zipPath); } catch (Exception) { }
                message = "could not open the zip (" + exception.Message + "). It was deleted, run the download again.";
                return false;
            }

            if (color == null || roughness == null || (normalGl == null && normalDx == null))
            {
                message = "the zip did not have the expected maps (Color, Normal, Roughness). It contains: " + string.Join(", ", names.ToArray());
                return false;
            }

            Directory.CreateDirectory(AlleyFolder);
            string prefix = AlleyFolder + "/T_" + set.Name + "_";

            File.WriteAllBytes(prefix + "BaseColor.jpg", color);
            Configure(prefix + "BaseColor.jpg", MapKind.Color);

            // Unity wants the OpenGL style normal map (green up). ambientCG ships both styles. If only the DirectX
            // style is there, flip its green channel.
            DeleteIfExists(prefix + "Normal.jpg");
            DeleteIfExists(prefix + "Normal.png");
            if (normalGl != null)
            {
                File.WriteAllBytes(prefix + "Normal.jpg", normalGl);
                Configure(prefix + "Normal.jpg", MapKind.Normal);
            }
            else
            {
                byte[] flipped = FlipGreenToPng(normalDx);
                if (flipped == null) { message = "could not read the normal map"; return false; }
                File.WriteAllBytes(prefix + "Normal.png", flipped);
                Configure(prefix + "Normal.png", MapKind.Normal);
            }

            byte[] metalSmooth = BuildMetalSmoothPng(roughness, metalness, set.MinSmoothness, set.MaxSmoothness);
            if (metalSmooth == null) { message = "could not read the roughness map"; return false; }
            File.WriteAllBytes(prefix + "MetalSmooth.png", metalSmooth);
            Configure(prefix + "MetalSmooth.png", MapKind.Data);

            DeleteIfExists(prefix + "AO.jpg");
            if (occlusion != null)
            {
                File.WriteAllBytes(prefix + "AO.jpg", occlusion);
                Configure(prefix + "AO.jpg", MapKind.Data);
            }

            message = null;
            return true;
        }

        private static void Configure(string assetPath, MapKind kind)
        {
            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
            TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null)
            {
                Debug.LogWarning("[Textures] Could not set import settings for " + assetPath);
                return;
            }

            importer.textureType = kind == MapKind.Normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            importer.sRGBTexture = kind == MapKind.Color;   // colour pictures are sRGB, maps that hold numbers are not
            importer.mipmapEnabled = true;
            importer.maxTextureSize = 1024;                 // 1K is plenty on a laptop and keeps the repo small
            importer.anisoLevel = 4;                        // keeps the ground sharp at grazing angles
            importer.wrapMode = TextureWrapMode.Repeat;
            if (kind == MapKind.Data)
            {
                importer.alphaSource = TextureImporterAlphaSource.FromInput;
                importer.alphaIsTransparency = false;       // the alpha holds smoothness, so it must not be touched up
            }
            importer.SaveAndReimport();
        }

        // Roughness (0 = shiny) becomes URP smoothness in the alpha of a metallic map, squeezed into the wet range of the set.
        private static byte[] BuildMetalSmoothPng(byte[] roughnessBytes, byte[] metalnessBytes, float minSmoothness, float maxSmoothness)
        {
            Texture2D roughness = NewDataTexture();
            Texture2D metalness = null;
            Texture2D result = null;
            try
            {
                if (!roughness.LoadImage(roughnessBytes)) return null;
                Color32[] r = roughness.GetPixels32();

                Color32[] m = null;
                if (metalnessBytes != null)
                {
                    metalness = NewDataTexture();
                    if (metalness.LoadImage(metalnessBytes) && metalness.width == roughness.width && metalness.height == roughness.height) m = metalness.GetPixels32();
                }

                Color32[] output = new Color32[r.Length];
                for (int i = 0; i < r.Length; i++)
                {
                    float smoothness = Mathf.Lerp(maxSmoothness, minSmoothness, r[i].r / 255f);
                    byte metallic = m != null ? m[i].r : (byte)0;
                    output[i] = new Color32(metallic, 0, 0, (byte)Mathf.RoundToInt(smoothness * 255f));
                }

                result = new Texture2D(roughness.width, roughness.height, TextureFormat.RGBA32, false, true);
                result.SetPixels32(output);
                result.Apply();
                return result.EncodeToPNG();
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(roughness);
                if (metalness != null) UnityEngine.Object.DestroyImmediate(metalness);
                if (result != null) UnityEngine.Object.DestroyImmediate(result);
            }
        }

        private static byte[] FlipGreenToPng(byte[] imageBytes)
        {
            Texture2D texture = NewDataTexture();
            try
            {
                if (!texture.LoadImage(imageBytes)) return null;
                Color32[] pixels = texture.GetPixels32();
                for (int i = 0; i < pixels.Length; i++) pixels[i].g = (byte)(255 - pixels[i].g);
                texture.SetPixels32(pixels);
                texture.Apply();
                return texture.EncodeToPNG();
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(texture);
            }
        }

        // ---------- small helpers, also used by AlleyShadows and AlleyWetness ----------

        /// <summary>
        /// Saves a small generated picture (a soft oval, a ring) as a PNG asset with settings that suit a sprite-style
        /// transparent material: clamped edges, no mipmaps, no compression. Returns the imported texture.
        /// </summary>
        public static Texture2D SaveSpriteTexture(string assetPath, Texture2D texture)
        {
            string folder = Path.GetDirectoryName(assetPath);
            if (!string.IsNullOrEmpty(folder)) Directory.CreateDirectory(folder);
            File.WriteAllBytes(assetPath, texture.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(texture);

            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
            TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Default;
                importer.alphaSource = TextureImporterAlphaSource.FromInput;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.filterMode = FilterMode.Bilinear;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
        }

        /// <summary>Smooth 0 to 1 ramp between two edges (what shader people call smoothstep). Mathf.SmoothStep is a different thing.</summary>
        public static float Ramp(float edgeStart, float edgeEnd, float value)
        {
            float t = Mathf.Clamp01((value - edgeStart) / (edgeEnd - edgeStart));
            return t * t * (3f - 2f * t);
        }

        private static Texture2D NewDataTexture()
        {
            return new Texture2D(2, 2, TextureFormat.RGBA32, false, true);
        }

        private static bool Ends(string name, string suffix)
        {
            return name.EndsWith(suffix, StringComparison.OrdinalIgnoreCase);
        }

        private static byte[] ReadAll(ZipArchiveEntry entry)
        {
            using (Stream stream = entry.Open())
            using (MemoryStream memory = new MemoryStream())
            {
                stream.CopyTo(memory);
                return memory.ToArray();
            }
        }

        private static void DeleteIfExists(string assetPath)
        {
            if (File.Exists(assetPath)) AssetDatabase.DeleteAsset(assetPath);
        }

        private static Texture LoadFirst(string pathA, string pathB)
        {
            Texture first = AssetDatabase.LoadAssetAtPath<Texture2D>(pathA);
            return first != null ? first : AssetDatabase.LoadAssetAtPath<Texture2D>(pathB);
        }

        private static void SetTexture(Material material, string property, Texture texture)
        {
            if (material.HasProperty(property)) material.SetTexture(property, texture);
        }

        private static void SetColor(Material material, string property, Color value)
        {
            if (material.HasProperty(property)) material.SetColor(property, value);
        }

        private static void SetFloat(Material material, string property, float value)
        {
            if (material.HasProperty(property)) material.SetFloat(property, value);
        }

        private static void SetKeyword(Material material, string keyword, bool on)
        {
            if (on) material.EnableKeyword(keyword);
            else material.DisableKeyword(keyword);
        }
    }
}
