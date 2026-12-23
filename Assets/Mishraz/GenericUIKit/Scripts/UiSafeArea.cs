using UnityEngine;

namespace GenericUIKit
{
    /// <summary>
    /// Fits a RectTransform to the screen's safe area (notches, rounded corners, home bar) by driving its anchors.
    /// Put it on a full-screen container directly under the Canvas and place your HUD and screens inside it.
    /// Full-bleed art such as overlay dim backgrounds can stay outside the container.
    /// </summary>
    [ExecuteAlways]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(RectTransform))]
    [AddComponentMenu("Mishraz/Generic UI Kit/Ui Safe Area")]
    public class UiSafeArea : MonoBehaviour
    {
        [Tooltip("Respect the safe area on the left and right edges (landscape notch).")]
        public bool horizontal = true;
        [Tooltip("Respect the safe area on the top and bottom edges (status bar, home indicator).")]
        public bool vertical = true;

        RectTransform _rect;
        Rect _lastSafe;
        Vector2Int _lastScreen;

        void OnEnable() { Apply(true); }

        void Update() { Apply(false); }

        void OnRectTransformDimensionsChange() { Apply(false); }

        /// <summary>Re-reads Screen.safeArea and updates the anchors. Called automatically; public for tests.</summary>
        public void Apply(bool force)
        {
            if (_rect == null) _rect = (RectTransform)transform;
            var screen = new Vector2Int(Screen.width, Screen.height);
            if (screen.x <= 0 || screen.y <= 0) return;
            var safe = Screen.safeArea;
            // The Editor can report a safe area for the display rather than for the Game view; a safe area that
            // does not fit the screen is meaningless, so fall back to the full screen.
            if (safe.width <= 0f || safe.height <= 0f || safe.xMax > screen.x + 1f || safe.yMax > screen.y + 1f)
                safe = new Rect(0f, 0f, screen.x, screen.y);
            if (!force && safe == _lastSafe && screen == _lastScreen) return;
            _lastSafe = safe;
            _lastScreen = screen;

            var min = safe.position;
            var max = safe.position + safe.size;
            if (!horizontal) { min.x = 0f; max.x = screen.x; }
            if (!vertical) { min.y = 0f; max.y = screen.y; }

            _rect.anchorMin = new Vector2(Mathf.Clamp01(min.x / screen.x), Mathf.Clamp01(min.y / screen.y));
            _rect.anchorMax = new Vector2(Mathf.Clamp01(max.x / screen.x), Mathf.Clamp01(max.y / screen.y));
            _rect.offsetMin = Vector2.zero;
            _rect.offsetMax = Vector2.zero;
        }
    }
}
