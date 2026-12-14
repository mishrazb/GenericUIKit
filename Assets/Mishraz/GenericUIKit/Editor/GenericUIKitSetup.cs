// Generic UI Kit — one-click setup.
// Tools > Generic UI Kit > Run Setup
//   1. Imports UIKit_Sheet.png as a Multiple sprite and slices it from UIKit_Sheet.json
//      (names, rects, 9-slice borders, centre pivots) through ISpriteEditorDataProvider.
//   2. Imports TMP Essentials if missing, then builds TextMeshPro SDF font assets
//      (Fredoka SemiBold + Bold) and an outline material preset for titles.
//   3. Builds uGUI prefabs (buttons, icon buttons, bars, counters, HUD, overlays)
//      and a demo scene.
// Safe to run again: sprite IDs are kept by name, so prefabs keep their references.
// Requires: Unity 2022.3 LTS or Unity 6+, 2D Sprite package (com.unity.2d.sprite), uGUI + TextMeshPro.
// Works from Assets/ (.unitypackage) or as a UPM package (art is copied into Assets/GenericUIKit).

using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TextCore.LowLevel;

namespace GenericUIKit.EditorTools
{
    public static class GenericUIKitSetup
    {
        // ---------- data ----------
        [System.Serializable] class SheetData { public string texture; public int width; public int height; public SpriteDef[] sprites; }
        [System.Serializable] class SpriteDef { public string name; public int x; public int y; public int w; public int h; public int[] border; }

        static readonly Color Ink = new Color32(0x1f, 0x23, 0x30, 0xff);
        static readonly Color BodyText = new Color32(0x3a, 0x3f, 0x4d, 0xff);

        static string _root;
        static Dictionary<string, Sprite> _sprites;
        static TMP_FontAsset _fontBody, _fontTitle;
        static Material _titleOutline;

        [MenuItem("Tools/Generic UI Kit/Run Setup", priority = 0)]
        public static void RunSetup()
        {
            // Setup builds in a scratch scene and finishes by opening the demo scene: offer to save first.
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var sheetPath = FindSheet();
            if (sheetPath == null) { Debug.LogError("[Generic UI Kit] UIKit_Sheet.png not found."); return; }
            // Installed as a UPM package the art is read-only: copy it into Assets/ and build there.
            if (sheetPath.StartsWith("Packages/")) sheetPath = CopyArtFromPackage(sheetPath);
            if (sheetPath == null) return;
            _root = Path.GetDirectoryName(Path.GetDirectoryName(sheetPath)).Replace('\\', '/'); // .../GenericUIKit

            if (!SliceSheet(sheetPath)) return;

            if (Resources.Load<TMP_Settings>("TMP Settings") == null)
            {
                Debug.Log("[Generic UI Kit] Importing TMP Essential Resources; setup continues when the import finishes.");
                AssetDatabase.importPackageCompleted += ContinueAfterTmpImport;
                TMP_PackageResourceImporter.ImportResources(true, false, false);
                return;
            }
            BuildFontsPrefabsScene();
        }

        static void ContinueAfterTmpImport(string packageName)
        {
            AssetDatabase.importPackageCompleted -= ContinueAfterTmpImport;
            EditorApplication.delayCall += RunSetup;
        }

        // Prefer the project copy (Assets/) over the package copy (Packages/).
        static string FindSheet()
        {
            var paths = AssetDatabase.FindAssets("UIKit_Sheet t:Texture2D").Select(AssetDatabase.GUIDToAssetPath)
                .Where(p => p.EndsWith("/Sprites/UIKit_Sheet.png")).ToList();
            return paths.FirstOrDefault(p => p.StartsWith("Assets/")) ?? paths.FirstOrDefault();
        }

        static string CopyArtFromPackage(string packageSheetPath)
        {
            const string target = "Assets/GenericUIKit";
            var pkgArt = Path.GetDirectoryName(Path.GetDirectoryName(packageSheetPath)).Replace('\\', '/'); // Packages/<name>/Art
            var info = UnityEditor.PackageManager.PackageInfo.FindForAssetPath(packageSheetPath);
            if (info == null) { Debug.LogError("[Generic UI Kit] Could not resolve the package folder."); return null; }
            var diskArt = Path.Combine(info.resolvedPath, pkgArt.Substring(info.assetPath.Length).TrimStart('/'));
            foreach (var sub in new[] { "Sprites", "Data", "Fonts" })
            {
                EnsureFolder($"{target}/{sub}");
                foreach (var file in Directory.GetFiles(Path.Combine(diskArt, sub)))
                {
                    if (file.EndsWith(".meta")) continue;
                    var name = Path.GetFileName(file);
                    var dst = $"{target}/{sub}/{name}";
                    if (AssetDatabase.LoadMainAssetAtPath(dst) == null) AssetDatabase.CopyAsset($"{pkgArt}/{sub}/{name}", dst);
                }
            }
            AssetDatabase.Refresh();
            Debug.Log("[Generic UI Kit] Copied kit art into " + target);
            return $"{target}/Sprites/UIKit_Sheet.png";
        }

