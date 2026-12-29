using DG.Tweening;
using UnityEngine;

namespace TweenBaker
{
    internal static class EasingEvaluator
    {
        // An explicit list keeps DOTween's internal and custom ease values out of the UI.
        internal static readonly Ease[] Presets =
        {
            Ease.Linear, Ease.InSine, Ease.OutSine, Ease.InOutSine,
            Ease.InQuad, Ease.OutQuad, Ease.InOutQuad, Ease.InCubic, Ease.OutCubic, Ease.InOutCubic,
            Ease.InQuart, Ease.OutQuart, Ease.InOutQuart, Ease.InQuint, Ease.OutQuint, Ease.InOutQuint,
            Ease.InExpo, Ease.OutExpo, Ease.InOutExpo, Ease.InCirc, Ease.OutCirc, Ease.InOutCirc,
            Ease.InBack, Ease.OutBack, Ease.InOutBack, Ease.InElastic, Ease.OutElastic, Ease.InOutElastic,
            Ease.InBounce, Ease.OutBounce, Ease.InOutBounce
        };

        internal static float Evaluate(Ease ease, float time, float amplitude, float period, float bounceIntensity = 1f)
        {
            float t = Mathf.Clamp01(time);
            float value = DOVirtual.EasedValue(0f, 1f, t, ease, amplitude, period);
            // Scale only the rebounds after the first impact. The approach and endpoints stay fixed.
            const float firstImpact = 1f / 2.75f;
            if (ease == Ease.OutBounce && t > firstImpact)
                return 1f - (1f - value) * bounceIntensity;
            if (ease == Ease.InBounce && t < 1f - firstImpact)
                return value * bounceIntensity;
            if (ease == Ease.InOutBounce)
            {
                if (t < (1f - firstImpact) * .5f) return value * bounceIntensity;
                if (t > (1f + firstImpact) * .5f) return 1f - (1f - value) * bounceIntensity;
            }
            return value;
        }
    }
}
