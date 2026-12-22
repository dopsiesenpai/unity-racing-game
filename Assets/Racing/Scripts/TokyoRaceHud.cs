using UnityEngine;
using UnityEngine.UI;

public sealed class TokyoRaceHud : MonoBehaviour
{
    [SerializeField] private TokyoCarDynamics car;
    [SerializeField] private TokyoRaceRoute route;
    [SerializeField] private TokyoRaceCamera raceCamera;
    [SerializeField] private Text speed;
    [SerializeField] private Text position;
    [SerializeField] private Text cameraName;
    [SerializeField] private TokyoTelemetryGraphic dial;
    [SerializeField] private TokyoTelemetryGraphic map;

    [Header("Solo time trial")]
    [SerializeField, Min(1)] private float countdownSeconds = 3f;
    [SerializeField, Min(1)] private float targetSeconds = 85f;
    [SerializeField, Min(0)] private float finishSample = 6.81f;
    [SerializeField, Min(1)] private int checkpoints = 24;
    [SerializeField, Min(1)] private float gateHalfWidth = 8f;
    [SerializeField, Min(.1f)] private float gateHeightTolerance = 2.5f;

    private static readonly Color Cyan = new(.6f, .92f, .96f);
    private static readonly Color Pink = new(1f, .39f, .74f);
    private Text timeLabel;
    private Text driftLabel;
    private Text bannerTitle;
    private Text bannerDetails;
    private GameObject banner;
    private float nextUpdate;

    private void Start()
    {
        if (!car || !route || route.Center == null || route.Center.Length < 3)
            return;

        car.StartTrial(new TokyoTimeTrial(route, finishSample, checkpoints,
            countdownSeconds, targetSeconds, gateHalfWidth, gateHeightTolerance));
        RectTransform timerPanel = CreatePanel("Trial Telemetry", Vector2.up * 34f,
            new Vector2(.5f, 1f), new Vector2(470f, 95f));
        timeLabel = CreateText("Lap Time", timerPanel, 30, Vector2.up * 19f, Cyan);
        driftLabel = CreateText("Drift Points", timerPanel, 23, Vector2.down * 21f, Cyan);
        RectTransform bannerPanel = CreatePanel("Race Result", Vector2.up * 112f,
            new Vector2(.5f, .5f), new Vector2(630f, 152f));
        banner = bannerPanel.gameObject;
        bannerTitle = CreateText("Race Message", bannerPanel, 42, Vector2.up * 28f, Cyan);
        bannerDetails = CreateText("Race Details", bannerPanel, 24, Vector2.down * 29f, Color.white);
        banner.SetActive(false);
    }

    private void Update()
    {
        if (!car || Time.unscaledTime < nextUpdate)
            return;
        nextUpdate = Time.unscaledTime + .045f;
        float speedKph = car.SpeedKph;
        speed.text = Mathf.RoundToInt(speedKph).ToString("000");
        if (car.Trial is { } trial)
            UpdateTrial(trial);
        cameraName.text = $"C  {raceCamera.ModeName}   /   L  LINE   /   R  RETRY";
        float velocity = speedKph / car.MaxForwardKph;
        dial.UpdateTelemetry(car.transform.position, car.transform.forward, velocity);
        map.UpdateTelemetry(car.transform.position, car.transform.forward, velocity);
    }

    private void UpdateTrial(TokyoTimeTrial trial)
    {
        position.text = $"LAP 1 / 1   ·   {Mathf.RoundToInt(trial.Progress * 100f)}%";
        timeLabel.text = $"{FormatTime(trial.Elapsed)}    /    {FormatTime(trial.Target)}";
        driftLabel.text = car.IsDrifting ? $"NITRO  {car.Charge:P0}" : $"DRIFT  {car.DriftPoints:N0}";
        driftLabel.color = car.IsDrifting ? Pink : Cyan;

        bool starting = trial.Elapsed < .8f;
        bool showBanner = starting || trial.Finished;
        if (banner.activeSelf != showBanner)
            banner.SetActive(showBanner);
        if (!showBanner)
            return;
        if (trial.Finished)
        {
            bannerTitle.text = trial.Won ? "YOU WIN" : "TIME TO BEAT MISSED";
            bannerTitle.color = trial.Won ? Cyan : Pink;
            string best = trial.NewBest ? "NEW PERSONAL BEST" : $"BEST  {FormatTime(trial.Best)}";
            bannerDetails.text = $"{FormatTime(trial.Elapsed)}  ·  {best}\n"
                + $"DRIFT  {car.DriftPoints:N0}    /    R  RETRY";
        }
        else
        {
            bannerTitle.text = trial.Countdown > 0f ? Mathf.CeilToInt(trial.Countdown).ToString() : "GO";
            bannerTitle.color = Cyan;
            bannerDetails.text = $"BEAT {FormatTime(trial.Target)}    ·    BRAKE + TURN TO DRIFT";
        }
    }

    private RectTransform CreatePanel(string label, Vector2 offset, Vector2 anchor, Vector2 size)
    {
        var rect = new GameObject(label, typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
        rect.SetParent(transform, false);
        rect.anchorMin = rect.anchorMax = anchor;
        rect.pivot = new Vector2(.5f, anchor.y);
        rect.anchoredPosition = new Vector2(offset.x, anchor.y == 1f ? -offset.y : offset.y);
        rect.sizeDelta = size;
        Image background = rect.GetComponent<Image>();
        background.color = new Color(.02f, .05f, .09f, .83f);
        background.raycastTarget = false;
        return rect;
    }

    private Text CreateText(string label, RectTransform panel, int fontSize, Vector2 offset, Color color)
    {
        var text = new GameObject(label, typeof(RectTransform), typeof(Text)).GetComponent<Text>();
        RectTransform rect = text.rectTransform;
        rect.SetParent(panel, false);
        rect.sizeDelta = new Vector2(panel.sizeDelta.x - 24f, 65f);
        rect.anchoredPosition = offset;
        text.font = speed.font;
        text.fontSize = fontSize;
        text.fontStyle = FontStyle.Bold;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = color;
        text.raycastTarget = false;
        return text;
    }

    private static string FormatTime(float seconds)
    {
        int hundredths = Mathf.RoundToInt(seconds * 100f);
        return $"{hundredths / 6000:00}:{hundredths / 100 % 60:00}.{hundredths % 100:00}";
    }
}