        // The importer edit-capability API (ISpriteFrameEditCapability) only exists in newer Editors and its
        // types differ between versions, so it is looked up at run time: the kit compiles on every Editor.
        // Where the API exists, every capability slicing needs must be granted or setup aborts.
        // Where it does not exist, the TextureImporter always allows sprite slicing.
        static bool CheckSliceCapability(ISpriteEditorDataProvider dataProvider)
        {
            System.Type capType = null;
            foreach (var asm in System.AppDomain.CurrentDomain.GetAssemblies())
                if ((capType = asm.GetType("UnityEditor.U2D.Sprites.ISpriteFrameEditCapability")) != null) break;
            if (capType == null) return true;

            const string abort = "[Generic UI Kit] Importer does not allow slicing this texture. Aborted.";
            var getProvider = typeof(ISpriteEditorDataProvider).GetMethod("GetDataProvider");
            var provider = getProvider?.MakeGenericMethod(capType).Invoke(dataProvider, null);
            if (provider == null) { Debug.LogError("[Generic UI Kit] Edit capability not supported by importer. Aborted."); return false; }
            var capability = capType.GetMethod("GetEditCapability")?.Invoke(provider, null);
            var has = capability?.GetType().GetMethods().FirstOrDefault(m => m.Name == "HasCapability" && m.GetParameters().Length == 1);
            if (has == null) { Debug.LogError(abort); return false; }
            var flagType = has.GetParameters()[0].ParameterType;
            foreach (var flag in new[] { "CreateAndDeleteSprite", "EditSpriteName", "EditSpriteRect", "EditBorder", "EditPivot" })
            {
                if (!flagType.IsEnum || !System.Enum.IsDefined(flagType, flag) ||
                    !(bool)has.Invoke(capability, new[] { System.Enum.Parse(flagType, flag) }))
                {
                    Debug.LogError(abort + " Missing capability: " + flag);
                    return false;
                }
            }
            return true;
        }

        // ---------- 1. sprite sheet ----------
        static bool SliceSheet(string sheetPath)
        {
            var jsonPath = _root + "/Data/UIKit_Sheet.json";
            var json = AssetDatabase.LoadAssetAtPath<TextAsset>(jsonPath);
            if (json == null) { Debug.LogError("[Generic UI Kit] Missing " + jsonPath); return false; }
            var data = JsonUtility.FromJson<SheetData>(json.text);

            var ti = (TextureImporter)AssetImporter.GetAtPath(sheetPath);
            ti.textureType = TextureImporterType.Sprite;
            ti.textureShape = TextureImporterShape.Texture2D; // a bare .meta can import as a cubemap
            ti.spriteImportMode = SpriteImportMode.Multiple;
            ti.alphaIsTransparency = true;
            ti.mipmapEnabled = false;
            ti.filterMode = FilterMode.Bilinear;
            ti.wrapMode = TextureWrapMode.Clamp;
            ti.maxTextureSize = Mathf.Max(2048, Mathf.NextPowerOfTwo(Mathf.Max(data.width, data.height)));
            ti.textureCompression = TextureImporterCompression.CompressedHQ;
            ti.SaveAndReimport();

            // Sprite data is in source-image space: confirm the file matches the JSON.
            ti.GetSourceTextureWidthAndHeight(out var srcW, out var srcH);
            if (srcW != data.width || srcH != data.height)
            {
                Debug.LogError($"[Generic UI Kit] Sheet is {srcW}x{srcH} but slicing data expects {data.width}x{data.height}. Aborted.");
                return false;
            }

            var factory = new SpriteDataProviderFactories();
            factory.Init();
            var dataProvider = factory.GetSpriteEditorDataProviderFromObject(ti);
            if (dataProvider == null) { Debug.LogError("[Generic UI Kit] Importer does not support sprite editing. Aborted."); return false; }
            dataProvider.InitSpriteEditorDataProvider();

            if (!CheckSliceCapability(dataProvider)) return false;

            var existing = dataProvider.GetSpriteRects().ToDictionary(r => r.name, r => r.spriteID);
            var rects = new List<SpriteRect>();
            foreach (var d in data.sprites)
            {
                var b = d.border != null && d.border.Length == 4 ? d.border : new int[4];
                rects.Add(new SpriteRect
                {
                    name = d.name,
                    rect = new Rect(d.x, data.height - d.y - d.h, d.w, d.h), // JSON is top-left origin
                    border = new Vector4(b[0], b[1], b[2], b[3]),           // L, B, R, T
                    alignment = SpriteAlignment.Center,
                    pivot = new Vector2(0.5f, 0.5f),
                    spriteID = existing.TryGetValue(d.name, out var id) ? id : GUID.Generate()
                });
            }
            dataProvider.SetSpriteRects(rects.ToArray());

            var nameIds = dataProvider.GetDataProvider<ISpriteNameFileIdDataProvider>();
            if (nameIds != null)
                nameIds.SetNameFileIdPairs(rects.Select(r => new SpriteNameFileIdPair(r.name, r.spriteID)).ToList());

            dataProvider.Apply();
            ti.SaveAndReimport();

            _sprites = AssetDatabase.LoadAllAssetsAtPath(sheetPath).OfType<Sprite>().ToDictionary(s => s.name);
            Debug.Log($"[Generic UI Kit] Sliced {_sprites.Count} sprites.");
            return true;
        }

