# Generic UI Kit

A casual-game UI kit for Unity uGUI: one sprite sheet with 128 sprites (icons, coins, gems, items, buttons, controls, bars, panels and overlay pieces), TextMeshPro fonts, ready-made prefabs and a demo scene.

## Requirements

- Unity 2022.3 LTS or Unity 6 (6000.0) and newer
- **2D Sprite** package (`com.unity.2d.sprite`). The UPM package installs it for you; with the `.unitypackage`, install it from Window > Package Manager > Unity Registry first.
- uGUI and TextMeshPro. They're built into Unity 6; on 2022.3 TextMeshPro is the `com.unity.textmeshpro` package, which the default templates already include.

## Render pipelines

Works the same in the **Built-in Render Pipeline, URP and HDRP**. The kit is uGUI only: sprites use Unity's default UI material, the package ships no Material assets of its own (label outlines come from the small `UiTextOutline` component, applied to TextMeshPro's own material instance), and there are no custom shaders or pipeline-specific scripts. The demo canvas is Screen Space - Overlay, so no camera or lighting setup is needed.

## Install

- **Unity Asset Store:** add it to My Assets, then import it from Window > Package Manager > My Assets.
- **Git (UPM):** Window > Package Manager > **+** > *Add package from git URL…* and enter `https://github.com/mishrazb/GenericUIKit.git?path=/Assets/Mishraz/GenericUIKit`. Setup copies the art into `Assets/GenericUIKit` and builds there, because installed packages are read-only.

## Setup (one click)

1. Install the kit (above).
2. Run **Tools > Generic UI Kit > Run Setup**. Unity asks you to save your open scene first.
3. Open `Scenes/UIKit_Demo`.

The setup does four things:

- Slices `Sprites/UIKit_Sheet.png` into named sprites, with 9-slice borders on buttons, panels, ribbons and bars. It uses the rects in `Data/UIKit_Sheet.json`.
- Imports TMP Essential Resources if your project doesn't have them yet, then carries on automatically.
- Creates the TextMeshPro SDF font assets `Fredoka-SemiBold SDF` and `Fredoka-Bold SDF`, plus a title material preset, `Fredoka-Bold SDF - Outline`, with an outline and drop shadow.
- Builds every prefab under `Prefabs/` and creates the demo scene.

Running it again is safe. Sprites keep their IDs, so existing references survive.

## What's in the sheet

| Group | Sprites |
|---|---|
| Buttons (9-slice) | `Button_{Green, Blue, Red, Yellow, Purple, Grey}` + `_Pressed` |
| Round buttons | `RoundButton_{Green, Blue, Red, Yellow, Grey}` |
| Controls | `Toggle_Track_{On, Off}` (9-slice), `Toggle_Knob`, `Checkbox_Box`, `Checkbox_Check`, `Radio_{On, Off}`, `Slider_Handle`, `Badge_Dot`, `Badge_Count` (9-slice), `Tab_{Active, Inactive}` (9-slice), `Input_Field` (9-slice), `Level_Node`, `Level_Node_Done`, `Level_Node_Locked`, `Spinner` |
| Panels & overlays | `Panel_Light`, `Panel_Dark`, `Panel_Inset`, `Ribbon_{Red, Blue, Green}`, `Vignette`, `White_Square`, `White_Rounded`, `Speech_Bubble`, `Divider` |
| Bars | `Bar_Track`, `Bar_Fill_{Green, Red, Blue, Yellow, Purple}`, `Pill_Counter` |
| Currency & items | `Coin_{Gold, Silver, Bronze}`, `Coin_Stack`, `Gem_{Blue, Green, Red, Purple}`, `Medal_{Gold, Silver, Bronze}`, `Key_{Gold, Silver}`, `Potion_{Red, Blue, Green}`, `Chest`, `Crown`, `Bomb`, `Timer`, `Ticket`, `Padlock_Gold`, `Lightbulb`, `Shield_Item`, `Energy_Bolt` |
| Status | `Heart_{Full, Half, Empty}`, `Star_{Full, Empty}` |
| Icons (white, tint with Image.color) | Play, Pause, Close, Check, Plus, Minus, ArrowLeft, ArrowRight, ArrowUp, ArrowDown, Home, Settings, Lock, Unlock, SoundOn, SoundOff, Music, Info, Question, Refresh, Trophy, Leaderboard, Cart, User, Share, Star, Heart, Menu, Gift, Mail, Bell, Calendar, Clock, Shield, Hint, Search, Edit, Trash, Exit, Video, Globe, Download, Camera, Chat, Flag, Coin |

The sheet is 2048×1024. For best batching, add it to a Sprite Atlas.

## Prefabs

