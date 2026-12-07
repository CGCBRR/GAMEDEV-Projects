using UnityEngine;

namespace BrewRush
{
    internal static class GameSettings
    {
        private const string Prefix = "BrewRush.";
        internal static float Master => Mathf.Clamp01(PlayerPrefs.GetFloat(Prefix + "Master", 1f));
        internal static float Music => Mathf.Clamp01(PlayerPrefs.GetFloat(Prefix + "Music", .7f));
        internal static float EffectsVolume => Mathf.Clamp01(PlayerPrefs.GetFloat(Prefix + "Effects", 1f));
        internal static float MouseSensitivity { get; private set; } = 1f;
        internal static bool Fullscreen => PlayerPrefs.GetInt(Prefix + "Fullscreen", 1) != 0;
        internal static int BestEarnings => PlayerPrefs.GetInt(Prefix + "BestEarnings", 0);

        internal static void Apply()
        {
            AudioListener.volume = Master;
            MouseSensitivity = Mathf.Clamp(PlayerPrefs.GetFloat(Prefix + "Sensitivity", 1f), .4f, 2.5f);
            if (Screen.fullScreen != Fullscreen)
                Screen.fullScreen = Fullscreen;
        }

        internal static void SetMaster(float value)
        {
            AudioListener.volume = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat(Prefix + "Master", AudioListener.volume);
        }

        internal static void SetMusic(float value) => PlayerPrefs.SetFloat(Prefix + "Music", Mathf.Clamp01(value));
        internal static void SetEffects(float value) => PlayerPrefs.SetFloat(Prefix + "Effects", Mathf.Clamp01(value));
        internal static void SetSensitivity(float value)
        {
            MouseSensitivity = Mathf.Clamp(value, .4f, 2.5f);
            PlayerPrefs.SetFloat(Prefix + "Sensitivity", MouseSensitivity);
        }

        internal static void SetFullscreen(bool value)
        {
            PlayerPrefs.SetInt(Prefix + "Fullscreen", value ? 1 : 0);
            Screen.fullScreen = value;
        }

        internal static void RestoreDefaults()
        {
            SetMaster(1f);
            SetMusic(.7f);
            SetEffects(1f);
            SetSensitivity(1f);
            SetFullscreen(true);
            Save();
        }

        internal static void SaveBest(int earnings)
        {
            if (earnings <= BestEarnings)
                return;
            PlayerPrefs.SetInt(Prefix + "BestEarnings", earnings);
            Save();
        }

        internal static void Save() => PlayerPrefs.Save();
    }
}
