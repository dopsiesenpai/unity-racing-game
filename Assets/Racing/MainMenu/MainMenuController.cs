using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public sealed class MainMenuController : MonoBehaviour
{
    [SerializeField] private string gameTitle = "MIDNIGHT RIDGE";
    [SerializeField] private TMP_Text title;
    [SerializeField] private Canvas canvas;
    [SerializeField] private CanvasGroup landing;
    [SerializeField] private CanvasGroup modes;
    [SerializeField] private CanvasGroup difficulty;
    [SerializeField] private CanvasGroup controls;
    [SerializeField] private Button enterButton;
    [SerializeField] private Button firstMode;
    [SerializeField] private Button vsAiButton;
    [SerializeField] private Button firstDifficulty;
    [SerializeField] private Button controlsButton;
    [SerializeField] private Button controlsBack;
    [SerializeField] private TMP_Text status;
    [SerializeField] private R33Garage garage;
    [SerializeField] private AudioSource uiAudio;
    [SerializeField] private AudioClip hoverClip;
    [SerializeField] private AudioClip clickClip;

    private enum Screen { Landing, Modes, Difficulty, Controls }
    private Screen screen;
    private Coroutine transition;
    private bool loading;
    private bool garageOpen;
    private float nextHover;

    private void Awake()
    {
        title.text = gameTitle;
        SetVisible(landing, true);
        SetVisible(modes, false);
        SetVisible(difficulty, false);
        SetVisible(controls, false);
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    private void Start() => Select(enterButton);

    private void Update()
    {
        if (garageOpen)
        {
            if (garage.IsOpen) return;
            garageOpen = false;
            canvas.enabled = true;
            Select(firstMode);
            return;
        }

        if (!loading && Keyboard.current?.escapeKey.wasPressedThisFrame == true)
        {
            if (screen == Screen.Controls) CloseControls();
            else if (screen == Screen.Difficulty) BackToModes();
            else if (screen == Screen.Modes) GoTo(Screen.Landing, enterButton);
        }
    }

    public void Enter() => GoTo(Screen.Modes, firstMode);
    public void ShowControls() => GoTo(Screen.Controls, controlsBack);
    public void CloseControls() => GoTo(Screen.Landing, controlsButton);
    public void ShowDifficulty() => GoTo(Screen.Difficulty, firstDifficulty);
    public void BackToModes() => GoTo(Screen.Modes, vsAiButton);

    public void OpenGarage()
    {
        if (loading || !garage.TryOpen()) return;
        PlayClick();
        garageOpen = true;
        canvas.enabled = false;
        EventSystem.current?.SetSelectedGameObject(null);
    }

    public void SinglePlayer() => StartRace(RaceMode.SinglePlayer, AIDifficulty.Medium);
    public void Easy() => StartRace(RaceMode.VsAI, AIDifficulty.Easy);
    public void Medium() => StartRace(RaceMode.VsAI, AIDifficulty.Medium);
    public void Hard() => StartRace(RaceMode.VsAI, AIDifficulty.Hard);

    public void PlayHover()
    {
        if (!hoverClip || loading || Time.unscaledTime < nextHover) return;
        nextHover = Time.unscaledTime + 0.075f;
        uiAudio.PlayOneShot(hoverClip, 0.42f);
    }

    private void PlayClick()
    {
        if (clickClip) uiAudio.PlayOneShot(clickClip, 0.65f);
    }

    private void StartRace(RaceMode mode, AIDifficulty level)
    {
        if (loading || garageOpen) return;
        if (!Application.CanStreamedLevelBeLoaded(GameConfig.RaceScene))
        {
            status.text = "Race scene unavailable";
            return;
        }

        PlayClick();
        loading = true;
        modes.interactable = difficulty.interactable = false;
        GameConfig.SelectRace(mode, level);
        StartCoroutine(LoadRace());
    }

    private IEnumerator LoadRace()
    {
        // Let the button click finish before the scene's audio source is unloaded.
        yield return new WaitForSecondsRealtime(0.18f);
        SceneManager.LoadSceneAsync(GameConfig.RaceScene);
    }

    private void GoTo(Screen next, Button focus)
    {
        if (screen == next || loading || garageOpen) return;
        PlayClick();
        if (transition != null) StopCoroutine(transition);
        screen = next;
        transition = StartCoroutine(Animate(focus));
    }

    private IEnumerator Animate(Button focus)
    {
        CanvasGroup[] panels = { landing, modes, difficulty, controls };
        float[] starts = { landing.alpha, modes.alpha, difficulty.alpha, controls.alpha };
        bool[] visible = { screen == Screen.Landing, screen is Screen.Modes or Screen.Difficulty,
            screen == Screen.Difficulty, screen == Screen.Controls };
        EventSystem.current?.SetSelectedGameObject(null);
        for (int i = 0; i < panels.Length; i++)
        {
            panels[i].interactable = panels[i].blocksRaycasts = false;
            if (visible[i]) panels[i].gameObject.SetActive(true);
        }

        const float duration = 0.28f;
        for (float elapsed = 0; elapsed < duration; elapsed += Time.unscaledDeltaTime)
        {
            for (int i = 0; i < panels.Length; i++)
            {
                float progress = Mathf.Clamp01((elapsed - (visible[i] ? 0.035f : 0f)) /
                    (duration - (visible[i] ? 0.035f : 0f)));
                float ease = 1f - Mathf.Pow(1f - progress, 3f);
                float alpha = Mathf.Lerp(starts[i], visible[i] ? 1f : 0f, ease);
                SetPose(panels[i], alpha);
            }
            yield return null;
        }

        for (int i = 0; i < panels.Length; i++)
            SetVisible(panels[i], visible[i]);
        // While difficulty is open, keep keyboard navigation inside that panel.
        if (screen == Screen.Difficulty)
            modes.interactable = modes.blocksRaycasts = false;
        Select(focus);
        transition = null;
    }

    private static void SetVisible(CanvasGroup panel, bool visible)
    {
        SetPose(panel, visible ? 1f : 0f);
        panel.interactable = panel.blocksRaycasts = visible;
        panel.gameObject.SetActive(visible);
    }

    private static void SetPose(CanvasGroup panel, float alpha)
    {
        panel.alpha = alpha;
        var rect = (RectTransform)panel.transform;
        rect.localScale = Vector3.one * Mathf.Lerp(0.97f, 1f, alpha);
        rect.anchoredPosition3D = new Vector3(rect.anchoredPosition.x,
            Mathf.Lerp(40f, 56f, alpha), 0f);
    }

    private static void Select(Button button) => EventSystem.current?.SetSelectedGameObject(button.gameObject);
}
