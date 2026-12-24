# Changelog

## [1.2.1] - 2026-12-15
- Removed the shipped outline Material (Asset Store SRP check): labels now get their outline from the new `UiTextOutline` component; prefabs updated.
- Runtime scripts moved into an assembly definition (`Mishraz.GenericUIKit`).
- Editor setup tool no longer keeps mutable static fields.
- Source PSD is now themeable: one tint layer per colour (Color blend, clipped).
- README: render pipeline support and theming notes.
- New `UiTheme` style sheet and `UiThemeStyler`: add it to a container and every standard Unity control on every Canvas is skinned with the kit sprites and font automatically (`UiThemeIgnore` opts out; `UiThemeStyler` for a per-container theme).
- `PointsHandler` and `UiClickHanlder`: result-screen sequence (stars, score, buttons), `ReplayResultSequence`, null-argument fix in `UiTextOutline`.
- Result sequence: fields are range-limited and clamped at runtime (a bad Inspector value can no longer make the stars pop in all at once); the score always starts from 0; `UiThemeStyler` uses `FindObjectsByType` (no deprecation warning in Unity 6).
- Demo scene optimised: camera without HDR / MSAA / occlusion culling and drawing only the UI layer; canvas sends only the vertex channels TextMeshPro needs; each overlay now gets its own nested Canvas (`Isolate Overlay Canvases` on `UiClickHanlder`) so animating one no longer rebuilds the whole screen.
- Removed the bonus level scene and the Scene Buttons / `LoadScene` helpers from `UiClickHanlder` (the kit is UI only; load scenes with your own code).
- `PointsHandler` **Play On Enable**: loading bars fill from 0 to Max by themselves when their object is enabled. `Overlay_Loading` uses it.
- `UiSliderLabel`: shows a slider's value as text (e.g. `65%`) on legacy or TextMeshPro labels. Added a percentage slider to the demo's Legacy UI section.
- `UiButtonVariant`: Primary, Success, Danger, Warning, Special and Neutral colours for standard Unity buttons, defined in the theme (`Button Variants`). Buttons use one white sprite (`Button_White`) with Color Tint, and a colour set on the Image is kept.
- Standard Unity dropdown restyled: white field, cream list popup with highlighted rows and a green tick; template sizes fixed so the last option is not clipped; the full-screen Blocker the dropdown creates is never styled.
- New `Overlay_ScrollView` prefab with a working vertical scroll view and blank space below the last item so the list scrolls fully.
- Phones and tablets: the demo scene is one responsive layout (safe area, portrait and landscape canvas, columns that follow the screen width, scrolling content, HUD that scales to fit). New components `UiSafeArea`, `UiResponsiveCanvas`, `UiAdaptiveLayout` and `UiScaleToFit`; `HUD_TopBar` has `UiScaleToFit`.

## [1.2.0] - 2026-12-15
- New `PointsHandler`: lerps a bar (Slider or width) and/or a number label when points are added or removed; `Has Max` off for plain counters (coins, score); code API with completion callbacks.
- New `UiClickHanlder`: wires buttons to PointsHandlers (Points Handler list) and to overlays (Overlays list) without Inspector OnClick.
- Overlay open/close animations: Fade, FadeScale and slide in from / out to Left, Right, Top, Bottom, with separate duration and ease curves per direction.
- README documents the scripts and code helpers (`OpenOverlay`, `CloseOverlay`, `ToggleOverlay`, `ChangePoints`).

## [1.1.1] - 2026-12-14
- Fixed Run Setup slicing 0 sprites and building blank prefabs when the sprite sheet was imported as a cubemap.
- Prefabs, demo scene and TextMesh Pro font assets are now included.

## [1.1.0] - 2026-12-14
- Sprite sheet filled out to 128 sprites (same 2048x1024 texture): keys, potions, medals, crown, bomb, timer, ticket, padlock, lightbulb, shield; toggle switch, checkbox tick, radio buttons, slider handle, notification badges, tabs, input field, level-map nodes, speech bubble, loading spinner, divider; 21 more white icons.
- Existing sprites keep their names; run Setup again to re-slice.

## [1.0.2] - 2026-12-14
- Setup compiles on every supported Editor: the sprite edit-capability API is looked up at run time.
- Kit moved to Assets/Mishraz/GenericUIKit (Asset Store upload folder; also installable as a UPM package from git).

## [1.0.1] - 2026-12-14
- Supports Unity 2022.3 LTS: manifest `unity` set to 2022.3, uGUI dependency lowered to 1.0.0.
- Sprite edit-capability check runs on Unity 6+ only (the API is not in older Editors).

## [1.0.0] - 2026-12-14
- First release: sprite sheet (74 sprites), Fredoka TMP fonts, setup tool, prefabs, demo scene.
