"""Generates the Generic UI Kit sprite sheet + slicing data.
Output: out/UIKit_Sheet.png, out/UIKit_Sheet.json (rects top-left origin, borders L,B,R,T)."""
import cairocffi as cairo, math, json, os, sys

OUT = sys.argv[1] if len(sys.argv) > 1 else "out"
os.makedirs(OUT, exist_ok=True)
PI = math.pi

def hexc(h, a=1.0):
    h = h.lstrip('#'); return (int(h[0:2], 16)/255, int(h[2:4], 16)/255, int(h[4:6], 16)/255, a)

def shade(h, f):
    r, g, b, _ = hexc(h)
    if f < 0: r, g, b = r*(1+f), g*(1+f), b*(1+f)
    else: r, g, b = r+(1-r)*f, g+(1-g)*f, b+(1-b)*f
    return (r, g, b, 1)

OUTLINE = '#1f2330'
PALETTE = {  # name: base colour
    'green': '#3fbf5f', 'blue': '#3b86e8', 'red': '#e5484d', 'yellow': '#f5b424',
    'purple': '#8b5cf6', 'grey': '#9aa1ad'}

def rrect(c, x, y, w, h, r):
    r = min(r, w/2, h/2)
    c.new_sub_path()
    c.arc(x+w-r, y+r, r, -PI/2, 0); c.arc(x+w-r, y+h-r, r, 0, PI/2)
    c.arc(x+r, y+h-r, r, PI/2, PI); c.arc(x+r, y+r, r, PI, 1.5*PI); c.close_path()

def fill(c, col): c.set_source_rgba(*(hexc(col) if isinstance(col, str) else col)); c.fill()

# ---------- sprite painters: each returns (w, h, border(L,B,R,T) or None, draw fn) ----------
SPRITES = []  # (name, w, h, border, fn)
def sprite(name, w, h, border=None):
    def deco(fn): SPRITES.append((name, w, h, border, fn)); return fn
    return deco

# Buttons: 9-slice with a bottom lip. pressed = lip removed, face shifted down.
def button(c, w, h, base, pressed, lip=10, r=28):
    o = 4  # outline
    top = lip if pressed else 0
    rrect(c, 0, top, w, h-top, r); fill(c, OUTLINE)
    if not pressed:
        rrect(c, o, o, w-2*o, h-2*o, r-o); fill(c, shade(base, -0.32))  # lip
    fh = h-2*o-(0 if pressed else lip)-top
    rrect(c, o, o+top, w-2*o, fh, r-o); fill(c, base)
    # top highlight band
    rrect(c, o+8, o+top+6, w-2*o-16, fh*0.36, (r-o)*0.7); fill(c, (1, 1, 1, 0.22))

for cname in ['green', 'blue', 'red', 'yellow', 'purple', 'grey']:
    for pressed in (False, True):
        nm = f"Button_{cname.capitalize()}" + ("_Pressed" if pressed else "")
        SPRITES.append((nm, 192, 104, (34, 40, 34, 34),
                        (lambda base, p: lambda c, w, h: button(c, w, h, base, p))(PALETTE[cname], pressed)))

# Round icon-button backgrounds
def round_btn(c, w, h, base):
    c.arc(w/2, h/2, w/2, 0, 2*PI); fill(c, OUTLINE)
    c.arc(w/2, h/2, w/2-4, 0, 2*PI); fill(c, shade(base, -0.32))
    c.arc(w/2, h/2-4, w/2-8, 0, 2*PI); fill(c, base)
    c.save(); c.translate(w/2, h/2-18); c.scale(1, 0.55); c.arc(0, 0, w/2-26, 0, 2*PI); c.restore(); fill(c, (1, 1, 1, 0.2))
for cname in ['green', 'blue', 'red', 'yellow', 'grey']:
    SPRITES.append((f"RoundButton_{cname.capitalize()}", 128, 128, None,
                    (lambda base: lambda c, w, h: round_btn(c, w, h, base))(PALETTE[cname])))

