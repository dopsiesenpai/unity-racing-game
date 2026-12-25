using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody))]
public sealed class CircuitCar : MonoBehaviour
{
    [SerializeField, Min(1f)] private float topSpeed = 35f;
    [SerializeField, Min(1f)] private float acceleration = 13f;
    [SerializeField, Min(1f)] private float brakeStrength = 26f;
    [SerializeField, Min(1f)] private float steeringRate = 86f;

    [SerializeField] private TokyoRaceRoute recoveryRoute;
    private Rigidbody body;
    private Vector3 spawnPosition;
    private Quaternion spawnRotation;
    private float throttle;
    private float steering;
    private bool handbrake;
    private bool resetRequested;

    private void Awake()
    {
        body = GetComponent<Rigidbody>();
        spawnPosition = body.position;
        spawnRotation = body.rotation;
    }

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null)
        {
            throttle = 0f;
            steering = 0f;
            handbrake = false;
            return;
        }

        throttle = (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed ? 1 : 0)
            - (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed ? 1 : 0);
        steering = (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed ? 1 : 0)
            - (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed ? 1 : 0);
        handbrake = keyboard.spaceKey.isPressed;
        resetRequested |= keyboard.rKey.wasPressedThisFrame;
    }

    private void FixedUpdate()
    {
        if (resetRequested || body.position.y < (recoveryRoute ? -35f : -4f))
        {
            if (recoveryRoute)
            {
                var points = recoveryRoute.Center;
                int nearest = recoveryRoute.Nearest(body.position);
                Vector3 direction = points[(nearest + 2) % points.Length]
                    - points[(nearest + points.Length - 2) % points.Length];
                spawnPosition = points[nearest] + Vector3.up;
                spawnRotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(direction, Vector3.up));
            }
            body.position = spawnPosition;
            body.rotation = spawnRotation;
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
            resetRequested = false;
            return;
        }

        Quaternion rotation = body.rotation;
        Vector3 forward = rotation * Vector3.forward;
        Vector3 right = rotation * Vector3.right;
        Vector3 velocity = body.linearVelocity;
        float forwardSpeed = Vector3.Dot(velocity, forward);
        float sideSpeed = Vector3.Dot(velocity, right);
        float dt = Time.fixedDeltaTime;

        float targetSpeed = throttle > 0f ? topSpeed : throttle < 0f ? -8f : 0f;
        bool changingDirection = Mathf.Abs(forwardSpeed) > 0.3f && throttle * forwardSpeed < 0f;
        float rate = changingDirection ? brakeStrength : throttle == 0f ? 3f : acceleration;
        if (handbrake)
        {
            targetSpeed = 0f;
            rate = brakeStrength * 0.7f;
        }
        forwardSpeed = Mathf.MoveTowards(forwardSpeed, targetSpeed, rate * dt);
        sideSpeed *= Mathf.Exp(-(handbrake ? 1.7f : 8f) * dt);
        body.linearVelocity = forward * forwardSpeed + right * sideSpeed + Vector3.up * velocity.y;

        float steeringGrip = Mathf.Clamp01(Mathf.Abs(forwardSpeed) / 4f);
        steeringGrip *= Mathf.Lerp(1f, 0.58f, Mathf.Abs(forwardSpeed) / topSpeed);
        float yaw = steering * Mathf.Sign(forwardSpeed) * steeringRate * steeringGrip * dt;
        body.MoveRotation(rotation * Quaternion.Euler(0f, yaw, 0f));
    }
}
