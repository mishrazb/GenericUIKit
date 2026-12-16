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
        public Sprite dropdownArrow;
        public Sprite dropdownCheck;
        [Tooltip("Row background in the open list.")] public Sprite dropdownItem;
    }
}