# Panels
def panel(c, w, h, face, inner, r=40):
    rrect(c, 0, 0, w, h, r); fill(c, OUTLINE)
    rrect(c, 6, 6, w-12, h-12, r-6); fill(c, face)
    rrect(c, 22, 22, w-44, h-44, r-20); fill(c, inner)
@sprite("Panel_Light", 256, 256, (56, 56, 56, 56))
def _(c, w, h): panel(c, w, h, '#f4ecdc', '#fffaf0')
@sprite("Panel_Dark", 256, 256, (56, 56, 56, 56))
def _(c, w, h): panel(c, w, h, '#343a4a', '#262b38')
@sprite("Panel_Inset", 128, 128, (28, 28, 28, 28))
def _(c, w, h):
    rrect(c, 0, 0, w, h, 24); fill(c, (0, 0, 0, 0.16))
    rrect(c, 0, 4, w, h-4, 24); fill(c, (1, 1, 1, 0.0));
    rrect(c, 2, 5, w-4, h-7, 22); fill(c, (0, 0, 0, 0.06))

def ribbon(c, w, h, base):
    # header banner with folded tails, 9-sliced horizontally
    t = 26
    c.move_to(0, 20); c.line_to(t+12, 20); c.line_to(t+12, h-6); c.line_to(0, h-6); c.line_to(14, (20+h-6)/2); c.close_path()
    c.move_to(w, 20); c.line_to(w-t-12, 20); c.line_to(w-t-12, h-6); c.line_to(w, h-6); c.line_to(w-14, (20+h-6)/2); c.close_path()
    c.set_source_rgba(*shade(base, -0.38)); c.fill_preserve(); c.set_source_rgba(*hexc(OUTLINE)); c.set_line_width(4); c.stroke()
    rrect(c, t, 2, w-2*t, h-20, 14); fill(c, OUTLINE)
    rrect(c, t+4, 6, w-2*t-8, h-28, 11); fill(c, base)
    rrect(c, t+12, 12, w-2*t-24, (h-28)*0.3, 8); fill(c, (1, 1, 1, 0.22))
for cname in ['red', 'blue', 'green']:
    SPRITES.append((f"Ribbon_{cname.capitalize()}", 320, 100, (70, 30, 70, 30),
                    (lambda base: lambda c, w, h: ribbon(c, w, h, base))(PALETTE[cname])))

# Bars
@sprite("Bar_Track", 128, 52, (26, 26, 26, 26))
def _(c, w, h):
    rrect(c, 0, 0, w, h, 26); fill(c, OUTLINE)
    rrect(c, 5, 5, w-10, h-10, 21); fill(c, '#3a4152')
    rrect(c, 5, 5, w-10, 10, 8); fill(c, (0, 0, 0, 0.25))
def bar_fill(c, w, h, base):
    rrect(c, 0, 0, w, h, h/2); fill(c, shade(base, -0.22))
    rrect(c, 0, 0, w, h-6, (h-6)/2); fill(c, base)
    rrect(c, 8, 5, w-16, (h-6)*0.32, 6); fill(c, (1, 1, 1, 0.35))
for cname in ['green', 'red', 'blue', 'yellow', 'purple']:
    SPRITES.append((f"Bar_Fill_{cname.capitalize()}", 96, 42, (21, 21, 21, 21),
                    (lambda base: lambda c, w, h: bar_fill(c, w, h, base))(PALETTE[cname])))
@sprite("Pill_Counter", 160, 68, (34, 34, 34, 34))
def _(c, w, h):
    rrect(c, 0, 0, w, h, h/2); fill(c, (0.08, 0.09, 0.13, 0.72))
    rrect(c, 3, 3, w-6, h-6, h/2-3); c.set_source_rgba(1, 1, 1, 0.12); c.set_line_width(2); c.stroke()
