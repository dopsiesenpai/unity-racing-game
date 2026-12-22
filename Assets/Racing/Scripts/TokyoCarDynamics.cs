using System;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody))]
public sealed class TokyoCarDynamics : MonoBehaviour
{
    [Serializable]
    public sealed class Wheel
    {
        public WheelCollider collider;
        public Transform visual;
        public Transform steeringCaliper;
        public ParticleSystem smoke;
        public bool front;
    }

    [SerializeField] private Wheel[] wheels;
    [SerializeField, Min(1)] private float maxForwardKph = 170f;

    private Rigidbody body;
    private Pose spawn;
    private float throttle;
    private float steer;
    private float steeringAngle;
    private bool parkingBrake;
    private bool reset;
    private float tippedTime;

    public float SpeedKph => body ? body.linearVelocity.magnitude * 3.6f : 0f;
    public float MaxForwardKph => maxForwardKph;
    public bool IsBraking => body && (parkingBrake ||
        throttle * Vector3.Dot(body.linearVelocity, transform.forward) < -.35f);

    private void Awake()
    {
        body = GetComponent<Rigidbody>();
        spawn = new Pose(body.position, body.rotation);
        body.centerOfMass = new Vector3(0, .27f, .13f);
    }

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null)
        {
            throttle = steer = 0f;
            parkingBrake = false;
            return;
        }
        throttle = (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed ? 1f : 0f)
            - (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed ? 1f : 0f);
        steer = (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed ? 1f : 0f)
            - (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed ? 1f : 0f);
        parkingBrake = keyboard.spaceKey.isPressed;
        reset |= keyboard.rKey.wasPressedThisFrame;
    }

    private void FixedUpdate()
    {
        tippedTime = Vector3.Dot(transform.up, Vector3.up) < .3f ? tippedTime + Time.fixedDeltaTime : 0f;
        if (reset || body.position.y < -7f || tippedTime > 1.8f)
        {
            body.position = spawn.position;
            body.rotation = spawn.rotation;
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
            steeringAngle = tippedTime = 0f;
            reset = false;
            foreach (var wheel in wheels)
            {
                wheel.collider.motorTorque = 0;
                wheel.collider.brakeTorque = 0;
                wheel.collider.steerAngle = 0;
                if (wheel.smoke)
                    wheel.smoke.Clear();
            }
            return;
        }

        float speed = body.linearVelocity.magnitude;
        float forwardSpeed = Vector3.Dot(body.linearVelocity, transform.forward);
        float speedFactor = Mathf.Clamp01(speed * 3.6f / maxForwardKph);
        float maxSteering = Mathf.Lerp(31f, 7.5f, Mathf.InverseLerp(7f, 33f, speed));
        steeringAngle = Mathf.MoveTowards(steeringAngle, steer * maxSteering, 105f * Time.fixedDeltaTime);
        bool changingDirection = throttle != 0 && Mathf.Abs(forwardSpeed) > .8f && throttle * forwardSpeed < 0;
        bool canDrive = !changingDirection && (throttle > 0 ? speedFactor < 1 : forwardSpeed > -8f);
        float torque = canDrive ? throttle * Mathf.Lerp(1550f, 490f, speedFactor * speedFactor) : 0f;

        foreach (var wheel in wheels)
        {
            var collider = wheel.collider;
            collider.steerAngle = wheel.front ? steeringAngle : 0f;
            collider.motorTorque = parkingBrake && !wheel.front ? 0 : torque * (wheel.front ? .36f : 1f);
            collider.brakeTorque = changingDirection ? (wheel.front ? 3100f : 2450f)
                : !wheel.front && parkingBrake ? 3600f : throttle == 0 ? 115f : 0f;
            var friction = collider.sidewaysFriction;
            friction.stiffness = wheel.front ? 1.58f : parkingBrake ? .56f : 1.82f;
            collider.sidewaysFriction = friction;

            if (wheel.smoke)
            {
                var emission = wheel.smoke.emission;
                float rate = 0f;
                if (speed > 5f && collider.GetGroundHit(out WheelHit hit))
                {
                    float slip = Mathf.Max(Mathf.Abs(hit.sidewaysSlip), Mathf.Abs(hit.forwardSlip) * .55f);
                    rate = Mathf.InverseLerp(.23f, .85f, slip) * 45f;
                    if (parkingBrake)
                        rate = Mathf.Max(rate, Mathf.InverseLerp(5f, 18f, speed) * 31f);
                    wheel.smoke.transform.position = hit.point + Vector3.up * .12f;
                }
                emission.rateOverTime = rate;
            }
        }

        int groundedWheels = 0;
        foreach (var wheel in wheels)
            if (wheel.collider.isGrounded)
                groundedWheels++;
        if (groundedWheels >= 2)
        {
            body.AddForce(-transform.up * (speed * 42f), ForceMode.Force);
            float sidewaysSpeed = Vector3.Dot(body.linearVelocity, transform.right);
            float stabilization = parkingBrake ? .22f : Mathf.Lerp(.85f, 1.65f, Mathf.InverseLerp(5f, 24f, speed));
            body.AddForce(-transform.right * Mathf.Clamp(sidewaysSpeed * stabilization, -4.5f, 4.5f),
                ForceMode.Acceleration);
        }
    }

    private void LateUpdate()
    {
        foreach (var wheel in wheels)
        {
            wheel.collider.GetWorldPose(out Vector3 position, out Quaternion rotation);
            wheel.visual.SetPositionAndRotation(position, rotation);
            if (wheel.steeringCaliper)
                wheel.steeringCaliper.SetPositionAndRotation(position,
                    transform.rotation * Quaternion.Euler(0, wheel.collider.steerAngle, 0));
        }
    }
}
