using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public sealed class RaceFinishManager : MonoBehaviour
{
    [SerializeField] private R33Race race;
    [SerializeField] private SimpleCarAutopilot autopilot;
    [SerializeField] private BoxCollider rearWall;
    [SerializeField] private RaceCheckpoint[] checkpoints;
    [SerializeField] private RaceCheckpoint finishLine;
    [SerializeField] private CinemachineBrain brain;
    [SerializeField] private CinemachineOrbitalFollow orbit;
    [SerializeField] private CanvasGroup results;
    [SerializeField] private Text finalTime;
    [SerializeField] private Text bestTime;
    [SerializeField] private GameObject newBestBadge;
    [SerializeField] private Button restartButton;

    private int nextCheckpoint;
    private bool debugRun;
    private bool loadingHome;
    private bool cursorVisible;
    private CursorLockMode cursorLock;
    private R33Garage garage;
    [SerializeReference, HideInInspector] private FinishCinematic cinematic;
    private string BestKey => "R33.Best." + gameObject.scene.name +
        (GameConfig.SelectedMode == RaceMode.VsAI ? ".VsAI." + GameConfig.SelectedDifficulty : ".1Lap");

    public bool Finished { get; private set; }
    public float BestTime { get; private set; }
    public bool IsFinishNext => nextCheckpoint == checkpoints.Length;
    public int FinishRouteIndex => finishLine.RouteIndex;
    public int NextRouteIndex => IsFinishNext ? FinishRouteIndex : checkpoints[nextCheckpoint].RouteIndex;

    private void Awake()
    {
        garage = race.car.GetComponent<R33Garage>();
        BestTime = PlayerPrefs.GetFloat(BestKey);
        if (GameConfig.SelectedMode == RaceMode.SinglePlayer && !PlayerPrefs.HasKey(BestKey) &&
            float.TryParse(PlayerPrefs.GetString("R33Best1"), out float legacyBest) &&
            float.IsFinite(legacyBest) && legacyBest > 0)
            BestTime = legacyBest;
    }

    internal void PassGate(RaceCheckpoint gate, Rigidbody body)
    {
        if (Finished || body != race.car.rb || Vector3.Dot(body.linearVelocity, gate.transform.forward) <= 0.5f)
            return;

        if (nextCheckpoint < checkpoints.Length && gate == checkpoints[nextCheckpoint])
            nextCheckpoint++;
        else if (gate == finishLine)
            CrossFinishLine();
    }

    public void CrossFinishLine()
    {
        if (Finished || !IsFinishNext || race.clockSeconds <= 0)
            return;

        Finished = true;
        float time = race.clockSeconds;
        bool newBest = !debugRun && (BestTime <= 0 || time < BestTime);
        if (newBest)
        {
            BestTime = time;
            PlayerPrefs.SetFloat(BestKey, BestTime);
            PlayerPrefs.Save();
        }

        finalTime.text = FormatTime(time);
        bestTime.text = FormatTime(BestTime);
        newBestBadge.SetActive(newBest);
        cursorVisible = Cursor.visible;
        cursorLock = Cursor.lockState;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        rearWall.enabled = false;
        autopilot.Begin(race, FinishRouteIndex);
        race.enabled = false;
        cinematic ??= new FinishCinematic(brain, orbit);
        cinematic.Play();
        ShowResults(true);
    }

    private void LateUpdate()
    {
        if (loadingHome) return;

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        if (UnityEngine.InputSystem.Keyboard.current?.f1Key.wasPressedThisFrame == true && !garage.IsOpen)
        {
            if (Finished) Restart();
            nextCheckpoint = checkpoints.Length;
            debugRun = true;
            race.JumpToFinishApproach(finishLine.RouteIndex);
        }
#endif
        if (!Finished)
            return;

        cinematic?.Advance(Time.deltaTime);
        ShowResults(!garage.IsOpen);
    }

    public void OpenGarage()
    {
        if (Finished && !loadingHome && garage.TryOpen())
            ShowResults(false);
    }

    public void GoHome()
    {
        if (!Finished || loadingHome || garage.IsOpen)
            return;

        loadingHome = true;
        RestoreCursor();
        ShowResults(false);
        SceneManager.LoadSceneAsync(GameConfig.HomeScene);
    }

    public void Restart()
    {
        if (loadingHome || garage.IsOpen)
            return;

        ShowResults(false);
        if (Finished)
            RestoreCursor();

        Finished = false;
        debugRun = false;
        nextCheckpoint = 0;
        cinematic?.Stop();
        autopilot.enabled = false;
        rearWall.enabled = true;
        race.ResetRun();
        race.enabled = true;
    }

    private void ShowResults(bool show)
    {
        if (results.gameObject.activeSelf == show)
            return;

        results.gameObject.SetActive(show);
        if (show && EventSystem.current)
            EventSystem.current.SetSelectedGameObject(restartButton.gameObject);
    }

    private void OnDestroy()
    {
        if (Finished && !loadingHome)
            RestoreCursor();
    }

    private void RestoreCursor()
    {
        Cursor.lockState = cursorLock;
        Cursor.visible = cursorVisible;
    }

    private static string FormatTime(float seconds) =>
        System.TimeSpan.FromSeconds(seconds).ToString(@"mm\:ss\.fff");
}
