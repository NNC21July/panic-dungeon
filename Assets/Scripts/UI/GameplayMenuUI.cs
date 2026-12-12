using System.Collections.Generic;
using DG.Tweening;
using Fusion;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// One local menu per gameplay view. Multiplayer never changes the global time scale.
[DefaultExecutionOrder(-2000)]
public class GameplayMenuUI : MonoBehaviour
{
    [SerializeField] private GameplayMenuSettings presentation;
    private NetworkRunner runner;
    private bool multiplayer;
    private NetworkInputProvider inputProvider;
    private CanvasGroup rootGroup, menuGroup, buttonGroup;
    private RectTransform menu, overlay, buttonContainer;
    private Button hamburger, resumeButton, settingsButton, leaveButton, cancelLeaveButton;
    private readonly List<RectTransform> buttonRects = new List<RectTransform>();
    private readonly List<PlayerInput> pausedPlayers = new List<PlayerInput>();
    private GameObject confirmation;
    private TMP_Text leavePrompt;
    private SettingsPanelUI settingsPanel;
    private Sequence motion;
    private bool opened, closing, leaving, inputLocked, previousInputBlock;
    private bool settingsWereOpen;
    private float previousTimeScale;
    private GameObject previousSelection;

    public static GameplayMenuUI Create(TMP_Text styleSource, NetworkRunner runner = null)
    {
        Canvas parent = styleSource.GetComponentInParent<Canvas>().rootCanvas;
        RectTransform root = Rect("GameplayMenu", parent.transform, Vector2.zero);
        Stretch(root);
        Canvas canvas = root.gameObject.AddComponent<Canvas>();
        canvas.overrideSorting = true;
        canvas.sortingOrder = parent.sortingOrder + 100;
        root.gameObject.AddComponent<GraphicRaycaster>();
        GameplayMenuUI ui = root.gameObject.AddComponent<GameplayMenuUI>();
        ui.runner = runner;
        ui.multiplayer = runner != null;
        ui.inputProvider = runner != null ? runner.GetComponent<NetworkInputProvider>() : null;
        ui.presentation = Resources.Load<GameplayMenuSettings>("GameplayMenuSettings");
        if (ui.presentation == null) ui.presentation = ScriptableObject.CreateInstance<GameplayMenuSettings>();
        ui.rootGroup = root.gameObject.AddComponent<CanvasGroup>();
        ui.Build(styleSource.font);
        if (runner != null) runner.AddVisibilityNodes(root.gameObject);
        return ui;
    }