@sprite("White_Square", 16, 16, (4, 4, 4, 4))
def _(c, w, h): c.rectangle(0, 0, w, h); fill(c, '#ffffff')
@sprite("White_Rounded", 64, 64, (24, 24, 24, 24))
def _(c, w, h): rrect(c, 0, 0, w, h, 24); fill(c, '#ffffff')
@sprite("Vignette", 256, 256, None)
def _(c, w, h):
    g = cairo.RadialGradient(w/2, h/2, w*0.2, w/2, h/2, w*0.72)
    g.add_color_stop_rgba(0, 0, 0, 0, 0); g.add_color_stop_rgba(1, 0, 0, 0, 0.85)
    c.set_source(g); c.paint()
@sprite("Checkbox_Box", 72, 72, (20, 20, 20, 20))
def _(c, w, h):
    rrect(c, 0, 0, w, h, 18); fill(c, OUTLINE); rrect(c, 5, 5, w-10, h-10, 14); fill(c, '#fffaf0')

# ---------- shapes for coloured icons ----------
def star_path(c, cx, cy, ro, ri, n=5, rot=-PI/2):
    for i in range(2*n):
        r = ro if i % 2 == 0 else ri; a = rot+i*PI/n
        (c.move_to if i == 0 else c.line_to)(cx+r*math.cos(a), cy+r*math.sin(a))
    c.close_path()

def heart_path(c, cx, cy, s):
    c.move_to(cx, cy+0.78*s)
    c.curve_to(cx-1.25*s, cy-0.05*s, cx-0.75*s, cy-1.05*s, cx, cy-0.42*s)
    c.curve_to(cx+0.75*s, cy-1.05*s, cx+1.25*s, cy-0.05*s, cx, cy+0.78*s); c.close_path()

def coin(c, w, h, base, rim, mark):
    cx, cy, R = w/2, h/2, w/2-4
    c.arc(cx, cy+4, R, 0, 2*PI); fill(c, OUTLINE)
    c.arc(cx, cy, R, 0, 2*PI); fill(c, OUTLINE)
    c.arc(cx, cy+3, R-5, 0, 2*PI); fill(c, rim)
    c.arc(cx, cy-1, R-7, 0, 2*PI); fill(c, base)
    c.arc(cx, cy-1, R-20, 0, 2*PI); c.set_source_rgba(*rim); c.set_line_width(4); c.stroke()
    star_path(c, cx, cy-1, R*0.42, R*0.19); fill(c, rim)
    c.save(); c.translate(cx-R*0.32, cy-R*0.42); c.rotate(-0.6); c.scale(1, 0.45); c.arc(0, 0, R*0.26, 0, 2*PI); c.restore(); fill(c, (1, 1, 1, 0.55))

COINS = {'Gold': ('#ffc93c', '#d98a12'), 'Silver': ('#dfe4ec', '#9aa3b3'), 'Bronze': ('#e59a5b', '#a85a2a')}
for nm, (b, r) in COINS.items():
    SPRITES.append((f"Coin_{nm}", 128, 128, None, (lambda b, r: lambda c, w, h: coin(c, w, h, hexc(b), hexc(r), None))(b, r)))

@sprite("Coin_Stack", 128, 128, None)
def _(c, w, h):
    b, r = hexc('#ffc93c'), hexc('#d98a12')
    for i in range(4):
        y = h-26-i*18
        c.save(); c.translate(w/2, y); c.scale(1, 0.42)
        c.arc(0, 10/0.42, 52, 0, 2*PI); c.restore(); fill(c, OUTLINE)
        c.rectangle(w/2-52, y, 104, 10); fill(c, OUTLINE)
        c.save(); c.translate(w/2, y); c.scale(1, 0.42); c.arc(0, 6/0.42, 48, 0, 2*PI); c.restore(); fill(c, r)
        c.save(); c.translate(w/2, y); c.scale(1, 0.42); c.arc(0, -2, 48, 0, 2*PI); c.restore(); fill(c, b)
        c.save(); c.translate(w/2, y); c.scale(1, 0.42); c.arc(0, -2, 30, 0, 2*PI); c.restore(); c.set_source_rgba(*r); c.set_line_width(3); c.stroke()

