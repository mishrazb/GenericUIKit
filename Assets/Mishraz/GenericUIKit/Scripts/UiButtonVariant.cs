using UnityEngine;

namespace GenericUIKit
{
    /// <summary>The ready-made looks a standard Unity button can take from the theme.</summary>
    public enum UiButtonStyle { Primary = 0, Success = 1, Danger = 2, Warning = 3, Special = 4, Neutral = 5, Demo_Button = 6 }

    /// <summary>
    /// Add to a standard Unity Button to pick one of the theme's button colours (Primary blue, Success green,
    /// Danger red, Warning yellow, Special purple, Neutral grey). Buttons without it use Primary.
    /// The colour comes from the <see cref="UiTheme"/>. A colour you then set on the Image is kept until the Style changes.
    /// </summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("Mishraz/Generic UI Kit/Ui Button Variant")]
    public class UiButtonVariant : MonoBehaviour
    {
        public UiButtonStyle style = UiButtonStyle.Success;

        // What the theme last applied, so a colour set by hand afterwards is left alone.
        [SerializeField, HideInInspector] bool applied;
        [SerializeField, HideInInspector] UiButtonStyle appliedStyle;
        [SerializeField, HideInInspector] Color appliedColor;

        internal bool NeedsColor(Color themeColor, Color current) =>
            !applied || appliedStyle != style || (appliedColor != themeColor && appliedColor == current);

        internal void Remember(Color themeColor) { applied = true; appliedStyle = style; appliedColor = themeColor; }

#if UNITY_EDITOR
        void OnValidate()
        {
            // Re-style when the style is changed in the Inspector, in and out of Play mode.
            UnityEditor.EditorApplication.delayCall += () =>
            {
                if (this == null) return;
                var styler = GetComponentInParent<UiThemeStyler>(true);
                UiThemeStyler.ApplyTo(transform, styler != null ? styler.theme : null);
            };
        }
#endif
    }
}
