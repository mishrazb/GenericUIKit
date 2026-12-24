using UnityEngine;
using UnityEngine.UI;

namespace GenericUIKit
{
    /// <summary>
    /// For a bar that is laid out by a Layout Group (a HUD top bar): on wide screens it stretches across its parent
    /// like normal; when the parent is narrower than the bar's preferred width (a phone in portrait), the whole bar
    /// is scaled down uniformly to fit instead of squeezing its children. Put it on a top-anchored bar.
    /// </summary>
    [ExecuteAlways]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(RectTransform))]
    [AddComponentMenu("Mishraz/Generic UI Kit/Ui Scale To Fit")]
    public class UiScaleToFit : MonoBehaviour
    {
        [Min(0.1f), Tooltip("Never scale below this.")]
        public float minScale = 0.4f;

        RectTransform _rect;
        float _lastParentWidth = -1f;
        float _lastPreferred = -1f;
        float _height = -1f;

        void OnEnable() { _lastParentWidth = -1f; Apply(); }

        void OnRectTransformDimensionsChange() { Apply(); }

        void LateUpdate() { Apply(); }

        /// <summary>Re-fits the bar. Called automatically; public for tests.</summary>
        public void Apply()
        {
            if (_rect == null) _rect = (RectTransform)transform;
            var parent = _rect.parent as RectTransform;
            if (parent == null) return;
            float available = parent.rect.width;
            if (available <= 0f) return;

            // remember the authored height once (the bar is anchored to the top edge)
            if (_height < 0f) _height = _rect.rect.height > 0f ? _rect.rect.height : 100f;

            float preferred = LayoutUtility.GetPreferredWidth(_rect);
            if (preferred <= 0f) return;
            if (Mathf.Approximately(available, _lastParentWidth) && Mathf.Approximately(preferred, _lastPreferred)) return;
            _lastParentWidth = available;
            _lastPreferred = preferred;

            if (preferred <= available)
            {
                _rect.anchorMin = new Vector2(0f, 1f);
                _rect.anchorMax = new Vector2(1f, 1f);
                _rect.pivot = new Vector2(0.5f, 1f);
                _rect.sizeDelta = new Vector2(0f, _height);
                _rect.anchoredPosition = Vector2.zero;
                _rect.localScale = Vector3.one;
            }
            else
            {
                float scale = Mathf.Max(minScale, available / preferred);
                _rect.anchorMin = _rect.anchorMax = new Vector2(0.5f, 1f);
                _rect.pivot = new Vector2(0.5f, 1f);
                _rect.sizeDelta = new Vector2(preferred, _height);
                _rect.anchoredPosition = Vector2.zero;
                _rect.localScale = new Vector3(scale, scale, 1f);
            }
        }
    }
}
