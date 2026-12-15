"""Builds the layered, THEMEABLE source PSD from the sprite sheet.

usage: python Tools/make_psd.py <UIKit_Sheet.png> <UIKit_Sheet.json> <out.psd> [--flat]

Coloured families (Button_*, RoundButton_*, Ribbon_*, Bar_Fill_*, Gem_*, Potion_*, Coin_*, Medal_*)
are written as one sub-group per colour:
    <Colour> / TINT <Colour> (change me)   solid colour, blend mode Color, clipped to the layer below
    <Colour> / <Colour> shape and shading  greyscale art (all shading, gloss and outline)
Change the TINT layer (double-click its thumbnail) or press Ctrl+U on the sub-group to re-theme.
Everything else stays one named layer per sprite. --flat writes the old one-layer-per-sprite PSD.

pip install pillow numpy psd-tools
"""
import json, sys
import numpy as np
from PIL import Image, ImageDraw, ImageFont
from psd_tools import PSDImage
from psd_tools.api.layers import PixelLayer, Group
from psd_tools.constants import BlendMode

args = [a for a in sys.argv[1:] if not a.startswith("--")]
FLAT = "--flat" in sys.argv
SHEET, JSON, OUT = args[:3]

sheet = Image.open(SHEET).convert("RGBA")
data = json.load(open(JSON))
W, H = data["width"], data["height"]

FAMILIES = ["Button", "RoundButton", "Ribbon", "Bar_Fill", "Gem", "Potion", "Coin", "Medal"]
SKIP = {"Coin_Stack"}  # multi-colour art, stays a normal layer


def group_of(n):
    for pre, g in [("Button_", "Buttons"), ("RoundButton_", "Round Buttons"), ("Panel_", "Panels & Overlays"), ("Ribbon_", "Panels & Overlays"),
                   ("Vignette", "Panels & Overlays"), ("White_", "Panels & Overlays"), ("Speech_", "Panels & Overlays"), ("Divider", "Panels & Overlays"),
                   ("Checkbox", "Controls"), ("Toggle_", "Controls"), ("Radio_", "Controls"), ("Slider_", "Controls"), ("Badge_", "Controls"),
                   ("Tab_", "Controls"), ("Input_", "Controls"), ("Level_Node", "Controls"), ("Spinner", "Controls"),
                   ("Bar_", "Bars"), ("Pill_", "Bars"),
                   ("Coin_", "Currency & Items"), ("Gem_", "Currency & Items"), ("Chest", "Currency & Items"), ("Energy", "Currency & Items"),
                   ("Key_", "Currency & Items"), ("Potion_", "Currency & Items"), ("Shield_Item", "Currency & Items"), ("Medal_", "Currency & Items"),
                   ("Crown", "Currency & Items"), ("Bomb", "Currency & Items"), ("Timer", "Currency & Items"), ("Ticket", "Currency & Items"),
                   ("Padlock_", "Currency & Items"), ("Lightbulb", "Currency & Items"),
                   ("Heart_", "Status"), ("Star_", "Status"), ("Icon_", "Icons (white)")]:
        if n.startswith(pre): return g
    return "Other"


def family_of(name):
    """('Button', 'Green') for Button_Green and Button_Green_Pressed, else None."""
    if name in SKIP: return None
    for fam in FAMILIES:
        if name.startswith(fam + "_"):
            colour = name[len(fam) + 1:].split("_")[0]
            return fam, colour
    return None


def dominant_colour(img):
    """Median colour of the saturated, mid-bright body pixels (ignores outline and white highlights)."""
    a = np.asarray(img, dtype=np.float32) / 255.0
    rgb, alpha = a[..., :3], a[..., 3]
    mx, mn = rgb.max(-1), rgb.min(-1)
    sat = np.where(mx > 0, (mx - mn) / np.maximum(mx, 1e-6), 0)
    ok = (alpha > 0.95) & (mx > 0.35) & (mx < 0.97)
    if not ok.any(): ok = alpha > 0.95
    px, s = rgb[ok], sat[ok]
    px = px[s >= np.quantile(s, 0.5)]  # most saturated half = the base colour
    return tuple(int(round(c * 255)) for c in np.median(px, axis=0))


