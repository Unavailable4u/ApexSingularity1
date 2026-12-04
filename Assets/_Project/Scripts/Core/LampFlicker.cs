using UnityEngine;

namespace ApexSingularity.Core
{
    /// <summary>
    /// Makes a tired lamp flicker: its light and its bulb glow dip and flutter, with the odd short drop-out, like a failing street lamp.
    /// Why: in the reference photos the red and the cold lamps look unreliable, which adds menace. Only a couple of lamps get this;
    /// the main amber lamps stay steady so the fight is always readable.
    /// Added by AlleyDressing. The bulb object must not be static (AlleyKit keeps objects named *_Flicker dynamic).
    /// </summary>
    [DisallowMultipleComponent]
    public class LampFlicker : MonoBehaviour
    {
        [Tooltip("The light that flickers.")]
        public Light lamp;

        [Tooltip("The bulb mesh whose glow flickers too. Optional.")]
        public Renderer bulb;

        [Tooltip("How deep the flutter goes. 0 = steady, 1 = from full to dark.")]
        [Range(0f, 1f)] public float depth = 0.3f;

        [Tooltip("How fast the flutter is, in wobbles per second.")]
        public float speed = 9f;

        [Tooltip("How often the lamp drops out for an instant (average per second).")]
        public float dropoutsPerSecond = 0.15f;

        [Tooltip("How long a drop-out lasts, in seconds.")]
        public float dropoutSeconds = 0.09f;

        private static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");

        private float baseIntensity;
        private Color baseEmission = Color.white;
        private MaterialPropertyBlock block;
        private float seed;
        private float dropoutLeft;

        private void Awake()
        {
            seed = Random.value * 100f;
            if (lamp != null) baseIntensity = lamp.intensity;
            if (bulb != null && bulb.sharedMaterial != null && bulb.sharedMaterial.HasProperty(EmissionId))
            {
                baseEmission = bulb.sharedMaterial.GetColor(EmissionId);
            }
            block = new MaterialPropertyBlock();
        }

        private void Update()
        {
            // Time.deltaTime follows the slow-motion, so a flicker slows down with the punches, which looks right.
            float dt = Time.deltaTime;
            if (dropoutLeft > 0f) dropoutLeft -= dt;
            else if (Random.value < dropoutsPerSecond * dt) dropoutLeft = dropoutSeconds * (0.6f + Random.value * 0.8f);

            float wobble = Mathf.PerlinNoise(seed, Time.time * speed);
            float level = 1f - depth * (1f - wobble);
            if (dropoutLeft > 0f) level *= 0.08f;

            if (lamp != null) lamp.intensity = baseIntensity * level;
            if (bulb != null)
            {
                bulb.GetPropertyBlock(block);
                block.SetColor(EmissionId, baseEmission * level);
                bulb.SetPropertyBlock(block);
            }
        }
    }
}