        // ---------- 2-3. fonts, prefabs, scene ----------
        static void BuildFontsPrefabsScene()
        {
            if (_sprites == null || _sprites.Count == 0)
            {
                var sheet = FindSheet();
                _sprites = AssetDatabase.LoadAllAssetsAtPath(sheet).OfType<Sprite>().ToDictionary(s => s.name);
            }
            _fontBody = MakeFontAsset("Fredoka-SemiBold");
            _fontTitle = MakeFontAsset("Fredoka-Bold");
            _titleOutline = MakeOutlinePreset(_fontTitle);

            var prefabDir = EnsureFolder(_root + "/Prefabs");
            EnsureFolder(prefabDir + "/Buttons"); EnsureFolder(prefabDir + "/Bars"); EnsureFolder(prefabDir + "/HUD"); EnsureFolder(prefabDir + "/Overlays");

            var buttons = new Dictionary<string, GameObject>();
            foreach (var c in new[] { "Green", "Blue", "Red", "Yellow", "Purple" })
                buttons[c] = Save(MakeButton(c, "Button"), prefabDir + $"/Buttons/Button_{c}.prefab");
            var iconButtons = new Dictionary<string, GameObject>();
            foreach (var c in new[] { "Green", "Blue", "Red", "Yellow", "Grey" })
                iconButtons[c] = Save(MakeIconButton(c, "Icon_Settings", 120), prefabDir + $"/Buttons/IconButton_{c}.prefab");

            var progress = Save(MakeBar("ProgressBar", "Bar_Fill_Blue", null, 0.65f, "65%"), prefabDir + "/Bars/ProgressBar.prefab");
            var health = Save(MakeBar("HealthBar", "Bar_Fill_Red", "Heart_Full", 0.8f, "80/100"), prefabDir + "/Bars/HealthBar.prefab");
            var energy = Save(MakeBar("EnergyBar", "Bar_Fill_Yellow", "Energy_Bolt", 0.45f, "45/100"), prefabDir + "/Bars/EnergyBar.prefab");
            var xp = Save(MakeBar("XPBar", "Bar_Fill_Purple", "Star_Full", 0.3f, "LV 7"), prefabDir + "/Bars/XPBar.prefab");

            var coins = Save(MakeCounter("CoinCounter", "Coin_Gold", "1,250", iconButtons["Green"]), prefabDir + "/HUD/CoinCounter.prefab");
            var gems = Save(MakeCounter("GemCounter", "Gem_Blue", "85", iconButtons["Green"]), prefabDir + "/HUD/GemCounter.prefab");
            var hud = Save(MakeHud(health, coins, gems, iconButtons["Yellow"]), prefabDir + "/HUD/HUD_TopBar.prefab");

            var dialog = Save(MakeDialog(buttons, iconButtons), prefabDir + "/Overlays/Overlay_Dialog.prefab");
            var pause = Save(MakePause(buttons), prefabDir + "/Overlays/Overlay_Pause.prefab");
            var victory = Save(MakeVictory(buttons, iconButtons, coins), prefabDir + "/Overlays/Overlay_Victory.prefab");
            var loading = Save(MakeLoading(progress), prefabDir + "/Overlays/Overlay_Loading.prefab");

            MakeDemoScene(hud, buttons, iconButtons, progress, energy, xp, new[] { dialog, pause, victory, loading });
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Generic UI Kit] Setup complete. Open Scenes/UIKit_Demo.");
        }

