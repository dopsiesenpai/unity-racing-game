using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public sealed class TokyoRacingLine : MonoBehaviour
{
    private const int VisibleSegments = 47;
    [SerializeField] private TokyoRaceRoute route;
    [SerializeField] private TokyoCarDynamics car;

    private readonly Vector3[] vertices = new Vector3[VisibleSegments * 4];
    private readonly Color32[] colors = new Color32[VisibleSegments * 4];
    private Mesh geometry;
    private MeshRenderer guide;
    private float nextUpdate;
    private bool visible = true;

    private void Awake()
    {
        guide = GetComponent<MeshRenderer>();
        geometry = new Mesh { name = "Nearby racing line" };
        geometry.MarkDynamic();
        geometry.vertices = vertices;
        var indices = new int[VisibleSegments * 6];
        for (int index = 0; index < VisibleSegments; index++)
        {
            int v = index * 4;
            int i = index * 6;
            indices[i] = v;
            indices[i + 1] = v + 2;
            indices[i + 2] = v + 1;
            indices[i + 3] = v + 1;
            indices[i + 4] = v + 2;
            indices[i + 5] = v + 3;
        }
        geometry.triangles = indices;
        GetComponent<MeshFilter>().sharedMesh = geometry;
    }

    private void OnDestroy()
    {
        if (geometry)
            Destroy(geometry);
    }

    private void LateUpdate()
    {
        if (Keyboard.current?.lKey.wasPressedThisFrame == true)
        {
            visible = !visible;
            guide.enabled = visible;
        }
        if (!visible || Time.unscaledTime < nextUpdate)
            return;
        nextUpdate = Time.unscaledTime + .06f;
        int nearest = route.Nearest(car.transform.position);
        int count = route.Line.Length;
        float speed = car.SpeedKph;
        for (int index = 0; index < VisibleSegments; index++)
        {
            int sample = (nearest + index + 2) % count;
            Vector3 start = route.Line[sample];
            Vector3 end = route.Line[(sample + 1) % count];
            Vector3 side = Vector3.Cross(Vector3.up, (end - start).normalized) * .105f;
            Vector3 from = Vector3.Lerp(start, end, .12f);
            Vector3 to = Vector3.Lerp(start, end, .83f);
            int offset = index * 4;
            vertices[offset] = from - side;
            vertices[offset + 1] = from + side;
            vertices[offset + 2] = to - side;
            vertices[offset + 3] = to + side;

            float limit = route.LimitKph[sample];
            Color color = limit >= speed - 5 ? new Color(.13f, .94f, .74f)
                : limit >= speed - 20 ? new Color(1f, .58f, .10f) : new Color(1f, .17f, .16f);
            float opacity = index < VisibleSegments - 13 ? 1f :
                Mathf.InverseLerp(VisibleSegments, VisibleSegments - 13, index);
            color *= opacity * .73f;
            colors[offset] = colors[offset + 1] = colors[offset + 2] = colors[offset + 3] = color;
        }
        geometry.vertices = vertices;
        geometry.colors32 = colors;
        geometry.RecalculateBounds();
    }
}
