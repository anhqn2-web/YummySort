using System;
using UnityEngine;
using YummySort.Data;

namespace YummySort.Gameplay
{
    /// <summary>
    /// Manages the countdown timer for a level.
    /// </summary>
    public class TimerController : MonoBehaviour
    {
        private float _remainingTime;
        private bool _isRunning;
        private float _warningThreshold = 10f;

        public event Action<float> OnTick;
        public event Action OnLowTimeWarning;
        public event Action OnTimeout;

        public float RemainingTime => _remainingTime;

        public void Initialize(float startTimeSeconds, float warningThreshold = 10f)
        {
            _remainingTime = startTimeSeconds;
            _warningThreshold = warningThreshold;
            _isRunning = false;
        }

        public void StartTimer() => _isRunning = true;
        public void StopTimer() => _isRunning = false;
        public void AddTime(float seconds) => _remainingTime += seconds;

        private void Update()
        {
            if (!_isRunning || _remainingTime <= 0) return;

            float prevTime = _remainingTime;
            _remainingTime -= Time.deltaTime;

            OnTick?.Invoke(_remainingTime);

            if (prevTime > _warningThreshold && _remainingTime <= _warningThreshold)
            {
                OnLowTimeWarning?.Invoke();
            }

            if (_remainingTime <= 0)
            {
                _remainingTime = 0;
                _isRunning = false;
                OnTimeout?.Invoke();
            }
        }
    }
}