        static TMP_FontAsset MakeFontAsset(string fileName)
        {
            var fontPath = _root + $"/Fonts/{fileName}.ttf";
            var assetPath = _root + $"/Fonts/{fileName} SDF.asset";
            var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(assetPath);
            if (existing != null) return existing;
            var font = AssetDatabase.LoadAssetAtPath<Font>(fontPath);
            if (font == null) { Debug.LogWarning("[Generic UI Kit] Missing font " + fontPath + "; using TMP default."); return TMP_Settings.defaultFontAsset; }

            var fa = TMP_FontAsset.CreateFontAsset(font, 90, 9, GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic, true);
            fa.name = fileName + " SDF";
            AssetDatabase.CreateAsset(fa, assetPath);
            fa.material.name = fa.name + " Material";
            AssetDatabase.AddObjectToAsset(fa.material, fa);
            fa.atlasTextures[0].name = fa.name + " Atlas";
            AssetDatabase.AddObjectToAsset(fa.atlasTextures[0], fa);
            fa.TryAddCharacters(" !\"#$%&'()*+,-./0123456789:;<=>?@ABCDEFGHIJKLMNOPQRSTUVWXYZ[\\]^_`abcdefghijklmnopqrstuvwxyz{|}~");
            EditorUtility.SetDirty(fa);
            AssetDatabase.SaveAssets();
            return fa;
        }