| Prefab | Notes |
|---|---|
| `Buttons/Button_{Color}` | Sprite-swap button: normal, pressed and disabled (grey). Label is TMP. |
| `Buttons/IconButton_{Color}` | Round button with a child `Icon` image. Swap the icon sprite. |
| `Bars/ProgressBar`, `HealthBar`, `EnergyBar`, `XPBar` | A non-interactable **Slider** on the child `Bar`, so the 9-slice fill keeps its round ends. Set `slider.value` (0–1) from code and write the `Label` text yourself. |
| `HUD/CoinCounter`, `GemCounter` | Icon, amount and a plus button. |
| `HUD/HUD_TopBar` | Health bar, coins, gems and pause, anchored to the top and stretched across the screen. |
| `Overlays/Overlay_Dialog` | Yes/no modal with a close button |
| `Overlays/Overlay_Pause` | Resume / Settings / Quit |
| `Overlays/Overlay_Victory` | Stars, reward, Home / Retry / Next |
| `Overlays/Overlay_Loading` | Title and progress bar |

Each overlay stretches to fill its parent canvas, and its `Dim` layer blocks clicks to the UI behind it. The prefabs have no scripts, so you wire `Button.onClick` and set texts and values from your own code.

## Scripts

| Script | Use |
|---|---|
| `PointsHandler` | Add to a bar (or any text). Lerps a Slider, a width and/or a number label. Untick **Has Max** for plain counters (coins, score). Tick **Play On Enable** for loading bars: the bar restarts at 0 and fills to Max by itself each time its object becomes active (e.g. when `Overlay_Loading` opens). |
| `UiSliderLabel` | Add to any Slider (legacy Text or TextMeshPro label as a child). Shows the value as text such as `65%`; change the **Format** to `HP {0}` for a plain number. |
| `UiSafeArea` | Put on a full-screen container under the Canvas and place your screen inside it. It follows the device's safe area (notches, rounded corners, home bar). |
| `UiResponsiveCanvas` | Add next to the Canvas Scaler. Switches the reference resolution between landscape (1920x1080) and portrait (1080x1920) so the UI keeps a sensible size on phones and tablets. |
| `UiAdaptiveLayout` | Add to a Grid Layout Group. Picks the number of columns from the available width (**Min Cell Width**, **Max Columns**) and sizes the cells to fill the row. |
| `UiScaleToFit` | Add to a top bar laid out by a Layout Group (the HUD). It stretches on wide screens and scales the whole bar down on narrow ones, instead of squeezing its children. |
| `UiClickHanlder` | One object that wires buttons without Inspector `OnClick`: **Points Handler** entries (button, handler, amount) and **Overlays** (open button, overlay, close button, open/close animation, duration and ease). |

Calling it from your own game code, with an optional callback when the animation ends:

```csharp
[SerializeField] PointsHandler health;   // e.g. the HealthBar
[SerializeField] PointsHandler coins;    // a text-only counter

void OnEnemyHit()  => health.RemovePoints(15f, () => Debug.Log("Health animation done"));
void OnPickup()    => coins.AddPoints(50f);
void OnRespawn()   => health.SetPoints(100f, instant: true);

// or through the click handler's static helper
UiClickHanlder.ChangePoints(health, +10f, onComplete: () => Debug.Log("done"));
```

### Changing the colour theme (PSD)

`Source/GenericUIKit_Sprites.psd` is built for re-theming. Each coloured family (Buttons, Round Buttons, Ribbons, Bar fills, Gems, Potions, Coins, Medals) has one sub-group per colour with two layers: a greyscale *shape and shading* layer and a **TINT ... (change me)** layer (Color blend mode, clipped to the shape).

1. Double-click the thumbnail of a TINT layer and pick a new colour (or select the sub-group and press Ctrl+U for a hue shift).
2. Export the whole 2048x1024 canvas as `UIKit_Sheet.png`.
3. Overwrite `Sprites/UIKit_Sheet.png` in Unity. Sprite names and slicing stay the same, so every prefab keeps working (run **Tools > Generic UI Kit > Run Setup** if you also changed sprite sizes).

Icons and other single-colour art stay as normal named layers.

### Showing and closing overlays

Add each overlay to the **Overlays** list on `UiClickHanlder`. An entry has an **Open Button**, the **Overlay** root, a **Close Button** inside it, and separate open and close settings:

| Setting | Options |
|---|---|
| Open Animation | `Fade`, `FadeScale`, `SlideInFromLeft`, `SlideInFromRight`, `SlideInFromTop`, `SlideInFromBottom` |
| Close Animation | `Fade`, `FadeScale`, `SlideOutToLeft`, `SlideOutToRight`, `SlideOutToTop`, `SlideOutToBottom` |
| Duration / Ease | Per direction. Ease is an `AnimationCurve` (defaults: out-back to open, in-cubic to close). |

