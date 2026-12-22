using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public sealed class StarterPlayer : MonoBehaviour
{
    [SerializeField, Min(0f)] private float moveSpeed = 5.5f;
    [SerializeField, Min(0f)] private float jumpHeight = 1.5f;
    [SerializeField, Min(0.01f)] private float gravity = 22f;
    [SerializeField] private float fallResetHeight = -8f;

    private CharacterController controller;
    private Vector3 spawnPosition;
    private float verticalSpeed;

    private void Awake()
    {
        controller = GetComponent<CharacterController>();
        spawnPosition = transform.position;
    }

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if ((keyboard != null && keyboard.rKey.wasPressedThisFrame) || transform.position.y < fallResetHeight)
        {
            controller.enabled = false;
            transform.position = spawnPosition;
            controller.enabled = true;
            verticalSpeed = 0f;
            return;
        }

        Vector2 input = Vector2.zero;
        if (keyboard != null)
        {
            input.x = (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed ? 1 : 0)
                - (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed ? 1 : 0);
            input.y = (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed ? 1 : 0)
                - (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed ? 1 : 0);
        }

        if (controller.isGrounded && verticalSpeed <= 0f)
        {
            verticalSpeed = keyboard != null && keyboard.spaceKey.wasPressedThisFrame
                ? Mathf.Sqrt(2f * gravity * jumpHeight)
                : -2f;
        }

        verticalSpeed -= gravity * Time.deltaTime;
        input = Vector2.ClampMagnitude(input, 1f);
        Vector3 velocity = new Vector3(input.x * moveSpeed, verticalSpeed, input.y * moveSpeed);
        CollisionFlags collisions = controller.Move(velocity * Time.deltaTime);
        if ((collisions & CollisionFlags.Above) != 0 && verticalSpeed > 0f)
            verticalSpeed = 0f;
    }
}