def to_grey(img):
    """Luminance (Rec.601) as RGB, alpha kept."""
    a = np.asarray(img, dtype=np.float32)
    lum = (a[..., 0] * 0.299 + a[..., 1] * 0.587 + a[..., 2] * 0.114)
    out = np.dstack([lum, lum, lum, a[..., 3]]).clip(0, 255).astype(np.uint8)
    return Image.fromarray(out, "RGBA")


def readme_image():
    lines = ["THEMING (read me, then delete or hide this layer)",
             "",
             "1. Open a Buttons / Bars / Gems ... sub-group (one per colour).",
             "2. Double-click the thumbnail of its 'TINT ... (change me)' layer and pick a new colour.",
             "   Or select the sub-group and press Ctrl+U (Hue/Saturation) for a quick shift.",
             "3. File > Export > PNG the whole canvas (2048x1024) as UIKit_Sheet.png.",
             "4. Copy it over Assets/Mishraz/GenericUIKit/Sprites/UIKit_Sheet.png in Unity.",
             "   Sprite names are kept, so prefabs keep their references (Run Setup re-slices).",
             "",
             "Tint layers use the Color blend mode and are clipped to the shape layer below,",
             "so all shading, gloss and outlines are preserved."]
    try: font = ImageFont.truetype("arial.ttf", 22)
    except Exception: font = ImageFont.load_default()
    im = Image.new("RGBA", (900, 36 + 30 * len(lines)), (20, 24, 34, 235))
    d = ImageDraw.Draw(im)
    for i, t in enumerate(lines): d.text((18, 16 + 30 * i), t, fill=(255, 255, 255, 255), font=font)
    return im


psd = PSDImage.new("RGBA", (W, H), depth=8)
order = ["Buttons", "Round Buttons", "Controls", "Panels & Overlays", "Bars", "Currency & Items", "Status", "Icons (white)"]
groups = {}
for gname in reversed(order):  # first appended = bottom
    groups[gname] = Group.new(psd, name=gname)

# collect colour families: (group, family, colour) -> [(sprite, crop)]
families = {}
plain = []
for s in data["sprites"]:
    im = sheet.crop((s["x"], s["y"], s["x"] + s["w"], s["y"] + s["h"]))
    fam = None if FLAT else family_of(s["name"])
    if fam: families.setdefault((group_of(s["name"]),) + fam, []).append((s, im))
    else: plain.append((s, im))

for s, im in plain:
    PixelLayer.frompil(im, groups[group_of(s["name"])], name=s["name"], top=s["y"], left=s["x"])

report = []
for (gname, fam, colour), items in families.items():
    sub = Group.new(groups[gname], name=f"{fam} {colour}")
    # bounding box of the colour's sprites; they never overlap on the sheet
    x0 = min(s["x"] for s, _ in items); y0 = min(s["y"] for s, _ in items)
    x1 = max(s["x"] + s["w"] for s, _ in items); y1 = max(s["y"] + s["h"] for s, _ in items)
    canvas = Image.new("RGBA", (x1 - x0, y1 - y0), (0, 0, 0, 0))
    for s, im in items: canvas.alpha_composite(to_grey(im), (s["x"] - x0, s["y"] - y0))
    names = ", ".join(s["name"] for s, _ in items)
    PixelLayer.frompil(canvas, sub, name=f"{colour} shape and shading ({names})", top=y0, left=x0)

    base = [im for s, im in items if not s["name"].endswith("_Pressed")][0]
    r, g, b = dominant_colour(base)
    tint = PixelLayer.frompil(Image.new("RGBA", canvas.size, (r, g, b, 255)), sub,
                              name=f"TINT {fam} {colour} (change me)", top=y0, left=x0)
    tint.blend_mode = BlendMode.COLOR
    tint._record.clipping = 1  # clip to the shape layer below
    report.append((fam, colour, (r, g, b)))

if not FLAT:
    readme = PixelLayer.frompil(readme_image(), psd, name="READ ME - Theming (delete when done)", top=10, left=10)

psd.save(OUT)
print(f"saved {OUT}: {len(plain)} plain layers, {len(families)} tintable colour groups")
for fam, colour, rgb in report: print(f"  {fam:12s} {colour:8s} #{rgb[0]:02x}{rgb[1]:02x}{rgb[2]:02x}")
