using TMPro;
using UnityEngine;
using UnityEngine.UI;

// One layout source for the editable prefab and the runtime fallback.
public static class SettingsPanelBuilder
{
    private static readonly Color ink = new Color(0.24f, 0.13f, 0.07f);
    private static readonly Color cream = new Color(1f, 0.88f, 0.61f);
    private static readonly Color gold = new Color(0.91f, 0.64f, 0.22f);
    private static readonly Color wood = new Color(0.37f, 0.19f, 0.10f);

    public static SettingsPanelUI Build(Transform parent)
    {
        RectTransform root = Rect("SettingsPanel", parent, Vector2.zero, Vector2.zero);
        Stretch(root);
        root.gameObject.AddComponent<CanvasGroup>();
        SettingsPanelUI controller = root.gameObject.AddComponent<SettingsPanelUI>();
        Image scrim = Box("DarkOverlay", root, Vector2.zero, Vector2.zero, new Color(0f, 0f, 0f, 0.72f));
        Stretch(scrim.rectTransform);
        scrim.raycastTarget = true;

        RectTransform panel = Rect("Panel", root, Vector2.zero, new Vector2(1440f, 810f));
        RawImage artwork = panel.gameObject.AddComponent<RawImage>();
        artwork.texture = Resources.Load<Texture2D>("SettingsPanelBackground");
        artwork.raycastTarget = true;
        TMP_Text title = Label("Title", panel, "SETTINGS", new Vector2(0f, 326f), new Vector2(650f, 92f), 66f, cream);
        title.alignment = TextAlignmentOptions.Center;
        Shadow shadow = title.gameObject.AddComponent<Shadow>();
        shadow.effectColor = new Color(0.15f, 0.06f, 0.03f, 0.9f);
        shadow.effectDistance = new Vector2(2f, -3f);
        Button close = MakeButton("Close", panel, "X", new Vector2(604f, 265f), new Vector2(58f, 54f), wood);

        Heading(panel, "AUDIO", new Vector2(-355f, 210f), 510f);
        Heading(panel, "CONTROLS", new Vector2(340f, 210f), 510f);
        Box("Divider", panel, new Vector2(0f, -16f), new Vector2(2f, 420f), new Color(0.32f, 0.17f, 0.07f, 0.35f));

        Slider[] sliders = new Slider[3];
        TMP_Text[] values = new TMP_Text[3];
        string[] names = { "Master", "Music", "SFX" };
        for (int i = 0; i < names.Length; i++)
        {
            float y = 142f - i * 69f;
            Label(names[i] + "Label", panel, names[i], new Vector2(-540f, y), new Vector2(130f, 42f), 28f, ink);
            sliders[i] = MakeSlider(names[i] + "Volume", panel, new Vector2(-318f, y));
            values[i] = Label(names[i] + "Value", panel, "100%", new Vector2(-121f, y), new Vector2(84f, 42f), 26f, ink);
            values[i].alignment = TextAlignmentOptions.Right;
        }

        Heading(panel, "DISPLAY", new Vector2(-355f, -91f), 510f);
        Label("FullscreenLabel", panel, "Fullscreen", new Vector2(-490f, -152f), new Vector2(230f, 48f), 28f, ink);
        Toggle fullscreen = MakeToggle(panel, new Vector2(-115f, -152f));
        Label("ResolutionLabel", panel, "Resolution", new Vector2(-490f, -219f), new Vector2(230f, 48f), 28f, ink);
        TMP_Dropdown resolution = MakeDropdown(panel, new Vector2(-244f, -219f));

        Button[] bindings = new Button[3];
        string[] actions = { "Move", "Dash", "Attack" };
        string[] keys = { "WASD / ARROWS", "SPACE", "LEFT MOUSE" };
        for (int i = 0; i < bindings.Length; i++)
        {
            float y = 135f - i * 83f;
            Label(actions[i] + "Label", panel, actions[i], new Vector2(171f, y), new Vector2(170f, 48f), 28f, ink);
            bindings[i] = MakeButton(actions[i] + "Binding", panel, keys[i], new Vector2(454f, y), new Vector2(277f, 58f), wood);
        }
        Label("MenuLabel", panel, "Close menu", new Vector2(186f, -114f), new Vector2(200f, 48f), 28f, ink);
        Button escape = MakeButton("MenuBinding", panel, "ESC", new Vector2(454f, -114f), new Vector2(277f, 58f), wood);
        escape.interactable = false;
        TMP_Text hint = Label("ControlsHint", panel, "Move order: Up, Left, Down, Right. Arrows also work.", new Vector2(340f, -196f), new Vector2(510f, 48f), 21f, ink);
        hint.alignment = TextAlignmentOptions.Center;

        Button reset = MakeButton("ResetDefaults", panel, "RESET AUDIO", new Vector2(-406f, -326f), new Vector2(300f, 58f), wood);
        Button back = MakeButton("Back", panel, "BACK", new Vector2(0f, -326f), new Vector2(242f, 58f), wood);
        BuildResetControlsButton(panel);
        controller.Configure(panel, sliders, values, fullscreen, resolution, bindings, reset, back, close);
        SettingsPanelFonts.Apply(root);
        return controller;
    }

