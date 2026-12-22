using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Camera))]
public sealed class TokyoRaceCamera : MonoBehaviour
{
    [SerializeField] private Transform target;
    [SerializeField] private Rigidbody body;
    private readonly RaycastHit[] hits = new RaycastHit[8];
    [SerializeField] float highSpeedFov = 6, boostFov = 4, chaseLag = .13f;
    private TokyoCarDynamics driver;
    private Camera cameraView;
    private Vector3 velocity;
    private int mode;
    private bool snap = true;
    private Vector3 previousTargetPosition;

    public string ModeName => mode == 1 ? "HIGH CHASE" : "CHASE";

    private void Awake()
    {
        driver = body.GetComponent<TokyoCarDynamics>();
        cameraView = GetComponent<Camera>();
        previousTargetPosition = target.position;
    }

    private void LateUpdate()
    {
        if (!target)
            return;
        if (Keyboard.current?.cKey.wasPressedThisFrame == true)
        {
            mode = (mode + 1) % 2;
            snap = true;
            velocity = Vector3.zero;
        }

        float speed = body.linearVelocity.magnitude;
        if (!snap)
            transform.position += target.position - previousTargetPosition;
        previousTargetPosition = target.position;
        Vector3 targetForward = target.forward;
        Vector3 elevated = target.position + target.up * 1.0f;
        Vector3 cameraTarget;
        Vector3 look;
        float fov;
        cameraView.nearClipPlane = .15f;
        bool high = mode == 1;
        float height = high ? 3.95f : 2.40f;
        float distance = (high ? 7.0f : 5.55f) + Mathf.SmoothStep(0f, high ? .85f : .65f,
            Mathf.InverseLerp(3f, 42f, speed));
        Vector3 prediction = Vector3.ProjectOnPlane(body.linearVelocity, targetForward) * .035f;
        cameraTarget = target.position + Vector3.up * height - targetForward * distance + prediction;
        Vector3 sweep = cameraTarget - elevated;
        float clearance = sweep.magnitude;
        int count = Physics.SphereCastNonAlloc(elevated, .23f, sweep.normalized, hits, clearance,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        for (int index = 0; index < count; index++)
            if (!hits[index].transform.IsChildOf(target))
                clearance = Mathf.Min(clearance, hits[index].distance - .15f);
        cameraTarget = elevated + sweep.normalized * Mathf.Max(.55f, clearance);
        if (snap || (cameraTarget - transform.position).sqrMagnitude > 185)
            transform.position = cameraTarget;
        else
            transform.position = Vector3.SmoothDamp(transform.position, cameraTarget, ref velocity, chaseLag);
        look = target.position + Vector3.up * .85f + targetForward * 6f - transform.position;
        transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(look),
            snap ? 1f : 1 - Mathf.Exp(-20f * Time.deltaTime));
        fov = high ? 58 : 53;
        float speedFov = Mathf.InverseLerp(12f, 42f, speed) * highSpeedFov + (driver ? driver.Boost * boostFov : 0);
        cameraView.fieldOfView = Mathf.Lerp(cameraView.fieldOfView, fov + speedFov,
            snap ? 1f : 1 - Mathf.Exp(-4f * Time.deltaTime));
        snap = false;
    }
}

