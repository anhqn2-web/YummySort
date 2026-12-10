using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using YummySort.Managers;

namespace YummySort.UI
{
    public class LevelMapNode : MonoBehaviour
    {
        [Header("State Objects")]
        [SerializeField] private GameObject completedState;
        [SerializeField] private GameObject currentState;
        [SerializeField] private GameObject lockedState;

        [Header("UI Elements")]
        [SerializeField] private TextMeshProUGUI levelNumberText;
        [SerializeField] private GameObject[] stars;
        [SerializeField] private Button nodeButton;

        private int _levelNumber;
        private bool _isLocked;
        private Action<int> _onClickCallback;
        private Coroutine _shakeRoutine;

        public int LevelNumber => _levelNumber;

        public void Setup(int levelNumber, bool isCompleted, bool isCurrent, int starCount, Action<int> onClick)
        {
            _levelNumber = levelNumber;
            _isLocked = !isCompleted && !isCurrent;
            _onClickCallback = onClick;

            if (levelNumberText != null)
                levelNumberText.text = levelNumber.ToString();

            if (completedState != null)
                completedState.SetActive(isCompleted);

            if (currentState != null)
                currentState.SetActive(isCurrent);

            if (lockedState != null)
                lockedState.SetActive(_isLocked);

            if (stars != null && stars.Length > 0)
            {
                if (stars[0] != null && stars[0].transform.parent != null && stars[0].transform.parent != transform)
                    stars[0].transform.parent.gameObject.SetActive(isCompleted);

                for (int i = 0; i < stars.Length; i++)
                {
                    if (stars[i] != null)
                        stars[i].SetActive(isCompleted && i < starCount);
                }
            }

            if (nodeButton == null)
                nodeButton = GetComponent<Button>();

            if (nodeButton != null)
            {
                nodeButton.onClick.RemoveAllListeners();
                nodeButton.onClick.AddListener(HandleClick);
            }
        }

        private void HandleClick()
        {
            AudioManager.Instance?.PlayButtonClick();

            if (_isLocked)
            {
                if (_shakeRoutine != null) StopCoroutine(_shakeRoutine);
                _shakeRoutine = StartCoroutine(ShakeRoutine());
                return;
            }

            _onClickCallback?.Invoke(_levelNumber);
        }

        private IEnumerator ShakeRoutine()
        {
            RectTransform rt = transform as RectTransform;
            if (rt == null) yield break;

            Vector2 origin = rt.anchoredPosition;
            float elapsed = 0f;
            const float duration = 0.25f;

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float offsetX = Mathf.Sin(elapsed * 45f) * 10f * (1f - elapsed / duration);
                rt.anchoredPosition = origin + new Vector2(offsetX, 0f);
                yield return null;
            }

            rt.anchoredPosition = origin;
            _shakeRoutine = null;
        }
    }
}