    private void Build(TMP_FontAsset font)
    {
        hamburger = Button("Menu", transform, "", Vector2.zero, new Vector2(52f, 48f), font, Open);
        RectTransform icon = (RectTransform)hamburger.transform;
        icon.anchorMin = icon.anchorMax = icon.pivot = new Vector2(0f, 1f);
        icon.anchoredPosition = new Vector2(14f, -14f);
        for (int i = 0; i < 3; i++)
        {
            Image bar = Image("Bar", icon, new Color(1f, 0.94f, 0.82f));
            bar.rectTransform.sizeDelta = new Vector2(26f, 3f);
            bar.rectTransform.anchoredPosition = new Vector2(0f, 9f - i * 9f);
            bar.raycastTarget = false;
        }
        menu = Rect("MenuPanel", transform, Vector2.zero);
        Stretch(menu);
        menuGroup = menu.gameObject.AddComponent<CanvasGroup>();
        // A fixed invisible blocker covers the screen while the visible overlay slides in.
        Image blocker = Image("InputBlocker", menu, Color.clear);
        Stretch(blocker.rectTransform);
        overlay = Image("SlidingOverlay", menu, Color.black).rectTransform;
        Stretch(overlay);
        buttonContainer = Rect("Buttons", menu, new Vector2(400f, 300f));
        buttonGroup = buttonContainer.gameObject.AddComponent<CanvasGroup>();
        resumeButton = Button("Resume", buttonContainer, "RESUME", new Vector2(0f, 88f), new Vector2(320f, 64f), font, Resume);
        settingsButton = Button("Settings", buttonContainer, "SETTINGS", Vector2.zero, new Vector2(320f, 64f), font, ShowSettings);
        leaveButton = Button("Leave", buttonContainer, "LEAVE", new Vector2(0f, -88f), new Vector2(320f, 64f), font, ShowLeave);
        buttonRects.Add((RectTransform)resumeButton.transform);
        buttonRects.Add((RectTransform)settingsButton.transform);
        buttonRects.Add((RectTransform)leaveButton.transform);
        Button[] menuButtons = { resumeButton, settingsButton, leaveButton };
        for (int i = 0; i < menuButtons.Length; i++)
        {
            Navigation navigation = new Navigation { mode = Navigation.Mode.Explicit };
            navigation.selectOnUp = menuButtons[(i + menuButtons.Length - 1) % menuButtons.Length];
            navigation.selectOnDown = menuButtons[(i + 1) % menuButtons.Length];
            menuButtons[i].navigation = navigation;
        }
        confirmation = Image("LeaveOverlay", menu, new Color(0f, 0f, 0f, 0.94f)).gameObject;
        Stretch((RectTransform)confirmation.transform);
        RectTransform card = Rect("LeaveConfirmation", confirmation.transform, new Vector2(720f, 300f));
        leavePrompt = Text("Prompt", card, "", new Vector2(680f, 160f), font);
        leavePrompt.rectTransform.anchoredPosition = new Vector2(0f, 50f);
        cancelLeaveButton = Button("Cancel", card, "CANCEL", new Vector2(-170f, -90f), new Vector2(280f, 60f), font, HideLeave);
        Button confirm = Button("ConfirmLeave", card, "LEAVE", new Vector2(170f, -90f), new Vector2(280f, 60f), font, ConfirmLeave);
        cancelLeaveButton.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnRight = confirm, selectOnLeft = confirm };
        confirm.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnRight = cancelLeaveButton, selectOnLeft = cancelLeaveButton };
        confirmation.SetActive(false);
        menu.gameObject.SetActive(false);
        SettingsPanelFonts.Apply(transform);
    }

    private bool ViewAvailable => !multiplayer || (runner != null && runner.IsRunning && !runner.IsServer && runner.GetVisible());

    private void Update()
    {
        if (rootGroup == null) return;
        bool available = ViewAvailable;
        rootGroup.alpha = available ? 1f : 0f;
        rootGroup.interactable = available && !leaving;
        rootGroup.blocksRaycasts = available;
        if (!available)
        {
            if (opened) CloseImmediately();
            return;
        }
        Rect bounds = ((RectTransform)transform).rect;
        float scale = Mathf.Min(1f, bounds.width / 780f, bounds.height / 500f);
        buttonContainer.localScale = Vector3.one * scale;
        confirmation.transform.GetChild(0).localScale = Vector3.one * scale;
        if (leaving) return;
        // Settings owns Escape (including rebind cancellation and display rollback).
        if (settingsPanel != null && settingsPanel.gameObject.activeSelf) return;
        if (settingsWereOpen)
        {
            settingsWereOpen = false;
            buttonGroup.interactable = true;
            settingsButton.Select();
        }
        if (opened && !closing && !motion.IsActive() && !confirmation.activeSelf)
            buttonGroup.interactable = true;
        if (Keyboard.current == null || !Keyboard.current.escapeKey.wasPressedThisFrame) return;
        if (confirmation.activeSelf) HideLeave();
        else if (opened) Resume();
        else Open();
    }

    private void Open()
    {
        if (opened || leaving || !ViewAvailable) return;
        previousSelection = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
        opened = true;
        LockInput();
        hamburger.gameObject.SetActive(false);
        menu.gameObject.SetActive(true);
        menuGroup.alpha = 1f;
        buttonGroup.interactable = false;
        Color color = presentation.overlayColor;
        color.a = presentation.overlayOpacity;
        overlay.GetComponent<Image>().color = color;
        float height = ((RectTransform)transform).rect.height;
        overlay.anchoredPosition = new Vector2(0f, height + presentation.extraSlideDistance);
        motion?.Kill();
        motion = DOTween.Sequence().SetUpdate(true);
        motion.AppendInterval(Mathf.Max(0f, presentation.openingDelay));
        motion.Append(overlay.DOAnchorPosY(0f, Mathf.Max(0.01f, presentation.overlayDuration)).SetEase(presentation.overlayEase));
        float buttonStart = Mathf.Max(0f, presentation.openingDelay) + Mathf.Max(0.01f, presentation.overlayDuration - presentation.buttonOverlayOverlap) + Mathf.Max(0f, presentation.buttonsDelay);
        for (int i = 0; i < buttonRects.Count; i++)
        {
            float target = 88f - i * 88f;
            buttonRects[i].anchoredPosition = new Vector2(0f, height / Mathf.Max(0.01f, buttonContainer.localScale.y) + presentation.extraSlideDistance);
            motion.Insert(buttonStart + (buttonRects.Count - 1 - i) * Mathf.Max(0f, presentation.buttonStagger),
                buttonRects[i].DOAnchorPosY(target, Mathf.Max(0.01f, presentation.buttonDuration)).SetEase(presentation.buttonEase));
        }
        motion.OnComplete(() => { buttonGroup.interactable = true; resumeButton.Select(); });
    }

    private void Resume()
    {
        if (!opened || closing || leaving) return;
        closing = true;
        buttonGroup.interactable = false;
        motion?.Kill();
        motion = DOTween.Sequence().SetUpdate(true);
        motion.Append(menuGroup.DOFade(0f, Mathf.Max(0.01f, presentation.closingDuration)).SetEase(presentation.closingEase));
        motion.OnComplete(CloseImmediately);
    }

    private void ShowSettings()
    {
        if (settingsPanel == null)
        {
            settingsPanel = SettingsPanelUI.Create(transform);
            if (runner != null) runner.AddVisibilityNodes(settingsPanel.gameObject);
        }
        buttonGroup.interactable = false;
        settingsWereOpen = true;
        settingsPanel.Show();
    }

    private void ShowLeave()
    {
        buttonGroup.interactable = false;
        bool creator = multiplayer && NetworkSessionBootstrap.Instance != null && NetworkSessionBootstrap.Instance.HasLocalServer;
        leavePrompt.text = creator
            ? "Close this room?\nLeaving ends the session for everyone."
            : multiplayer ? "Leave this match and return to the main menu?" : "Leave this game and return to the main menu?";
        confirmation.SetActive(true);
        cancelLeaveButton.Select();
    }

    private void HideLeave()
    {
        confirmation.SetActive(false);
        buttonGroup.interactable = true;
        leaveButton.Select();
    }

    private void ConfirmLeave()
    {
        if (leaving) return;
        if (multiplayer && NetworkSessionBootstrap.Instance == null)
        {
            leavePrompt.text = "Session manager is unavailable. Cancel and try again.";
            return;
        }
        leaving = true;
        leavePrompt.text = "Leaving...";
        GameSettingsManager.Instance?.FlushSave();
        if (multiplayer) NetworkSessionBootstrap.Instance.LeaveSession();
        else
        {
            SceneManager.LoadSceneAsync("MainMenu");
        }
    }

    private void LockInput()
    {
        if (inputLocked) return;
        inputLocked = true;
        if (multiplayer)
        {
            if (inputProvider != null)
            {
                previousInputBlock = inputProvider.MenuInputBlocked;
                inputProvider.SetMenuInputBlocked(true);
            }
            if (runner.TryGetPlayerObject(runner.LocalPlayer, out NetworkObject player))
                player.GetComponent<PlayerMovement>()?.SetMoveInput(Vector2.zero);
        }
        else
        {
            previousTimeScale = Time.timeScale;
            Time.timeScale = 0f;
            pausedPlayers.Clear();
            foreach (PlayerInput player in PlayerInput.all)
                if (player.gameObject.scene == gameObject.scene && player.inputIsActive)
                {
                    pausedPlayers.Add(player);
                    player.DeactivateInput();
                }
        }
    }

    private void UnlockInput()
    {
        if (!inputLocked) return;
        inputLocked = false;
        if (multiplayer)
        {
            if (inputProvider != null) inputProvider.SetMenuInputBlocked(previousInputBlock);
        }
        else
        {
            Time.timeScale = previousTimeScale;
            foreach (PlayerInput player in pausedPlayers)
                if (player != null && player.isActiveAndEnabled) player.ActivateInput();
            pausedPlayers.Clear();
        }
    }

    private void CloseImmediately()
    {
        motion?.Kill();
        if (settingsPanel != null && settingsPanel.gameObject.activeSelf) settingsPanel.Close();
        confirmation.SetActive(false);
        menu.gameObject.SetActive(false);
        hamburger.gameObject.SetActive(true);
        opened = closing = false;
        settingsWereOpen = false;
        UnlockInput();
        if (EventSystem.current != null && previousSelection != null && previousSelection.activeInHierarchy)
            EventSystem.current.SetSelectedGameObject(previousSelection);
    }

    private void OnDisable()
    {
        if (menu != null) CloseImmediately();
        else UnlockInput();
    }

    private static RectTransform Rect(string name, Transform parent, Vector2 size)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform));
        obj.layer = parent.gameObject.layer;
        RectTransform rect = (RectTransform)obj.transform;
        rect.SetParent(parent, false);
        rect.sizeDelta = size;
        return rect;
    }

    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }

    private static Image Image(string name, Transform parent, Color color)
    {
        Image image = Rect(name, parent, Vector2.zero).gameObject.AddComponent<Image>();
        image.color = color;
        return image;
    }

    private static TMP_Text Text(string name, Transform parent, string value, Vector2 size, TMP_FontAsset font)
    {
        TMP_Text text = Rect(name, parent, size).gameObject.AddComponent<TextMeshProUGUI>();
        text.font = font;
        text.text = value;
        text.fontSize = 26f;
        text.alignment = TextAlignmentOptions.Center;
        text.color = new Color(1f, 0.94f, 0.82f);
        text.raycastTarget = false;
        return text;
    }

    private static Button Button(string name, Transform parent, string label, Vector2 position,
        Vector2 size, TMP_FontAsset font, UnityEngine.Events.UnityAction callback)
    {
        Image background = Image(name, parent, new Color(0.2f, 0.23f, 0.29f));
        background.rectTransform.sizeDelta = size;
        background.rectTransform.anchoredPosition = position;
        Button button = background.gameObject.AddComponent<Button>();
        button.targetGraphic = background;
        button.onClick.AddListener(callback);
        TMP_Text text = Text("Label", background.transform, label, size, font);
        Stretch(text.rectTransform);
        return button;
    }
}
