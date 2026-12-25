using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;

// The rival uses the same chassis and tire solver as the player.
[DefaultExecutionOrder(100)]
[RequireComponent(typeof(R33Race))]
public class R33Pack : MonoBehaviour
{
    public bool opponents;
    public GameObject rivalPrefab;

    private static readonly Color[] RivalColors = {
        new(1f, .26f, .08f), new(.07f, .72f, .86f), new(.62f, .85f, .08f), new(.74f, .17f, .89f)
    };

    private R33Race race;
    private R33Drive rival;
    private int playerLast, rivalLast, gap;
    private float stuck;
    private float speedMultiplier = 1f, corneringMultiplier = 1f, throttleMultiplier = 1f;
    public int Place => gap > 0 ? 2 : 1;
    internal R33Drive Rival => opponents ? rival : null;

    internal float RivalGapMeters
    {
        get
        {
            int samples = race.car.route.Center.Length;
            int lapOffset = (gap - (rivalLast - playerLast)) / samples;
            return race.CourseDistance(rival.transform.position, rivalLast) -
                race.CourseDistance(race.car.transform.position, playerLast) + lapOffset * race.CourseLength;
        }
    }

    private void Start()
    {
        race = GetComponent<R33Race>();
        if (GameConfig.HasMenuSelection)
        {
            opponents = GameConfig.SelectedMode == RaceMode.VsAI;
            (speedMultiplier, corneringMultiplier, throttleMultiplier) = GameConfig.SelectedDifficulty switch {
                AIDifficulty.Easy => (.78f, .85f, .74f),
                AIDifficulty.Hard => (1.12f, 1.12f, 1.24f),
                _ => (1f, 1f, 1f)
            };
        }
        if (opponents) Spawn();
    }

    private void Spawn()
    {
        // Configure AI before Awake so the rival does not initialize player audio.
        var staging = new GameObject("Rival staging");
        staging.SetActive(false);
        var clone = Instantiate(rivalPrefab, staging.transform);
        clone.name = "Rival";
        rival = clone.GetComponent<R33Drive>();
        rival.ai = true;
        rival.route = race.car.route;
        if (clone.TryGetComponent<R33Garage>(out var garage)) garage.enabled = false;
        foreach (var source in clone.GetComponents<AudioSource>()) source.enabled = false;
        foreach (var light in clone.GetComponentsInChildren<Light>()) light.enabled = false;
        ApplyRivalPaint();
        rival.power *= .97f;
        rival.topKph *= speedMultiplier;
        clone.transform.SetParent(null);
        Destroy(staging);
        RestartGrid();
    }

    private void ApplyRivalPaint()
    {
        var playerBody = race.car.transform.Find("Agera Body")?.GetComponent<MeshRenderer>();
        var rivalBody = rival.transform.Find("Agera Body")?.GetComponent<MeshRenderer>();
        if (!playerBody || !rivalBody) return;

        Color playerColor = playerBody.sharedMaterial.color;
        Color chosen = RivalColors[0];
        float largestDifference = -1f;
        foreach (Color color in RivalColors)
        {
            var delta = new Vector3(color.r - playerColor.r, color.g - playerColor.g, color.b - playerColor.b);
            if (delta.sqrMagnitude <= largestDifference) continue;
            largestDifference = delta.sqrMagnitude;
            chosen = color;
        }

        Material original = rivalBody.sharedMaterial;
        var paint = new Material(original) { name = "Rival paint", color = chosen };
        if (paint.HasProperty("_EmissionColor")) paint.SetColor("_EmissionColor", chosen.linear * .058f);
        rival.rivalPaint = paint;
        foreach (var renderer in rival.GetComponentsInChildren<MeshRenderer>(true))
        {
            var slots = renderer.sharedMaterials;
            if (System.Array.IndexOf(slots, original) < 0) continue;
            for (int i = 0; i < slots.Length; i++)
                if (slots[i] == original) slots[i] = paint;
            renderer.sharedMaterials = slots;
        }
    }

    internal void RestartGrid()
    {
        if (!rival) return;
        race.car.Respawn(0, lateralOffset: -1.65f);
        rival.Respawn(0, lateralOffset: 1.65f);
        playerLast = rivalLast = gap = 0;
        stuck = 0f;
        rival.SetStartHold(race.WaitingForStart);
    }

    internal void SetStartHold(bool hold)
    {
        if (rival) rival.SetStartHold(hold);
    }

    private void Update()
    {
        var keyboard = Keyboard.current;
        if (!GameConfig.HasMenuSelection && keyboard?.oKey.wasPressedThisFrame == true &&
            race.clockSeconds < .1f && race.car.speed < 4f)
        {
            opponents = !opponents;
            if (opponents) Spawn();
            else if (rival) Destroy(rival.gameObject);
        }
        if (!opponents || !rival || race.WaitingForStart) return;

        if (race.complete)
        {
            rival.AIInput(0, rival.speed > 5f ? -1f : 0f);
            return;
        }

        // Older practice scenes without a countdown still launch when the player drives away.
        if (!race.HasStarted && race.car.throttle <= .1f) return;

        var road = rival.route.Center;
        int playerIndex = race.car.route.Nearest(race.car.transform.position);
        int index = rival.route.Nearest(rival.transform.position);
        gap += Step(index, rivalLast, road.Length) - Step(playerIndex, playerLast, road.Length);
        playerLast = playerIndex;
        rivalLast = index;
        float speed = rival.speed / 3.6f;
        int aim = (index + Clamp(RoundToInt(1.6f + speed * .076f), 2, 8)) % road.Length;
        Vector3 forward = (road[(aim + 1) % road.Length] - road[aim]).normalized;
        Vector3 right = Vector3.Cross(Vector3.up, forward).normalized;
        float lane = 1.55f;
        float target = Min(52f * speedMultiplier, race.LimitAt((index + 2) % road.Length) * .89f * corneringMultiplier);
        Vector3 player = rival.transform.InverseTransformPoint(race.car.transform.position);
        if (player.z > 0 && player.z < 24 && Abs(player.x) < 2.15f)
        {
            lane = player.x >= 0 ? -2.6f : 2.6f;
            if (player.z < 9f) target = Min(target, race.car.speed / 3.6f * .85f);
        }

        Vector3 local = rival.transform.InverseTransformPoint(road[aim] + right * lane);
        float steering = Clamp(Atan2(local.x, local.z) * Rad2Deg / (30f / (1f + rival.speed * rival.speed * .000164f)), -1, 1);
        rival.AIInput(steering, Clamp((target - speed) * .52f * throttleMultiplier, -1, 1));
        stuck = speed < 1f || local.z < 0 ? stuck + Time.deltaTime : 0f;
        if (stuck > 3f)
        {
            rival.Respawn(index);
            stuck = 0f;
        }
    }

    private static int Step(int index, int previous, int length)
    {
        int delta = index - previous;
        if (delta > length / 2) return delta - length;
        if (delta < -length / 2) return delta + length;
        return delta;
    }
}
