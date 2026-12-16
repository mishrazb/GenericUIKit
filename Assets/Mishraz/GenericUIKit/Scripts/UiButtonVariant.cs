using UnityEngine;

namespace GenericUIKit
{
    /// <summary>The ready-made looks a standard Unity button can take from the theme.</summary>
    public enum UiButtonStyle { Primary = 0, Success = 1, Danger = 2, Warning = 3, Special = 4, Neutral = 5 }

    /// <summary>
    /// Add to a standard Unity Button to pick one of the theme's button looks (Primary blue, Success green,
    /// Danger red, Warning yellow, Special purple, Neutral grey). Buttons without it use Primary.
    /// The look comes from the <see cref="UiTheme"/>, so changing the theme changes every button of that style.
    /// </summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("Mishraz/Generic UI Kit/Ui Button Variant")]
    public class UiButtonVariant : MonoBehaviour
    {
        public UiButtonStyle style = UiButtonStyle.Success;

#if UNITY_EDITOR
        void OnValidate()
        {
            // Re-style when the style is changed in the Inspector.
            UnityEditor.EditorApplication.delayCall += () => { if (this != null && !Application.isPlaying) UiThemeStyler.ApplyTo(transform); };
        }
#endif
    }
}
