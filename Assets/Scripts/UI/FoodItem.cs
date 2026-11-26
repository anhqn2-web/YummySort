using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using YummySort.Data;
using YummySort.Gameplay;

namespace YummySort.UI
{
    /// <summary>
    /// Visual representation of a food item on the shelf.
    /// Handles user input (Drag & Drop + Tap) and visual state updates.
    /// </summary>
    [RequireComponent(typeof(Image))]
    public class FoodItem : MonoBehaviour, IPointerClickHandler, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        [Header("Visual Settings")]
        [SerializeField] private Color blockedColor = new Color(0.3f, 0.3f, 0.3f, 0.5f);
        [SerializeField] private Color availableColor = Color.white;

        private Image _image;
        private FoodRuntime _runtime;
        private Canvas _canvas;
        private RectTransform _rectTransform;
        private CanvasGroup _canvasGroup;
        private Transform _originalParent;
        private Vector3 _originalPosition;
        private int _originalSlotIndex;
        private ShelfPlate _currentPlate;

        public FoodRuntime CurrentRuntime => _runtime;

        /// <summary>
        /// Fired when the user taps on this food item.
        /// </summary>
        public static event Action<FoodItem> OnFoodSelected;

        private void Awake()
        {
            _image = GetComponent<Image>();
            _image.preserveAspect = true;
            _rectTransform = GetComponent<RectTransform>();
            _canvas = GetComponentInParent<Canvas>();
            _canvasGroup = GetComponent<CanvasGroup>();
            if (_canvasGroup == null) _canvasGroup = gameObject.AddComponent<CanvasGroup>();
        }

        public void LinkRuntime(FoodRuntime runtime)
        {
            if (_runtime != null)
                _runtime.OnStateChanged -= HandleStateChanged;

            _runtime = runtime;
            _runtime.OnStateChanged += HandleStateChanged;

            if (_image == null)
                _image = GetComponent<Image>();

            _image.sprite = runtime.Data.icon;
            _image.preserveAspect = true;
            UpdateVisuals(runtime.CurrentState);
        }

        public void SetPlate(ShelfPlate plate, int slotIndex)
        {
            _currentPlate = plate;
            _originalSlotIndex = slotIndex;
        }

        private void OnDestroy()
        {
            if (_runtime != null)
                _runtime.OnStateChanged -= HandleStateChanged;
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (_runtime == null) return;
            if (_runtime.CurrentState == FoodState.Blocked) return;

            OnFoodSelected?.Invoke(this);
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            if (_runtime == null || _runtime.CurrentState == FoodState.Blocked) return;

            _originalParent = transform.parent;
            _originalPosition = transform.position;
            
            // Move to top layer during drag
            transform.SetParent(_canvas.transform);
            _canvasGroup.blocksRaycasts = false;
            _canvasGroup.alpha = 0.7f;
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (_runtime == null || _runtime.CurrentState == FoodState.Blocked) return;
            
            _rectTransform.anchoredPosition += eventData.delta / _canvas.scaleFactor;
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            if (_runtime == null || _runtime.CurrentState == FoodState.Blocked) return;

            _canvasGroup.blocksRaycasts = true;
            _canvasGroup.alpha = 1f;

            // Check if dropped on a plate
            ShelfPlate targetPlate = null;
            var results = new List<RaycastResult>();
            EventSystem.current.RaycastAll(eventData, results);
            foreach (var result in results)
            {
                targetPlate = result.gameObject.GetComponentInParent<ShelfPlate>();
                if (targetPlate != null) break;
            }

            if (targetPlate != null)
            {
                int slot = targetPlate.GetFirstEmptySlot();
                if (slot != -1)
                {
                    if (_currentPlate != null) _currentPlate.RemoveItem(this);
                    _currentPlate = targetPlate;
                    _currentPlate.PlaceItem(this, slot);
                    return;
                }
            }

            // Return to original
            transform.SetParent(_originalParent);
            transform.position = _originalPosition;
        }

        public void MoveToPlate(ShelfPlate plate)
        {
            int slot = plate.GetFirstEmptySlot();
            if (slot != -1)
            {
                if (_currentPlate != null) _currentPlate.RemoveItem(this);
                _currentPlate = plate;
                _currentPlate.PlaceItem(this, slot);
            }
        }

        private void HandleStateChanged(FoodRuntime runtime, FoodState newState)
        {
            UpdateVisuals(newState);
        }

        private void UpdateVisuals(FoodState state)
        {
            if (_image == null) return;

            switch (state)
            {
                case FoodState.Blocked:
                    _image.color = blockedColor;
                    break;
                case FoodState.Available:
                case FoodState.OnPlate:
                    _image.color = availableColor;
                    break;
                case FoodState.Removed:
                case FoodState.Matched:
                    gameObject.SetActive(false);
                    break;
            }
        }
    }
}