using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// References the same input asset used by gameplay, including PlayerInput's runtime copies.
[CreateAssetMenu(menuName = "Panic Dungeon/Input/Game Input Settings")]
public class GameInputSettings : ScriptableObject
{
    [SerializeField] private InputActionAsset actions;
    private readonly HashSet<InputActionAsset> appliedAssets = new HashSet<InputActionAsset>();
    private string overridesJson = "";
    public InputActionAsset Actions => actions;
    public static readonly string[] ActionNames = { "Movement/Move", "Movement/Dash", "Movement/Attack" };
    public static readonly string[] MoveParts = { "up", "left", "down", "right" };

    public void Initialize(string json)
    {
        appliedAssets.Clear();
        overridesJson = "";
        if (actions == null) return;
        actions.RemoveAllBindingOverrides();
        try
        {
            if (!string.IsNullOrWhiteSpace(json)) actions.LoadBindingOverridesFromJson(json);
            overridesJson = actions.SaveBindingOverridesAsJson();
        }
        catch (Exception exception)
        {
            actions.RemoveAllBindingOverrides();
            Debug.LogWarning($"Could not load controls. Using defaults. {exception.Message}");
        }
        appliedAssets.Add(actions);
        ApplyToNewPlayers();
    }

    public InputActionAsset CreateDraft()
    {
        InputActionAsset draft = Instantiate(actions);
        draft.Disable();
        draft.RemoveAllBindingOverrides();
        if (!string.IsNullOrEmpty(overridesJson)) draft.LoadBindingOverridesFromJson(overridesJson);
        return draft;
    }

    public void Apply(string json)
    {
        overridesJson = json;
        foreach (InputActionAsset asset in appliedAssets)
            if (asset != null) ApplyTo(asset);
        ApplyToNewPlayers();
    }

    public void ApplyToNewPlayers()
    {
        if (actions == null) return;
        appliedAssets.RemoveWhere(asset => asset == null);
        foreach (PlayerInput player in PlayerInput.all)
        {
            InputActionAsset asset = player.actions;
            if (asset == null || appliedAssets.Contains(asset)) continue;
            InputAction move = asset.FindAction(ActionNames[0]);
            if (move == null || move.id != actions.FindAction(ActionNames[0]).id) continue;
            ApplyTo(asset);
            appliedAssets.Add(asset);
        }
    }

    private void ApplyTo(InputActionAsset asset)
    {
        asset.RemoveAllBindingOverrides();
        if (!string.IsNullOrEmpty(overridesJson)) asset.LoadBindingOverridesFromJson(overridesJson);
    }

    public void ClearRuntimeOverrides()
    {
        foreach (InputActionAsset asset in appliedAssets)
            if (asset != null) asset.RemoveAllBindingOverrides();
        appliedAssets.Clear();
    }

    public static int[] BindingIndices(InputAction action, bool movement)
    {
        if (!movement)
        {
            for (int i = 0; i < action.bindings.Count; i++)
                if (!action.bindings[i].isComposite && !action.bindings[i].isPartOfComposite)
                    return new[] { i };
        }
        else
        {
            int[] indices = { -1, -1, -1, -1 };
            bool foundComposite = false;
            for (int i = 0; i < action.bindings.Count; i++)
            {
                InputBinding binding = action.bindings[i];
                if (binding.isComposite)
                {
                    if (foundComposite) break;
                    foundComposite = true;
                    continue;
                }
                if (!foundComposite || !binding.isPartOfComposite) continue;
                int part = Array.IndexOf(MoveParts, binding.name);
                if (part >= 0) indices[part] = i;
            }
            if (Array.IndexOf(indices, -1) < 0) return indices;
        }
        throw new InvalidOperationException($"Missing editable bindings for {action.name}.");
    }
}
