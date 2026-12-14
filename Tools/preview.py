"""Mock-up of the kit as the setup script lays it out (approximate), built from the real sheet + font."""
import json, sys
from PIL import Image, ImageDraw, ImageFont
P = "Assets/Mishraz/GenericUIKit"
sheet = Image.open(f"{P}/Sprites/UIKit_Sheet.png").convert("RGBA")
D = {s["name"]: s for s in json.load(open(f"{P}/Data/UIKit_Sheet.json"))["sprites"]}
FB, FS = f"{P}/Fonts/Fredoka-Bold.ttf", f"{P}/Fonts/Fredoka-SemiBold.ttf"

def spr(n): s = D[n]; return sheet.crop((s["x"], s["y"], s["x"]+s["w"], s["y"]+s["h"]))
def nine(n, w, h):
    s = D[n]; im = spr(n); L, B, R, T = s["border"]; W, H = im.size
    out = Image.new("RGBA", (w, h))
    xs = [(0, L, 0, L), (L, W-R, L, w-R), (W-R, W, w-R, w)]
    ys = [(0, T, 0, T), (T, H-B, T, h-B), (H-B, H, h-B, h)]
    for sx0, sx1, dx0, dx1 in xs:
        for sy0, sy1, dy0, dy1 in ys:
            if sx1 > sx0 and sy1 > sy0 and dx1 > dx0 and dy1 > dy0:
                out.alpha_composite(im.crop((sx0, sy0, sx1, sy1)).resize((dx1-dx0, dy1-dy0), Image.LANCZOS), (dx0, dy0))
    return out
def put(c, im, x, y): c.alpha_composite(im, (int(x), int(y)))
def simple(c, n, x, y, size): put(c, spr(n).resize((size, size), Image.LANCZOS), x, y)
def text(c, s, cx, cy, size, fill=(255, 255, 255), outline=True, font=FB):
    d = ImageDraw.Draw(c); f = ImageFont.truetype(font, size)
    if outline: d.text((cx, cy+size*0.07), s, font=f, anchor="mm", fill=(31, 35, 48), stroke_width=max(3, size//9), stroke_fill=(31, 35, 48))
    d.text((cx, cy), s, font=f, anchor="mm", fill=fill, stroke_width=max(3, size//9) if outline else 0, stroke_fill=(31, 35, 48))
def button(c, col, label, x, y, w=320, h=104):
    put(c, nine(f"Button_{col}", w, h), x, y)
    text(c, label, x+w/2, y+h/2-6, 40, (31, 35, 48) if col == "Yellow" else (255, 255, 255), col != "Yellow")
def icon_btn(c, col, glyph, x, y, size=120):
    simple(c, f"RoundButton_{col}", x, y, size); g = int(size*.5); simple(c, glyph, x+(size-g)//2, y+(size-g)//2-4, g)
def bar(c, fill_sprite, icon, frac, label, x, y, w=480):
    put(c, nine("Bar_Track", w, 52), x+(40 if icon else 0), y+16 if icon else y)
    bx = x+(40 if icon else 0); by = y+16 if icon else y; inset = 34 if icon else 6
    fw = int((w-inset-6)*frac)
    if fw > 0: put(c, nine(fill_sprite, max(fw, 42), 40), bx+inset, by+6)
    text(c, label, bx+inset/2+w/2, by+24, 30)
    if icon: simple(c, icon, x, y, 84)
def counter(c, icon, amount, x, y, plus=True):
    put(c, nine("Pill_Counter", 236, 64), x+44, y+10); simple(c, icon, x, y, 84)
    text(c, amount, x+44+(236-62+44)/2, y+40, 34)
    if plus: simple(c, "RoundButton_Green", x+44+236-58, y+16, 52); simple(c, "Icon_Plus", x+44+236-58+12, y+26, 28)

def scene(overlay=None):
    c = Image.new("RGBA", (1920, 1080), (75, 108, 168, 255))
    # HUD
    bar(c, "Bar_Fill_Red", "Heart_Full", .8, "80/100", 32, 18)
    counter(c, "Coin_Gold", "1,250", 1920-32-96-28-280-28-280, 18)
    counter(c, "Gem_Blue", "85", 1920-32-96-28-280, 18)
    icon_btn(c, "Yellow", "Icon_Pause", 1920-32-96, 12, 96)
    # showcase
    cols = ["Green", "Blue", "Red", "Yellow", "Purple"]
    x0 = (1920-1370)//2
    for i, col in enumerate(cols + ["Grey"]):
        button(c, col, col if col != "Grey" else "Disabled", x0+(i % 4)*350, 340+(i//4)*134)
    for i, (f, ic, v, l) in enumerate([("Bar_Fill_Yellow", "Energy_Bolt", .45, "45/100"), ("Bar_Fill_Purple", "Star_Full", .3, "LV 7"), ("Bar_Fill_Blue", None, .65, "65%")]):
        bar(c, f, ic, v, l, 200, 760+i*100 - (0 if ic else -16))
    for i, (col, g) in enumerate(zip(["Green", "Blue", "Red", "Yellow", "Grey"], ["Icon_Play", "Icon_Home", "Icon_Cart", "Icon_Trophy", "Icon_SoundOn"])):
        icon_btn(c, col, g, 1060+i*140, 880)
    if overlay:
        dim = Image.new("RGBA", c.size, (13, 15, 23, 173)); c.alpha_composite(dim)
        put(c, spr("Vignette").resize(c.size, Image.LANCZOS).point(lambda p: p) , 0, 0)
        overlay(c)
    return c.convert("RGB")

def victory(c):
    W, H = 720, 640; x, y = (1920-W)//2, (1080-H)//2
    put(c, nine("Panel_Light", W, H), x, y)
    put(c, nine("Ribbon_Green", 600, 110), x+60, y-55); text(c, "Level Complete", 960, y-55+42, 48)
    for sx, sy, s, n in [(-150, -14, 130, "Star_Full"), (0, 14, 160, "Star_Full"), (150, -14, 130, "Star_Empty")]:
        simple(c, n, 960+sx-s//2, 540-140-sy-s//2, s)
    counter(c, "Coin_Gold", "+250", 960-140, 540+20-42, plus=False)
    by = y+H-44-120
    icon_btn(c, "Blue", "Icon_Home", 960-(120+28+120+28+300)//2, by)
    icon_btn(c, "Yellow", "Icon_Refresh", 960-(120+28+120+28+300)//2+148, by)
    button(c, "Green", "Next", 960-(120+28+120+28+300)//2+296, by+8, 300)
def dialog(c):
    W, H = 760, 520; x, y = (1920-W)//2, (1080-H)//2
    put(c, nine("Panel_Light", W, H), x, y)
    put(c, nine("Ribbon_Red", 560, 110), x+100, y-55); text(c, "Title", 960, y-55+42, 48)
    d = ImageDraw.Draw(c); f = ImageFont.truetype(FS, 34)
    d.multiline_text((960, y+200), "Are you sure you want to continue?\nUnsaved progress will be lost.", font=f, anchor="mm", align="center", fill=(58, 63, 77))
    button(c, "Red", "No", 960-296, y+H-44-104, 280); button(c, "Green", "Yes", 960+16, y+H-44-104, 280)
    icon_btn(c, "Red", "Icon_Close", x+W-14-44, y+14-44, 88)

out = sys.argv[1]
scene(victory).save(f"{out}/Preview_Victory.png")
scene(dialog).save(f"{out}/Preview_Dialog.png")
scene().save(f"{out}/Preview_HUD.png")
