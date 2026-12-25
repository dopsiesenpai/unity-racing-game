using UnityEngine;

[DefaultExecutionOrder(500)]
public sealed class PineMoon : MonoBehaviour
{
    public Light moon;
    public RaceRoute route;
    public Mesh bark, needles;
    public Material wood, foliage;
    // Preserve the pool when Unity reloads scripts during a race.
    [SerializeField, HideInInspector] private Transform[] trees = new Transform[50];
    private int previous = -1;

    private void OnEnable()
    {
        var sky = RenderSettings.skybox;
        if (moon && sky && sky.HasProperty("_RidgeMoonDirection"))
        {
            Vector3 direction = sky.GetVector("_RidgeMoonDirection");
            moon.transform.rotation = Quaternion.LookRotation(-direction);
        }
    }

    private void Start()
    {
        var grove = new GameObject("Shoulder pines");
        for (int i = 0; i < trees.Length; i++)
        {
            var trunk = new GameObject("Pine").transform;
            trunk.SetParent(grove.transform);
            trees[i] = trunk;
            AddMesh(trunk.gameObject, bark, wood);
            var crown = new GameObject("Boughs");
            crown.transform.SetParent(trunk, false);
            AddMesh(crown, needles, foliage);
        }
    }

    private static void AddMesh(GameObject part, Mesh mesh, Material material)
    {
        part.AddComponent<MeshFilter>().sharedMesh = mesh;
        var renderer = part.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.TwoSided;
    }

    private void DrawMovingPines()
    {
        var blur = RidgeAirflow.TreePass(GetComponent<Camera>());
        if (!blur) return;
        int count = 0;
        foreach (var tree in trees)
            if (tree.gameObject.activeSelf) visible[count++] = tree.localToWorldMatrix;
        if (count == 0) return;
        var draw = new UnityEngine.RenderParams(blur) {
            camera = GetComponent<Camera>(),
            worldBounds = new Bounds(transform.position, Vector3.one * 380),
            shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off
        };
        Graphics.RenderMeshInstanced(draw, bark, 0, visible, count);
        Graphics.RenderMeshInstanced(draw, needles, 0, visible, count);
    }

    private readonly Matrix4x4[] visible = new Matrix4x4[50];

    private void LateUpdate()
    {
        var line = route.Center;
        int sample = route.Nearest(transform.position);
        if (sample == previous) { DrawMovingPines(); return; }
        previous = sample;
        for (int i = -22; i < 28; i++)
        {
            int index = (sample + i + line.Length) % line.Length;
            int slot = index % trees.Length;
            var tree = trees[slot];
            float seed = Mathf.PerlinNoise(index * .316f, 7.1f);
            tree.gameObject.SetActive(seed > .33f);
            if (seed <= .33f) continue;
            var tangent = line[(index + 1) % line.Length] - line[(index + line.Length - 1) % line.Length];
            var side = Vector3.Cross(Vector3.up, tangent).normalized * (index % 2 == 0 ? 1 : -1);
            var site = line[index] + side * (8.75f + 2.4f * seed);
            if (!Physics.Raycast(site + Vector3.up * 14, Vector3.down, out var hit, 30, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                tree.gameObject.SetActive(false);
                continue;
            }
            tree.SetPositionAndRotation(hit.point - Vector3.up * .36f, Quaternion.Euler(0, index * 137.5f, 0));
            tree.localScale = Vector3.one * (.84f + .58f * seed);
        }
        DrawMovingPines();
    }
}
