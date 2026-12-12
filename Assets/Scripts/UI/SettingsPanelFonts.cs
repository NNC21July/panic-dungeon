using TMPro;
using UnityEngine;
using UnityEngine.UI;

[CreateAssetMenu(menuName = "Panic Dungeon/UI/Settings Panel Fonts")]
public class SettingsPanelFonts : ScriptableObject
{
    [SerializeField] private TMP_FontAsset titleFont, headingFont, bodyFont;

    public static void Apply(Transform root)
    {
        SettingsPanelFonts fonts = Resources.Load<SettingsPanelFonts>("SettingsPanelFonts");
        if (fonts == null)
            return;

        foreach (TMP_Text text in root.GetComponentsInChildren<TMP_Text>(true))
        {
            TMP_FontAsset font = fonts.bodyFont;
            if (text.name == "Title")
                font = fonts.titleFont;
            else if (text.name.EndsWith("Heading") || text.GetComponentInParent<Button>() != null)
                font = fonts.headingFont;
            if (font == null)
                continue;
            text.font = font;
            text.fontSharedMaterial = font.material;
            // The imported Bold font already contains its weight; avoid synthetic bold.
            text.fontStyle = FontStyles.Normal;
        }
    }
}
