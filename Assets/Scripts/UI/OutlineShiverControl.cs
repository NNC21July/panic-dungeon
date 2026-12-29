using UnityEngine;
using UnityEngine.UI;

// Attach to an outline Image. Keyframe Intensity in the Animation window.
// The Shader Graph's Amplitude float must have the reference _Amplitude.
[ExecuteAlways, RequireComponent(typeof(Image)), DisallowMultipleComponent]
public sealed class OutlineShiverControl : MonoBehaviour, IMaterialModifier
{
    [Tooltip("0 = still, 1 = material amplitude, 2 = twice the amplitude.")]
    [Range(0f, 3f)] public float intensity = 1f;

    const string Amplitude = "_Amplitude";
    Material imageCopy;
    float lastIntensity;

    // uGUI asks this component which material to draw on this Image.
    public Material GetModifiedMaterial(Material source)
    {
        if (!isActiveAndEnabled || !source || !source.HasProperty(Amplitude))
            return source;

        // Reuse a private copy. The shared material and other Images stay unchanged.
        if (!imageCopy)
            imageCopy = new Material(source) { hideFlags = HideFlags.HideAndDontSave };
        else
        {
            if (imageCopy.shader != source.shader) imageCopy.shader = source.shader;
            imageCopy.CopyPropertiesFromMaterial(source);
        }

        float strength = source.GetFloat(Amplitude) * intensity;
        imageCopy.SetFloat(Amplitude, strength);
        lastIntensity = intensity;
        return imageCopy;
    }

    void OnEnable() => GetComponent<Image>().SetMaterialDirty();

    // Refresh when scrubbing animation keys or adjusting the Inspector.
    void OnDidApplyAnimationProperties()
    {
        if (intensity != lastIntensity) GetComponent<Image>().SetMaterialDirty();
    }

    void LateUpdate()
    {
        if (!Application.IsPlaying(gameObject) || intensity != lastIntensity)
            GetComponent<Image>().SetMaterialDirty();
    }

    void OnDisable()
    {
        if (TryGetComponent<Image>(out var image)) image.SetMaterialDirty();
        if (!imageCopy) return;
        if (Application.IsPlaying(gameObject)) Destroy(imageCopy);
        else DestroyImmediate(imageCopy);
        imageCopy = null;
    }
}
