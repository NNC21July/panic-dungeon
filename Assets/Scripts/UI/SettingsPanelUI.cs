using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using System.Collections.Generic;

// Audio changes are live; display changes must be confirmed before saving.
public class SettingsPanelUI : MonoBehaviour
{
    [SerializeField] private RectTransform panel;
    [SerializeField] private Slider[] volumeSliders;
    [SerializeField] private TMP_Text[] volumeLabels;
    [SerializeField] private Toggle fullscreenToggle;
    [SerializeField] private TMP_Dropdown resolutionDropdown;
    [SerializeField] private Button[] bindingButtons;
    [SerializeField] private Button resetButton, backButton, closeButton;
    private CanvasGroup canvasGroup;
    private GameObject previousSelection;
    private Tween fadeTween;
    private bool initialized;
    private bool dropdownWasExpanded;
    private GameSettingsManager settingsManager;
    private readonly List<Vector2Int> resolutions = new List<Vector2Int>();
    private GameObject displayConfirmation;
    private TMP_Text confirmationLabel;
    private Button keepDisplayButton, revertDisplayButton;
    private bool showingConfirmation;
    private int refreshDisplayFrame = -1;
    private SettingsRebindingUI rebinding;
    private Button resetControlsButton;
    private bool previousNavigationEvents;

    public static SettingsPanelUI Create(Transform parent)
    {
        GameObject prefab = Resources.Load<GameObject>("SettingsPanel");
        return prefab != null
            ? Instantiate(prefab, parent, false).GetComponent<SettingsPanelUI>()
            : SettingsPanelBuilder.Build(parent);
    }

