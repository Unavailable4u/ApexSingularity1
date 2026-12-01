using UnityEngine;
using UnityEngine.InputSystem;

namespace ApexSingularity.Player
{
    /// <summary>
    /// Basic third-person movement for the placeholder Raaid (T-103).
    /// Moves relative to the camera, turns the body toward the move direction.
    /// Reads the NEW Input System directly (the project has the old one switched off).
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CharacterController))]
    public class PlayerMotor : MonoBehaviour
    {
        [Tooltip("The camera that defines which way is 'forward'. Filled in automatically if empty.")]
        public Transform cameraTransform;

        [Header("Speed")]
        public float walkSpeed = 3.5f;
        public float runSpeed = 6f;

        [Header("Feel")]
        [Tooltip("Degrees per second the body turns toward the move direction.")]
        public float turnSpeed = 720f;
        public float gravity = -20f;

        private CharacterController controller;
        private float verticalVelocity;

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            if (cameraTransform == null && Camera.main != null)
            {
                cameraTransform = Camera.main.transform;
            }
        }

        private void Update()
        {
            Vector2 input = ReadMoveInput();

            // "Forward" and "right" on the flat ground, taken from where the camera looks.
            Vector3 forward = Vector3.forward;
            Vector3 right = Vector3.right;
            if (cameraTransform != null)
            {
                forward = Vector3.ProjectOnPlane(cameraTransform.forward, Vector3.up).normalized;
                right = Vector3.ProjectOnPlane(cameraTransform.right, Vector3.up).normalized;
            }

            Vector3 direction = forward * input.y + right * input.x;
            if (direction.sqrMagnitude > 1f)
            {
                direction.Normalize();
            }

            if (direction.sqrMagnitude > 0.0001f)
            {
                Quaternion targetRotation = Quaternion.LookRotation(direction, Vector3.up);
                transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRotation, turnSpeed * Time.deltaTime);
            }

            // A small downward push keeps the controller glued to the ground.
            if (controller.isGrounded && verticalVelocity < 0f)
            {
                verticalVelocity = -2f;
            }
            verticalVelocity += gravity * Time.deltaTime;

            float speed = IsRunning() ? runSpeed : walkSpeed;
            Vector3 velocity = direction * speed + Vector3.up * verticalVelocity;
            controller.Move(velocity * Time.deltaTime);
        }

        private static Vector2 ReadMoveInput()
        {
            Vector2 move = Vector2.zero;

            Keyboard keyboard = Keyboard.current;
            if (keyboard != null)
            {
                if (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed) move.y += 1f;
                if (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed) move.y -= 1f;
                if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed) move.x += 1f;
                if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed) move.x -= 1f;
            }

            Gamepad pad = Gamepad.current;
            if (pad != null)
            {
                Vector2 stick = pad.leftStick.ReadValue();
                if (stick.sqrMagnitude > move.sqrMagnitude)
                {
                    move = stick;
                }
            }

            return Vector2.ClampMagnitude(move, 1f);
        }

        private static bool IsRunning()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard.leftShiftKey.isPressed) return true;

            Gamepad pad = Gamepad.current;
            return pad != null && pad.leftStickButton.isPressed;
        }
    }
}
