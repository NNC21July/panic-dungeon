using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Phase 1: an interactive view only. No preferences or gameplay settings are changed.
public class SettingsPanelUI : MonoBehaviour
{
    [SerializeField] private RectTransform panel;
    [SerializeField] private Slider[] volumeSliders;
    [SerializeField] private TMP_Text[] volumeLabels;
    [SerializeField] private Toggle fullscreenToggle;
    [SerializeField] private TMP_Dropdown resolutionDropdown;
    [SerializeField] private Button[] bindingButtons;
    [SerializeField] private Button resetButton, backButton, closeButton, applyButton;
    [SerializeField] private TMP_Text statusLabel;
    private CanvasGroup canvasGroup;
    private GameObject previousSelection;
    private Tween fadeTween;
    private bool initialized;
    private bool dropdownWasExpanded;

    public static SettingsPanelUI Create(Transform parent)
    {
        GameObject prefab = Resources.Load<GameObject>("SettingsPanel");
        return prefab != null
            ? Instantiate(prefab, parent, false).GetComponent<SettingsPanelUI>()
            : SettingsPanelBuilder.Build(parent);
    }

    public void Configure(RectTransform panelRect, Slider[] sliders, TMP_Text[] labels,
        Toggle fullscreen, TMP_Dropdown resolution, Button[] bindings,
        Button reset, Button back, Button close, Button apply, TMP_Text status)
    {
        panel = panelRect;
        volumeSliders = sliders;
        volumeLabels = labels;
        fullscreenToggle = fullscreen;
        resolutionDropdown = resolution;
        bindingButtons = bindings;
        resetButton = reset;
        backButton = back;
        closeButton = close;
        applyButton = apply;
        statusLabel = status;
    }

    public void Show()
    {
        previousSelection = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
        gameObject.SetActive(true);
        transform.SetAsLastSibling();
        Initialize();
        SettingsPanelFonts.Apply(transform);
        ResetPreview();
        dropdownWasExpanded = false;
        Canvas.ForceUpdateCanvases();
        FitPanel();
        fadeTween?.Kill();
        canvasGroup.alpha = 0f;
        fadeTween = canvasGroup.DOFade(1f, 0.18f).SetUpdate(true);
        backButton.Select();
    }

    private void Initialize()
    {
        if (initialized)
            return;
        initialized = true;
        canvasGroup = GetComponent<CanvasGroup>();
        for (int i = 0; i < volumeSliders.Length; i++)
        {
            int index = i;
            volumeSliders[i].onValueChanged.AddListener(value => volumeLabels[index].text = $"{Mathf.RoundToInt(value * 100f)}%");
        }
        foreach (Button button in bindingButtons)
            button.onClick.AddListener(() => statusLabel.text = "Key rebinding will be connected in a later phase.");
        resetButton.onClick.AddListener(ResetPreview);
        backButton.onClick.AddListener(Close);
        closeButton.onClick.AddListener(Close);
        applyButton.interactable = false;
    }

    private void ResetPreview()
    {
        float[] defaults = { 1f, 0.7f, 1f };
        for (int i = 0; i < volumeSliders.Length; i++)
        {
            volumeSliders[i].SetValueWithoutNotify(defaults[i]);
            volumeLabels[i].text = $"{Mathf.RoundToInt(defaults[i] * 100f)}%";
        }
        fullscreenToggle.SetIsOnWithoutNotify(Screen.fullScreen);
        resolutionDropdown.ClearOptions();
        // These are preview choices, not a list of validated display modes yet.
        resolutionDropdown.AddOptions(new System.Collections.Generic.List<string>
        {
            $"{Screen.width} x {Screen.height} (current)", "1280 x 720", "1600 x 900", "1920 x 1080", "2560 x 1440"
        });
        resolutionDropdown.SetValueWithoutNotify(0);
        resolutionDropdown.RefreshShownValue();
        statusLabel.text = "UI PREVIEW - changes are not applied or saved yet.";
    }

    private void LateUpdate()
    {
        FitPanel();
        bool dropdownOpen = resolutionDropdown.IsExpanded;
        // The dropdown may consume Escape earlier in this frame. Do not close both menus.
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame && !dropdownOpen && !dropdownWasExpanded)
            Close();
        dropdownWasExpanded = dropdownOpen;
    }

    private void FitPanel()
    {
        if (panel == null)
            return;
        Rect bounds = ((RectTransform)transform).rect;
        float scale = Mathf.Min((bounds.width - 32f) / panel.sizeDelta.x, (bounds.height - 32f) / panel.sizeDelta.y);
        panel.localScale = Vector3.one * Mathf.Max(0.01f, scale);
    }

    public void Close()
    {
        resolutionDropdown.Hide();
        gameObject.SetActive(false);
        if (EventSystem.current != null && previousSelection != null && previousSelection.activeInHierarchy)
            EventSystem.current.SetSelectedGameObject(previousSelection);
    }

    private void OnDisable()
    {
        fadeTween?.Kill();
    }
}
