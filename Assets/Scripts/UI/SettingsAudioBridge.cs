using UnityEngine;
using YummySort.Managers;

namespace YummySort.UI
{
    public class SettingsAudioBridge : MonoBehaviour
    {
        public void OnSoundToggleChanged(bool isOn)
        {
            AudioManager.Instance?.SetSFXEnabled(isOn);
        }

        public void OnMusicToggleChanged(bool isOn)
        {
            AudioManager.Instance?.SetMusicEnabled(isOn);
        }

        public void OnVibrateToggleChanged(bool isOn)
        {
            PlayerPrefs.SetInt("Setting_Vibrate", isOn ? 1 : 0);
            PlayerPrefs.Save();
        }
    }
}