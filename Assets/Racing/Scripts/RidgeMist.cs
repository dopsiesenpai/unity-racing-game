using UnityEngine;

public sealed class RidgeMist : MonoBehaviour
{
    private void LateUpdate()
    {
        float valley = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(5f, 120f, transform.position.y));
        float drift = Mathf.PerlinNoise(transform.position.x * .008f + Time.time * .015f, transform.position.z * .008f);
        RenderSettings.fogDensity = 1.48f * (.0078f + valley * (.002f + .004f * drift));
    }
}
