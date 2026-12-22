using UnityEngine;

public sealed class StarterFollowCamera : MonoBehaviour
{
    [SerializeField] private Transform target;
    [SerializeField] private Vector3 offset = new Vector3(0f, 6.7f, -10f);
    [SerializeField] private float lookAhead = 4.5f;
    [SerializeField, Min(0f)] private float smoothTime = 0.16f;

    private Vector3 velocity;

    private void LateUpdate()
    {
        if (target == null)
            return;

        Vector3 desiredPosition = target.position + offset;
        if ((desiredPosition - transform.position).sqrMagnitude > 64f)
        {
            transform.position = desiredPosition;
            velocity = Vector3.zero;
        }
        else
        {
            transform.position = Vector3.SmoothDamp(transform.position, desiredPosition, ref velocity, smoothTime);
        }

        transform.rotation = Quaternion.LookRotation(Vector3.forward * lookAhead - offset);
    }
}
