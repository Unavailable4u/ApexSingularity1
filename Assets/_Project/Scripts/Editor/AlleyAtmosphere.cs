using UnityEngine;
using UnityEngine.Rendering;

namespace ApexSingularity.EditorTools
{
    /// <summary>
    /// The air of the alley (patch 25): the colour of the shadows, the fog, the sky and the moon, set from the reference photos.
    ///   - Teal-navy everywhere in the dark (fog, ambient light, sky), so the warm amber lamps and the red and pink accents stand out.
    ///   - Fog that is thick enough to turn the far end into a hazy glow, as in the photos with the bright end of the alley.
    ///   - A cloudy night sky (a Panoramic skybox painted by code) that shows in the gap between the tall walls.
    ///   - A rare, weak flash of far-off lightning (StormFlash).
    /// Called by AlleyPrototypeBuilder after the camera exists. All numbers are in this file and listed in docs/VISUAL_POLISH.md.
    /// </summary>
    internal static class AlleyAtmosphere
    {
        public static readonly Color FogColor = new Color(0.045f, 0.085f, 0.12f);

        public static void Apply(Camera camera, Light moon, Transform lights)
        {
            // ---------- fog and ambient light ----------
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = FogColor;
            RenderSettings.fogDensity = 0.028f;

            // Three colours instead of one: a little more light from above than from the ground, so walls are not flat grey.
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.05f, 0.08f, 0.15f);
            RenderSettings.ambientEquatorColor = new Color(0.04f, 0.06f, 0.09f);
            RenderSettings.ambientGroundColor = new Color(0.02f, 0.03f, 0.04f);

            // ---------- the moon: a weak, cold fill. The tall walls hold most of its light off the floor. ----------
            if (moon != null)
            {
                moon.color = new Color(0.4f, 0.55f, 0.9f);
                moon.intensity = 0.45f;
                moon.shadowStrength = 0.85f;
                moon.transform.rotation = Quaternion.Euler(58f, -28f, 0f);
            }

            // ---------- the sky ----------
            Material sky = MakeSky();
            RenderSettings.skybox = sky;
            camera.backgroundColor = new Color(0.02f, 0.04f, 0.08f);
            camera.clearFlags = sky != null ? CameraClearFlags.Skybox : CameraClearFlags.SolidColor;

            // ---------- lightning ----------
            GameObject flash = new GameObject("StormFlash");
            flash.transform.SetParent(lights, false);
            flash.transform.rotation = Quaternion.Euler(62f, 150f, 0f);
            Light flashLight = flash.AddComponent<Light>();
            flashLight.type = LightType.Directional;
            flashLight.color = new Color(0.72f, 0.82f, 1f);
            flashLight.intensity = 0f;
            flashLight.shadows = LightShadows.None; // it must never move the shadows around
            flashLight.enabled = false;             // StormFlash switches it on for the instant of a flash
            ApexSingularity.Core.StormFlash storm = flash.AddComponent<ApexSingularity.Core.StormFlash>();
            storm.flashLight = flashLight;
        }

        private static Material MakeSky()
        {
            Shader shader = Shader.Find("Skybox/Panoramic");
            if (shader == null)
            {
                Debug.LogWarning("[Atmosphere] The Skybox/Panoramic shader was not found. The sky stays a plain dark colour.");
                return null;
            }

            Texture2D picture = AlleyKit.Picture("T_Look_Sky.png", AlleyKit.PictureUse.Sky, delegate { return AlleyTextureFactory.SkyPanorama(1024, 512, 7); });

            string path = AlleyKit.MaterialFolder + "/M_AlleySky.mat";
            Material material = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>(path);
            bool isNew = material == null;
            if (isNew) material = new Material(shader);
            material.shader = shader;
            material.SetTexture("_MainTex", picture);
            if (material.HasProperty("_Exposure")) material.SetFloat("_Exposure", 1.15f);
            if (material.HasProperty("_Tint")) material.SetColor("_Tint", Color.white);
            if (material.HasProperty("_Rotation")) material.SetFloat("_Rotation", 0f);
            if (isNew) UnityEditor.AssetDatabase.CreateAsset(material, path);
            else UnityEditor.EditorUtility.SetDirty(material);
            return material;
        }
    }
}
