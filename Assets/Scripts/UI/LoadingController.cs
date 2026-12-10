using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

namespace YummySort.UI
{
    public class LoadingController : MonoBehaviour
    {
        [Header("UI References")]
        [SerializeField] private Slider progressBar;
        [SerializeField] private TextMeshProUGUI progressText;

        [Header("Settings")]
        [SerializeField] private float minLoadDuration = 2.0f;
        [SerializeField] private string targetSceneName = "MainMenu";

        private void Start()
        {
            StartCoroutine(LoadSceneAsync());
        }

        private IEnumerator LoadSceneAsync()
        {
            float startTime = Time.time;
            AsyncOperation asyncOp = SceneManager.LoadSceneAsync(targetSceneName);
            asyncOp.allowSceneActivation = false;

            float progress = 0f;

            while (progress < 1f)
            {
                // Calculate actual loading progress (0 to 0.9)
                float loadProgress = Mathf.Clamp01(asyncOp.progress / 0.9f);
                
                // Calculate time-based progress
                float timeProgress = Mathf.Clamp01((Time.time - startTime) / minLoadDuration);
                
                // Use the minimum of both to ensure we wait for both loading and min duration
                progress = Mathf.Min(loadProgress, timeProgress);

                if (progressBar != null)
                {
                    progressBar.value = progress;
                }

                if (progressText != null)
                {
                    progressText.text = $"{Mathf.RoundToInt(progress * 100f)}%";
                }

                if (asyncOp.progress >= 0.9f && timeProgress >= 1f)
                {
                    progress = 1f;
                    if (progressBar != null) progressBar.value = 1f;
                    if (progressText != null) progressText.text = "100%";
                }

                yield return null;
            }

            // Ensure visual hits 100% before activating
            asyncOp.allowSceneActivation = true;
        }
    }
}
