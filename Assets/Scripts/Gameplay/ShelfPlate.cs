using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using YummySort.Data;
using UnityEngine.EventSystems;
using YummySort.UI;

namespace YummySort.Gameplay
{
    public class ShelfPlate : MonoBehaviour, IPointerClickHandler
    {
        [Header("Slots")]
        [SerializeField] private RectTransform[] slots; // Size 3: 0=Left, 1=Center, 2=Right

        [Header("Settings")]
        [SerializeField] private float matchAnimDuration = 0.3f;
        [SerializeField] private float promotionDelay = 0.2f;

        private FoodItem[] _frontLayerItems = new FoodItem[3];
        private List<FoodItem> _backLayerQueue = new List<FoodItem>();
        private int _plateIndex;

        private static FoodItem _selectedItem;

        public int PlateIndex => _plateIndex;
        public bool IsFull => _frontLayerItems.All(item => item != null);
        public bool IsEmpty => _frontLayerItems.All(item => item == null) && _backLayerQueue.Count == 0;

        public void Initialize(int index)
        {
            _plateIndex = index;
            FoodItem.OnFoodSelected += HandleFoodSelected;
        }

        private void OnDestroy()
        {
            FoodItem.OnFoodSelected -= HandleFoodSelected;
        }

        private void HandleFoodSelected(FoodItem item)
        {
            _selectedItem = item;
        }

        public void OnPointerClick(UnityEngine.EventSystems.PointerEventData eventData)
        {
            if (_selectedItem != null && !IsFull)
            {
                _selectedItem.MoveToPlate(this);
                _selectedItem = null;
            }
        }

        public void AddFoodToBackLayer(FoodItem item, int slotIndex)
        {
            _backLayerQueue.Add(item);
            item.transform.SetParent(slots[slotIndex], false);
            item.transform.SetAsFirstSibling();
            item.SetLayerStyle(1);
            item.SetPlate(this, slotIndex);
        }

        public Transform GetSlot(int index)
        {
            if (index < 0 || index >= slots.Length) return transform;
            return slots[index];
        }

        public bool HasSpaceAtSlot(int index)
        {
            if (index < 0 || index >= _frontLayerItems.Length) return false;
            return _frontLayerItems[index] == null;
        }

        public int GetFirstEmptySlot()
        {
            for (int i = 0; i < _frontLayerItems.Length; i++)
            {
                if (_frontLayerItems[i] == null) return i;
            }
            return -1;
        }

        public int GetNearestEmptySlot(Vector3 worldPosition)
        {
            int bestSlot = -1;
            float minDistance = float.MaxValue;

            for (int i = 0; i < slots.Length; i++)
            {
                if (_frontLayerItems[i] != null) continue;

                float dist = Vector3.Distance(worldPosition, slots[i].position);
                if (dist < minDistance)
                {
                    minDistance = dist;
                    bestSlot = i;
                }
            }
            return bestSlot;
        }

        public void PlaceItem(FoodItem item, int slotIndex)
        {
            if (slotIndex < 0 || slotIndex >= _frontLayerItems.Length) return;
            
            // Strictly enforce occupancy
            if (_frontLayerItems[slotIndex] != null && _frontLayerItems[slotIndex] != item) return;

            // If item was already on this plate at another slot, clear it
            for (int i = 0; i < _frontLayerItems.Length; i++)
            {
                if (_frontLayerItems[i] == item) _frontLayerItems[i] = null;
            }

            _frontLayerItems[slotIndex] = item;
            item.transform.SetParent(slots[slotIndex], false);
            item.transform.SetAsLastSibling();
            item.SetLayerStyle(0);
            item.SetPlate(this, slotIndex);

            CheckForTripleMatch();
        }

        public void RemoveItem(FoodItem item)
        {
            for (int i = 0; i < _frontLayerItems.Length; i++)
            {
                if (_frontLayerItems[i] == item)
                {
                    _frontLayerItems[i] = null;
                    break;
                }
            }

            if (_frontLayerItems.All(x => x == null))
            {
                PromoteBackLayer();
            }
        }

        private void CheckForTripleMatch()
        {
            if (_frontLayerItems.Any(item => item == null)) return;

            string groupId = _frontLayerItems[0].CurrentRuntime.Data.matchGroupId;
            if (_frontLayerItems.All(item => item != null && item.CurrentRuntime.Data.matchGroupId == groupId))
            {
                StartCoroutine(ProcessMatch());
            }
        }

        private IEnumerator ProcessMatch()
        {
            // Play brief pop/shrink animation
            float elapsed = 0;
            Vector3[] startScales = _frontLayerItems.Select(item => item.transform.localScale).ToArray();

            while (elapsed < matchAnimDuration)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / matchAnimDuration;
                float scale = Mathf.Lerp(1f, 0f, t);
                
                foreach (var item in _frontLayerItems)
                {
                    if (item != null) item.transform.localScale = startScales[0] * scale;
                }
                yield return null;
            }

            // Remove items
            foreach (var item in _frontLayerItems)
            {
                if (item != null)
                {
                    item.CurrentRuntime.CurrentState = FoodState.Removed;
                    item.gameObject.SetActive(false);
                }
            }

            _frontLayerItems = new FoodItem[3];

            // Notify Progress
            // We need a way to notify ProgressController. 
            // In the original code, LevelManager/ProgressController listened to FoodRuntime.OnStateChanged.
            // That should still work if we set state to Removed.

            // Promote back layer
            yield return new WaitForSeconds(promotionDelay);
            PromoteBackLayer();
        }

        private void PromoteBackLayer()
        {
            if (_backLayerQueue.Count == 0) return;

            // Simple promotion: move items from back queue to front slots
            // The requirement says "promotes forward when the front layer becomes completely empty"
            // Let's assume we promote up to 3 items.
            
            int itemsToPromote = Mathf.Min(_backLayerQueue.Count, 3);
            for (int i = 0; i < itemsToPromote; i++)
            {
                var item = _backLayerQueue[0];
                _backLayerQueue.RemoveAt(0);
                
                OnRequestPromotion?.Invoke(this, item.CurrentRuntime, i);
            }
        }

        public static event Action<ShelfPlate, FoodRuntime, int> OnRequestPromotion;
    }
}
