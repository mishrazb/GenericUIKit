using TMPro;
using UnityEngine;

namespace GenericUIKit
{
    /// <summary>
    /// Gives a TextMeshPro label the kit's outline without a custom material asset.
    /// The outline is applied to the text's own material instance, so it works in
    /// Built-in, URP and HDRP and the package ships no extra Material.
    /// </summary>
    [ExecuteAlways]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(TMP_Text))]
    public class UiTextOutline : MonoBehaviour
    {
        [Range(0f, 1f)] public float width = 0.22f;
        public Color32 color = new Color32(0x1f, 0x23, 0x30, 0xff);

        TMP_Text _text;

        void OnEnable() => Apply();
        void Start() => Apply();   // TextMeshPro has set up its material by now

#if UNITY_EDITOR
        void OnValidate()
        {
            // Never touch the material while assets import or the Inspector validates: defer it.
            UnityEditor.EditorApplication.delayCall += () => { if (this != null) Apply(); };
        }
#endif

        /// <summary>Re-applies the outline (call after changing width or color from code).</summary>
        public void Apply()
        {
            if (_text == null) _text = GetComponent<TMP_Text>();
            // TMP creates its material lazily; setting the outline before then throws ArgumentNullException.
            if (_text == null || !isActiveAndEnabled || _text.font == null || _text.fontSharedMaterial == null) return;
            // The CanvasRenderer only gets its material once the label has been enabled and initialised.
            var cr = _text.canvasRenderer;
            if (cr == null || cr.materialCount == 0 || cr.GetMaterial() == null) return;
            if (Mathf.Approximately(_text.outlineWidth, width) && _text.outlineColor.Equals(color)) return;
            _text.outlineWidth = width;
            _text.outlineColor = color;
        }
    }
}