    public static Button BuildResetControlsButton(Transform parent)
    {
        Transform existing = parent.Find("ResetControls");
        if (existing != null) return existing.GetComponent<Button>();
        return MakeButton("ResetControls", parent, "RESET CONTROLS", new Vector2(406f, -326f), new Vector2(300f, 58f), wood);
    }

    public static GameObject BuildRebindingPrompt(Transform parent, out TMP_Text message)
    {
        Image overlay = Box("RebindingPrompt", parent, Vector2.zero, Vector2.zero, new Color(0f, 0f, 0f, 0.85f));
        Stretch(overlay.rectTransform);
        overlay.raycastTarget = true;
        Image card = Box("RebindingCard", overlay.transform, Vector2.zero, new Vector2(1050f, 360f), wood);
        message = Label("Message", card.transform, "Press a key...", Vector2.zero, new Vector2(1000f, 320f), 28f, cream);
        message.alignment = TextAlignmentOptions.Center;
        SettingsPanelFonts.Apply(overlay.transform);
        return overlay.gameObject;
    }

    public static GameObject BuildDisplayConfirmation(Transform parent, out TMP_Text message,
        out Button keep, out Button revert)
    {
        Image overlay = Box("DisplayConfirmation", parent, Vector2.zero, Vector2.zero, new Color(0f, 0f, 0f, 0.85f));
        Stretch(overlay.rectTransform);
        overlay.raycastTarget = true;
        Image card = Box("ConfirmationCard", overlay.transform, Vector2.zero, new Vector2(760f, 260f), wood);
        card.raycastTarget = true;
        message = Label("Message", card.transform, "Keep these display settings?", new Vector2(0f, 45f), new Vector2(720f, 100f), 30f, cream);
        message.alignment = TextAlignmentOptions.Center;
        keep = MakeButton("Keep", card.transform, "KEEP CHANGES", new Vector2(-175f, -70f), new Vector2(300f, 58f), wood);
        revert = MakeButton("Revert", card.transform, "REVERT", new Vector2(175f, -70f), new Vector2(300f, 58f), wood);
        SettingsPanelFonts.Apply(overlay.transform);
        return overlay.gameObject;
    }

    private static void Heading(Transform parent, string text, Vector2 position, float width)
    {
        Label(text + "Heading", parent, text, position, new Vector2(width, 50f), 35f, ink);
        Box(text + "Underline", parent, position + new Vector2(0f, -28f), new Vector2(width, 2f), new Color(0.32f, 0.17f, 0.07f, 0.45f));
    }

    private static Slider MakeSlider(string name, Transform parent, Vector2 position)
    {
        RectTransform root = Rect(name, parent, position, new Vector2(275f, 46f));
        Image hitArea = root.gameObject.AddComponent<Image>();
        hitArea.color = Color.clear;
        Image track = Box("Track", root, Vector2.zero, new Vector2(275f, 14f), wood);
        track.raycastTarget = true;
        RectTransform fillArea = Rect("FillArea", root, Vector2.zero, new Vector2(263f, 8f));
        Image fill = Box("Fill", fillArea, Vector2.zero, Vector2.zero, gold);
        Stretch(fill.rectTransform);
        RectTransform handleArea = Rect("HandleArea", root, Vector2.zero, new Vector2(263f, 46f));
        Image handle = Box("Handle", handleArea, Vector2.zero, new Vector2(34f, 34f), cream);
        handle.sprite = Resources.GetBuiltinResource<Sprite>("UI/Skin/Knob.psd");
        handle.raycastTarget = true;
        Slider slider = root.gameObject.AddComponent<Slider>();
        slider.fillRect = fill.rectTransform;
        slider.handleRect = handle.rectTransform;
        slider.targetGraphic = handle;
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.value = 1f;
        return slider;
    }

