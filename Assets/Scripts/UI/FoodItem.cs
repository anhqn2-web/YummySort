using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using YummySort.Data;
using YummySort.Gameplay;
using YummySort.Managers;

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
        [SerializeField] private float flyBackDuration = 0.18f;
        [SerializeField] private float backLayerOffsetY = -6f;

        private Image _hitboxImage;
        private Image _iconImage;
        private FoodRuntime _runtime;
        private Canvas _canvas;
        private RectTransform _canvasRect;
        private RectTransform _rectTransform;
        private CanvasGroup _canvasGroup;
        private Transform _originalParent;
        private Vector3 _originalLocalPosition;
        private int _originalSlotIndex;
        private ShelfPlate _currentPlate;
        private Coroutine _flyBackCoroutine;

        public FoodRuntime CurrentRuntime => _runtime;
        public int OriginalSlotIndex => _originalSlotIndex;

        /// <summary>
        /// Fired when the user taps on this food item.
        /// </summary>
        public static event Action<FoodItem> OnFoodSelected;
        public static bool IsHammerTargeting { get; set; }
        public static bool IsWandTargeting { get; set; }

        private void Awake()
        {
            _rectTransform = GetComponent<RectTransform>();
            _rectTransform.sizeDelta = new Vector2(34, 78);

            _hitboxImage = GetComponent<Image>();
            _hitboxImage.color = new Color(1, 1, 1, 0); // Transparent hitbox
            _hitboxImage.raycastTarget = true;

            // Setup Icon child
            GameObject iconGo = new GameObject("Icon");
            iconGo.transform.SetParent(transform);
            RectTransform iconRt = iconGo.AddComponent<RectTransform>();
            iconRt.anchoredPosition = Vector2.zero;
            iconRt.sizeDelta = new Vector2(46, 46);
            iconRt.localScale = Vector3.one;

            _iconImage = iconGo.AddComponent<Image>();
            _iconImage.preserveAspect = true;
            _iconImage.raycastTarget = false;
            _iconImage.enabled = false;

            _canvas = GetComponentInParent<Canvas>();
            if (_canvas != null) _canvasRect = _canvas.GetComponent<RectTransform>();
            if (_canvasGroup == null) _canvasGroup = gameObject.AddComponent<CanvasGroup>();
        }

        private void Start()
        {
            if (EventSystem.current != null)
            {
                EventSystem.current.pixelDragThreshold = 4;
            }
        }

        public void LinkRuntime(FoodRuntime runtime)
        {
            if (_iconImage == null) Awake();

            if (runtime == null || runtime.Data == null)
            {
                Debug.LogWarning("[FoodItem] Không tìm thấy FoodData tương ứng với foodId trong LevelData. Hãy kiểm tra lại Food Id trong Resources/Data/Foods.");
                _iconImage.enabled = false;
                gameObject.SetActive(false);
                return;
            }

            if (_runtime != null)
                _runtime.OnStateChanged -= HandleStateChanged;

            _runtime = runtime;
            _runtime.OnStateChanged += HandleStateChanged;

            _iconImage.sprite = runtime.Data.icon;
            _iconImage.enabled = (_iconImage.sprite != null);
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
            if (Mathf.Approximately(Time.timeScale, 0f)) return;
            if (_runtime == null) return;

            if (IsWandTargeting)
            {
                if (_currentPlate != null)
                {
                    ShelfPlate.NotifyPlateSelected(_currentPlate);
                }
                return;
            }

            if (IsHammerTargeting)
            {
                if (_runtime.CurrentState != FoodState.Blocked)
                {
                    OnFoodSelected?.Invoke(this);
                }
                return;
            }

            if (_runtime.CurrentState == FoodState.Blocked) return;

            OnFoodSelected?.Invoke(this);
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            if (Mathf.Approximately(Time.timeScale, 0f)) return;
            if (IsHammerTargeting || IsWandTargeting) return;
            if (_runtime == null || _runtime.CurrentState == FoodState.Blocked) return;

            AudioManager.Instance?.PlayPickFood();

            if (_flyBackCoroutine != null) StopCoroutine(_flyBackCoroutine);

            _originalParent = transform.parent;
            _originalLocalPosition = transform.localPosition;

            // Capture visual size before reparenting
            Vector3 originalLossyScale = transform.lossyScale;

            // Move to top layer during drag
            transform.SetParent(_canvas.transform, false);

            // Maintain visual size relative to canvas scale, plus 1.15x boost
            float targetScale = (originalLossyScale.x / _canvas.transform.lossyScale.x) * 1.15f;
            transform.localScale = new Vector3(targetScale, targetScale, 1f);

            _canvasGroup.blocksRaycasts = false;
            UpdateDragPosition(eventData);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (Mathf.Approximately(Time.timeScale, 0f)) return;
            if (IsHammerTargeting) return;
            if (_runtime == null || _runtime.CurrentState == FoodState.Blocked) return;
            UpdateDragPosition(eventData);
        }

        private void UpdateDragPosition(PointerEventData eventData)
        {
            if (_canvas == null || _canvasRect == null) return;

            Camera cam = _canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : _canvas.worldCamera;
            if (RectTransformUtility.ScreenPointToWorldPointInRectangle(_canvasRect, eventData.position, cam, out Vector3 worldPoint))
            {
                _rectTransform.position = worldPoint;
            }
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            if (Mathf.Approximately(Time.timeScale, 0f)) return;
            if (IsHammerTargeting) return;
            if (_runtime == null || _runtime.CurrentState == FoodState.Blocked) return;

            _canvasGroup.blocksRaycasts = true;

            // Check if dropped on a plate
            ShelfPlate targetPlate = null;
            var results = new List<RaycastResult>();
            EventSystem.current.RaycastAll(eventData, results);
            foreach (var result in results)
            {
                // Ignore other FoodItems when looking for the target plate
                if (result.gameObject.GetComponentInParent<FoodItem>() != null &&
                    result.gameObject.GetComponentInParent<FoodItem>() != this)
                    continue;

                targetPlate = result.gameObject.GetComponentInParent<ShelfPlate>();
                if (targetPlate != null) break;
            }

            if (targetPlate != null)
            {
                // Accept if dropped on the plate background or an empty slot
                int slot = targetPlate.GetNearestEmptySlot(eventData.position);
                if (slot != -1)
                {
                    if (_currentPlate != null) _currentPlate.RemoveItem(this);
                    _currentPlate = targetPlate;
                    _currentPlate.PlaceItem(this, slot);
                    AudioManager.Instance?.PlayDropFood();
                    return;
                }
            }

            // Rejected or invalid: Fly back
            StartFlyBack();
        }

        private void StartFlyBack()
        {
            AudioManager.Instance?.PlayInvalidMove();
            if (_flyBackCoroutine != null) StopCoroutine(_flyBackCoroutine);
            _flyBackCoroutine = StartCoroutine(FlyBackRoutine());
        }

        private IEnumerator FlyBackRoutine()
        {
            Vector3 startPos = transform.position;
            Vector3 startScale = transform.localScale;

            float elapsed = 0;
            while (elapsed < flyBackDuration)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / flyBackDuration;
                t = t * (2 - t); // Ease out quad

                // Animate in world space
                Vector3 currentTargetPos = _originalParent.TransformPoint(Vector3.zero);
                transform.position = Vector3.Lerp(startPos, currentTargetPos, t);
                transform.localScale = Vector3.Lerp(startScale, Vector3.one, t);
                yield return null;
            }

            // Snap to exact parent and local reset
            transform.SetParent(_originalParent, false);
            transform.localPosition = Vector3.zero;
            transform.localScale = Vector3.one;
            _flyBackCoroutine = null;
        }

        public void SetLayerStyle(int layer)
        {
            if (layer == 1) // Back layer
            {
                if (_iconImage != null) _iconImage.color = new Color(0.55f, 0.55f, 0.55f, 1f);
                transform.localScale = new Vector3(0.9f, 0.9f, 1f);
                transform.localPosition = new Vector3(0f, 15f, 0f);
                SetRaycastTarget(false);
                if (_runtime != null) _runtime.CurrentState = FoodState.Blocked;
            }
            else // Front layer
            {
                transform.SetAsLastSibling();
                if (_iconImage != null) _iconImage.color = availableColor;
                transform.localScale = Vector3.one;
                transform.localPosition = Vector3.zero;
                SetRaycastTarget(true);
                if (_runtime != null) _runtime.CurrentState = FoodState.Available;
            }
        }

        public IEnumerator SetLayerStyleRoutine(int layer, float duration)
        {
            Vector3 startScale = transform.localScale;
            Vector3 startLocalPos = transform.localPosition;
            Color startColor = _iconImage != null ? _iconImage.color : Color.white;

            Vector3 targetScale;
            Vector3 targetLocalPos;
            Color targetColor;

            if (layer == 1) // To Back
            {
                targetScale = new Vector3(0.9f, 0.9f, 1f);
                targetLocalPos = new Vector3(0f, 15f, 0f);
                targetColor = new Color(0.55f, 0.55f, 0.55f, 1f);
                SetRaycastTarget(false);
                if (_runtime != null) _runtime.CurrentState = FoodState.Blocked;
            }
            else // To Front
            {
                transform.SetAsLastSibling();
                targetScale = Vector3.one;
                targetLocalPos = Vector3.zero;
                targetColor = availableColor;
                SetRaycastTarget(true);
                if (_runtime != null) _runtime.CurrentState = FoodState.Available;
            }

            float elapsed = 0;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / duration;
                transform.localScale = Vector3.Lerp(startScale, targetScale, t);
                transform.localPosition = Vector3.Lerp(startLocalPos, targetLocalPos, t);
                if (_iconImage != null) _iconImage.color = Color.Lerp(startColor, targetColor, t);
                yield return null;
            }

            transform.localScale = targetScale;
            transform.localPosition = targetLocalPos;
            if (_iconImage != null) _iconImage.color = targetColor;
        }

        public IEnumerator PlayDestroyAnimation(float duration)
        {
            Vector3 startScale = transform.localScale;
            float elapsed = 0;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / duration;
                transform.localScale = Vector3.Lerp(startScale, Vector3.zero, t);
                yield return null;
            }
            gameObject.SetActive(false);
        }

        public void SetRaycastTarget(bool enabled)
        {
            if (_hitboxImage != null) _hitboxImage.raycastTarget = enabled;
        }

        public void MoveToPlate(ShelfPlate plate)
        {
            int slot = plate.GetFirstEmptySlot();
            if (slot != -1)
            {
                if (_currentPlate != null) _currentPlate.RemoveItem(this);
                _currentPlate = plate;
                _currentPlate.PlaceItem(this, slot);
                AudioManager.Instance?.PlayDropFood();
            }
        }

        private void HandleStateChanged(FoodRuntime runtime, FoodState newState)
        {
            UpdateVisuals(newState);
        }

        private void UpdateVisuals(FoodState state)
        {
            if (_iconImage == null) return;

            switch (state)
            {
                case FoodState.Blocked:
                    _iconImage.color = blockedColor;
                    break;
                case FoodState.Available:
                case FoodState.OnPlate:
                    _iconImage.color = availableColor;
                    break;
                case FoodState.Removed:
                case FoodState.Matched:
                    gameObject.SetActive(false);
                    break;
            }
        }
    }
}