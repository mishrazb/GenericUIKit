using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace GenericUIKit
{
    /// <summary>
    /// Keeps a ScrollRect's Content sized to its children. Rebuilds the layout whenever the scroll view is shown
    /// (an overlay that starts inactive or scaled down can otherwise keep a stale, too-small Content height),
    /// adds optional blank space under the last item, and scrolls back to the top.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(ScrollRect))]
    [AddComponentMenu("Mishraz/Generic UI Kit/Ui Scroll Fit")]
    public class UiScrollFit : MonoBehaviour
    {
        [Tooltip("Blank space kept under the last item, in pixels, so the list can scroll fully past its end.")]
        public float bottomSpace = 200f;
        [Tooltip("Jump back to the top each time the scroll view is shown.")]
        public bool scrollToTopOnShow = true;

        ScrollRect _scroll;

        void OnEnable()
        {
            _scroll = GetComponent<ScrollRect>();
            StartCoroutine(Fit());
        }

        /// <summary>Re-measures the content now. Call after adding or removing items from code.</summary>
        public void Refresh()
        {
            if (_scroll == null) _scroll = GetComponent<ScrollRect>();
            var content = _scroll != null ? _scroll.content : null;
            if (content == null) return;

            var group = content.GetComponent<VerticalLayoutGroup>();
            if (group != null && bottomSpace > group.padding.bottom)
                group.padding.bottom = Mathf.RoundToInt(bottomSpace);

            Canvas.ForceUpdateCanvases();
            LayoutRebuilder.ForceRebuildLayoutImmediate(content);
        }

        IEnumerator Fit()
        {
            Refresh();
            yield return null;          // children (TextMeshPro) have their size by now
            Refresh();
            if (scrollToTopOnShow && _scroll != null) _scroll.verticalNormalizedPosition = 1f;
        }
    }
}