        static Material MakeOutlinePreset(TMP_FontAsset fa)
        {
            var path = _root + $"/Fonts/{fa.name} - Outline.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null) return mat;
            mat = new Material(fa.material) { name = fa.name + " - Outline" };
            mat.EnableKeyword(ShaderUtilities.Keyword_Outline);
            mat.SetFloat(ShaderUtilities.ID_OutlineWidth, 0.22f);
            mat.SetColor(ShaderUtilities.ID_OutlineColor, Ink);
            mat.EnableKeyword(ShaderUtilities.Keyword_Underlay);
            mat.SetColor(ShaderUtilities.ID_UnderlayColor, new Color(0.12f, 0.14f, 0.19f, 0.9f));
            mat.SetFloat(ShaderUtilities.ID_UnderlayOffsetY, -0.6f);
            mat.SetFloat(ShaderUtilities.ID_UnderlayDilate, 0.22f);
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        // ---------- builders ----------
        static GameObject MakeButton(string color, string label)
        {
            var go = Node($"Button_{color}", null, 320, 104);
            var img = Img(go, "Button_" + color, true, true);
            var btn = go.AddComponent<UnityEngine.UI.Button>();
            btn.targetGraphic = img;
            btn.transition = UnityEngine.UI.Selectable.Transition.SpriteSwap;
            btn.spriteState = new UnityEngine.UI.SpriteState
            {
                highlightedSprite = S("Button_" + color),
                selectedSprite = S("Button_" + color),
                pressedSprite = S($"Button_{color}_Pressed"),
                disabledSprite = S("Button_Grey")
            };
            var t = Text("Label", go.transform, label, 40, color == "Yellow" ? Ink : Color.white, _fontTitle);
            Stretch(t.rectTransform, 16, 18, 16, 8); // leave room for the bottom lip
            if (color != "Yellow") t.fontSharedMaterial = _titleOutline;
            return go;
        }

        static GameObject MakeIconButton(string color, string icon, float size)
        {
            var go = Node($"IconButton_{color}", null, size, size);
            var img = Img(go, "RoundButton_" + color, false, true);
            var btn = go.AddComponent<UnityEngine.UI.Button>();
            btn.targetGraphic = img;
            var colors = btn.colors; colors.pressedColor = new Color(0.82f, 0.82f, 0.82f); colors.disabledColor = new Color(0.6f, 0.6f, 0.6f, 0.7f); btn.colors = colors;
            var ic = Node("Icon", go.transform, size * 0.5f, size * 0.5f);
            ((RectTransform)ic.transform).anchoredPosition = new Vector2(0, size * 0.035f);
            Img(ic, icon, false, false);
            return go;
        }

        // Bars use a non-interactable Slider so the 9-slice fill keeps round ends: set slider.value (0..1) from code.
        static GameObject MakeBar(string name, string fillSprite, string iconSprite, float value, string label)
        {
            float w = 480, h = 52;
            var go = Node(name, null, iconSprite != null ? w + 40 : w, iconSprite != null ? 84 : h);
            var barRoot = Node("Bar", go.transform, w, h);
            var brt = (RectTransform)barRoot.transform;
            brt.anchorMin = brt.anchorMax = new Vector2(1, 0.5f); brt.pivot = new Vector2(1, 0.5f); brt.anchoredPosition = Vector2.zero;

            var bg = Node("Background", barRoot.transform, 0, 0); Stretch((RectTransform)bg.transform, 0, 0, 0, 0); Img(bg, "Bar_Track", true, false);
            var area = Node("Fill Area", barRoot.transform, 0, 0); Stretch((RectTransform)area.transform, iconSprite != null ? 34 : 6, 6, 6, 6);
            var fillGo = Node("Fill", area.transform, 0, 0); Stretch((RectTransform)fillGo.transform, 0, 0, 0, 0); Img(fillGo, fillSprite, true, false);

            var slider = barRoot.AddComponent<UnityEngine.UI.Slider>();
            slider.interactable = false;
            slider.transition = UnityEngine.UI.Selectable.Transition.None;
            slider.navigation = new UnityEngine.UI.Navigation { mode = UnityEngine.UI.Navigation.Mode.None };
            slider.fillRect = (RectTransform)fillGo.transform;
            slider.direction = UnityEngine.UI.Slider.Direction.LeftToRight;
            slider.minValue = 0; slider.maxValue = 1; slider.value = value;

            var t = Text("Label", barRoot.transform, label, 30, Color.white, _fontTitle);
            Stretch(t.rectTransform, iconSprite != null ? 34 : 0, 2, 0, 0);
            t.fontSharedMaterial = _titleOutline;

            if (iconSprite != null)
            {
                var icon = Node("Icon", go.transform, 84, 84);
                var irt = (RectTransform)icon.transform;
                irt.anchorMin = irt.anchorMax = irt.pivot = new Vector2(0, 0.5f); irt.anchoredPosition = Vector2.zero;
                Img(icon, iconSprite, false, false);
            }
            return go;
        }

        static GameObject MakeCounter(string name, string icon, string amount, GameObject plusPrefab)
        {
            var go = Node(name, null, 280, 84);
            var pill = Node("Background", go.transform, 236, 68);
            var prt = (RectTransform)pill.transform; prt.anchorMin = prt.anchorMax = prt.pivot = new Vector2(1, 0.5f); prt.anchoredPosition = Vector2.zero;
            Img(pill, "Pill_Counter", true, false);
            var ic = Node("Icon", go.transform, 84, 84);
            var irt = (RectTransform)ic.transform; irt.anchorMin = irt.anchorMax = irt.pivot = new Vector2(0, 0.5f); irt.anchoredPosition = Vector2.zero;
            Img(ic, icon, false, false);
            var t = Text("Amount", pill.transform, amount, 34, Color.white, _fontTitle);
            Stretch(t.rectTransform, 44, 0, 62, 0); t.alignment = TextAlignmentOptions.Center;
            var plus = Instance(plusPrefab, pill.transform, "PlusButton");
            var pl = (RectTransform)plus.transform; pl.sizeDelta = new Vector2(52, 52);
            pl.anchorMin = pl.anchorMax = new Vector2(1, 0.5f); pl.pivot = new Vector2(1, 0.5f); pl.anchoredPosition = new Vector2(-6, 0);
            var plIcon = plus.transform.Find("Icon").GetComponent<UnityEngine.UI.Image>(); plIcon.sprite = S("Icon_Plus");
            ((RectTransform)plIcon.transform).sizeDelta = new Vector2(28, 28);
            return go;
        }

        static GameObject MakeHud(GameObject health, GameObject coins, GameObject gems, GameObject iconBtn)
        {
            var go = Node("HUD_TopBar", null, 0, 120);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = new Vector2(0, 1); rt.anchorMax = new Vector2(1, 1); rt.pivot = new Vector2(0.5f, 1); rt.sizeDelta = new Vector2(0, 120); rt.anchoredPosition = Vector2.zero;
            var hl = go.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            hl.padding = new RectOffset(32, 32, 18, 18); hl.spacing = 28; hl.childAlignment = TextAnchor.MiddleLeft;
            // Width is controlled so the spacer can flex; every other child gets a fixed preferred width.
            hl.childControlWidth = true; hl.childControlHeight = false; hl.childForceExpandWidth = hl.childForceExpandHeight = false;
            AddFixed(Instance(health, go.transform, "HealthBar"));
            var spacer = Node("Spacer", go.transform, 10, 10); spacer.AddComponent<UnityEngine.UI.LayoutElement>().flexibleWidth = 1;
            AddFixed(Instance(coins, go.transform, "CoinCounter"));
            AddFixed(Instance(gems, go.transform, "GemCounter"));
            var pause = Instance(iconBtn, go.transform, "PauseButton");
            pause.transform.Find("Icon").GetComponent<UnityEngine.UI.Image>().sprite = S("Icon_Pause");
            ((RectTransform)pause.transform).sizeDelta = new Vector2(96, 96);
            AddFixed(pause);
            return go;
        }

        static void AddFixed(GameObject go) { go.AddComponent<UnityEngine.UI.LayoutElement>().preferredWidth = ((RectTransform)go.transform).sizeDelta.x; }

        static GameObject OverlayRoot(string name, out GameObject panel, string panelSprite, Vector2 panelSize)
        {
            var go = Node(name, null, 0, 0);
            Stretch((RectTransform)go.transform, 0, 0, 0, 0);
            var dim = Node("Dim", go.transform, 0, 0); Stretch((RectTransform)dim.transform, 0, 0, 0, 0);
            var di = Img(dim, "White_Square", true, true); di.color = new Color(0.05f, 0.06f, 0.09f, 0.68f); // raycast on: blocks clicks behind
            var vig = Node("Vignette", go.transform, 0, 0); Stretch((RectTransform)vig.transform, 0, 0, 0, 0); Img(vig, "Vignette", false, false).color = new Color(1, 1, 1, 0.6f);
            panel = Node("Panel", go.transform, panelSize.x, panelSize.y);
            Img(panel, panelSprite, true, true);
            return go;
        }

        static void Ribbon(GameObject panel, string sprite, string title, float width)
        {
            var r = Node("Header", panel.transform, width, 110);
            var rt = (RectTransform)r.transform; rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1); rt.pivot = new Vector2(0.5f, 0.5f); rt.anchoredPosition = new Vector2(0, 0);
            Img(r, sprite, true, false);
            var t = Text("Title", r.transform, title, 48, Color.white, _fontTitle);
            Stretch(t.rectTransform, 70, 26, 70, 4); t.fontSharedMaterial = _titleOutline;
        }

