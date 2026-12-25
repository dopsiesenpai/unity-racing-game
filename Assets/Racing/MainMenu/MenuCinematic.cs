using UnityEngine;

public sealed class MenuCinematic : MonoBehaviour
{
    [SerializeField] private Transform car;
    [SerializeField] private Renderer tailRings;
    [SerializeField] private Light rearWash;
    [SerializeField] private Transform exhaust;
    [SerializeField] private Light exhaustGlow;
    [SerializeField] private AudioSource engine;
    [SerializeField] private Vector3 cameraOffset = new(-5.5f, 2.05f, -7.8f);
    [SerializeField] private Vector3 lookOffset = new(-2.15f, 0.75f, 1.9f);
    [SerializeField] private float cycleSeconds = 32f;

    private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
    private MaterialPropertyBlock lamps;
    private Vector3 exhaustRest;

    private void Awake()
    {
        lamps = new MaterialPropertyBlock();
        if (exhaust) exhaustRest = exhaust.localPosition;
        Frame(0f);
    }

    private void LateUpdate()
    {
        if (Time.timeScale == 0f) return;

        float time = Time.timeSinceLevelLoad;
        Frame(time);
        float pulse = Mathf.Pow(0.5f + 0.5f * Mathf.Sin(time * 0.71f - 1.5f), 9f);
        float vibration = (Mathf.PerlinNoise(time * 19f, 0.4f) - 0.5f) * (0.4f + pulse);
        if (engine)
        {
            engine.pitch = 0.94f + pulse * 0.27f;
            engine.volume = 0.23f + pulse * 0.09f;
        }
        if (exhaust) exhaust.localPosition = exhaustRest + Vector3.up * (vibration * 0.012f);
        if (exhaustGlow) exhaustGlow.intensity = 0.11f + pulse * 0.24f + vibration * 0.05f;
        if (rearWash) rearWash.intensity = 1.4f + vibration * 0.09f;
        if (tailRings)
        {
            lamps ??= new MaterialPropertyBlock();
            tailRings.GetPropertyBlock(lamps);
            lamps.SetColor(BaseColor, new Color(1.35f + vibration * 0.08f, 0.012f, 0.008f));
            tailRings.SetPropertyBlock(lamps);
        }
    }

    private void Frame(float time)
    {
        float phase = time * (2f * Mathf.PI / cycleSeconds);
        Vector3 offset = Quaternion.AngleAxis(7f * Mathf.Sin(phase), Vector3.up) * cameraOffset;
        offset *= 1f + 0.07f * (1f - Mathf.Cos(phase));
        offset.y += 0.14f * Mathf.Sin(phase);
        Vector3 position = car.TransformPoint(offset);
        Vector3 target = car.TransformPoint(lookOffset);
        float impulse = (Mathf.PerlinNoise(time * 13f, 1f) - 0.5f) * 0.08f;
        transform.SetPositionAndRotation(position,
            Quaternion.LookRotation(target - position, Vector3.up) * Quaternion.Euler(impulse, 0f, impulse));
    }
}
