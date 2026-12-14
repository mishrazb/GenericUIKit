import json, inspect
from PIL import Image
from psd_tools import PSDImage
from psd_tools.api.layers import PixelLayer, Group
sheet = Image.open("Assets/Mishraz/GenericUIKit/Sprites/UIKit_Sheet.png").convert("RGBA")
data = json.load(open("Assets/Mishraz/GenericUIKit/Data/UIKit_Sheet.json"))
W, H = data["width"], data["height"]
def group_of(n):
    for pre, g in [("Button_", "Buttons"), ("RoundButton_", "Round Buttons"), ("Panel_", "Panels & Overlays"), ("Ribbon_", "Panels & Overlays"),
                   ("Vignette", "Panels & Overlays"), ("White_", "Panels & Overlays"), ("Checkbox", "Panels & Overlays"),
                   ("Bar_", "Bars"), ("Pill_", "Bars"), ("Coin_", "Currency & Items"), ("Gem_", "Currency & Items"),
                   ("Chest", "Currency & Items"), ("Energy", "Currency & Items"), ("Heart_", "Status"), ("Star_", "Status"), ("Icon_", "Icons (white)")]:
        if n.startswith(pre): return g
    return "Other"
psd = PSDImage.new("RGBA", (W, H), depth=8)
order = ["Buttons", "Round Buttons", "Panels & Overlays", "Bars", "Currency & Items", "Status", "Icons (white)"]
groups = {}
for gname in reversed(order):  # first appended = bottom
    groups[gname] = Group.new(psd, name=gname)
for s in data["sprites"]:
    im = sheet.crop((s["x"], s["y"], s["x"]+s["w"], s["y"]+s["h"]))
    PixelLayer.frompil(im, groups[group_of(s["name"])], name=s["name"], top=s["y"], left=s["x"])
psd.save("Media/GenericUIKit_Sprites.psd")
print("saved")