        static GameObject Row(Transform parent, string name, float w, float h, float y, float spacing)
        {
            var row = Node(name, parent, w, h);
            var rt = (RectTransform)row.transform; rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0); rt.pivot = new Vector2(0.5f, 0); rt.anchoredPosition = new Vector2(0, y);
            var hl = row.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            hl.spacing = spacing; hl.childAlignment = TextAnchor.MiddleCenter;
            hl.childControlWidth = hl.childControlHeight = false; hl.childForceExpandWidth = hl.childForceExpandHeight = false;
            return row;
        }

        static GameObject LabeledButton(GameObject prefab, Transform parent, string name, string label, float w)
        {
            var b = Instance(prefab, parent, name);
            ((RectTransform)b.transform).sizeDelta = new Vector2(w, 104);
            b.GetComponentInChildren<TextMeshProUGUI>().text = label;
            return b;
        }

        static GameObject MakeDialog(Dictionary<string, GameObject> buttons, Dictionary<string, GameObject> icons)
        {
            var go = OverlayRoot("Overlay_Dialog", out var panel, "Panel_Light", new Vector2(760, 520));
            Ribbon(panel, "Ribbon_Red", "Title", 560);
            var body = Text("Message", panel.transform, "Are you sure you want to continue? Unsaved progress will be lost.", 34, BodyText, _fontBody);
            Stretch(body.rectTransform, 70, 170, 70, 90);
            var row = Row(panel.transform, "Buttons", 640, 104, 44, 32);
            LabeledButton(buttons["Red"], row.transform, "NoButton", "No", 280);
            LabeledButton(buttons["Green"], row.transform, "YesButton", "Yes", 280);
            var close = Instance(icons["Red"], panel.transform, "CloseButton");
            var crt = (RectTransform)close.transform; crt.sizeDelta = new Vector2(88, 88);
            crt.anchorMin = crt.anchorMax = new Vector2(1, 1); crt.pivot = new Vector2(0.5f, 0.5f); crt.anchoredPosition = new Vector2(-14, -14);
            close.transform.Find("Icon").GetComponent<UnityEngine.UI.Image>().sprite = S("Icon_Close");
            return go;
        }

        static GameObject MakePause(Dictionary<string, GameObject> buttons)
        {
            var go = OverlayRoot("Overlay_Pause", out var panel, "Panel_Dark", new Vector2(560, 600));
            Ribbon(panel, "Ribbon_Blue", "Paused", 440);
            var col = Node("Buttons", panel.transform, 400, 420);
            ((RectTransform)col.transform).anchoredPosition = new Vector2(0, -30);
            var vl = col.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
            vl.spacing = 24; vl.childAlignment = TextAnchor.MiddleCenter;
            vl.childControlWidth = vl.childControlHeight = false; vl.childForceExpandWidth = vl.childForceExpandHeight = false;
            LabeledButton(buttons["Green"], col.transform, "ResumeButton", "Resume", 380);
            LabeledButton(buttons["Blue"], col.transform, "SettingsButton", "Settings", 380);
            LabeledButton(buttons["Red"], col.transform, "QuitButton", "Quit", 380);
            return go;
        }

        static GameObject MakeVictory(Dictionary<string, GameObject> buttons, Dictionary<string, GameObject> icons, GameObject coins)
        {
            var go = OverlayRoot("Overlay_Victory", out var panel, "Panel_Light", new Vector2(720, 640));
            Ribbon(panel, "Ribbon_Green", "Level Complete", 600);
            var stars = Node("Stars", panel.transform, 460, 160);
            ((RectTransform)stars.transform).anchoredPosition = new Vector2(0, 140);
            string[] starSprites = { "Star_Full", "Star_Full", "Star_Empty" };
            float[] xs = { -150, 0, 150 }, ys = { -14, 14, -14 }, sizes = { 130, 160, 130 };
            for (int i = 0; i < 3; i++)
            {
                var s = Node("Star" + (i + 1), stars.transform, sizes[i], sizes[i]);
                ((RectTransform)s.transform).anchoredPosition = new Vector2(xs[i], ys[i]);
                Img(s, starSprites[i], false, false);
            }
            var reward = Instance(coins, panel.transform, "Reward");
            ((RectTransform)reward.transform).anchoredPosition = new Vector2(0, -20);
            reward.transform.Find("Background/PlusButton").gameObject.SetActive(false);
            reward.GetComponentInChildren<TextMeshProUGUI>().text = "+250";
            var row = Row(panel.transform, "Buttons", 600, 120, 44, 28);
            var home = Instance(icons["Blue"], row.transform, "HomeButton");
            home.transform.Find("Icon").GetComponent<UnityEngine.UI.Image>().sprite = S("Icon_Home");
            var retry = Instance(icons["Yellow"], row.transform, "RetryButton");
            retry.transform.Find("Icon").GetComponent<UnityEngine.UI.Image>().sprite = S("Icon_Refresh");
            LabeledButton(buttons["Green"], row.transform, "NextButton", "Next", 300);
            return go;
        }

        static GameObject MakeLoading(GameObject progress)
        {
            var go = OverlayRoot("Overlay_Loading", out var panel, "Panel_Dark", new Vector2(640, 260));
            var t = Text("Title", panel.transform, "Loading...", 46, Color.white, _fontTitle);
            Stretch(t.rectTransform, 40, 140, 40, 40);
            var bar = Instance(progress, panel.transform, "ProgressBar");
            ((RectTransform)bar.transform).anchoredPosition = new Vector2(0, -50);
            return go;
        }

        static void MakeDemoScene(GameObject hud, Dictionary<string, GameObject> buttons, Dictionary<string, GameObject> icons,
                                  GameObject progress, GameObject energy, GameObject xp, GameObject[] overlays)
        {
            var scenePath = EnsureFolder(_root + "/Scenes") + "/UIKit_Demo.unity";
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var cam = new GameObject("Main Camera", typeof(Camera)).GetComponent<Camera>();
            cam.tag = "MainCamera"; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color32(0x4b, 0x6c, 0xa8, 0xff); cam.orthographic = true;

            var canvasGo = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(UnityEngine.UI.CanvasScaler), typeof(UnityEngine.UI.GraphicRaycaster));
            canvasGo.layer = 5;
            canvasGo.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.GetComponent<UnityEngine.UI.CanvasScaler>();
            scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080); scaler.matchWidthOrHeight = 0.5f;

            var es = new GameObject("EventSystem", typeof(EventSystem));
