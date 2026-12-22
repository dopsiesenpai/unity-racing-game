using UnityEngine;

public sealed class TokyoBrakeLights : MonoBehaviour
{
    [SerializeField] private TokyoCarDynamics driver;
    [SerializeField] private Renderer[] lamps;
    [SerializeField] private int[] slots;
    [SerializeField] private Material[] running;
    [SerializeField] private Material braking;
    [SerializeField] private Light[] glow;
    private bool previous;
    private bool initialized;

    private void LateUpdate()
    {
        bool active = driver.IsBraking;
        if (initialized && active == previous)
            return;
        initialized = true;
        previous = active;
        for (int index = 0; index < lamps.Length; index++)
        {
            var materials = lamps[index].sharedMaterials;
            materials[slots[index]] = active ? braking : running[index];
            lamps[index].sharedMaterials = materials;
        }
        foreach (var light in glow)
            light.enabled = active;
    }
}
