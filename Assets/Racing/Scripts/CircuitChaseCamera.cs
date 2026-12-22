using UnityEngine;

public sealed class CircuitChaseCamera : MonoBehaviour
{
    [SerializeField] private Transform target;
    [SerializeField, Min(1f)] private float distance = 7.4f;
    [SerializeField, Min(1f)] private float height = 3.4f;
    [SerializeField, Min(0.01f)] private float smoothTime = 0.16f;

    private Vector3 velocity;

    private void LateUpdate()
    {
        if (target == null)
            return;

        Vector3 position = target.position + Vector3.up * height - target.forward * distance;
        if ((position - transform.position).sqrMagnitude > 225f)
        {
            transform.position = position;
            velocity = Vector3.zero;
        }
        else
        {
            transform.position = Vector3.SmoothDamp(transform.position, position, ref velocity, smoothTime);
        }

        Vector3 look = target.position + Vector3.up * 0.9f + target.forward * 5f;
        Quaternion rotation = Quaternion.LookRotation(look - transform.position);
        transform.rotation = Quaternion.Slerp(transform.rotation, rotation, 1f - Mathf.Exp(-13f * Time.deltaTime));
    }
}
