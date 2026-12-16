using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GenericUIKit
{
    /// <summary>
    /// Style-sheet applier. With the default theme's "Auto Style Canvases" on (the default), every standard
    /// Unity control on every Canvas is skinned automatically, in the Editor and at runtime; no setup needed.
    /// Add this component to a container only to use a different theme for that part of the UI.
    /// Elements that already use the kit's own sprites are left alone, and so is anything under a
    /// <see cref="UiThemeIgnore"/>. Styling is idempotent: once an element is styled, your own tweaks stay.
    /// </summary>
    [ExecuteAlways]
    [DisallowMultipleComponent]
    [AddComponentMenu("Mishraz/Generic UI Kit/Ui Theme Styler")]
    public class UiThemeStyler : MonoBehaviour
    {
        [Tooltip("The style sheet to apply. Empty uses the default theme.")]
        public UiTheme theme;
        [Tooltip("Re-style whenever children are added or the theme changes.")]
        public bool autoApply = true;
        [Tooltip("Also restyle elements that already use the kit's sprites.")]
        public bool restyleKitElements = false;

        // ---- automatic styling ----------------------------------------------------------------------

        /// <summary>Styles everything under <paramref name="root"/> with the theme (default theme if null).</summary>
        public static void ApplyTo(Transform root, UiTheme theme = null, bool restyleKit = false)
        {
            theme = theme != null ? theme : UiTheme.Default;
            if (root == null || theme == null) return;
            new Worker(theme, restyleKit, root).Run();
        }

        /// <summary>Styles every root Canvas in the loaded scenes if the default theme has Auto Style Canvases on.</summary>
        public static void StyleAllCanvases()
        {
            var t = UiTheme.Default;
            if (t == null || !t.autoStyleCanvases) return;
            foreach (var c in FindObjectsOfType<Canvas>(true))
                if (c.isRootCanvas && c.GetComponentInParent<UiThemeStyler>(true) == null) ApplyTo(c.transform, t);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void HookSceneLoads()
        {
            UnityEngine.SceneManagement.SceneManager.sceneLoaded += (_, __) => StyleAllCanvases();
            StyleAllCanvases();
        }

        // ---- component ------------------------------------------------------------------------------

        bool _applying;

        void OnEnable() { RequestApply(); }
        void OnTransformChildrenChanged() { if (autoApply) RequestApply(); }

#if UNITY_EDITOR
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
            if (_applying) return;
            _applying = true;
            try { ApplyTo(transform, theme, restyleKitElements); }
            finally { _applying = false; }
        }

        // ---- worker ---------------------------------------------------------------------------------

        sealed class Worker
        {
            readonly UiTheme theme;
            readonly bool restyleKit;
            readonly Transform root;
            readonly Sprite kitSprite;

            public Worker(UiTheme theme, bool restyleKit, Transform root)
            {
                this.theme = theme; this.restyleKit = restyleKit; this.root = root;
                kitSprite = theme.button != null ? theme.button : theme.panel;
            }

            T[] All<T>() where T : Component => root.GetComponentsInChildren<T>(true);

            public void Run()
            {
                foreach (var s in All<Selectable>())
                {
                    if (Skip(s.transform)) continue;
                    if (s is Dropdown || s is TMP_Dropdown) StyleDropdown(s);
                    else if (s is Slider sl) StyleSlider(sl);
                    else if (s is Scrollbar sb) StyleScrollbar(sb);
                    else if (s is Toggle t) { if (!InsideDropdown(t.transform)) StyleToggle(t); }
                    else if (s is InputField || s is TMP_InputField) SetImage(s.targetGraphic as Image, theme.inputField, Color.white);
                    else if (s is Button) StyleButton(s);
                }
                foreach (var sr in All<ScrollRect>())
                {
                    if (Skip(sr.transform) || InsideDropdown(sr.transform)) continue;
                    SetImage(sr.GetComponent<Image>(), theme.panelInset != null ? theme.panelInset : theme.panel, theme.panelColor);
                }
                foreach (var t in All<Text>()) if (!Skip(t.transform)) StyleText(t);
                foreach (var t in All<TMP_Text>()) if (!Skip(t.transform)) StyleTmp(t);
            }

            // ---- controls ----

            void StyleButton(Selectable b)
            {
                var img = b.targetGraphic as Image;
                if (img == null || theme.button == null || IsStyled(img, theme.button)) return;
                SetImage(img, theme.button, theme.buttonColor);
                SpriteSwap(b);
            }

            void SpriteSwap(Selectable b)
            {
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

            void StyleSlider(Slider s)
            {
                var bg = s.transform.Find("Background");
                if (bg != null) SetImage(bg.GetComponent<Image>(), theme.sliderTrack, Color.white);
                if (s.fillRect != null) SetImage(s.fillRect.GetComponent<Image>(), theme.sliderFill, Color.white);
                if (s.handleRect != null)
                {
                    var h = s.handleRect.GetComponent<Image>();
                    if (SetImage(h, theme.sliderHandle, Color.white)) { h.type = Image.Type.Simple; h.preserveAspect = true; }
                }
            }

            void StyleScrollbar(Scrollbar s)
            {
                SetImage(s.GetComponent<Image>(), theme.scrollbarTrack, Color.white);
                if (s.handleRect != null) SetImage(s.handleRect.GetComponent<Image>(), theme.scrollbarHandle, theme.scrollbarHandleColor);
            }

            void StyleToggle(Toggle t)
            {
                SetImage(t.targetGraphic as Image, theme.toggleBox, Color.white);
                var check = t.graphic as Image;
                if (SetImage(check, theme.toggleCheck, Color.white)) check.type = Image.Type.Simple;
            }

            void StyleDropdown(Selectable dd)
            {
                var img = dd.targetGraphic as Image;
                if (img != null && theme.button != null && !IsStyled(img, theme.button))
                {
                    SetImage(img, theme.button, theme.buttonColor);
                    SpriteSwap(dd);
                }
                var arrow = dd.transform.Find("Arrow");
                if (arrow != null)
                {
                    var a = arrow.GetComponent<Image>();
                    if (SetImage(a, theme.dropdownArrow, Color.white)) { a.type = Image.Type.Simple; a.preserveAspect = true; }
                }
                var template = dd.transform.Find("Template");
                if (template == null) return;
                SetImage(template.GetComponent<Image>(), theme.panel, theme.panelColor);
                var item = template.GetComponentInChildren<Toggle>(true);
                if (item == null) return;
                SetImage(item.targetGraphic as Image, theme.dropdownItem != null ? theme.dropdownItem : theme.button, Color.white);
                var chk = item.graphic as Image;
                if (SetImage(chk, theme.dropdownCheck, Color.white)) chk.type = Image.Type.Simple;
            }

            // ---- text ----

            void StyleText(Text t)
            {
                bool input = t.GetComponentInParent<InputField>(true) != null;
                if (theme.legacyFont == null || t.font == theme.legacyFont) return;   // already styled
                t.font = theme.legacyFont;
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
                if (t.GetComponentInParent<TMP_InputField>(true) != null) { t.color = theme.inputTextColor; Dirty(t); return; }
                t.color = theme.textColor;
                var o = t.GetComponent<UiTextOutline>();
                if (o == null) o = t.gameObject.AddComponent<UiTextOutline>();
                o.width = theme.tmpOutlineWidth;
                o.color = theme.outlineColor;
                o.Apply();
                Dirty(t);
            }

            // ---- helpers ----

            // Returns true only when it actually changed the image, so a styled element is never touched twice.
            bool SetImage(Image img, Sprite sprite, Color color)
            {
                if (img == null || sprite == null || img.sprite == sprite) return false;
                if (!restyleKit && img.sprite != null && kitSprite != null && img.sprite.texture == kitSprite.texture) return false;   // kit art stays
                img.sprite = sprite;
                img.type = sprite.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
                img.color = color;
                Dirty(img);
                return true;
            }

            bool IsStyled(Image img, Sprite target)
            {
                if (img.sprite == target) return true;
                if (restyleKit || img.sprite == null || kitSprite == null) return false;
                return img.sprite.texture == kitSprite.texture;   // a kit sprite (maybe another colour): keep it
            }

            static bool Skip(Transform t) => t.GetComponentInParent<UiThemeIgnore>(true) != null;
            static bool InsideDropdown(Transform t) =>
                t.parent != null && (t.parent.GetComponentInParent<Dropdown>(true) != null || t.parent.GetComponentInParent<TMP_Dropdown>(true) != null);

            static void Dirty(Object o)
            {
#if UNITY_EDITOR
                if (!Application.isPlaying) UnityEditor.EditorUtility.SetDirty(o);
#endif
            }
        }
    }
}
