using System;
using YummySort.Gameplay;

namespace YummySort.Gameplay
{
    /// <summary>
    /// Tracks level progress based on the number of removed food items.
    /// </summary>
    public class ProgressController
    {
        private int _totalItems;
        private int _removedItems;

        public event Action<float, int, int> OnProgressChanged;

        public void Initialize(int totalItems)
        {
            _totalItems = totalItems;
            _removedItems = 0;
            Notify();
        }

        public void IncrementRemoved()
        {
            _removedItems++;
            Notify();
        }

        private void Notify()
        {
            float progress = _totalItems > 0 ? (float)_removedItems / _totalItems : 1f;
            OnProgressChanged?.Invoke(progress, _removedItems, _totalItems);
        }

        public bool IsComplete => _removedItems >= _totalItems;
    }
}
