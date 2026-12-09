using UnityEngine;
using System.IO;

public class GameSettingsManager : MonoBehaviour
{
    private GameSettingsData settings = new GameSettingsData();

    private void Awake()
    {
        Load();
    }

    public void Load()
    {
        settings = new GameSettingsData();
        string path = Path.Combine(Application.persistentDataPath, "settings.json");

        if (!File.Exists(path))
            return;

        try
        {
            string json = File.ReadAllText(path);
            GameSettingsData loadedSettings = new GameSettingsData();
            // Missing JSON fields keep their defaults instead of becoming zero.
            JsonUtility.FromJsonOverwrite(json, loadedSettings);
            ValidateSettings(loadedSettings);
            settings = loadedSettings;
        }
        catch (System.Exception exception)
        {
            Debug.LogWarning($"Could not load settings. Using defaults. {exception.Message}");
        }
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
            return true;
        }
        catch (System.Exception exception)
        {
            Debug.LogWarning($"Could not save settings. Current settings were kept. {exception.Message}");
            return false;
        }
    }

    private void ValidateSettings(GameSettingsData data)
    {
        GameSettingsData defaults = new GameSettingsData();
        data.masterVolume = ValidateVolume(data.masterVolume, defaults.masterVolume);
        data.musicVolume = ValidateVolume(data.musicVolume, defaults.musicVolume);
        data.sfxVolume = ValidateVolume(data.sfxVolume, defaults.sfxVolume);
    }

    private float ValidateVolume(float value, float defaultValue)
    {
        if (float.IsNaN(value) || float.IsInfinity(value))
            return defaultValue;

        return Mathf.Clamp01(value);
    }
}
