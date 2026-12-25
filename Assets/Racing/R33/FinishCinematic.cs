using Unity.Cinemachine;
using UnityEngine;

[System.Serializable]
internal sealed class FinishCinematic
{
    // Yaw is relative to the car, so every shot keeps tracking through bends.
    private static readonly (string name, float seconds, float yaw, float pitch, float radius, float fov)[] Sequence =
    {
        ("Rear Chase", 2.6f, -17f, 13f, 7.2f, 53f),
        ("Low Side Tracking", 2.4f, 82f, 7f, 7.5f, 49f),
        ("Front Three-Quarter", 2.8f, -143f, 12f, 8.0f, 48f),
        ("Wide High Chase", 3.2f, 33f, 32f, 10.8f, 48f)
    };

    [SerializeField] private CinemachineOrbitalFollow[] shots = new CinemachineOrbitalFollow[Sequence.Length];
    [SerializeField] private CinemachineBrain brain;
    [SerializeField] private CinemachineBlendDefinition previousBlend;
    [SerializeField] private int current;
    [SerializeField] private float elapsed;

    public FinishCinematic(CinemachineBrain brain, CinemachineOrbitalFollow template)
    {
        this.brain = brain;
        previousBlend = brain.DefaultBlend;
        shots[0] = template;
        for (int i = 1; i < shots.Length; i++)
            shots[i] = Object.Instantiate(template, template.transform.parent);
    }

    public void Play()
    {
        current = 0;
        elapsed = 0f;
        brain.DefaultBlend = new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.Cut, 0f);
        Activate(current);
        brain.enabled = true;
    }

    public void Advance(float deltaTime)
    {
        elapsed += deltaTime;
        if (elapsed < Sequence[current].seconds)
            return;

        elapsed -= Sequence[current].seconds;
        shots[current].gameObject.SetActive(false);
        current = (current + 1) % shots.Length;
        Activate(current);
    }

    public void Stop()
    {
        brain.enabled = false;
        brain.DefaultBlend = previousBlend;
        shots[current].gameObject.SetActive(false);
    }

    private void Activate(int index)
    {
        var shot = shots[index];
        var settings = Sequence[index];
        shot.name = "Finish " + settings.name;
        shot.HorizontalAxis.Value = settings.yaw;
        shot.VerticalAxis.Value = settings.pitch;
        shot.Radius = settings.radius;
        var camera = (CinemachineCamera)shot.VirtualCamera;
        camera.Lens.FieldOfView = settings.fov;
        camera.PreviousStateIsValid = false;
        shot.gameObject.SetActive(true);
    }
}