def gem(c, w, h, base):
    cx = w/2; top, mid, bot = 22, 50, h-12
    pts = [(cx-34, top), (cx+34, top), (w-12, mid), (cx, bot), (12, mid)]
    c.move_to(*pts[0]); [c.line_to(*p) for p in pts[1:]]; c.close_path()
    c.set_source_rgba(*hexc(OUTLINE)); c.set_line_width(8); c.set_line_join(cairo.LINE_JOIN_ROUND); c.stroke_preserve(); fill(c, base)
    # facets
    c.move_to(cx-34, top); c.line_to(cx-18, mid); c.line_to(12, mid); c.close_path(); fill(c, shade(base, 0.25))
    c.move_to(cx-34, top); c.line_to(cx+34, top); c.line_to(cx+18, mid); c.line_to(cx-18, mid); c.close_path(); fill(c, shade(base, 0.42))
    c.move_to(12, mid); c.line_to(cx-18, mid); c.line_to(cx, bot); c.close_path(); fill(c, shade(base, 0.1))
    c.move_to(w-12, mid); c.line_to(cx+18, mid); c.line_to(cx, bot); c.close_path(); fill(c, shade(base, -0.28))
    c.move_to(cx-18, mid+3); c.line_to(cx-6, mid+3); c.line_to(cx-2, mid+30); c.close_path(); fill(c, (1, 1, 1, 0.5))
for nm, col in [('Blue', '#3aa6f0'), ('Green', '#34c77b'), ('Red', '#ef4f68'), ('Purple', '#9d6cf5')]:
    SPRITES.append((f"Gem_{nm}", 128, 128, None, (lambda col: lambda c, w, h: gem(c, w, h, col))(col)))

def heart_icon(c, w, h, full, half=False):
    heart_path(c, w/2, h/2+6, 52); c.set_source_rgba(*hexc(OUTLINE)); c.set_line_width(9); c.set_line_join(cairo.LINE_JOIN_ROUND); c.stroke_preserve()
    fill(c, '#e5484d' if full else '#4a5163')
    if half:
        c.save(); c.rectangle(w/2, 0, w/2, h); c.clip(); heart_path(c, w/2, h/2+6, 52); fill(c, '#4a5163'); c.restore()
    if full or half:
        c.save(); c.translate(w/2-22, h/2-16); c.rotate(-0.7); c.scale(1, 0.55); c.arc(0, 0, 13, 0, 2*PI); c.restore(); fill(c, (1, 1, 1, 0.55))
SPRITES += [("Heart_Full", 128, 128, None, lambda c, w, h: heart_icon(c, w, h, True)),
            ("Heart_Half", 128, 128, None, lambda c, w, h: heart_icon(c, w, h, True, True)),
            ("Heart_Empty", 128, 128, None, lambda c, w, h: heart_icon(c, w, h, False))]

def star_icon(c, w, h, full):
    c.set_line_join(cairo.LINE_JOIN_ROUND)
    star_path(c, w/2, h/2+5, 58, 27); c.set_source_rgba(*hexc(OUTLINE)); c.set_line_width(9); c.stroke_preserve()
    fill(c, '#ffc93c' if full else '#4a5163')
    if full:
        star_path(c, w/2, h/2+5, 40, 18); c.set_source_rgba(1, 1, 1, 0.25); c.set_line_width(4); c.stroke()
SPRITES += [("Star_Full", 128, 128, None, lambda c, w, h: star_icon(c, w, h, True)),
            ("Star_Empty", 128, 128, None, lambda c, w, h: star_icon(c, w, h, False))]

