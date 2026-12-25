using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[RequireComponent(typeof(Button))]
public sealed class MenuButtonFeedback : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler,
    ISelectHandler, IDeselectHandler
{
    [SerializeField] private MainMenuController menu;
    [SerializeField] private CanvasGroup highlight;
    private Button button;
    private bool hovered;
    private bool selected;
    private float glow;

    private void Awake() => button = GetComponent<Button>();

    private void OnDisable()
    {
        hovered = selected = false;
        glow = 0f;
        transform.localScale = Vector3.one;
        if (highlight) highlight.alpha = 0f;
    }

    private void Update()
    {
        bool interactable = button.IsInteractable();
        glow = interactable && hovered
            ? Mathf.MoveTowards(glow, 1f, Time.unscaledDeltaTime * 8f)
            : 0f;
        float emphasis = Mathf.Max(glow, interactable && selected ? 0.5f : 0f);
        transform.localScale = Vector3.one * (1f + emphasis * 0.018f);
        highlight.alpha = glow * 0.8f;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        hovered = true;
        if (button.IsInteractable()) menu.PlayHover();
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        hovered = false;
        glow = 0f;
        highlight.alpha = 0f;
    }

    public void OnSelect(BaseEventData eventData)
    {
        selected = true;
        if (!hovered && button.IsInteractable()) menu.PlayHover();
    }
    public void OnDeselect(BaseEventData eventData) => selected = false;
}
