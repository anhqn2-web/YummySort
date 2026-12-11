using UnityEngine;
using UnityEngine.SceneManagement;
using YummySort.Managers;

namespace YummySort.UI
{
    public class PausePanelController : MonoBehaviour
    {
        private void OnEnable()
        {
            Time.timeScale = 0f;
        }

        private void OnDisable()
        {
            Time.timeScale = 1f;
        }

        public void ResumeGame()
        {
            AudioManager.Instance?.PlayButtonClick();
            gameObject.SetActive(false);
        }

        public void RestartLevel()
        {
            AudioManager.Instance?.PlayButtonClick();
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }

        public void BackToLevelSelect()
        {
            AudioManager.Instance?.PlayButtonClick();
            Time.timeScale = 1f;
            SceneManager.LoadScene("LevelSelect");
        }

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