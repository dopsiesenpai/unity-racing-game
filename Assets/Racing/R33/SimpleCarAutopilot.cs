using UnityEngine;

[RequireComponent(typeof(R33Drive))]
public sealed class SimpleCarAutopilot : MonoBehaviour
{
    [SerializeField, Min(5f)] private float straightSpeedKph = 88f;
    private R33Race race;
    private float straightSpeed;
    private R33Drive car;
    private Vector3[] waypoints;
    private int segment;

    internal void Begin(R33Race race, int finishWaypoint)
    {
        this.race = race;
        car = GetComponent<R33Drive>();
        waypoints = car.route.Center;
        float entrySpeed = Vector3.Dot(car.rb.linearVelocity, car.rb.rotation * Vector3.forward);
        straightSpeed = Mathf.Clamp(entrySpeed, straightSpeedKph / 3.6f, 150f / 3.6f);
        segment = (finishWaypoint + waypoints.Length - 1) % waypoints.Length;
        enabled = true;
    }

    internal void GetControls(out float steering, out float throttle)
    {
        Vector3 position = car.rb.position;
        Vector3 forward = car.rb.rotation * Vector3.forward;
        float forwardSpeed = Vector3.Dot(car.rb.linearVelocity, forward);
        float lookAhead = Mathf.Clamp(7f + forwardSpeed * 0.45f, 7f, 23f);
        int next = (segment + 1) % waypoints.Length;

        // Move the segment cursor forward as the car crosses each waypoint.
        for (int i = 0; i < 12; i++)
        {
            int after = (next + 1) % waypoints.Length;
            Vector3 tangent = waypoints[after] - waypoints[segment];
            if (Vector3.Dot(position - waypoints[next], tangent) < 0)
                break;
            segment = next;
            next = after;
        }

        Vector3 start = waypoints[segment];
        Vector3 span = waypoints[next] - start;
        Vector3 target = start + span * Mathf.Clamp01(Vector3.Dot(position - start, span) / span.sqrMagnitude);
        while (Vector3.Distance(target, waypoints[next]) < lookAhead)
        {
            lookAhead -= Vector3.Distance(target, waypoints[next]);
            target = waypoints[next];
            next = (next + 1) % waypoints.Length;
        }
        target = Vector3.MoveTowards(target, waypoints[next], lookAhead);

        Vector3 local = Quaternion.Inverse(car.rb.rotation) * (target - position);
        float heading = Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg;
        steering = Mathf.Clamp(heading / 24f, -1f, 1f);
        // Carry pace across the line, then ease toward the straightaway target.
        // The race's braking profile lowers the target before the upcoming bends.
        straightSpeed = Mathf.MoveTowards(straightSpeed, straightSpeedKph / 3.6f, 2.2f * Time.fixedDeltaTime);
        float targetSpeed = Mathf.Min(straightSpeed, race.LimitAt(segment));
        targetSpeed *= Mathf.Lerp(1f, 0.55f, Mathf.InverseLerp(0.35f, 1f, Mathf.Abs(steering)));
        throttle = Mathf.Clamp((targetSpeed - forwardSpeed) * 0.26f + 0.08f, -1f, 0.88f);
    }
}
