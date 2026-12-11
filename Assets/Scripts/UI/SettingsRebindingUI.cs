using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;

// Rebind a disabled draft, so cancelling a four-key sequence never changes gameplay.
public class SettingsRebindingUI : MonoBehaviour
{
    private GameSettingsManager manager;
    private Button[] buttons;
    private GameObject popup;
    private TMP_Text prompt;
    private InputActionAsset draft;
    private InputAction action;
    private InputActionRebindingExtensions.RebindingOperation operation;
    private int[] indices;
    private int actionIndex, step;
    private float nextCaptureAt;
    private bool accepted;
    private readonly HashSet<KeyControl> heldMoveKeys = new HashSet<KeyControl>();
    private readonly Queue<KeyControl> moveKeyPresses = new Queue<KeyControl>();
    private bool listeningForMove;
    private string error = "";
    public bool IsCapturing => draft != null;
    public int FinishedFrame { get; private set; } = -1;
    public event Action<bool> CaptureChanged;

    public void Initialize(GameSettingsManager settingsManager, Button[] bindingButtons, Transform panel)
    {
        manager = settingsManager;
        buttons = bindingButtons;
        popup = SettingsPanelBuilder.BuildRebindingPrompt(panel, out prompt);
        popup.SetActive(false);
        for (int i = 0; i < buttons.Length; i++)
        {
            int index = i;
            buttons[i].onClick.AddListener(() => Begin(index));
        }
        RefreshLabels();
    }

    public void RefreshLabels()
    {
        if (manager.InputSettings == null || manager.InputSettings.Actions == null) return;
        for (int i = 0; i < buttons.Length; i++)
        {
            InputAction input = manager.InputSettings.Actions.FindAction(GameInputSettings.ActionNames[i], true);
            int[] bindings = GameInputSettings.BindingIndices(input, i == 0);
            string[] labels = new string[bindings.Length];
            for (int j = 0; j < bindings.Length; j++) labels[j] = input.GetBindingDisplayString(bindings[j]);
            buttons[i].GetComponentInChildren<TMP_Text>(true).text = string.Join(" / ", labels);
        }
    }

    private void Begin(int index)
    {
        if (IsCapturing || manager.DisplayPreviewActive || manager.InputSettings == null) return;
        draft = manager.InputSettings.CreateDraft();
        actionIndex = index;
        action = draft.FindAction(GameInputSettings.ActionNames[index], true);
        indices = GameInputSettings.BindingIndices(action, index == 0);
        step = 0;
        error = "";
        popup.SetActive(true);
        popup.transform.SetAsLastSibling();
        CaptureChanged?.Invoke(true);
        if (actionIndex == 0)
            StartMoveCapture();
        else
            // Do not capture the mouse click / submit key that opened this prompt.
            nextCaptureAt = Time.unscaledTime + 0.2f;
        RefreshPrompt();
    }

    private void StartMoveCapture()
    {
        heldMoveKeys.Clear();
        moveKeyPresses.Clear();
        // Ignore keys already held when opening the prompt, until they are released.
        foreach (InputDevice device in InputSystem.devices)
            if (device is Keyboard keyboard)
                foreach (KeyControl key in keyboard.allKeys)
                    if (key.isPressed) heldMoveKeys.Add(key);
        InputSystem.onEvent += OnMoveInputEvent;
        listeningForMove = true;
    }

    private void OnMoveInputEvent(InputEventPtr inputEvent, InputDevice device)
    {
        if (!(device is Keyboard keyboard) ||
            (!inputEvent.IsA<StateEvent>() && !inputEvent.IsA<DeltaStateEvent>())) return;

        // Read every event, not just one frame's keyboard state. Fast typing can produce
        // several presses and releases before Update, and their order must be preserved.
        foreach (KeyControl key in keyboard.allKeys)
        {
            if (!key.ReadValueFromEvent(inputEvent, out float value)) continue;
            if (value < 0.5f)
                heldMoveKeys.Remove(key);
            else if (heldMoveKeys.Add(key))
                moveKeyPresses.Enqueue(key);
        }
        // Let release events update the device normally, so keys cannot get stuck held.
    }

