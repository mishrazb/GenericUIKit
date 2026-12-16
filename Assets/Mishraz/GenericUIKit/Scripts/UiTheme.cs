using TMPro;
using UnityEngine;

namespace GenericUIKit
{
    /// <summary>
    /// The kit's "style sheet": one asset that says what every standard Unity UI control should look like.
    /// Put a <see cref="UiThemeStyler"/> on any container and every legacy Button, Slider, Toggle, Dropdown,
    /// Scrollbar, Input Field and Text below it picks up these sprites, colours and fonts automatically.
    /// Duplicate the asset to make another theme (Create > Mishraz > Generic UI Kit > UI Theme).
    /// </summary>
    [CreateAssetMenu(fileName = "UiTheme", menuName = "Mishraz/Generic UI Kit/UI Theme")]
    public class UiTheme : ScriptableObject
    {
        /// <summary>The theme shipped in Resources, used when a styler has none assigned.</summary>
        public static UiTheme Default => Resources.Load<UiTheme>("UIKit_DefaultTheme");

        [Tooltip("Style every standard Unity control on every Canvas automatically (Editor and runtime). Untick to style only under a Ui Theme Styler.")]
        public bool autoStyleCanvases = true;

        [Header("Fonts")]
        [Tooltip("Font for legacy UnityEngine.UI.Text.")]
        public Font legacyFont;
        [Tooltip("Font for TextMeshPro labels that still use the default TMP font.")]
        public TMP_FontAsset tmpFont;

        [Header("Text")]
        public Color textColor = Color.white;
        public Color outlineColor = new Color32(0x1f, 0x23, 0x30, 0xff);
        [Tooltip("Text typed into input fields (they sit on a light sprite).")] public Color inputTextColor = new Color32(0x30, 0x34, 0x42, 0xff);
        [Range(0f, 1f), Tooltip("TextMeshPro outline width.")] public float tmpOutlineWidth = 0.22f;
        [Tooltip("Legacy Text outline distance in pixels. Zero turns the outline off.")] public Vector2 legacyOutline = new Vector2(2f, -2f);
        [Tooltip("Font size for legacy Text. 0 keeps each label's own size.")] public int legacyFontSize = 0;

        [Header("Button")]
        public Sprite button;
        public Sprite buttonPressed;
        public Sprite buttonDisabled;
        public Color buttonColor = Color.white;

        [Tooltip("Extra looks for buttons that carry a Ui Button Variant. Primary uses the Button sprites above.")]
        public ButtonVariant[] buttonVariants = new ButtonVariant[0];

        [Header("Panels")]
        [Tooltip("Scroll views, dropdown lists, other panels.")] public Sprite panel;
        public Sprite panelInset;
        public Color panelColor = Color.white;

        [Header("Slider")]
        public Sprite sliderTrack;
        public Sprite sliderFill;
        public Sprite sliderHandle;

        [Header("Scrollbar")]
        public Sprite scrollbarTrack;
        public Sprite scrollbarHandle;
        public Color scrollbarHandleColor = new Color32(0x6a, 0xb8, 0xff, 0xff);

        [Header("Toggle")]
        public Sprite toggleBox;
        public Sprite toggleCheck;

        [Header("Input field")]
        public Sprite inputField;

        [Header("Dropdown")]
        [Tooltip("The closed dropdown (the field you click).")] public Sprite dropdownField;
        [Tooltip("Minimum text size for the dropdown field and its options. 0 keeps each label's own size.")] public int dropdownFontSize = 30;
        [Tooltip("Minimum arrow size in pixels. 0 keeps the arrow's own size.")] public float dropdownArrowSize = 34f;
        public Sprite dropdownArrow;
        public Color dropdownArrowColor = new Color32(0x3a, 0x3f, 0x52, 0xff);
        [Tooltip("The popup behind the list of options.")] public Sprite dropdownList;
        [Range(1f, 4f), Tooltip("Higher values draw thinner borders on the list popup.")] public float dropdownListBorderScale = 2f;
        [Tooltip("Row background in the open list.")] public Sprite dropdownItem;
        public Color dropdownItemNormal = new Color(1f, 1f, 1f, 0f);
        public Color dropdownItemHighlight = new Color32(0xc7, 0xe0, 0xff, 0xff);
        public Color dropdownItemPressed = new Color32(0x9c, 0xc7, 0xff, 0xff);
        public Color dropdownItemSelected = new Color32(0xe3, 0xef, 0xff, 0xff);
        public Sprite dropdownCheck;

        /// <summary>Sprites for a button variant. Primary returns the main Button sprites.</summary>
        public bool TryGetButton(UiButtonStyle style, out Sprite normal, out Sprite pressed, out Sprite disabled)
        {
            normal = button; pressed = buttonPressed; disabled = buttonDisabled;
            if (style == UiButtonStyle.Primary) return normal != null;
            foreach (var v in buttonVariants)
                if (v.style == style && v.normal != null) { normal = v.normal; pressed = v.pressed; disabled = v.disabled; break; }
            return normal != null;
        }
    }

    /// <summary>Look of one button variant inside a <see cref="UiTheme"/>.</summary>
    [System.Serializable]
    public struct ButtonVariant
    {
        public UiButtonStyle style;
        public Sprite normal;
        public Sprite pressed;
        public Sprite disabled;
    }
}
