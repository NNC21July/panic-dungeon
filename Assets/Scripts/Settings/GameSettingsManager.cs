using UnityEngine;
using System.IO;

[DefaultExecutionOrder(-1000)]
public class GameSettingsManager : MonoBehaviour
{
    private GameSettingsData settings = new GameSettingsData();
    private GameAudioSettings audioSettings;
    private bool audioReady;
    private bool savePending;
    private float saveAt;
    private float displayDeadline;
    private Vector2Int previousResolution, previewResolution;
    private FullScreenMode previousDisplayMode;
    private bool previewFullscreen;
    private int previewFrame;
    public bool DisplayPreviewActive { get; private set; }
    public float DisplaySecondsRemaining => Mathf.Max(0f, displayDeadline - Time.realtimeSinceStartup);
    public bool SaveFailed { get; private set; }
    public bool SavePending => savePending;
    public static GameSettingsManager Instance { get; private set; }
    public bool AudioSettingsApplied { get; private set; }
    public GameInputSettings InputSettings { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetInstance()
    {
        Instance = null;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void CreateManager()
    {
        if (Instance == null)
            new GameObject("GameSettingsManager").AddComponent<GameSettingsManager>();
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        audioSettings = GameAudioSettings.Load();
        InputSettings = Resources.Load<GameInputSettings>("GameInputSettings");
        Load();
    }

    private void Start()
    {
        // Unity mixer parameters must be set in Start or later, not Awake.
        audioReady = true;
        ApplyAudioSettings();
        if (settings.resolutionWidth > 0 && settings.resolutionHeight > 0)
        {
            // A previously selected monitor may no longer be connected.
            if (settings.fullscreen && !IsSupportedResolution(settings.resolutionWidth, settings.resolutionHeight))
            {
                settings.resolutionWidth = Screen.currentResolution.width;
                settings.resolutionHeight = Screen.currentResolution.height;
            }
            SetDisplay(settings.resolutionWidth, settings.resolutionHeight, settings.fullscreen);
        }
    }

    private void Update()
    {
        InputSettings?.ApplyToNewPlayers();
        if (DisplayPreviewActive && DisplaySecondsRemaining <= 0f)
            RevertDisplay();
        if (savePending && !SaveFailed && Time.unscaledTime >= saveAt)
            FlushSave();
    }

    private void OnApplicationPause(bool paused)
    {
        if (!paused) return;
        RevertDisplay();
        FlushSave();
    }

    private void OnApplicationQuit()
    {
        RevertDisplay();
        FlushSave();
    }

    public void SetAudioVolume(int index, float value)
    {
        switch (index)
        {
            case 0: settings.masterVolume = value; break;
            case 1: settings.musicVolume = value; break;
            case 2: settings.sfxVolume = value; break;
            default: return;
        }
        ValidateSettings(settings);
        ApplyAudioSettings();
        QueueSave();
    }

    public void ResetAudio()
    {
        GameSettingsData defaults = new GameSettingsData();
        settings.masterVolume = defaults.masterVolume;
        settings.musicVolume = defaults.musicVolume;
        settings.sfxVolume = defaults.sfxVolume;
        ApplyAudioSettings();
        QueueSave();
    }

    private void QueueSave()
    {
        savePending = true;
        SaveFailed = false;
        saveAt = Time.unscaledTime + 0.3f;
    }

    public void SetBindingOverrides(string json)
    {
        if (InputSettings == null) return;
        InputSettings.Apply(json);
        settings.bindingOverridesJson = json;
        QueueSave();
        FlushSave();
    }

    public bool FlushSave()
    {
        if (!savePending) return !SaveFailed;
        bool saved = Save(JsonUtility.ToJson(settings));
        SaveFailed = !saved;
        savePending = !saved;
        return saved;
    }

    public void PreviewDisplay(int width, int height, bool fullscreen)
    {
        if (DisplayPreviewActive || !IsValidResolution(width, height)) return;
        previousResolution = new Vector2Int(Screen.width, Screen.height);
        previousDisplayMode = Screen.fullScreenMode;
        previewResolution = new Vector2Int(width, height);
        previewFullscreen = fullscreen;
        displayDeadline = Time.realtimeSinceStartup + 15f;
        previewFrame = Time.frameCount;
        DisplayPreviewActive = true;
        SetDisplay(width, height, fullscreen);
    }

    public void ConfirmDisplay()
    {
        // Screen changes are deferred until the end of the requesting frame.
        if (!DisplayPreviewActive || Time.frameCount <= previewFrame) return;
        settings.resolutionWidth = previewResolution.x;
        settings.resolutionHeight = previewResolution.y;
        settings.fullscreen = previewFullscreen;
        DisplayPreviewActive = false;
        QueueSave();
        FlushSave();
    }

    public void RevertDisplay()
    {
        if (!DisplayPreviewActive) return;
        DisplayPreviewActive = false;
        Screen.SetResolution(previousResolution.x, previousResolution.y, previousDisplayMode);
    }

    private static void SetDisplay(int width, int height, bool fullscreen)
    {
        Screen.SetResolution(width, height, fullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed);
    }

    private static bool IsSupportedResolution(int width, int height)
    {
        foreach (Resolution resolution in Screen.resolutions)
            if (resolution.width == width && resolution.height == height) return true;
        return width == Screen.width && height == Screen.height;
    }

    private static bool IsValidResolution(int width, int height)
    {
        return width >= 320 && height >= 200 && width <= 16384 && height <= 16384;
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            InputSettings?.ClearRuntimeOverrides();
            Instance = null;
        }
    }

    public GameSettingsData GetSettingsCopy()
    {
        return settings.Clone();
    }

    public void Load()
    {
        settings = new GameSettingsData();
        string path = Path.Combine(Application.persistentDataPath, "settings.json");

        try
        {
            if (File.Exists(path))
            {
                string json = File.ReadAllText(path);
                GameSettingsData loadedSettings = new GameSettingsData();
                // Missing JSON fields keep their defaults instead of becoming zero.
                JsonUtility.FromJsonOverwrite(json, loadedSettings);
                ValidateSettings(loadedSettings);
                settings = loadedSettings;
            }
        }
        catch (System.Exception exception)
        {
            Debug.LogWarning($"Could not load settings. Using defaults. {exception.Message}");
        }
        InputSettings?.Initialize(settings.bindingOverridesJson);
        if (audioReady)
            ApplyAudioSettings();
    }

    public bool Save(string modified)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(modified))
                throw new System.ArgumentException("No settings were supplied.");