@sprite("Energy_Bolt", 128, 128, None)
def _(c, w, h):
    pts = [(74, 8), (24, 72), (58, 72), (48, 120), (104, 50), (68, 50), (84, 8)]
    c.move_to(*pts[0]); [c.line_to(*p) for p in pts[1:]]; c.close_path()
    c.set_line_join(cairo.LINE_JOIN_ROUND); c.set_source_rgba(*hexc(OUTLINE)); c.set_line_width(9); c.stroke_preserve(); fill(c, '#ffd23f')
@sprite("Chest", 128, 128, None)
def _(c, w, h):
    c.set_line_join(cairo.LINE_JOIN_ROUND)
    rrect(c, 10, 52, 108, 64, 8); c.set_source_rgba(*hexc(OUTLINE)); c.set_line_width(8); c.stroke_preserve(); fill(c, '#b26b34')
    c.move_to(10, 56); c.line_to(10, 40); c.curve_to(10, 10, 118, 10, 118, 40); c.line_to(118, 56); c.close_path()
    c.set_source_rgba(*hexc(OUTLINE)); c.stroke_preserve(); fill(c, '#c9803f')
    for x in (30, 92): c.rectangle(x-6, 22, 12, 94); fill(c, '#f1b52d')
    rrect(c, 52, 46, 24, 30, 5); fill(c, OUTLINE); rrect(c, 56, 50, 16, 22, 3); fill(c, '#ffd23f')

# ---------- white glyph icons (tintable), 96x96 ----------
def stroke_w(c, lw=11):
    c.set_source_rgba(1, 1, 1, 1); c.set_line_width(lw); c.set_line_cap(cairo.LINE_CAP_ROUND); c.set_line_join(cairo.LINE_JOIN_ROUND); c.stroke()
def fill_w(c): c.set_source_rgba(1, 1, 1, 1); c.fill()

ICONS = {}
def icon(name):
    def deco(fn): SPRITES.append(("Icon_"+name, 96, 96, None, fn)); return fn
    return deco
@icon("Play")
def _(c, w, h): c.move_to(30, 18); c.line_to(80, 48); c.line_to(30, 78); c.close_path(); c.set_line_join(cairo.LINE_JOIN_ROUND); c.set_source_rgba(1,1,1,1); c.set_line_width(10); c.stroke_preserve(); c.fill()
@icon("Pause")
def _(c, w, h): rrect(c, 22, 16, 18, 64, 6); rrect(c, 56, 16, 18, 64, 6); fill_w(c)
@icon("Close")
def _(c, w, h): c.move_to(24, 24); c.line_to(72, 72); c.move_to(72, 24); c.line_to(24, 72); stroke_w(c, 14)
@icon("Check")
def _(c, w, h): c.move_to(18, 50); c.line_to(40, 72); c.line_to(80, 26); stroke_w(c, 14)
@icon("Plus")
def _(c, w, h): c.move_to(48, 18); c.line_to(48, 78); c.move_to(18, 48); c.line_to(78, 48); stroke_w(c, 14)
@icon("Minus")
def _(c, w, h): c.move_to(18, 48); c.line_to(78, 48); stroke_w(c, 14)
@icon("ArrowLeft")
def _(c, w, h): c.move_to(58, 18); c.line_to(28, 48); c.line_to(58, 78); stroke_w(c, 14)
@icon("ArrowRight")
def _(c, w, h): c.move_to(38, 18); c.line_to(68, 48); c.line_to(38, 78); stroke_w(c, 14)
@icon("Home")
def _(c, w, h):
    c.move_to(14, 46); c.line_to(48, 16); c.line_to(82, 46); stroke_w(c, 11)
    c.move_to(24, 44); c.line_to(24, 80); c.line_to(42, 80); c.line_to(42, 60); c.line_to(54, 60); c.line_to(54, 80); c.line_to(72, 80); c.line_to(72, 44); c.line_to(48, 24); c.close_path(); fill_w(c)
