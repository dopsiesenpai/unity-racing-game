using UnityEngine;

[RequireComponent(typeof(BoxCollider))]
public sealed class RaceCheckpoint : MonoBehaviour
{
    [SerializeField] private RaceFinishManager race;
    [SerializeField] private int routeIndex;

    public int RouteIndex => routeIndex;

    private void OnTriggerEnter(Collider other)
    {
        if (other.attachedRigidbody)
            race.PassGate(this, other.attachedRigidbody);
    }
}
