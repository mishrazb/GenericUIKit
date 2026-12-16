using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GenericUIKit
{
    /// <summary>
    /// Style-sheet applier. Put it on a container (for example the object holding your legacy Unity UI):
    /// every standard control below it is skinned from the <see cref="UiTheme"/> automatically, both in the
    /// Editor and at runtime, including controls you add later. Nothing needs to be set up per element.
    /// Elements that already use the kit's own sprites (the kit prefabs) are left alone, and so is anything
    /// under a <see cref="UiThemeIgnore"/>.
    /// </summary>
    [ExecuteAlways]
    [DisallowMultipleComponent]
    [AddComponentMenu("Mishraz/Generic UI Kit/Ui Theme Styler")]
    public class UiThemeStyler : MonoBehaviour
    {
        [Tooltip("The style sheet to apply. Assigned automatically when the component is added.")]
        public UiTheme theme;
        [Tooltip("Re-style whenever children are added or the theme changes. Untick to hand-tweak elements afterwards.")]
        public bool autoApply = true;
        [Tooltip("Also restyle elements that already use the kit's sprites.")]
        public bool restyleKitElements = false;

        bool _applying;
        Sprite _kitSprite;   // any kit sprite, used to recognise kit-styled elements by their texture

        void OnEnable() { RequestApply(); }
        void OnTransformChildrenChanged() { if (autoApply) RequestApply(); }

#if UNITY_EDITOR
        void Reset()
        {
            foreach (var guid in UnityEditor.AssetDatabase.FindAssets("t:UiTheme"))
            {
                theme = UnityEditor.AssetDatabase.LoadAssetAtPath<UiTheme>(UnityEditor.AssetDatabase.GUIDToAssetPath(guid));
                if (theme != null && theme.name.Contains("Default")) break;
            }
        }
        void OnValidate() { if (autoApply) RequestApply(); }
#endif

        void RequestApply()
        {
#if UNITY_EDITOR
            if (!Application.isPlaying)
            {
                // Never change components while the Inspector validates or assets import: defer.
                UnityEditor.EditorApplication.delayCall += () => { if (this != null && isActiveAndEnabled) Apply(); };
                return;
            }
#endif
            Apply();
        }

        /// <summary>Applies the theme to everything under this object. Safe to call from code at any time.</summary>
        [ContextMenu("Apply Theme Now")]
        public void Apply()
        {
            if (theme == null || _applying) return;
            _applying = true;
            try
            {
                _kitSprite = theme.button != null ? theme.button : theme.panel;
                var done = new HashSet<Graphic>();

                foreach (var s in GetComponentsInChildren<Selectable>(true))
                {
                    if (Skip(s.transform)) continue;
                    var dd = s as Dropdown;
                    bool tmpDd = s is TMP_Dropdown;
                    if (dd != null || tmpDd) StyleDropdown(s, done);
                    else if (s is Slider sl) StyleSlider(sl, done);
                    else if (s is Scrollbar sb) StyleScrollbar(sb, done);
                    else if (s is Toggle t) { if (!InsideDropdown(t.transform)) StyleToggle(t, done); }
                    else if (s is InputField || s is TMP_InputField) StyleInput(s, done);
                    else if (s is Button b) StyleButton(b, done);
                }

                foreach (var sr in GetComponentsInChildren<ScrollRect>(true))
                {
                    if (Skip(sr.transform) || InsideDropdown(sr.transform)) continue;
                    var img = sr.GetComponent<Image>();
                    if (img != null) SetImage(img, theme.panelInset != null ? theme.panelInset : theme.panel, theme.panelColor, done);
                }

                foreach (var t in GetComponentsInChildren<Text>(true)) if (!Skip(t.transform)) StyleText(t);
                foreach (var t in GetComponentsInChildren<TMP_Text>(true)) if (!Skip(t.transform)) StyleTmp(t);
            }
            finally { _applying = false; }
        }

        // ---- controls -------------------------------------------------------------------------------

        void StyleButton(Selectable b, HashSet<Graphic> done)
        {
            var img = b.targetGraphic as Image;
            if (img == null || theme.button == null) return;
            if (IsKitStyled(img)) return;
            SetImage(img, theme.button, theme.buttonColor, done);
            b.transition = Selectable.Transition.SpriteSwap;
            b.spriteState = new SpriteState
            {
                highlightedSprite = theme.button,
                selectedSprite = theme.button,
                pressedSprite = theme.buttonPressed != null ? theme.buttonPressed : theme.button,
                disabledSprite = theme.buttonDisabled != null ? theme.buttonDisabled : theme.button
            };
            Dirty(b);
        }

        void StyleSlider(Slider s, HashSet<Graphic> done)
        {
            var bg = s.transform.Find("Background");
            if (bg != null) SetImage(bg.GetComponent<Image>(), theme.sliderTrack, Color.white, done);
            if (s.fillRect != null) SetImage(s.fillRect.GetComponent<Image>(), theme.sliderFill, Color.white, done);
            if (s.handleRect != null)
            {
                var h = s.handleRect.GetComponent<Image>();
                if (SetImage(h, theme.sliderHandle, Color.white, done)) { h.type = Image.Type.Simple; h.preserveAspect = true; }
            }
        }

        void StyleScrollbar(Scrollbar s, HashSet<Graphic> done)
        {
            SetImage(s.GetComponent<Image>(), theme.scrollbarTrack, Color.white, done);
            if (s.handleRect != null) SetImage(s.handleRect.GetComponent<Image>(), theme.scrollbarHandle, theme.scrollbarHandleColor, done);
        }

        void StyleToggle(Toggle t, HashSet<Graphic> done)
        {
            SetImage(t.targetGraphic as Image, theme.toggleBox, Color.white, done);
            if (SetImage(t.graphic as Image, theme.toggleCheck, Color.white, done)) ((Image)t.graphic).type = Image.Type.Simple;
        }

        void StyleInput(Selectable s, HashSet<Graphic> done)
        {
            SetImage(s.targetGraphic as Image, theme.inputField, Color.white, done);
        }

        void StyleDropdown(Selectable dd, HashSet<Graphic> done)
        {
            var img = dd.targetGraphic as Image;
            if (img != null && theme.button != null && !IsKitStyled(img))
            {
                SetImage(img, theme.button, theme.buttonColor, done);
                dd.transition = Selectable.Transition.SpriteSwap;
                dd.spriteState = new SpriteState
                {
                    highlightedSprite = theme.button, selectedSprite = theme.button,
                    pressedSprite = theme.buttonPressed != null ? theme.buttonPressed : theme.button,
                    disabledSprite = theme.buttonDisabled != null ? theme.buttonDisabled : theme.button
                };
                Dirty(dd);
            }
            var arrow = dd.transform.Find("Arrow");
            if (arrow != null && SetImage(arrow.GetComponent<Image>(), theme.dropdownArrow, Color.white, done))
            { var a = arrow.GetComponent<Image>(); a.type = Image.Type.Simple; a.preserveAspect = true; }

            var template = dd.transform.Find("Template");
            if (template == null) return;
            SetImage(template.GetComponent<Image>(), theme.panel, theme.panelColor, done);
            var item = template.GetComponentInChildren<Toggle>(true);
            if (item == null) return;
            SetImage(item.targetGraphic as Image, theme.dropdownItem != null ? theme.dropdownItem : theme.button, Color.white, done);
            if (SetImage(item.graphic as Image, theme.dropdownCheck, Color.white, done)) ((Image)item.graphic).type = Image.Type.Simple;
        }

        // ---- text -----------------------------------------------------------------------------------

        void StyleText(Text t)
        {
            if (theme.legacyFont != null) t.font = theme.legacyFont;
            bool input = t.GetComponentInParent<InputField>(true) != null;
            t.color = input ? theme.inputTextColor : theme.textColor;
            if (theme.legacyFontSize > 0 && !input) t.fontSize = theme.legacyFontSize;
            var o = t.GetComponent<Outline>();
            if (theme.legacyOutline != Vector2.zero && !input)
            {
                if (o == null) o = t.gameObject.AddComponent<Outline>();
                o.effectColor = theme.outlineColor;
                o.effectDistance = theme.legacyOutline;
            }
            else if (o != null) o.enabled = false;
            Dirty(t);
        }

        void StyleTmp(TMP_Text t)
        {
            // Only labels still on TMP's default font: the kit's own labels already carry their style.
            if (theme.tmpFont == null || t.font != TMP_Settings.defaultFontAsset) return;
            t.font = theme.tmpFont;
            if (t.GetComponentInParent<TMP_InputField>(true) != null) { t.color = theme.inputTextColor; return; }
            t.color = theme.textColor;
            var o = t.GetComponent<UiTextOutline>();
            if (o == null) o = t.gameObject.AddComponent<UiTextOutline>();
            o.width = theme.tmpOutlineWidth;
            o.color = theme.outlineColor;
            o.Apply();
            Dirty(t);
        }

        // ---- helpers --------------------------------------------------------------------------------

        bool SetImage(Image img, Sprite sprite, Color color, HashSet<Graphic> done)
        {
            if (img == null || sprite == null || !done.Add(img)) return false;
            img.sprite = sprite;
            img.type = sprite.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
            img.color = color;
            Dirty(img);
            return true;
        }

        bool IsKitStyled(Image img)
        {
            if (restyleKitElements || img.sprite == null || _kitSprite == null) return false;
            return img.sprite.texture == _kitSprite.texture;
        }

        bool Skip(Transform t) => t.GetComponentInParent<UiThemeIgnore>(true) != null;
        static bool InsideDropdown(Transform t) =>
            t.parent != null && (t.GetComponentInParent<Dropdown>(true) != null || t.GetComponentInParent<TMP_Dropdown>(true) != null);

        static void Dirty(Object o)
        {
#if UNITY_EDITOR
            if (!Application.isPlaying) UnityEditor.EditorUtility.SetDirty(o);
#endif
        }
    }
}