@icon("Settings")
def _(c, w, h):
    n, ro, ri = 8, 40, 31
    for i in range(n*2):
        a0 = i*PI/n - PI/(n*2.6); a1 = i*PI/n + PI/(n*2.6); r = ro if i % 2 == 0 else ri
        if i == 0: c.move_to(48+r*math.cos(a0), 48+r*math.sin(a0))
        else: c.line_to(48+r*math.cos(a0), 48+r*math.sin(a0))
        c.line_to(48+r*math.cos(a1), 48+r*math.sin(a1))
    c.close_path(); c.new_sub_path(); c.arc_negative(48, 48, 13, 2*PI, 0)
    c.set_fill_rule(cairo.FILL_RULE_EVEN_ODD); fill_w(c); c.set_fill_rule(cairo.FILL_RULE_WINDING)
@icon("Lock")
def _(c, w, h):
    c.arc(48, 40, 18, PI, 2*PI); c.line_to(66, 46); c.move_to(30, 46); c.line_to(30, 40); stroke_w(c, 10)
    rrect(c, 18, 42, 60, 42, 8); c.new_sub_path(); c.arc_negative(48, 60, 6, 2*PI, 0); c.rectangle(52, 62, -8, 12)
    c.set_fill_rule(cairo.FILL_RULE_EVEN_ODD); fill_w(c); c.set_fill_rule(cairo.FILL_RULE_WINDING)
def speaker(c):
    c.move_to(14, 36); c.line_to(30, 36); c.line_to(50, 18); c.line_to(50, 78); c.line_to(30, 60); c.line_to(14, 60); c.close_path()
    c.set_line_join(cairo.LINE_JOIN_ROUND); c.set_source_rgba(1,1,1,1); c.set_line_width(6); c.stroke_preserve(); c.fill()
@icon("SoundOn")
def _(c, w, h):
    speaker(c); c.arc(52, 48, 16, -0.8, 0.8); stroke_w(c, 8); c.new_sub_path(); c.arc(52, 48, 30, -0.85, 0.85); stroke_w(c, 8)
@icon("SoundOff")
def _(c, w, h):
    speaker(c); c.move_to(62, 36); c.line_to(84, 60); c.move_to(84, 36); c.line_to(62, 60); stroke_w(c, 9)
@icon("Music")
def _(c, w, h):
    c.move_to(38, 70); c.line_to(38, 22); c.line_to(78, 14); c.line_to(78, 62); stroke_w(c, 9)
    c.move_to(38, 26); c.line_to(78, 18); stroke_w(c, 12)
    c.save(); c.translate(28, 72); c.scale(1.25, 1); c.arc(0, 0, 11, 0, 2*PI); c.restore(); fill_w(c)
    c.save(); c.translate(68, 64); c.scale(1.25, 1); c.arc(0, 0, 11, 0, 2*PI); c.restore(); fill_w(c)
@icon("Info")
def _(c, w, h):
    c.arc(48, 22, 8, 0, 2*PI); fill_w(c); c.move_to(48, 42); c.line_to(48, 78); stroke_w(c, 14)
@icon("Question")
def _(c, w, h):
    c.arc(48, 34, 18, PI*1.05, PI*2.25); c.line_to(48, 58); stroke_w(c, 12); c.arc(48, 78, 7, 0, 2*PI); fill_w(c)
@icon("Refresh")
def _(c, w, h):
    c.arc(48, 50, 28, -PI*0.35, PI*1.45); stroke_w(c, 10)
    c.move_to(54, 8); c.line_to(80, 26); c.line_to(52, 38); c.close_path(); fill_w(c)
