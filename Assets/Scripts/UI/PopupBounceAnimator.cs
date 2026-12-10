using System.Collections;
using UnityEngine;

namespace YummySort.UI
{
    public class PopupBounceAnimator : MonoBehaviour
    {
        [Header("Target (Kéo khung Card vào đây)")]
        [SerializeField] private Transform targetCard;

        [Header("Bounce Settings")]
        [SerializeField] private float startScaleMultiplier = 0.25f;
        [SerializeField] private float overshootMultiplier = 1.15f;
        [SerializeField] private float undershootMultiplier = 0.94f;

        private Transform _resolvedTarget;
        private Vector3 _baseScale = Vector3.one;
        private bool _initialized;
        private Coroutine _bounceRoutine;

        private void Awake()
        {
            ResolveTargetAndBaseScale();
        }

        private void ResolveTargetAndBaseScale()
        {
            if (_initialized && _resolvedTarget != null) return;

            if (targetCard != null)
            {
                _resolvedTarget = targetCard;
            }
            else
            {
                Transform foundCard = transform.Find("Card");
                if (foundCard != null)
                {
                    _resolvedTarget = foundCard;
                }
                else
                {
                    RectTransform rt = GetComponent<RectTransform>();
                    bool isFullScreenOverlay = rt != null
                        && rt.anchorMin == Vector2.zero
                        && rt.anchorMax == Vector2.one
                        && transform.childCount > 0;

                    _resolvedTarget = isFullScreenOverlay ? transform.GetChild(0) : transform;
                }
            }

            if (_resolvedTarget != null)
            {
                _baseScale = _resolvedTarget.localScale;
                if (_baseScale.sqrMagnitude < 0.001f)
                    _baseScale = Vector3.one;

                _initialized = true;
            }
        }

        private void OnEnable()
        {
            ResolveTargetAndBaseScale();
            if (_resolvedTarget == null) return;

            _resolvedTarget.localScale = _baseScale * startScaleMultiplier;

            if (_bounceRoutine != null)
                StopCoroutine(_bounceRoutine);

            _bounceRoutine = StartCoroutine(PlayBounce());
        }

        private void OnDisable()
        {
            if (_bounceRoutine != null)
            {
                StopCoroutine(_bounceRoutine);
                _bounceRoutine = null;
            }

            if (_initialized && _resolvedTarget != null)
                _resolvedTarget.localScale = _baseScale;
        }

        private IEnumerator PlayBounce()
        {
            // Chờ 1 frame để tránh bị script mở popup ghi đè localScale
            _resolvedTarget.localScale = _baseScale * startScaleMultiplier;
            yield return null;

            // Nhịp 1: Phóng từ nhỏ vượt nhẹ lên 115% (0.16s)
            float duration1 = 0.16f;
            float elapsed = 0f;
            while (elapsed < duration1)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration1);
                float eased = 1f - (1f - t) * (1f - t);
                _resolvedTarget.localScale = _baseScale * Mathf.Lerp(startScaleMultiplier, overshootMultiplier, eased);
                yield return null;
            }

            // Nhịp 2: Nhún nhẹ xuống 94% (0.08s)
            float duration2 = 0.08f;
            elapsed = 0f;
            while (elapsed < duration2)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration2);
                _resolvedTarget.localScale = _baseScale * Mathf.Lerp(overshootMultiplier, undershootMultiplier, t);
                yield return null;
            }

            // Nhịp 3: Ổn định về đúng kích thước gốc 100% (0.08s)
            float duration3 = 0.08f;
            elapsed = 0f;
            while (elapsed < duration3)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration3);
                _resolvedTarget.localScale = _baseScale * Mathf.Lerp(undershootMultiplier, 1f, t);
                yield return null;
            }

            _resolvedTarget.localScale = _baseScale;
            _bounceRoutine = null;
        }
    }
}