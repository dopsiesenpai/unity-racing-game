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
        [NonSerialized] public Transform mount;
        [NonSerialized] public Vector3 restPosition;
        [NonSerialized] public Quaternion restRotation;
        [NonSerialized] public float compression, previousCompression;
    }

    [SerializeField] private Wheel[] wheels;
    [SerializeField, Min(1)] private float maxForwardKph = 170f;
    public enum HandlingState { GRIP, DRIFT_ENTER, DRIFTING, DRIFT_EXIT }
    public HandlingState State { get; private set; }
    public float Charge { get; private set; }
    public float Boost => boostTime / Mathf.Max(.01f, boostDuration);
    [Header("Grip and drive")]
    [SerializeField, Min(0)] float turnIn = 12, slowTurn = 97, fastTurn = 43, gripResponse = 16;
    [SerializeField, Min(0)] float acceleration = 12, braking = 23, coastDrag = .75f;
    [Header("Drift (angles in degrees, rates per second)")]
    [SerializeField, Min(0)] float entryKph = 34, entrySeconds = .18f, neutralGrace = .32f;
    [SerializeField, Range(0,1)] float steerThreshold = .25f;
    [SerializeField, Min(0)] float arcTightness = 57, wideArc = 17, maxSlip = 26, entryBite = 6;
    [SerializeField, Min(0)] float yawRecovery = 5, yawLimit = 110, arcResponse = 7;
    [SerializeField, Range(0,1)] float driftDragMultiplier = .22f;
    [SerializeField, Min(0)] float chargeRate = .65f, boostSurge = 14, boostDuration = .48f;
    [Header("Contact and chassis")]
    [SerializeField, Range(0,1)] float wallSlideRetention = .98f;
    [SerializeField, Range(0,1)] float grazingDot = .45f;
    [SerializeField, Min(0)] float downforce = .12f, rollDegrees = 4, pitchDegrees = 2;
    Transform shell;
    float filteredSteer, arcRate, slip, side, age, neutralTime, boostTime, boostStrength;
    float wheelTravel, previousTravel;
    float previousSlip, previousRoll, previousPitch, roll, pitch;
    float entryDirection;
    Vector3 incoming, wall;
    bool tapped;
    [ContextMenu("Handling/Heavy Muscle")]
    void HeavyMuscle() => ApplyPreset(9, 24, 46, .35f, 4, .97f, 16);
    [ContextMenu("Handling/Nimble Drift")]
    void NimbleDrift() => ApplyPreset(12, 26, 57, .22f, 5, .98f, 14);
    [ContextMenu("Handling/Hypercar")]
    void Hypercar() => ApplyPreset(16, 21, 51, .12f, 7, .99f, 20);

    void ApplyPreset(float response, float angle, float arc, float drag, float recovery,
        float retention, float surge)
    {
        turnIn = response;
        maxSlip = angle;
        arcTightness = arc;
        driftDragMultiplier = drag;
        yawRecovery = recovery;
        wallSlideRetention = retention;
        boostSurge = surge;
#if UNITY_EDITOR
        UnityEditor.EditorUtility.SetDirty(this);
#endif
    }
    private Rigidbody body;
    private Pose spawn;
    private float throttle;
    private float steer;
    private float steeringAngle;
    private bool parkingBrake;
    private bool reset;
    private float tippedTime;


    private float driftPoints;

    public float SpeedKph => body ? body.linearVelocity.magnitude * 3.6f : 0f;
    public float MaxForwardKph => maxForwardKph;
    public bool IsDrifting => State == HandlingState.DRIFT_ENTER || State == HandlingState.DRIFTING;
    public float AcceleratorInput => Mathf.Clamp01(throttle);
    public float ChassisSlipDegrees => slip;
    public int AudioResetVersion { get; private set; }
    public int DriftPoints => Mathf.FloorToInt(driftPoints);
    internal TokyoTimeTrial Trial { get; private set; }
    public bool IsBraking => body && (parkingBrake ||
        throttle * Vector3.Dot(body.linearVelocity, transform.forward) < -.35f);

    private void Awake()
    {
        body = GetComponent<Rigidbody>();
        body.constraints |= RigidbodyConstraints.FreezeRotation;
        body.interpolation = RigidbodyInterpolation.Interpolate;
        body.linearDamping = 0;
        shell = new GameObject("Arcade chassis pose").transform;
        shell.SetParent(transform, false);
        for (int i = transform.childCount - 1; i >= 0; --i)
        {
            Transform child = transform.GetChild(i);
            if (child != shell && !child.GetComponentInChildren<Collider>(true))
                child.SetParent(shell, true);
        }
        foreach (var wheel in wheels)
        {
            wheel.mount = new GameObject(wheel.visual.name + " hub").transform;
            wheel.mount.SetParent(shell, false);
            wheel.mount.position = wheel.visual.position;
            wheel.restPosition = wheel.mount.localPosition;
            wheel.visual.SetParent(wheel.mount, true);
            wheel.restRotation = wheel.visual.localRotation;
            if (wheel.steeringCaliper) wheel.steeringCaliper.SetParent(wheel.mount, true);
            var c = wheel.collider;
            var lateral = c.sidewaysFriction;
            lateral.stiffness = 0;
            c.sidewaysFriction = lateral;
            var longitudinal = c.forwardFriction;
            longitudinal.stiffness = 0;
            c.forwardFriction = longitudinal;
        }
        spawn = new Pose(body.position, body.rotation);
        body.centerOfMass = new Vector3(0, .27f, .13f);
    }

    internal void StartTrial(TokyoTimeTrial trial)
    {
        Trial = trial;
        Trial.Reset(body.position);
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
        bool accelerate = keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed;
        bool brake = keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed;
        throttle = brake ? -1f : accelerate ? 1f : 0f;
        steer = (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed ? 1f : 0f)
            - (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed ? 1f : 0f);
        parkingBrake = keyboard.spaceKey.isPressed;
        if ((keyboard.spaceKey.wasPressedThisFrame || keyboard.sKey.wasPressedThisFrame ||
            keyboard.downArrowKey.wasPressedThisFrame) && Mathf.Abs(steer) >= steerThreshold)
        {
            tapped = true;
            entryDirection = steer;
        }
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
            steeringAngle = tippedTime = wheelTravel = previousTravel = 0f;
            slip = previousSlip = roll = previousRoll = pitch = previousPitch = driftPoints = Charge = boostTime = filteredSteer = arcRate = 0;
            State = HandlingState.GRIP; tapped = false; wall = incoming = Vector3.zero;
            reset = false;
            Trial?.Reset(spawn.position);
            AudioResetVersion++;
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

        float dt = Time.fixedDeltaTime;
        bool heldAtStart = Trial != null && Trial.Countdown > 0f;
        Trial?.Step(body.position, dt);
        Vector3 velocity = body.linearVelocity;
        Vector3 forward = body.rotation * Vector3.forward;
        Vector3 planar = Vector3.ProjectOnPlane(velocity, Vector3.up);
        float speed = planar.magnitude;
        bool reverse = Vector3.Dot(planar, forward) < 0;
        int contacts = 0;
        foreach (var wheel in wheels)
            if (wheel.collider.isGrounded) contacts++;
        bool grounded = contacts >= 2;
        previousSlip = slip;
        previousRoll = roll;
        previousPitch = pitch;
        bool brake = parkingBrake || throttle < 0;
        StepDrift(dt, grounded && !heldAtStart && !reverse, speed, brake);
        filteredSteer = Mathf.Lerp(filteredSteer, steer, Blend(turnIn, dt));
        float gripTurn = Mathf.Lerp(slowTurn, fastTurn, Mathf.Clamp01(speed * 3.6f / maxForwardKph));
        float turn = filteredSteer * gripTurn * (reverse ? -1 : 1);
        float pressure = (1 + side * filteredSteer) * .5f;
        if (IsDrifting) turn = side * Mathf.Lerp(wideArc, arcTightness, pressure);
        arcRate = Mathf.Lerp(arcRate, grounded ? turn : 0, Blend(IsDrifting ? arcResponse : turnIn, dt));
        float step = Mathf.Clamp(arcRate, -yawLimit, yawLimit) * Mathf.Clamp01(speed / 4) * dt;
        Quaternion heading = Quaternion.AngleAxis(step, Vector3.up) * body.rotation;
        body.MoveRotation(heading);
        if (grounded || heldAtStart)
        {
            float signed = reverse ? -speed : speed;
            float targetSpeed = throttle < 0 ? -8 : maxForwardKph / 3.6f;
            float change = acceleration;
            if (IsDrifting)
            {
                change = throttle > 0 ? acceleration : 0;
                targetSpeed = maxForwardKph / 3.6f;
                signed = Mathf.Max(0, signed - coastDrag * driftDragMultiplier * dt);
            }
            else if (parkingBrake || throttle == 0)
            {
                targetSpeed = 0;
                change = parkingBrake ? braking : coastDrag;
            }
            else if (signed * throttle < 0) change = braking;
            if (boostTime > 0 && throttle > 0 && !brake)
            {
                change = boostSurge * boostStrength + acceleration;
                targetSpeed = maxForwardKph / 3.6f + boostSurge * boostDuration;
            }
            signed = heldAtStart ? 0 : Mathf.MoveTowards(signed, targetSpeed, change * dt);
            Vector3 aim = heading * Vector3.forward;
            Vector3 travel = speed > .1f ? planar.normalized * (reverse ? -1 : 1) : aim;
            planar = Vector3.Slerp(travel, aim, Blend(gripResponse, dt)).normalized * signed;
            if (wall != Vector3.zero && Vector3.Dot(planar, wall) < 0)
                planar = Vector3.ProjectOnPlane(planar, wall);
            body.linearVelocity = planar + Vector3.up * velocity.y;
            body.AddForce(Vector3.down * speed * downforce, ForceMode.Acceleration);
        }
        previousTravel = wheelTravel;
        wheelTravel += Vector3.Dot(body.linearVelocity, forward) * dt;
        incoming = Vector3.ProjectOnPlane(body.linearVelocity, Vector3.up);
        wall = Vector3.zero;
        float wantedSlip = IsDrifting ? side * Mathf.Min(maxSlip, maxSlip * Mathf.Lerp(.48f, 1, pressure)
            + (State == HandlingState.DRIFT_ENTER ? entryBite : 0)) : 0;
        slip = Mathf.Lerp(slip, wantedSlip, Blend(IsDrifting ? arcResponse : yawRecovery, dt));
        roll = Mathf.Lerp(roll, rollDegrees * Mathf.Clamp(arcRate / Mathf.Max(1, arcTightness), -1, 1), Blend(turnIn, dt));
        pitch = Mathf.Lerp(pitch, pitchDegrees * (Boost > 0 ? -Boost : brake ? 1 : 0), Blend(turnIn, dt));
        boostTime = Mathf.Max(0, boostTime - dt);
        // As the tail rotates out, unwind the front tyres towards the travel direction.
        float steerTarget = filteredSteer * 16 - slip * .95f;
        steeringAngle = Mathf.Lerp(steeringAngle, Mathf.Clamp(steerTarget, -22, 22), Blend(turnIn, dt));
        foreach (var wheel in wheels)
        {
            var c = wheel.collider;
            wheel.previousCompression = wheel.compression;
            c.GetWorldPose(out Vector3 centre, out _);
            float extension = Vector3.Dot(c.transform.TransformPoint(c.center) - centre, c.transform.up);
            float restExtension = Vector3.Dot(transform.TransformPoint(wheel.restPosition)
                - c.transform.TransformPoint(c.center), -c.transform.up);
            wheel.compression = restExtension - Mathf.Clamp(extension, 0, c.suspensionDistance);
            if (!wheel.smoke) continue;
            var emission = wheel.smoke.emission;
            emission.rateOverTime = IsDrifting && wheel.collider.isGrounded ? 31 : 0;
            if (wheel.collider.GetGroundHit(out WheelHit hit))
                wheel.smoke.transform.position = hit.point + Vector3.up * .12f;
        }
    }

    static float Blend(float rate, float dt) => 1 - Mathf.Exp(-rate * dt);

    void StepDrift(float dt, bool eligible, float speed, bool brake)
    {
        age += dt;
        if (State == HandlingState.GRIP && eligible && speed * 3.6f >= entryKph &&
            (tapped || (brake && Mathf.Abs(steer) >= steerThreshold)))
        {
            side = Mathf.Sign(tapped ? entryDirection : steer);
            State = HandlingState.DRIFT_ENTER;
            age = neutralTime = Charge = boostTime = 0;
        }
        tapped = false;
        if (IsDrifting)
        {
            neutralTime = Mathf.Abs(steer) < steerThreshold ? neutralTime + dt : 0;
            if (age >= entrySeconds) State = HandlingState.DRIFTING;
            float quality = Mathf.Clamp01(Mathf.Abs(slip) / Mathf.Max(1, maxSlip))
                * Mathf.Clamp01(speed * 3.6f / maxForwardKph);
            Charge = Mathf.Clamp01(Charge + quality * chargeRate * dt);
            if (Trial is { Finished: false, Countdown: 0f }) driftPoints += quality * 140 * dt;
            if (!eligible || speed < 3 || (State == HandlingState.DRIFTING && (!brake || neutralTime >= neutralGrace)))
            {
                State = HandlingState.DRIFT_EXIT;
                boostStrength = Mathf.Lerp(.25f, 1, Charge);
                boostTime = eligible && speed >= 3 && throttle > 0 ? boostDuration : 0;
                Charge = 0;
            }
        }
        else if (State == HandlingState.DRIFT_EXIT && Mathf.Abs(slip) < .6f)
            State = HandlingState.GRIP;
    }

    void OnCollisionEnter(Collision collision) => Slide(collision);
    void OnCollisionStay(Collision collision) => Slide(collision);

    void Slide(Collision collision)
    {
        for (int i = 0; i < collision.contactCount; i++)
        {
            Vector3 normal = collision.GetContact(i).normal;
            if (Mathf.Abs(normal.y) > .3f) continue;
            normal = Vector3.ProjectOnPlane(normal, Vector3.up).normalized;
            float approach = -Vector3.Dot(incoming.normalized, normal);
            if (approach <= 0 || approach > grazingDot) continue;
            wall = normal;
            Vector3 tangent = Vector3.ProjectOnPlane(incoming, normal).normalized;
            float retained = incoming.magnitude * Mathf.Lerp(1, wallSlideRetention, approach);
            body.linearVelocity = tangent * retained + Vector3.up * body.linearVelocity.y;
            break;
        }
    }
    private void LateUpdate()
    {
        float alpha = Mathf.Clamp01((Time.time - Time.fixedTime) / Time.fixedDeltaTime);
        shell.localRotation = Quaternion.Euler(Mathf.Lerp(previousPitch, pitch, alpha),
            Mathf.Lerp(previousSlip, slip, alpha), Mathf.Lerp(previousRoll, roll, alpha));
        foreach (var wheel in wheels)
        {
            float lift = Mathf.Lerp(wheel.previousCompression, wheel.compression, alpha);
            wheel.mount.localPosition = wheel.restPosition + Vector3.up * lift;
            wheel.mount.localRotation = Quaternion.Euler(0, wheel.front ? steeringAngle : 0, 0);
            float travel = Mathf.Lerp(previousTravel, wheelTravel, alpha);
            float spin = travel * Mathf.Rad2Deg / Mathf.Max(.01f, wheel.collider.radius);
            wheel.visual.localRotation = Quaternion.AngleAxis(spin, Vector3.right) * wheel.restRotation;
        }
    }
}



