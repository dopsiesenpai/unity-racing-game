using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(CanvasRenderer))]
public sealed class TokyoTelemetryGraphic : MaskableGraphic
{
    [SerializeField] private bool minimap;
    [SerializeField] private TokyoRaceRoute route;
    private Vector3 position;
    private Vector3 heading;
    private float fraction;
    private static readonly Color32 TrackDark = new(3, 10, 20, 255);
    private static readonly Color32 TrackCyan = new(99, 218, 235, 250);
    private static readonly Color32 Needle = new(122, 239, 249, 255);

    public void UpdateTelemetry(Vector3 worldPosition, Vector3 direction, float speedFraction)
    {
        position = worldPosition;
        heading = direction;
        fraction = speedFraction;
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        if (minimap)
        {
            if (route)
                DrawMap(mesh);
        }
        else
            DrawDial(mesh);
    }

    private void DrawDial(VertexHelper mesh)
    {
        Rect viewport = rectTransform.rect;
        Vector2 center = viewport.center + Vector2.down * 13f;
        float radius = Mathf.Min(viewport.width * .41f, viewport.height * .63f);
        const int steps = 48;
        for (int index = 0; index < steps; index++)
        {
            float t = index / (float)steps;
            Vector2 point = Sweep(t);
            Vector2 next = Sweep((index + .85f) / steps);
            Color32 active = Color.Lerp(new Color(.20f, .79f, .93f), new Color(1, .37f, .58f), Mathf.InverseLerp(.65f, 1, t));
            Segment(mesh, center + point * radius, center + next * radius, 5f,
                t < fraction ? active : new Color32(44, 73, 92, 255));
            if (index % 6 == 0)
                Segment(mesh, center + point * (radius - 11), center + point * (radius - 6), 1.3f, TrackCyan);
        }
        Vector2 needle = Sweep(Mathf.Clamp01(fraction));
        Segment(mesh, center + needle * (radius - 13f), center + needle * (radius + 3f), 2.6f, Needle);

        static Vector2 Sweep(float t)
        {
            float angle = Mathf.Lerp(202f, -22f, t) * Mathf.Deg2Rad;
            return new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
        }
    }

    private void DrawMap(VertexHelper mesh)
    {
        Vector3[] samples = route.Center;
        var min = new Vector2(float.PositiveInfinity, float.PositiveInfinity);
        var max = new Vector2(float.NegativeInfinity, float.NegativeInfinity);
        foreach (var sample in samples)
        {
            var flat = new Vector2(sample.x, sample.z);
            min = Vector2.Min(min, flat);
            max = Vector2.Max(max, flat);
        }
        Rect view = rectTransform.rect;
        Vector2 center = (min + max) * .5f;
        float scale = Mathf.Min((view.width - 20f) / (max.x - min.x), (view.height - 20f) / (max.y - min.y));
        Vector2 Project(Vector3 world) => (new Vector2(world.x, world.z) - center) * scale + view.center;
        for (int index = 0; index < samples.Length; index += 3)
        {
            Vector2 from = Project(samples[index]);
            Vector2 to = Project(samples[index + 3 < samples.Length ? index + 3 : 0]);
            Segment(mesh, from, to, 6.5f, TrackDark);
        }
        for (int index = 0; index < samples.Length; index += 3)
        {
            Vector2 from = Project(samples[index]);
            Vector2 to = Project(samples[index + 3 < samples.Length ? index + 3 : 0]);
            Segment(mesh, from, to, 3.2f, TrackCyan);
        }
        Vector2 marker = Project(position);
        Vector2 direction = new Vector2(heading.x, heading.z).normalized;
        Vector2 side = new(direction.y, -direction.x);
        Vector2 finish = Project(samples[5]);
        Segment(mesh, finish + Vector2.left * 5f, finish + Vector2.right * 5f, 2f, new Color32(220, 242, 245, 255));
        Triangle(mesh, marker + direction * 10f, marker - direction * 5.1f - side * 5.6f,
            marker - direction * 5.1f + side * 5.6f, new Color32(255, 109, 163, 255));
    }

    private static void Segment(VertexHelper mesh, Vector2 start, Vector2 end, float width, Color32 color)
    {
        Vector2 delta = (end - start).normalized;
        Vector2 normal = new Vector2(-delta.y, delta.x) * (width * .5f);
        int offset = mesh.currentVertCount;
        mesh.AddVert(start - normal, color, Vector2.zero);
        mesh.AddVert(start + normal, color, Vector2.zero);
        mesh.AddVert(end - normal, color, Vector2.zero);
        mesh.AddVert(end + normal, color, Vector2.zero);
        mesh.AddTriangle(offset, offset + 1, offset + 2);
        mesh.AddTriangle(offset + 1, offset + 3, offset + 2);
    }

    private static void Triangle(VertexHelper mesh, Vector2 a, Vector2 b, Vector2 c, Color32 color)
    {
        int offset = mesh.currentVertCount;
        mesh.AddVert(a, color, Vector2.zero);
        mesh.AddVert(b, color, Vector2.zero);
        mesh.AddVert(c, color, Vector2.zero);
        mesh.AddTriangle(offset, offset + 1, offset + 2);
    }
}
