using UnityEngine;
using UnityEngine.UI;

namespace GenericUIKit
{
    /// <summary>
    /// Switches a Canvas Scaler between a landscape and a portrait reference resolution, so the same layout
    /// keeps a sensible size on phones and tablets in either orientation. Add it next to the Canvas Scaler.
    /// </summary>
    [ExecuteAlways]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CanvasScaler))]
    [AddComponentMenu("Mishraz/Generic UI Kit/Ui Responsive Canvas")]
    public class UiResponsiveCanvas : MonoBehaviour
    {
        [Tooltip("Reference resolution used when the screen is wider than tall.")]
        public Vector2 landscapeReference = new Vector2(1920f, 1080f);
        [Tooltip("Reference resolution used when the screen is taller than wide.")]
        public Vector2 portraitReference = new Vector2(1080f, 1920f);
        [Range(0f, 1f), Tooltip("0 = match width, 1 = match height.")]
        public float match = 0.5f;

        CanvasScaler _scaler;
        int _lastW, _lastH;

        void OnEnable() { Apply(true); }

        void Update() { Apply(false); }

        /// <summary>True when the screen is currently taller than wide.</summary>
        public bool IsPortrait { get { return Screen.height > Screen.width; } }

        /// <summary>Re-applies the reference resolution. Called automatically; public for tests.</summary>
        public void Apply(bool force)
        {
            if (!force && Screen.width == _lastW && Screen.height == _lastH) return;
            _lastW = Screen.width;
            _lastH = Screen.height;
            if (_scaler == null) _scaler = GetComponent<CanvasScaler>();
            if (_scaler == null) return;

            _scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            _scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            _scaler.referenceResolution = IsPortrait ? portraitReference : landscapeReference;
            _scaler.matchWidthOrHeight = match;
        }
    }
}
