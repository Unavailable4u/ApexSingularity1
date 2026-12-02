using UnityEngine;

namespace ApexSingularity.Core
{
    /// <summary>
    /// A cheap fake contact shadow: a soft dark oval that lies on the ground under a character.
    /// Why: the moon's shadows are faint and the lamp's shadow only covers part of the alley, so people can look
    /// pasted on the ground. A small dark oval under the feet is what makes them feel planted.
    /// The oval is its own object (NOT a child of the character), so a falling or tipping character root does not
    /// tip the oval over. It follows the footprint of the body, so it stretches out when the body lies down.
    /// Added by AlleyShadows (menu: Apex Singularity > Add Shadows To Open Scene).
    /// </summary>
    [DisallowMultipleComponent]
    public class BlobShadow : MonoBehaviour
    {
        [Tooltip("The character this oval belongs to (the root object that holds the body).")]
        public Transform target;

        [Tooltip("Height above the ground (y = 0). A hair above the puddles, which sit at about 0.011.")]
        public float groundHeight = 0.02f;

        [Tooltip("Oval size = the footprint of the body times this number.")]
        public float footprintScale = 1.15f;

        [Tooltip("Smallest and largest oval size in metres, so arms swinging do not make it jump around.")]
        public float minSize = 0.7f;
        public float maxSize = 2.4f;

        [Tooltip("How quickly the oval follows the body. Higher is snappier.")]
        public float followSpeed = 15f;

        private Renderer[] bodyRenderers;
        private Renderer blobRenderer;
        private bool placed;

        private void Awake()
        {
            blobRenderer = GetComponent<Renderer>();
            CacheBodyRenderers();
        }

        private void LateUpdate()
        {
            if (target == null) return;
            if (bodyRenderers == null) CacheBodyRenderers();

            bool visible = target.gameObject.activeInHierarchy && bodyRenderers.Length > 0;
            if (blobRenderer != null) blobRenderer.enabled = visible;
            if (!visible) return;

            // The footprint is the box around the body, seen from above. A standing body gives a small oval,
            // a body lying down gives a long one.
            bool hasBounds = false;
            Bounds bounds = new Bounds(target.position, Vector3.zero);
            for (int i = 0; i < bodyRenderers.Length; i++)
            {
                if (bodyRenderers[i] == null || !bodyRenderers[i].enabled) continue;
                if (!hasBounds) { bounds = bodyRenderers[i].bounds; hasBounds = true; }
                else bounds.Encapsulate(bodyRenderers[i].bounds);
            }
            if (!hasBounds) return;

            float sizeX = Mathf.Clamp(bounds.size.x * footprintScale, minSize, maxSize);
            float sizeZ = Mathf.Clamp(bounds.size.z * footprintScale, minSize, maxSize);
            Vector3 wantedPosition = new Vector3(bounds.center.x, groundHeight, bounds.center.z);
            Vector3 wantedScale = new Vector3(sizeX, sizeZ, 1f);

            // A quad stands up by default. Turned 90 degrees around X it lies flat, and its local Y becomes world Z.
            transform.rotation = Quaternion.Euler(90f, 0f, 0f);

            if (!placed)
            {
                // First frame: snap into place, do not glide in from the origin.
                transform.position = wantedPosition;
                transform.localScale = wantedScale;
                placed = true;
                return;
            }

            float blend = 1f - Mathf.Exp(-followSpeed * Time.deltaTime);
            transform.position = Vector3.Lerp(transform.position, wantedPosition, blend);
            transform.localScale = Vector3.Lerp(transform.localScale, wantedScale, blend);
        }

        // The character's own meshes decide the footprint. Small props (the purse) are left out when a body mesh exists.
        private void CacheBodyRenderers()
        {
            bodyRenderers = new Renderer[0];
            if (target == null) return;

            SkinnedMeshRenderer[] skinned = target.GetComponentsInChildren<SkinnedMeshRenderer>();
            if (skinned.Length > 0)
            {
                bodyRenderers = new Renderer[skinned.Length];
                for (int i = 0; i < skinned.Length; i++) bodyRenderers[i] = skinned[i];
                return;
            }
            bodyRenderers = target.GetComponentsInChildren<Renderer>(); // the capsule fallback
        }
    }
}
