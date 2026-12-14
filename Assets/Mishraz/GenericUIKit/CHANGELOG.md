# Changelog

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
