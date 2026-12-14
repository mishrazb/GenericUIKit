# Tools

Run these from the repository root with Python 3 and `pip install cairocffi pillow rectpack psd-tools`.

- `python Tools/gen.py Exports/sheet` draws `UIKit_Sheet.png` and `UIKit_Sheet.json` into `Exports/sheet`. Copy the PNG to `Assets/Mishraz/GenericUIKit/Sprites/` and the JSON to `Assets/Mishraz/GenericUIKit/Data/`, then run **Run Setup** again in Unity. Sprite IDs are kept by name, so prefabs keep their references.
- `python Tools/preview.py Media` renders the three preview images.
- `python Tools/make_psd.py` writes `Media/GenericUIKit_Sprites.psd`, with one named layer per sprite.
