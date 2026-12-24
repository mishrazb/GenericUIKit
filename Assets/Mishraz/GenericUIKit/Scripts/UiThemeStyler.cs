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
            foreach (var c in FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None))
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

            public Worker(UiTheme theme, bool restyleKit, Transform root)
            {
                this.theme = theme; this.restyleKit = restyleKit; this.root = root;
            }

            T[] All<T>() where T : Component => root.GetComponentsInChildren<T>(true);

            public void Run()
            {
                foreach (var s in All<Selectable>())
                {
                    if (Skip(s.transform) || s.name == "Blocker") continue;   // Blocker: the full-screen click catcher a Dropdown creates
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

            // A button gets the white sprite once and takes its colour from the Image, so a colour you set stays.
            void StyleButton(Selectable b)
            {
                var img = b.targetGraphic as Image;
                if (img == null || theme.button == null) return;
                var variant = b.GetComponent<UiButtonVariant>();
                if (variant != null)
                {
                    // Painted again only when the style, or the theme's colour for it, changes.
                    var color = theme.GetButtonColor(variant.style);
                    if (!variant.NeedsColor(color, img.color)) return;
                    PaintButton(b, img, color);
                    variant.Remember(color);
                    Dirty(variant);
                }
                else if (!IsStyled(img, theme.button))
                {
                    // White is Unity's default for a new button; any other colour was chosen by you.
                    PaintButton(b, img, img.color == Color.white ? theme.buttonColor : img.color);
                }
            }

            void PaintButton(Selectable b, Image img, Color color)
            {
                ForceImage(img, theme.button, color);
                b.transition = Selectable.Transition.ColorTint;
                b.colors = ColorBlock.defaultColorBlock;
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
                // The closed field: a white input-style box with dark text.
                var field = theme.dropdownField != null ? theme.dropdownField : theme.button;
                var img = dd.targetGraphic as Image;
                if (img != null && field != null && img.sprite != field)
                {
                    ForceImage(img, field, Color.white);
                    dd.transition = Selectable.Transition.ColorTint;
                    dd.colors = new ColorBlock
                    {
                        normalColor = Color.white, highlightedColor = new Color32(0xe8, 0xf2, 0xff, 0xff),
                        pressedColor = new Color32(0xc7, 0xe0, 0xff, 0xff), selectedColor = Color.white,
                        disabledColor = new Color(0.75f, 0.75f, 0.75f, 0.6f), colorMultiplier = 1f, fadeDuration = 0.1f
                    };
                    Dirty(dd);
                }
                var arrow = dd.transform.Find("Arrow");
                if (arrow != null)
                {
                    var a = arrow.GetComponent<Image>();
                    if (Put(a, theme.dropdownArrow, theme.dropdownArrowColor)) { a.type = Image.Type.Simple; a.preserveAspect = true; }
                    var ar = (RectTransform)arrow;
                    if (theme.dropdownArrowSize > 0f && ar.sizeDelta.x < theme.dropdownArrowSize)
                    { ar.sizeDelta = new Vector2(theme.dropdownArrowSize, theme.dropdownArrowSize); ar.anchoredPosition = new Vector2(-(theme.dropdownArrowSize * 0.5f + 8f), 0f); Dirty(ar); }
                }

                // The popup: a cream panel with thin borders, rows that light up under the pointer.
                var template = dd.transform.Find("Template");
                if (template == null) return;
                var listSprite = theme.dropdownList != null ? theme.dropdownList : theme.panel;
                var panel = template.GetComponent<Image>();
                if (panel != null && listSprite != null && panel.sprite != listSprite)
                {
                    ForceImage(panel, listSprite, Color.white);
                    panel.pixelsPerUnitMultiplier = theme.dropdownListBorderScale;
                }
                var item = template.GetComponentInChildren<Toggle>(true);
                if (item == null) return;
                var row = item.targetGraphic as Image;
                var rowSprite = theme.dropdownItem != null ? theme.dropdownItem : theme.button;
                if (row != null && rowSprite != null && row.sprite != rowSprite)
                {
                    ForceImage(row, rowSprite, Color.white);
                    item.transition = Selectable.Transition.ColorTint;
                    item.colors = new ColorBlock
                    {
                        normalColor = theme.dropdownItemNormal, highlightedColor = theme.dropdownItemHighlight,
                        pressedColor = theme.dropdownItemPressed, selectedColor = theme.dropdownItemSelected,
                        disabledColor = new Color(1f, 1f, 1f, 0.3f), colorMultiplier = 1f, fadeDuration = 0.08f
                    };
                    Dirty(item);
                }
                var chk = item.graphic as Image;
                if (Put(chk, theme.dropdownCheck, Color.white)) { chk.type = Image.Type.Simple; chk.preserveAspect = true; }

                FixListLayout(template, item);
                GrowDropdownText(dd);
            }

            void GrowDropdownText(Selectable dd)
            {
                if (theme.dropdownFontSize <= 0) return;
                foreach (var tx in dd.GetComponentsInChildren<Text>(true))
                    if (tx.fontSize < theme.dropdownFontSize) { tx.fontSize = theme.dropdownFontSize; Dirty(tx); }
            }

            // Unity sizes the open list from (Item height x options) + (Content height - Item height). When a dropdown has been
            // resized in the scene those two disagree and the last row is clipped, so give the Content a little padding.
            void FixListLayout(Transform template, Toggle item)
            {
                var itemRect = item.transform as RectTransform;
                var content = itemRect != null ? itemRect.parent as RectTransform : null;
                if (content == null || itemRect.rect.height <= 0f) return;
                float wanted = Mathf.Round(itemRect.rect.height + 16f);
                // Centre the item inside Content: its offset from its own anchor centre is (0.5 - anchorMid) x Content height.
                float anchorMid = (itemRect.anchorMin.y + itemRect.anchorMax.y) * 0.5f;
                float y = (0.5f - anchorMid) * wanted;
                if (Mathf.Abs(content.sizeDelta.y - wanted) < 0.5f && Mathf.Abs(itemRect.anchoredPosition.y - y) < 0.5f) return;
                content.sizeDelta = new Vector2(content.sizeDelta.x, wanted);
                itemRect.anchoredPosition = new Vector2(itemRect.anchoredPosition.x, y);
                Dirty(content); Dirty(itemRect);
            }

            // ---- text ----

            void StyleText(Text t)
            {
                if (theme.legacyFont == null) return;
                // Text on a light surface (input fields, dropdowns) is dark with no outline; other text is light with one.
                bool dark = t.GetComponentInParent<InputField>(true) != null || t.GetComponentInParent<Dropdown>(true) != null;
                var o = t.GetComponent<Outline>();
                bool outlined = o != null && o.enabled;
                if (t.font == theme.legacyFont)
                {
                    // Already styled. Only correct dark-surface text that was styled light by an older theme.
                    if (!dark || (t.color == theme.inputTextColor && !outlined)) return;
                }
                t.font = theme.legacyFont;
                t.color = dark ? theme.inputTextColor : theme.textColor;
                if (theme.legacyFontSize > 0 && !dark) t.fontSize = theme.legacyFontSize;
                if (theme.legacyOutline != Vector2.zero && !dark)
                {
                    if (o == null) o = t.gameObject.AddComponent<Outline>();
                    o.enabled = true;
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
                if (!restyleKit && img.sprite != null && IsKitArt(img.sprite)) return false;   // kit art stays
                img.sprite = sprite;
                img.type = sprite.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
                img.color = color;
                Dirty(img);
                return true;
            }

            // Sets sprite and colour when either differs, with no kit-art protection (for parts only a dropdown has).
            bool Put(Image img, Sprite sprite, Color color)
            {
                if (img == null || sprite == null || (img.sprite == sprite && img.color == color)) return false;
                img.sprite = sprite; img.color = color;
                Dirty(img);
                return true;
            }

            // Like SetImage but also replaces kit art (used where the look is chosen explicitly).
            void ForceImage(Image img, Sprite sprite, Color color)
            {
                img.sprite = sprite;
                img.type = sprite.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
                img.color = color;
                Dirty(img);
            }

            bool IsStyled(Image img, Sprite target)
            {
                if (img.sprite == target) return true;
                if (restyleKit || img.sprite == null) return false;
                return IsKitArt(img.sprite);   // a kit sprite (maybe another colour): keep it
            }

            // Kit art shares a texture with the theme's panel (the sprite sheet) or its button.
            bool IsKitArt(Sprite sprite) => SameTexture(sprite, theme.panel) || SameTexture(sprite, theme.button);
            static bool SameTexture(Sprite a, Sprite b) => b != null && a.texture == b.texture;

            static bool Skip(Transform t) => t.GetComponentInParent<UiThemeIgnore>(true) != null;
            static bool InsideDropdown(Transform t) =>
                t.parent != null && (t.parent.GetComponentInParent<Dropdown>(true) != null || t.parent.GetComponentInParent<TMP_Dropdown>(true) != null);

            static void Dirty(Object o)
            {
#if UNITY_EDITOR
                if (Application.isPlaying) return;
                UnityEditor.EditorUtility.SetDirty(o);
                if (UnityEditor.PrefabUtility.IsPartOfPrefabInstance(o)) UnityEditor.PrefabUtility.RecordPrefabInstancePropertyModifications(o);
#endif
            }
        }
    }
}
