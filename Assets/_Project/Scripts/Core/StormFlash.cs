using UnityEngine;
using UnityEngine.Rendering;

namespace ApexSingularity.Core
{
    /// <summary>
    /// Now and then a far-off flash of lightning lights the cloud sky and the tops of the walls, like the stormy sky in the references.
    /// Why: a storm that never flashes feels like a still picture. The flashes are rare, short and weak, and never move the shadows,
    /// so they cannot hide the action. To turn them off, untick this component on the object "StormFlash" (or lower Strength).
    /// Added by AlleyAtmosphere.
    /// </summary>
    [DisallowMultipleComponent]
    public class StormFlash : MonoBehaviour
    {
        [Tooltip("A cold light with no shadows that makes the flash. Intensity is controlled here.")]
        public Light flashLight;

        [Tooltip("How bright the flash light gets at its peak.")]
        public float strength = 0.9f;

        [Tooltip("How much brighter the sky gets at the peak of a flash (1 = no change).")]
        public float skyBoost = 2.6f;

        [Tooltip("Seconds between flashes, shortest and longest.")]
        public Vector2 gap = new Vector2(11f, 26f);

        [Tooltip("Seconds before the first flash.")]
        public float firstDelay = 9f;

        private static readonly int ExposureId = Shader.PropertyToID("_Exposure");

        private Material skyCopy;
        private float baseExposure = 1f;
        private float nextFlash;
        private float flashTime = -1f;
        private float flashLength;

        private void Start()
        {
            nextFlash = Time.time + firstDelay;
            SetFlashLight(0f);

            // Work on a copy of the sky, so the saved sky asset is never changed by playing.
            Material sky = RenderSettings.skybox;
            if (sky != null && sky.HasProperty(ExposureId))
            {
                skyCopy = new Material(sky);
                baseExposure = skyCopy.GetFloat(ExposureId);
                RenderSettings.skybox = skyCopy;
            }
        }

        private void OnDestroy()
        {
            if (skyCopy != null) Destroy(skyCopy);
        }

        private void Update()
        {
            if (flashTime < 0f)
            {
                if (Time.time >= nextFlash)
                {
                    flashTime = 0f;
                    flashLength = 0.45f + Random.value * 0.3f;
                }
                return;
            }

            flashTime += Time.deltaTime;
            float t = flashTime / flashLength;
            float level = 0f;
            if (t < 1f)
            {
                // Two quick flickers and a fading tail.
                level = Mathf.Max(Pulse(t, 0.0f, 0.12f), Pulse(t, 0.22f, 0.18f) * 0.7f, Pulse(t, 0.5f, 0.5f) * 0.35f);
            }

            SetFlashLight(strength * level);
            if (skyCopy != null) skyCopy.SetFloat(ExposureId, baseExposure * Mathf.Lerp(1f, skyBoost, level));

            if (t >= 1f)
            {
                flashTime = -1f;
                nextFlash = Time.time + Random.Range(gap.x, gap.y);
                SetFlashLight(0f);
                if (skyCopy != null) skyCopy.SetFloat(ExposureId, baseExposure);
            }
        }

        // The light is switched off between flashes, so it costs nothing the rest of the time.
        private void SetFlashLight(float intensity)
        {
            if (flashLight == null) return;
            flashLight.intensity = intensity;
            flashLight.enabled = intensity > 0.001f;
        }

        // A little bump: quick rise, slower fall, starting at "start" and lasting "length" (both as a part of the whole flash).
        private static float Pulse(float t, float start, float length)
        {
            float x = (t - start) / length;
            if (x < 0f || x > 1f) return 0f;
            return x < 0.25f ? x / 0.25f : 1f - (x - 0.25f) / 0.75f;
        }
    }
}
