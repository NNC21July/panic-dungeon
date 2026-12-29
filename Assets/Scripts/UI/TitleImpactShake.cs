
using UnityEngine;
using DG.Tweening;
using Coffee.UIExtensions;

public class TitleImpactShake : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private RectTransform shakeTarget;

    [Header("Shake Settings")]
    [SerializeField] private float duration = 0.22f;
    [SerializeField] private Vector2 strength = new Vector2(12f, 8f);
    [SerializeField] private int vibrato = 18;
    [SerializeField] private float randomness = 90f;
    [SerializeField] private UIParticle impactFX;

    private Tween shakeTween;
    private Vector2 originalPosition;

    private void Start()
    {
        if (shakeTarget != null)
        {
            originalPosition = shakeTarget.anchoredPosition;
        }
    }

    public void PlayImpactShake()
    {
        impactFX.Play();

        if (shakeTarget == null)
        {
            Debug.LogWarning("TitleImpactShake: No shake target assigned.");
            return;
        }
        // Prevent overlapping shakes.
        shakeTween?.Kill();
        // Restore the original position.
        shakeTarget.anchoredPosition = originalPosition;
        // Perform the screen shake.
        shakeTween = shakeTarget.DOShakeAnchorPos(
            duration,
            strength,
            vibrato,
            randomness,
            false,
            true
        );
    }

    private void OnDisable()
    {
        shakeTween?.Kill();
        if (shakeTarget != null)
            shakeTarget.anchoredPosition = originalPosition;
    }
}
