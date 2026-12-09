[System.Serializable]
public class GameSettingsData
{
    // Audio volumes use a 0 to 1 range.
    public float masterVolume = 1f,
                musicVolume = 0.7f,
                sfxVolume = 0.7f;

    public bool fullscreen = true;

    public int resolutionWidth = 0,
               resolutionHeight = 0;

    public string bindingOverridesJson = "";

    public GameSettingsData Clone()
    {
        return new GameSettingsData
        {
            masterVolume = this.masterVolume,
            musicVolume = this.musicVolume,
            sfxVolume = this.sfxVolume,
            fullscreen = this.fullscreen,
            resolutionWidth = this.resolutionWidth,
            resolutionHeight = this.resolutionHeight,
            bindingOverridesJson = this.bindingOverridesJson
        };
    }
}