    private static Toggle MakeToggle(Transform parent, Vector2 position)
    {
        Image border = Box("Fullscreen", parent, position, new Vector2(42f, 42f), wood);
        border.raycastTarget = true;
        Image mark = Box("Checkmark", border.transform, Vector2.zero, new Vector2(26f, 26f), cream);
        mark.sprite = Resources.GetBuiltinResource<Sprite>("UI/Skin/Checkmark.psd");
        Toggle toggle = border.gameObject.AddComponent<Toggle>();
        toggle.targetGraphic = border;
        toggle.graphic = mark;
        toggle.isOn = true;
        return toggle;
    }

    private static TMP_Dropdown MakeDropdown(Transform parent, Vector2 position)
    {
        GameObject dropdownObject = TMP_DefaultControls.CreateDropdown(new TMP_DefaultControls.Resources
        {
            checkmark = Resources.GetBuiltinResource<Sprite>("UI/Skin/Checkmark.psd")
        });
        dropdownObject.name = "Resolution";
        dropdownObject.transform.SetParent(parent, false);
        dropdownObject.layer = parent.gameObject.layer;
        RectTransform rect = dropdownObject.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = new Vector2(315f, 48f);
        TMP_Dropdown dropdown = dropdownObject.GetComponent<TMP_Dropdown>();
        foreach (TMP_Text text in dropdownObject.GetComponentsInChildren<TMP_Text>(true))
        {
            text.font = TMP_Settings.defaultFontAsset;
            text.fontSize = 23f;
            text.color = ink;
            text.raycastTarget = false;
        }
        dropdownObject.GetComponent<Image>().color = cream;
        dropdown.template.GetComponent<Image>().color = cream;
        dropdown.itemText.transform.parent.Find("Item Background").GetComponent<Image>().color = cream;
        dropdown.ClearOptions();
        dropdown.AddOptions(new System.Collections.Generic.List<string> { "1920 x 1080" });
        RectTransform item = dropdown.itemText.transform.parent.GetComponent<RectTransform>();
        item.sizeDelta = new Vector2(item.sizeDelta.x, 40f);
        dropdown.template.sizeDelta = new Vector2(dropdown.template.sizeDelta.x, 180f);
        // DefaultControls has no arrow sprite when no resource sprites are supplied.
        Image arrow = dropdownObject.transform.Find("Arrow").GetComponent<Image>();
        arrow.enabled = false;
        TMP_Text arrowText = Label("ArrowGlyph", arrow.transform, "v", Vector2.zero, new Vector2(24f, 30f), 24f, ink);
        arrowText.alignment = TextAlignmentOptions.Center;
        return dropdown;
    }

    private static Button MakeButton(string name, Transform parent, string text, Vector2 position, Vector2 size, Color color)
    {
        Image background = Box(name, parent, position, size, color);
        background.raycastTarget = true;
        Outline outline = background.gameObject.AddComponent<Outline>();
        outline.effectColor = new Color(0.15f, 0.08f, 0.04f, 0.9f);
        outline.effectDistance = new Vector2(2f, -2f);
        TMP_Text label = Label("Label", background.transform, text, Vector2.zero, size - new Vector2(18f, 4f), 25f, cream);
        label.alignment = TextAlignmentOptions.Center;
        Button button = background.gameObject.AddComponent<Button>();
        button.targetGraphic = background;
        ColorBlock colors = button.colors;
        colors.highlightedColor = new Color(1.25f, 1.25f, 1.15f);
        colors.selectedColor = colors.highlightedColor;
        colors.pressedColor = new Color(0.8f, 0.8f, 0.8f);
        colors.disabledColor = new Color(0.65f, 0.65f, 0.65f, 0.65f);
        colors.fadeDuration = 0.12f;
        button.colors = colors;
        return button;
    }

    private static TMP_Text Label(string name, Transform parent, string text, Vector2 position, Vector2 size, float fontSize, Color color)
    {
        TMP_Text label = Rect(name, parent, position, size).gameObject.AddComponent<TextMeshProUGUI>();
        label.font = TMP_Settings.defaultFontAsset;
        label.text = text;
        label.fontSize = fontSize;
        label.fontStyle = FontStyles.Bold;
        label.color = color;
        label.alignment = TextAlignmentOptions.MidlineLeft;
        label.raycastTarget = false;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.enableAutoSizing = true;
        label.fontSizeMin = fontSize * 0.8f;
        label.fontSizeMax = fontSize;
        return label;
    }

    private static Image Box(string name, Transform parent, Vector2 position, Vector2 size, Color color)
    {
        Image image = Rect(name, parent, position, size).gameObject.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    private static RectTransform Rect(string name, Transform parent, Vector2 position, Vector2 size)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform));
        obj.layer = parent != null ? parent.gameObject.layer : 5;
        RectTransform rect = obj.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        return rect;
    }

    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }
}
