using UnityEngine;
using UnityEngine.InputSystem;

namespace ApexSingularity.Player
{
    /// <summary>
    /// Over-the-shoulder camera (decision D-014). Mouse or right stick orbits around the target.
    /// A sphere cast pulls the camera forward when a wall is in the way, which matters a lot
    /// in a narrow alley.
    /// </summary>
    [DisallowMultipleComponent]
    public class ThirdPersonCamera : MonoBehaviour
    {
        public Transform target;

        [Header("Position")]
        [Tooltip("How high above the target's feet the camera aims.")]
        public float pivotHeight = 1.6f;
        [Tooltip("How far behind the target the camera sits.")]
        public float distance = 3.2f;
        [Tooltip("Sideways shift. Positive = camera over the RIGHT shoulder.")]
        public float shoulderOffset = 0.6f;

        [Header("Look")]
        [Tooltip("Degrees per mouse pixel.")]
        public float mouseSensitivity = 0.12f;
        [Tooltip("Degrees per second at full right-stick.")]
        public float stickSensitivity = 140f;
        public float minPitch = -15f;
        public float maxPitch = 55f;

        [Header("Wall avoidance")]
        public float collisionRadius = 0.25f;
        [Tooltip("What can block the camera. By default everything except the 'Ignore Raycast' layer, which the player is on.")]
        public LayerMask obstacleMask = ~(1 << 2);

        private float yaw;
        private float pitch = 12f;
        private float currentDistance;
        private float shakeStrength;
        private float shakeDuration;
        private float shakeTimeLeft;

        /// <summary>
        /// Rattles the camera for a moment (an impact). The shake fades out by itself.
        /// </summary>
        public void Shake(float strength, float seconds)
        {
            shakeStrength = strength;
            shakeDuration = Mathf.Max(0.01f, seconds);
            shakeTimeLeft = shakeDuration;
        }

        /// <summary>
        /// Turns the camera to look along a compass direction (0 = toward +Z) and levels it out.
        /// Used by cutscenes when they restart.
        /// </summary>
        public void ResetLook(float yawDegrees)
        {
            yaw = yawDegrees;
            pitch = 12f;
        }

        private void Start()
        {
            currentDistance = distance;
            if (target != null)
            {
                yaw = target.eulerAngles.y;
            }
            SetCursorLocked(true);
        }

        private void Update()
        {
            // Esc frees the mouse so you can reach the Unity editor. A click grabs it back.
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
            {
                SetCursorLocked(false);
            }

            Mouse mouse = Mouse.current;
            if (mouse != null && mouse.leftButton.wasPressedThisFrame && Cursor.lockState != CursorLockMode.Locked)
            {
                SetCursorLocked(true);
            }
        }

        private void LateUpdate()
        {
            if (target == null) return;

            if (Cursor.lockState == CursorLockMode.Locked)
            {
                Vector2 look = ReadLookInput();
                yaw += look.x;
                pitch -= look.y;
                pitch = Mathf.Clamp(pitch, minPitch, maxPitch);
            }

            Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
            Vector3 pivot = target.position + Vector3.up * pivotHeight;

            // Shift to the shoulder, but not through a wall.
            Vector3 origin = pivot + rotation * Vector3.right * shoulderOffset;
            if (Physics.Linecast(pivot, origin, out RaycastHit shoulderHit, obstacleMask, QueryTriggerInteraction.Ignore))
            {
                origin = shoulderHit.point + shoulderHit.normal * collisionRadius;
            }

            // Pull the camera in if something is behind us.
            Vector3 backward = rotation * Vector3.back;
            float wantedDistance = distance;
            if (Physics.SphereCast(origin, collisionRadius, backward, out RaycastHit hit, distance, obstacleMask, QueryTriggerInteraction.Ignore))
            {
                wantedDistance = Mathf.Max(0.4f, hit.distance);
            }

            // Snap in quickly (so we never see through a wall), ease back out slowly.
            if (wantedDistance < currentDistance)
            {
                currentDistance = wantedDistance;
            }
            else
            {
                currentDistance = Mathf.MoveTowards(currentDistance, wantedDistance, 8f * Time.deltaTime);
            }

            transform.position = origin + backward * currentDistance;
            transform.rotation = rotation;

            if (shakeTimeLeft > 0f)
            {
                shakeTimeLeft -= Time.deltaTime;
                float fade = Mathf.Clamp01(shakeTimeLeft / shakeDuration);
                transform.position += Random.insideUnitSphere * shakeStrength * fade;
            }
        }

        private Vector2 ReadLookInput()
        {
            Vector2 look = Vector2.zero;

            Mouse mouse = Mouse.current;
            if (mouse != null)
            {
                look += mouse.delta.ReadValue() * mouseSensitivity;
            }

            Gamepad pad = Gamepad.current;
            if (pad != null)
            {
                look += pad.rightStick.ReadValue() * stickSensitivity * Time.deltaTime;
            }

            return look;
        }

        private static void SetCursorLocked(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }
    }
}
