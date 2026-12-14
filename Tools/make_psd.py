import json, sys
SHEET, JSON, OUT = sys.argv[1:4]
from PIL import Image
from psd_tools import PSDImage
from psd_tools.api.layers import PixelLayer, Group
sheet = Image.open(SHEET).convert("RGBA")
data = json.load(open(JSON))
W, H = data["width"], data["height"]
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
psd = PSDImage.new("RGBA", (W, H), depth=8)
order = ["Buttons", "Round Buttons", "Controls", "Panels & Overlays", "Bars", "Currency & Items", "Status", "Icons (white)"]
groups = {}
for gname in reversed(order):  # first appended = bottom
    groups[gname] = Group.new(psd, name=gname)
for s in data["sprites"]:
    im = sheet.crop((s["x"], s["y"], s["x"]+s["w"], s["y"]+s["h"]))
    PixelLayer.frompil(im, groups[group_of(s["name"])], name=s["name"], top=s["y"], left=s["x"])
psd.save(OUT)
print("saved")
