using DG.Tweening;
using UnityEngine;

[CreateAssetMenu(menuName = "Panic Dungeon/UI/Gameplay Menu Settings")]
public class GameplayMenuSettings : ScriptableObject
{
    [Header("Overlay")]
    [Range(0f, 1f)] public float overlayOpacity = 0.85f;
    public Color overlayColor = new Color(0.04f, 0.045f, 0.06f);
    [Min(0f)] public float openingDelay = 0f;
    [Min(0.01f)] public float overlayDuration = 0.35f;
    public Ease overlayEase = Ease.OutCubic;
    [Header("Buttons (after the overlay)")]
    [Min(0f)] public float buttonOverlayOverlap = 0.1f;
    [Min(0f)] public float buttonsDelay = 0.08f;
    [Min(0f)] public float buttonStagger = 0.08f;
    [Min(0.01f)] public float buttonDuration = 0.4f;
    [Min(0f)] public float extraSlideDistance = 60f;
    public Ease buttonEase = Ease.OutCubic;
    [Header("Closing")]
    [Min(0.01f)] public float closingDuration = 0.2f;
    public Ease closingEase = Ease.InCubic;
}
