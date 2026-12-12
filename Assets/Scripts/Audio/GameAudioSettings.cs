using UnityEngine;
using UnityEngine.Audio;

// Shared mixer references for scene audio and sources created at runtime.
[CreateAssetMenu(menuName = "Panic Dungeon/Audio/Game Audio Settings")]
public class GameAudioSettings : ScriptableObject
{
    [SerializeField] private AudioMixer mixer;
    [SerializeField] private AudioMixerGroup sfxGroup, trapGroup, musicGroup;

    public AudioMixerGroup MusicGroup => musicGroup;

    public static GameAudioSettings Load()
    {
        return Resources.Load<GameAudioSettings>("GameAudioSettings");
    }

    public bool ApplyVolumes(GameSettingsData settings)
    {
        if (mixer == null)
        {
            Debug.LogWarning("GameAudioSettings is missing its mixer reference.");
            return false;
        }

        bool masterApplied = mixer.SetFloat("MasterVolume", ToDecibels(settings.masterVolume));
        bool musicApplied = mixer.SetFloat("MusicVolume", ToDecibels(settings.musicVolume));
        bool sfxApplied = mixer.SetFloat("SfxVolume", ToDecibels(settings.sfxVolume));
        if (!masterApplied || !musicApplied || !sfxApplied)
            Debug.LogWarning("Expose MasterVolume, MusicVolume, and SfxVolume on the main audio mixer.");
        return masterApplied && musicApplied && sfxApplied;
    }

    public void RouteSfx(AudioSource source, bool isTrap = false)
    {
        AudioMixerGroup group = isTrap ? trapGroup : sfxGroup;
        if (source == null || group == null)
        {
            Debug.LogWarning("Cannot route sound: an AudioSource or mixer group is missing.");
            return;
        }
        source.outputAudioMixerGroup = group;
    }

    private static float ToDecibels(float volume)
    {
        if (float.IsNaN(volume) || float.IsInfinity(volume) || volume <= 0f)
            return -80f;
        return Mathf.Max(-80f, Mathf.Log10(Mathf.Clamp01(volume)) * 20f);
    }
}
