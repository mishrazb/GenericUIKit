# Generic UI Kit for Unity

A free casual-game UI kit for Unity uGUI: a 128-sprite sheet (icons, coins, gems, items, buttons, toggles, tabs, progress and health bars, panels and overlays), Fredoka TextMeshPro fonts, prefabs and a demo scene. Works on Unity 2022.3 LTS and Unity 6.

![HUD preview](Media/Preview_HUD.png)
![Victory overlay](Media/Preview_Victory.png)

## Install

**Package Manager (git URL)**, in Window > Package Manager > **+** > *Add package from git URL…*:

```
https://github.com/mishrazb/GenericUIKit.git?path=/Assets/Mishraz/GenericUIKit
```

Then run **Tools > Generic UI Kit > Run Setup**. It copies the art into `Assets/GenericUIKit`, slices the sheet, builds the TextMeshPro font assets and creates the prefabs and demo scene.

**Unity Asset Store:** coming soon.

Full documentation: [Assets/Mishraz/GenericUIKit/README.md](Assets/Mishraz/GenericUIKit/README.md)

## Repository layout

| Path | What |
|---|---|
| `Assets/Mishraz/GenericUIKit/` | The kit. This folder is the Asset Store upload and the UPM package. |
| `Media/` | Store and README images |
| `Assets/Mishraz/GenericUIKit/Source/` | Layered PSD with one named layer per sprite, shipped with the package |
| `Tools/` | Python scripts that draw the sheet (`gen.py`), the previews (`preview.py`) and the PSD (`make_psd.py`) |

To work on the kit itself, clone the repository, open it in Unity 6000.0.42f1 and run **Window > TextMeshPro > Import TMP Essential Resources**. Unity's TextMesh Pro files are not stored here.

## License

The art is CC BY 4.0 and the code is MIT; see [LICENSE.md](LICENSE.md). The Fredoka font is under the SIL Open Font License 1.1. Copies from the Unity Asset Store are covered by the Asset Store EULA instead.

Credit line: **UI Kit by Mishraz (https://mishraz.com)**