    public void Configure(RectTransform panelRect, Slider[] sliders, TMP_Text[] labels,
        Toggle fullscreen, TMP_Dropdown resolution, Button[] bindings,
        Button reset, Button back, Button close)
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
    }

    public void Show()
    {
        previousSelection = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
        gameObject.SetActive(true);
        transform.SetAsLastSibling();
        Initialize();
        UpdateConfirmation();
        SettingsPanelFonts.Apply(transform);
        RefreshAudioControls();
        rebinding.RefreshLabels();
        RefreshDisplayPreview();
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
        settingsManager = GameSettingsManager.Instance;
        for (int i = 0; i < volumeSliders.Length; i++)
        {
            int index = i;
            volumeSliders[i].onValueChanged.AddListener(value => UpdateAudioValue(index, value));
        }
        foreach (Button button in bindingButtons)
            button.interactable = settingsManager.InputSettings != null;
        fullscreenToggle.interactable = true;
        resolutionDropdown.interactable = true;
        fullscreenToggle.onValueChanged.AddListener(_ => PreviewDisplay());
        resolutionDropdown.onValueChanged.AddListener(_ => PreviewDisplay());
        resetButton.onClick.AddListener(ResetDefaults);
        backButton.onClick.AddListener(Close);
        closeButton.onClick.AddListener(Close);
        resetButton.GetComponentInChildren<TMP_Text>(true).text = "RESET AUDIO";
        // Old prefab instances may still contain the retired Apply button.
        Transform oldApply = panel.Find("Apply");
        if (oldApply != null) oldApply.gameObject.SetActive(false);
        TMP_Text hint = panel.Find("ControlsHint")?.GetComponent<TMP_Text>();
        if (hint != null) hint.text = "Move order: Up, Left, Down, Right. Arrows also work.";
        resetControlsButton = SettingsPanelBuilder.BuildResetControlsButton(panel);
        rebinding = gameObject.AddComponent<SettingsRebindingUI>();
        rebinding.Initialize(settingsManager, bindingButtons, panel);
        rebinding.CaptureChanged += OnCaptureChanged;
        resetControlsButton.onClick.AddListener(rebinding.ResetControls);
        displayConfirmation = SettingsPanelBuilder.BuildDisplayConfirmation(panel, out confirmationLabel,
            out keepDisplayButton, out revertDisplayButton);
        keepDisplayButton.onClick.AddListener(() => settingsManager.ConfirmDisplay());
        revertDisplayButton.onClick.AddListener(() => settingsManager.RevertDisplay());
        displayConfirmation.SetActive(false);
    }

    private void UpdateAudioValue(int index, float value)
    {
        settingsManager.SetAudioVolume(index, value);
        volumeLabels[index].text = $"{Mathf.RoundToInt(value * 100f)}%";
    }

    private void RefreshAudioControls()
    {
        GameSettingsData settings = settingsManager.GetSettingsCopy();
        float[] values = { settings.masterVolume, settings.musicVolume, settings.sfxVolume };
        for (int i = 0; i < volumeSliders.Length; i++)
        {
            volumeSliders[i].SetValueWithoutNotify(values[i]);
            volumeLabels[i].text = $"{Mathf.RoundToInt(values[i] * 100f)}%";
        }
    }

    private void ResetDefaults()
    {
        settingsManager.ResetAudio();
        RefreshAudioControls();
    }

    private void PreviewDisplay()
    {
        if (resolutions.Count == 0 || settingsManager.DisplayPreviewActive) return;
        Vector2Int resolution = resolutions[resolutionDropdown.value];
        resolutionDropdown.Hide();
        settingsManager.PreviewDisplay(resolution.x, resolution.y, fullscreenToggle.isOn);
        UpdateConfirmation();
    }

    private void RefreshDisplayPreview()
    {
        fullscreenToggle.SetIsOnWithoutNotify(Screen.fullScreen);
        resolutions.Clear();
        foreach (Resolution resolution in Screen.resolutions)
        {
            Vector2Int size = new Vector2Int(resolution.width, resolution.height);
            if (!resolutions.Contains(size)) resolutions.Add(size);
        }
        Vector2Int current = new Vector2Int(Screen.width, Screen.height);
        if (!resolutions.Contains(current)) resolutions.Add(current);
        resolutions.Sort((a, b) => a.x != b.x ? a.x.CompareTo(b.x) : a.y.CompareTo(b.y));
        List<string> options = new List<string>();
        foreach (Vector2Int size in resolutions) options.Add($"{size.x} x {size.y}");
        resolutionDropdown.ClearOptions();
        resolutionDropdown.AddOptions(options);
        resolutionDropdown.SetValueWithoutNotify(resolutions.IndexOf(current));
        resolutionDropdown.RefreshShownValue();
    }

    private void LateUpdate()
    {
        if (!initialized) return;
        FitPanel();
        if (rebinding.IsCapturing)
        {
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) rebinding.Cancel();
            return;
        }
        if (rebinding.FinishedFrame == Time.frameCount) return;
        UpdateConfirmation();
        if (refreshDisplayFrame >= 0 && Time.frameCount > refreshDisplayFrame)
        {
            refreshDisplayFrame = -1;
            RefreshDisplayPreview();
        }
        bool dropdownOpen = resolutionDropdown.IsExpanded;
        // The dropdown may consume Escape earlier in this frame. Do not close both menus.
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame && !dropdownOpen && !dropdownWasExpanded)
        {
            if (settingsManager.DisplayPreviewActive) settingsManager.RevertDisplay();
            else Close();
        }
        dropdownWasExpanded = dropdownOpen;
    }

    private void UpdateConfirmation()
    {
        bool active = settingsManager.DisplayPreviewActive;
        if (showingConfirmation != active)
        {
            showingConfirmation = active;
            displayConfirmation.SetActive(active);
            SetPanelInteractable(!active);
            if (active) revertDisplayButton.Select();
            else
            {
                refreshDisplayFrame = Time.frameCount;
                backButton.Select();
            }
        }
        if (active)
            confirmationLabel.text = $"Keep these display settings?\nReverting in {Mathf.CeilToInt(settingsManager.DisplaySecondsRemaining)} seconds";
    }

    private void SetPanelInteractable(bool interactable)
    {
        foreach (Slider slider in volumeSliders) slider.interactable = interactable;
        foreach (Button button in bindingButtons) button.interactable = interactable && settingsManager.InputSettings != null;
        fullscreenToggle.interactable = resolutionDropdown.interactable = interactable;
        resetButton.interactable = backButton.interactable = closeButton.interactable = interactable;
        resetControlsButton.interactable = interactable && settingsManager.InputSettings != null;
    }

    private void OnCaptureChanged(bool capturing)
    {
        SetPanelInteractable(!capturing);
        if (EventSystem.current == null) return;
        if (capturing)
        {
            previousNavigationEvents = EventSystem.current.sendNavigationEvents;
            EventSystem.current.sendNavigationEvents = false;
            EventSystem.current.SetSelectedGameObject(null);
        }
        else
        {
            EventSystem.current.sendNavigationEvents = previousNavigationEvents;
            if (isActiveAndEnabled) backButton.Select();
        }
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
        rebinding?.Cancel();
        if (settingsManager != null)
        {
            settingsManager.RevertDisplay();
            settingsManager.FlushSave();
        }
    }
}
