using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;
using UnityEngine.EventSystems;

namespace YummySort.UI
{
    public class ToggleSwitch : MonoBehaviour, IPointerClickHandler
    {
        [Header("UI References")]
        [SerializeField] private Image backgroundImage;
        [SerializeField] private RectTransform handleRect;

        [Header("Appearance")]
        [SerializeField] private Color onColor = new Color32(102, 196, 51, 255);   // Xanh lá
        [SerializeField] private Color offColor = new Color32(82, 82, 82, 255);    // Xám đậm
        [SerializeField] private float handleOffsetX = 26f;
        [SerializeField] private float slideSpeed = 14f;

        [Header("Save Key (Optional)")]
        [SerializeField] private string playerPrefsKey = "Setting_Sound";
        [SerializeField] private bool defaultValue = true;

        [Header("Events")]
        public UnityEvent<bool> onValueChanged;

        private bool _isOn;
        private Vector2 _targetPos;
        private Color _targetColor;

        public bool IsOn => _isOn;

        private void Awake()
        {
            bool savedState = string.IsNullOrEmpty(playerPrefsKey)
                ? defaultValue
                : PlayerPrefs.GetInt(playerPrefsKey, defaultValue ? 1 : 0) == 1;

            SetState(savedState, instant: true, invokeEvent: false);
        }

        private void Update()
        {
            if (handleRect != null)
            {
                handleRect.anchoredPosition = Vector2.Lerp(
                    handleRect.anchoredPosition,
                    _targetPos,
                    Time.unscaledDeltaTime * slideSpeed
                );
            }

            if (backgroundImage != null)
            {
                backgroundImage.color = Color.Lerp(
                    backgroundImage.color,
                    _targetColor,
                    Time.unscaledDeltaTime * slideSpeed
                );
            }
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            SetState(!_isOn, instant: false, invokeEvent: true);
        }

        public void SetState(bool isOn, bool instant = false, bool invokeEvent = true)
        {
            _isOn = isOn;
            _targetPos = new Vector2(_isOn ? handleOffsetX : -handleOffsetX, 0f);
            _targetColor = _isOn ? onColor : offColor;

            if (instant)
            {
                if (handleRect != null) handleRect.anchoredPosition = _targetPos;
                if (backgroundImage != null) backgroundImage.color = _targetColor;
            }

            if (!string.IsNullOrEmpty(playerPrefsKey))
            {
                PlayerPrefs.SetInt(playerPrefsKey, _isOn ? 1 : 0);
                PlayerPrefs.Save();
            }

            if (invokeEvent)
            {
                onValueChanged?.Invoke(_isOn);
            }
        }
    }
}