#if ENABLE_INPUT_SYSTEM && UIKIT_INPUT_SYSTEM
            es.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
#else
            es.AddComponent<StandaloneInputModule>();
#endif
            Instance(hud, canvasGo.transform, "HUD_TopBar");

            var grid = Node("Showcase", canvasGo.transform, 1400, 640);
            ((RectTransform)grid.transform).anchoredPosition = new Vector2(0, -60);
            var gl = grid.AddComponent<UnityEngine.UI.GridLayoutGroup>();
            gl.cellSize = new Vector2(320, 104); gl.spacing = new Vector2(30, 30);
            gl.childAlignment = TextAnchor.UpperCenter; gl.constraint = UnityEngine.UI.GridLayoutGroup.Constraint.FixedColumnCount; gl.constraintCount = 4;
            foreach (var kv in buttons) LabeledButton(kv.Value, grid.transform, kv.Key + "Button", kv.Key, 320);
            var disabled = LabeledButton(buttons["Blue"], grid.transform, "DisabledButton", "Disabled", 320);
            disabled.GetComponent<UnityEngine.UI.Button>().interactable = false;

            var bars = Node("Bars", canvasGo.transform, 560, 300);
            var brt = (RectTransform)bars.transform; brt.anchorMin = brt.anchorMax = brt.pivot = new Vector2(0.5f, 0); brt.anchoredPosition = new Vector2(-380, 60);
            var vl = bars.AddComponent<UnityEngine.UI.VerticalLayoutGroup>(); vl.spacing = 16; vl.childAlignment = TextAnchor.LowerLeft;
            vl.childControlWidth = vl.childControlHeight = false; vl.childForceExpandWidth = vl.childForceExpandHeight = false;
            Instance(energy, bars.transform, "EnergyBar"); Instance(xp, bars.transform, "XPBar"); Instance(progress, bars.transform, "ProgressBar");

            var iconRow = Node("IconButtons", canvasGo.transform, 700, 130);
            var irt = (RectTransform)iconRow.transform; irt.anchorMin = irt.anchorMax = irt.pivot = new Vector2(0.5f, 0); irt.anchoredPosition = new Vector2(420, 80);
            var hl = iconRow.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>(); hl.spacing = 20; hl.childAlignment = TextAnchor.MiddleCenter;
            hl.childControlWidth = hl.childControlHeight = false; hl.childForceExpandWidth = hl.childForceExpandHeight = false;
            string[] glyphs = { "Icon_Play", "Icon_Home", "Icon_Cart", "Icon_Trophy", "Icon_SoundOn" };
            int g = 0;
            foreach (var kv in icons)
            {
                var b = Instance(kv.Value, iconRow.transform, "IconButton_" + kv.Key);
                b.transform.Find("Icon").GetComponent<UnityEngine.UI.Image>().sprite = S(glyphs[g++ % glyphs.Length]);
            }

            foreach (var o in overlays) Instance(o, canvasGo.transform, o.name).SetActive(false); // toggle on in the Hierarchy to preview

            EditorSceneManager.SaveScene(scene, scenePath);
        }

        // ---------- helpers ----------
        static Sprite S(string name)
        {
            if (_sprites.TryGetValue(name, out var s)) return s;
            Debug.LogWarning("[Generic UI Kit] Missing sprite " + name);
            return null;
        }

        static GameObject Node(string name, Transform parent, float w, float h)
        {
            var go = new GameObject(name, typeof(RectTransform)) { layer = 5 };
            if (parent != null) go.transform.SetParent(parent, false);
            ((RectTransform)go.transform).sizeDelta = new Vector2(w, h);
            return go;
        }

        static UnityEngine.UI.Image Img(GameObject go, string sprite, bool sliced, bool raycast)
        {
            var img = go.AddComponent<UnityEngine.UI.Image>();
            img.sprite = S(sprite);
            img.type = sliced ? UnityEngine.UI.Image.Type.Sliced : UnityEngine.UI.Image.Type.Simple;
            img.preserveAspect = !sliced;
            img.raycastTarget = raycast;
            return img;
        }

        static TextMeshProUGUI Text(string name, Transform parent, string text, float size, Color color, TMP_FontAsset font)
        {
            var go = Node(name, parent, 200, 60);
            var t = go.AddComponent<TextMeshProUGUI>();
            if (font != null) t.font = font;
            t.text = text; t.fontSize = size; t.color = color;
            t.alignment = TextAlignmentOptions.Center;
            t.raycastTarget = false;
            return t;
        }

        static void Stretch(RectTransform rt, float left, float bottom, float right, float top)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(left, bottom); rt.offsetMax = new Vector2(-right, -top);
        }

        static GameObject Instance(GameObject prefab, Transform parent, string name)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            go.name = name;
            return go;
        }

        static GameObject Save(GameObject go, string path)
        {
            var prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
            return prefab;
        }

        static string EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return path;
            var parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
            return path;
        }
    }
}
