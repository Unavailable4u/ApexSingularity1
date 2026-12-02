using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using ApexSingularity.Core;

namespace ApexSingularity.EditorTools
{
    /// <summary>
    /// Visual polish step 2: shadows. Without them nothing looks planted on the ground, which is a big part of why
    /// the characters looked like they were floating.
    ///   1. The street lamp now casts real soft shadows. It is the one light worth the cost: it is the brightest,
    ///      it sits over the middle of the alley, and its shadows fall across the characters and the walls.
    ///      The other lights stay shadowless to keep the laptop cool.
    ///   2. Each character gets a BlobShadow, a soft dark oval on the ground (cheap, and it works under every light).
    /// Menu: Apex Singularity > Add Shadows To Open Scene (no rebuild needed). The scene builder calls Apply too.
    /// </summary>
    public static class AlleyShadows
    {
        private const string BlobTexturePath = "Assets/_Project/Art/Textures/T_BlobShadow.png";
        private const string BlobMaterialPath = "Assets/_Project/Art/Materials/M_BlobShadow.mat";
        private const string LampLightName = "Light_Lamp";
        private const string LampBulbName = "Lamp_Bulb";
        private const string GroupName = "Shadows";
        private static readonly string[] CharacterNames = { "Raaid_Placeholder", "Woman_Placeholder", "Thief_Placeholder" };

        [MenuItem("Apex Singularity/Add Shadows To Open Scene")]
        public static void AddToOpenScene()
        {
            if (GameObject.Find(LampLightName) == null)
            {
                EditorUtility.DisplayDialog("Shadows", "No object called " + LampLightName + " was found in the open scene. Open Prototype_Alley first.", "OK");
                return;
            }

            Apply();
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            AssetDatabase.SaveAssets();
            Debug.Log("[Shadows] Done. The lamp casts soft shadows and each character has a contact shadow. Save the scene (Ctrl+S).");
        }

        /// <summary>Safe to call again: it reuses what is already in the scene.</summary>
        public static void Apply()
        {
            EnableLampShadows();
            AddContactShadows();
        }

        private static void EnableLampShadows()
        {
            GameObject lampObject = GameObject.Find(LampLightName);
            if (lampObject != null)
            {
                Light lamp = lampObject.GetComponent<Light>();
                if (lamp != null)
                {
                    lamp.shadows = LightShadows.Soft;
                    lamp.shadowStrength = 0.85f; // not pitch black: the night air and the other lights fill the shadow a little

                    // A point light draws its shadow six times (one per side of a cube). The default size, High (1024), would not
                    // fit six sides into the 2048 shadow atlas of the URP asset. Medium (512) fits and is easy on the laptop.
                    // 0 = Low, 1 = Medium, 2 = High.
                    UniversalAdditionalLightData lightData = lamp.GetUniversalAdditionalLightData();
                    lightData.additionalLightsShadowResolutionTier = 1;
                    EditorUtility.SetDirty(lamp);
                }
            }

            // The glowing bulb sits right next to the light. If it cast a shadow it would block the lamp's own light on one side.
            GameObject bulb = GameObject.Find(LampBulbName);
            if (bulb != null)
            {
                Renderer bulbRenderer = bulb.GetComponent<Renderer>();
                if (bulbRenderer != null) bulbRenderer.shadowCastingMode = ShadowCastingMode.Off;
            }
        }

        private static void AddContactShadows()
        {
            Material material = LoadOrCreateBlobMaterial();

            GameObject group = GameObject.Find(GroupName);
            if (group == null) group = new GameObject(GroupName);

            foreach (string characterName in CharacterNames)
            {
                GameObject character = GameObject.Find(characterName);
                if (character == null) continue;

                string blobName = "Blob_" + characterName;
                GameObject blob = GameObject.Find(blobName);
                if (blob == null)
                {
                    blob = GameObject.CreatePrimitive(PrimitiveType.Quad);
                    blob.name = blobName;
                    blob.transform.SetParent(group.transform, false);
                    UnityEngine.Object.DestroyImmediate(blob.GetComponent<Collider>()); // a flat picture must not block anyone or the camera
                }

                // Where it sits until the game runs (BlobShadow then takes over every frame).
                Vector3 feet = character.transform.position;
                blob.transform.position = new Vector3(feet.x, 0.02f, feet.z);
                blob.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
                blob.transform.localScale = new Vector3(0.9f, 0.9f, 1f);

                MeshRenderer renderer = blob.GetComponent<MeshRenderer>();
                renderer.sharedMaterial = material;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                renderer.lightProbeUsage = LightProbeUsage.Off;
                renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;

                BlobShadow blobShadow = blob.GetComponent<BlobShadow>();
                if (blobShadow == null) blobShadow = blob.AddComponent<BlobShadow>();
                blobShadow.target = character.transform;
            }
        }

        // Sprites/Default is the same see-through shader the rain uses, so it is known to work in this project. It is unlit,
        // does not write depth, and draws after the solid things. The picture's alpha is the oval, the material colour is black.
        private static Material LoadOrCreateBlobMaterial()
        {
            Material material = AssetDatabase.LoadAssetAtPath<Material>(BlobMaterialPath);
            if (material == null)
            {
                Shader shader = Shader.Find("Sprites/Default");
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, BlobMaterialPath);
            }
            material.mainTexture = LoadOrCreateBlobTexture();
            material.color = new Color(0f, 0f, 0f, 0.55f); // how dark the middle of the oval is. Raise the last number for darker.
            EditorUtility.SetDirty(material);
            return material;
        }

        private static Texture2D LoadOrCreateBlobTexture()
        {
            Texture2D existing = AssetDatabase.LoadAssetAtPath<Texture2D>(BlobTexturePath);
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
                    // Solid in the middle, a soft fade to nothing at the rim.
                    float alpha = 1f - AlleyTextures.Ramp(0.05f, 1f, distance);
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(alpha * 255f));
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply();
            return AlleyTextures.SaveSpriteTexture(BlobTexturePath, texture);
        }
    }
}