@icon("Trophy")
def _(c, w, h):
    c.move_to(26, 14); c.line_to(70, 14); c.line_to(70, 38); c.curve_to(70, 58, 26, 58, 26, 38); c.close_path(); fill_w(c)
    c.arc(26, 30, 12, PI/2, PI*1.5); stroke_w(c, 7); c.new_sub_path(); c.arc_negative(70, 30, 12, PI/2, -PI/2); stroke_w(c, 7)
    c.rectangle(43, 54, 10, 14); fill_w(c); rrect(c, 28, 68, 40, 14, 4); fill_w(c)
@icon("Cart")
def _(c, w, h):
    c.move_to(8, 18); c.line_to(22, 18); c.line_to(32, 62); c.line_to(76, 62); c.line_to(86, 30); c.line_to(26, 30); stroke_w(c, 9)
    c.arc(36, 78, 7, 0, 2*PI); fill_w(c); c.arc(72, 78, 7, 0, 2*PI); fill_w(c)
@icon("User")
def _(c, w, h):
    c.arc(48, 32, 18, 0, 2*PI); fill_w(c)
    c.move_to(14, 86); c.curve_to(14, 52, 82, 52, 82, 86); c.close_path(); fill_w(c)
@icon("Share")
def _(c, w, h):
    for x, y in [(70, 22), (26, 48), (70, 74)]: c.arc(x, y, 12, 0, 2*PI); fill_w(c)
    c.move_to(70, 22); c.line_to(26, 48); c.line_to(70, 74); stroke_w(c, 7)
@icon("Star")
def _(c, w, h): star_path(c, 48, 51, 42, 19); c.set_line_join(cairo.LINE_JOIN_ROUND); c.set_source_rgba(1,1,1,1); c.set_line_width(6); c.stroke_preserve(); c.fill()
@icon("Heart")
def _(c, w, h): heart_path(c, 48, 52, 38); fill_w(c)
@icon("Menu")
def _(c, w, h):
    for y in (26, 48, 70): c.move_to(20, y); c.line_to(76, y)
    stroke_w(c, 11)
@icon("Gift")
def _(c, w, h):
    rrect(c, 16, 40, 64, 42, 6); fill_w(c); rrect(c, 12, 30, 72, 14, 4); fill_w(c)
    c.save(); c.set_operator(cairo.OPERATOR_CLEAR); c.rectangle(44, 28, 8, 56); c.fill(); c.restore()
    c.move_to(48, 28); c.curve_to(30, 6, 18, 24, 46, 28); c.move_to(48, 28); c.curve_to(66, 6, 78, 24, 50, 28); stroke_w(c, 6)

# ---------- pack (MaxRects, best short side fit) ----------
PAD = 4
import rectpack
def pack(W, H):
    p = rectpack.newPacker(rotation=False, pack_algo=rectpack.MaxRectsBssf)
    for name, w, h, b, fn in SPRITES: p.add_rect(w+PAD*2, h+PAD*2, rid=name)
    p.add_bin(W, H); p.pack()
    rs = p.rect_list()
    if len(rs) < len(SPRITES): return None
    # rectpack uses bottom-left origin; flip to top-left
    return {rid: (x+PAD, H-(y+h)+PAD) for _, x, y, w, h, rid in rs}
W, H = 512, 512
while (rects := pack(W, H)) is None:
    if W == H: W *= 2
    else: H *= 2

surf = cairo.ImageSurface(cairo.FORMAT_ARGB32, W, H)
data = {"texture": "UIKit_Sheet.png", "width": W, "height": H, "sprites": []}
for name, w, h, b, fn in SPRITES:
    x, y = rects[name]
    c = cairo.Context(surf); c.translate(x, y); c.rectangle(0, 0, w, h); c.clip(); fn(c, w, h)
    data["sprites"].append({"name": name, "x": x, "y": y, "w": w, "h": h,
                            "border": list(b) if b else [0, 0, 0, 0]})
surf.write_to_png(f"{OUT}/UIKit_Sheet.png")
json.dump(data, open(f"{OUT}/UIKit_Sheet.json", "w"), indent=1)
print(W, H, len(SPRITES), "sprites")