            GameSettingsData loadedSettings = settings.Clone();
            JsonUtility.FromJsonOverwrite(modified, loadedSettings);
            ValidateSettings(loadedSettings);
            string json = JsonUtility.ToJson(loadedSettings, true);
            string directory = Application.persistentDataPath;
            string path = Path.Combine(directory, "settings.json");
            string temporaryPath = path + ".tmp";
            Directory.CreateDirectory(directory);

            File.WriteAllText(temporaryPath, json);
            if (File.Exists(path))
                File.Replace(temporaryPath, path, null);
            else
                File.Move(temporaryPath, path);

            settings = loadedSettings;
        }
        catch (System.Exception exception)
        {
            Debug.LogWarning($"Could not save settings. Current settings were kept. {exception.Message}");
            return false;
        }
        // Saving and mixer application are separate: an audio setup error is not a disk failure.
        if (audioReady)
            ApplyAudioSettings();
        return true;
    }

    private void ApplyAudioSettings()
    {
        AudioSettingsApplied = false;
        if (audioSettings == null)
        {
            Debug.LogWarning("Missing Assets/Resources/GameAudioSettings asset. Audio preferences could not be applied.");
            return;
        }
        AudioSettingsApplied = audioSettings.ApplyVolumes(settings);
    }

    private void ValidateSettings(GameSettingsData data)
    {
        GameSettingsData defaults = new GameSettingsData();
        data.masterVolume = ValidateVolume(data.masterVolume, defaults.masterVolume);
        data.musicVolume = ValidateVolume(data.musicVolume, defaults.musicVolume);
        data.sfxVolume = ValidateVolume(data.sfxVolume, defaults.sfxVolume);
        // Zero means no saved display preference. Windowed sizes need not match monitor modes.
        if (!IsValidResolution(data.resolutionWidth, data.resolutionHeight))
            data.resolutionWidth = data.resolutionHeight = 0;
        data.bindingOverridesJson ??= "";
    }

    private float ValidateVolume(float value, float defaultValue)
    {
        if (float.IsNaN(value) || float.IsInfinity(value))
            return defaultValue;

        return Mathf.Clamp01(value);
    }
}