The buttons are wired for you. To drive overlays from your own code, call the helper functions on the `UiClickHanlder` (all accept an optional callback that runs when the animation has finished, and the overlay must be in the Overlays list):

```csharp
[SerializeField] UiClickHanlder ui;
[SerializeField] GameObject pauseOverlay, victoryOverlay;

void OnPausePressed() => ui.OpenOverlay(pauseOverlay);
void OnResume()       => ui.CloseOverlay(pauseOverlay);
void OnTogglePause()  => ui.ToggleOverlay(pauseOverlay);

void OnLevelComplete()
{
    // show the victory screen, then load the next level once it has finished closing
    ui.OpenOverlay(victoryOverlay);
    nextButton.onClick.AddListener(() => ui.CloseOverlay(victoryOverlay, LoadNextLevel));
}

void OnSceneChange() => ui.CloseAllOverlays();
```

The same methods can be used from a normal Button `OnClick()` in the Inspector (pick the `UiClickHanlder` object, then `OpenOverlay` / `CloseOverlay` / `ToggleOverlay` and drag the overlay into the argument).
Custom curves: `ui` entries accept any curve, or build one in code from `UiClickHanlder.UiEase` (`OutBack`, `InBack`, `OutCubic`, `InCubic`, `InOut`).

### Result screen intro (stars, score, buttons)

Add the victory overlay to **Result Sequences** on `UiClickHanlder` (it must also be in Overlays). When the overlay is opened through the handler it plays: **1.** the stars pop in one by one, **2.** the score counts up, **3.** the buttons panel fades in from the bottom.

| Field | Set to |
|---|---|
| Stars | `Star1`, `Star2`, `Star3` in pop-in order |
| Score | a `PointsHandler` on the reward `Amount` text: *Has Max* off, *Start Value* 0, *Label Format* `+{0}` |
| Score Value | the final score, e.g. 250 |
| Buttons | the `Buttons` row |

The pieces are public helpers you can call yourself:

```csharp
ui.ScaleIn(starRect, duration: 0.45f, fromScale: 0f, delay: 0.3f);            // pop-in with overshoot
ui.FadeInFromBottom(buttonsRect, duration: 0.4f, slideUp: 160f);              // fade + rise
ui.PlayResultSequence(victoryOverlay);                                         // the whole intro
ui.ReplayResultSequence();                                                    // replay element 0 (or ReplayResultSequence(index))
```

### Scroll view overlay

`Overlay_ScrollView` is a vertical scroll view with a title, a close button and a scroll bar. Put your items under **Scroll Pane > Viewport > Content**; Content has a Vertical Layout Group and a Content Size Fitter, so it grows with its children and the scroll bar resizes itself.

The Layout Group's **Padding > Bottom** (300) leaves blank space under the last item, so the end of the list can be scrolled clear of the pane edge and the Dismiss button. Change that value to make the space smaller or larger. The **Ui Scroll Fit** component on Scroll Pane re-measures Content every time the overlay is shown (so a hidden or scaled-down overlay never keeps a stale height), keeps at least its **Bottom Space** under the last item, and scrolls back to the top. Call `GetComponent<UiScrollFit>().Refresh()` after adding items from code. Open it with an Overlays entry like any other overlay.

### Styling standard Unity controls (Ui Theme)

Standard Unity controls (Button, Slider, Toggle, Dropdown, Scrollbar, Input Field, Scroll View, Text) are skinned **automatically** with the kit sprites, the Fredoka font and the dark outline. There is nothing to set up: it runs on every Canvas, in the Editor and at runtime, and covers controls you add later. Sizes and positions are never changed, and kit prefabs are left alone.

The style sheet is `Themes/Resources/UIKit_DefaultTheme`. Edit it to change any sprite, colour or font.

- Turn the automatic styling off: untick **Auto Style Canvases** on the theme.
- Use a different theme for one part of the UI: Create > Mishraz > Generic UI Kit > UI Theme, then add **Ui Theme Styler** to a container and assign it.
- Leave something out: add **Ui Theme Ignore** to it.
- Style from code: `UiThemeStyler.ApplyTo(transform)`.

Styling runs once per element, so colours you change afterwards are kept.

### Button variants

A standard Button is **Primary** (blue). Add the **Ui Button Variant** component and pick a **Style** to change its look:

| Style | Look | Sprites |
|---|---|---|
| Primary | blue (default, no component needed) | `Button_Blue`, `_Pressed` |
| Success | green | `Button_Green`, `_Pressed` |
| Danger | red | `Button_Red`, `_Pressed` |
| Warning | yellow | `Button_Yellow`, `_Pressed` |
| Special | purple | `Button_Purple`, `_Pressed` |
| Neutral | grey | `Button_Grey`, `_Pressed` |

