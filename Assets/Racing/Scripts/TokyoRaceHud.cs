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

    private float nextUpdate;

    private void Update()
    {
        if (!car || Time.unscaledTime < nextUpdate)
            return;
        nextUpdate = Time.unscaledTime + .045f;
        float speedKph = car.SpeedKph;
        speed.text = Mathf.RoundToInt(speedKph).ToString("000");
        int progress = route.Nearest(car.transform.position);
        float percent = 100f * Mathf.Max(0, progress - 6) / (route.Center.Length - 6);
        position.text = $"P1 / 1    ·    {Mathf.RoundToInt(percent)}%";
        cameraName.text = $"C  {raceCamera.ModeName}    /    L  LINE";
        float velocity = speedKph / car.MaxForwardKph;
        dial.UpdateTelemetry(car.transform.position, car.transform.forward, velocity);
        map.UpdateTelemetry(car.transform.position, car.transform.forward, velocity);
    }
}