    private void ProcessMoveKeys()
    {
        while (IsCapturing && moveKeyPresses.Count > 0)
        {
            KeyControl key = moveKeyPresses.Dequeue();
            if (key.keyCode == Key.Escape)
            {
                Cancel();
                return;
            }
            string path = "<Keyboard>/" + key.name;
            error = FindConflict(path);
            if (string.IsNullOrEmpty(error))
            {
                action.ApplyBindingOverride(indices[step], path);
                step++;
                if (step == indices.Length)
                {
                    manager.SetBindingOverrides(draft.SaveBindingOverridesAsJson());
                    Cancel();
                    return;
                }
            }
            RefreshPrompt();
        }
    }

    private void Update()
    {
        if (IsCapturing && actionIndex == 0)
        {
            ProcessMoveKeys();
            return;
        }
        if (!IsCapturing || operation != null || Time.unscaledTime < nextCaptureAt) return;
        accepted = false;
        operation = action.PerformInteractiveRebinding(indices[step])
            .WithExpectedControlType("Button")
            .WithControlsHavingToMatchPath("<Keyboard>")
            .WithControlsExcluding("<Keyboard>/anyKey")
            .WithCancelingThrough("<Keyboard>/escape")
            .WithMatchingEventsBeingSuppressed()
            .OnApplyBinding((_, path) =>
            {
                error = FindConflict(path);
                accepted = string.IsNullOrEmpty(error);
                if (accepted) action.ApplyBindingOverride(indices[step], path);
            })
            .OnCancel(_ => Cancel())
            .OnComplete(completed =>
            {
                completed.Dispose();
                operation = null;
                if (accepted) step++;
                if (step == indices.Length)
                {
                    manager.SetBindingOverrides(draft.SaveBindingOverridesAsJson());
                    Cancel();
                    return;
                }
                // Only single-input Dash/Attack retries use this operation.
                nextCaptureAt = Time.unscaledTime;
                RefreshPrompt();
            });
        if (actionIndex != 0) operation.WithControlsHavingToMatchPath("<Mouse>");
        operation.Start();
    }

    private string FindConflict(string path)
    {
        if (string.Equals(path, "<Keyboard>/escape", StringComparison.OrdinalIgnoreCase))
            return "Escape is reserved for closing menus.";
        if (actionIndex == 0)
            for (int i = 0; i < step; i++)
                if (string.Equals(action.bindings[indices[i]].effectivePath, path, StringComparison.OrdinalIgnoreCase))
                    return "That key is already chosen for another direction. Try another key.";

        foreach (InputAction other in draft)
            for (int i = 0; i < other.bindings.Count; i++)
            {
                InputBinding binding = other.bindings[i];
                if (binding.isComposite || !string.Equals(binding.effectivePath, path, StringComparison.OrdinalIgnoreCase)) continue;
                if (other == action && Array.IndexOf(indices, i) >= 0) continue;
                // Arrow keys may still serve the same direction as a primary movement key.
                if (other == action && actionIndex == 0 && binding.name == GameInputSettings.MoveParts[step]) continue;
                return $"Already used by {other.name}{(binding.isPartOfComposite ? " " + binding.name : "")}. Try another input.";
            }
        return "";
    }

    private void RefreshPrompt()
    {
        string instruction = actionIndex == 0
            ? $"MOVE ({step + 1}/4): Press {GameInputSettings.MoveParts[step].ToUpperInvariant()}\nOrder: UP, LEFT, DOWN, RIGHT"
            : $"{action.name.ToUpperInvariant()}: Press a key or mouse button";
        string chosen = "";
        if (actionIndex == 0 && step > 0)
        {
            string[] labels = new string[step];
            for (int i = 0; i < step; i++) labels[i] = action.GetBindingDisplayString(indices[i]);
            chosen = "\nChosen: " + string.Join(" / ", labels);
        }
        prompt.text = instruction + chosen + "\nEscape cancels" + (string.IsNullOrEmpty(error) ? "" : "\n" + error);
    }

    public void ResetControls()
    {
        if (IsCapturing) return;
        manager.SetBindingOverrides("");
        RefreshLabels();
    }

    public void Cancel()
    {
        if (listeningForMove)
        {
            InputSystem.onEvent -= OnMoveInputEvent;
            listeningForMove = false;
        }
        heldMoveKeys.Clear();
        moveKeyPresses.Clear();
        if (!IsCapturing) return;
        operation?.Dispose();
        operation = null;
        Destroy(draft);
        draft = null;
        action = null;
        popup.SetActive(false);
        FinishedFrame = Time.frameCount;
        CaptureChanged?.Invoke(false);
        RefreshLabels();
    }

    private void OnDisable() { Cancel(); }
    private void OnApplicationFocus(bool focused) { if (!focused) Cancel(); }
}