The sprites for each style live in the theme (`Themes/Resources/UIKit_DefaultTheme`): Primary uses the theme's **Button** fields, every other style is an entry in its **Button Variants** list (Style, Normal, Pressed, Disabled). Changing an entry restyles every button of that style. The Style dropdown in the Inspector restyles the button right away.

**Switch a style from code**

```csharp
var v = button.GetComponent<UiButtonVariant>() ?? button.gameObject.AddComponent<UiButtonVariant>();
v.style = UiButtonStyle.Danger;
UiThemeStyler.ApplyTo(button.transform);      // re-skin this button now
```

**Change what a style looks like.** Select the theme, open **Button Variants**, and drag different sprites into an entry. For example, point *Warning* at `Button_Purple` to make every Warning button purple. Sprites should be 9-sliced (set a Border in the Sprite Editor) so they stretch cleanly; the kit's `Button_*` sprites already are.

**Add your own style** (for example *Gold*)

1. Make the artwork: recolour the tint layer in `Source/GenericUIKit_Sprites.psd`, or draw your own normal, pressed and (optionally) disabled sprites, and slice them with a Border.
2. Open `Scripts/UiButtonVariant.cs` and add the name **at the end** of the enum. Do not reorder the existing entries; the numbers are saved in your scenes.

   ```csharp
   public enum UiButtonStyle { Primary = 0, Success = 1, Danger = 2, Warning = 3, Special = 4, Neutral = 5, Gold = 6 }
   ```
3. Select the theme, click **+** under **Button Variants**, set **Style** to `Gold` and assign the sprites.
4. Add **Ui Button Variant** to a button and choose `Gold`.

If a style has no entry in the theme, those buttons fall back to Primary, so a missing entry never leaves a button blank. Adding a style means editing the enum, so the kit must sit in your `Assets/` folder (a Package Manager install is read-only). To re-skin the existing styles instead, no code is needed.

**Different looks per screen.** Create another theme (**Create > Mishraz > Generic UI Kit > UI Theme**), give it its own Button Variants, and put a **Ui Theme Styler** on the container that should use it; buttons under it take their sprites from that theme instead of the default.

**Dropdown.** The closed field is a white input box with dark text and an arrow. The open list is a cream popup with rows that light up under the pointer and a green tick on the selected option. Colours, sprites and sizes are in the theme's Dropdown section. If you resized a dropdown in the scene, the styler also fixes the template so the last option is not clipped.

### Responsive layout (phones and tablets)

The demo scene is one layout that reflows; there is no separate mobile scene. It is built from four small components you can use on your own canvas:

1. **Canvas:** add `UiResponsiveCanvas` to the object that has the Canvas Scaler. In portrait the canvas switches to a 1080x1920 reference, in landscape to 1920x1080.
2. **Notches:** create a full-screen child of the Canvas (anchors stretched, zero offsets), add `UiSafeArea`, and put your HUD and screens inside it. Full-screen backgrounds, such as an overlay's dim layer, can stay outside it.
3. **Rows that become columns:** give a container a **Grid Layout Group** and add `UiAdaptiveLayout`. Set **Min Cell Width** (the narrowest a cell may get) and **Max Columns**; it uses as many columns as fit, from one on a phone in portrait to your maximum on a tablet or desktop. Set the cell **height** yourself. Put each item inside a cell object (a plain RectTransform) if you want it to keep its own size and sit centred in the cell.
4. **Scrolling:** put the sections in a **Scroll Rect** with a Vertical Layout Group and a Content Size Fitter on its content, as in the demo (`Canvas > SafeArea > Scroll > Viewport > Content`). Content only scrolls when it is taller than the screen.
5. **HUD bar:** `UiScaleToFit` on a top bar that has a Horizontal Layout Group (`HUD_TopBar` already has it).

Tested in the Game view at 1080x2400 and 2400x1080 (phone), 1536x2048 and 2048x1536 (tablet) and 1920x1080 (desktop). Overlay panels (dialog, pause, victory, scroll list) already fit portrait and landscape; if you add a wide custom panel, anchor it to stretch with margins rather than giving it a fixed pixel width.

## Colours

Ink/outline `#1F2330` · Green `#3FBF5F` · Blue `#3B86E8` · Red `#E5484D` · Yellow `#F5B424` · Purple `#8B5CF6` · Grey `#9AA1AD` · Panel light `#F4ECDC` / `#FFFAF0` · Panel dark `#343A4A` / `#262B38`. Text on yellow uses ink, never white.

## Licence

The art is original to this kit. Fredoka is © 2016 The Fredoka Project Authors and licensed under the SIL Open Font License 1.1 (`Fonts/OFL.txt`).
