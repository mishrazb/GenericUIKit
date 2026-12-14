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

# ---------- v1.1 additions: items ----------
def outline_fill(c, col, lw=8):
    c.set_line_join(cairo.LINE_JOIN_ROUND); c.set_source_rgba(*hexc(OUTLINE)); c.set_line_width(lw); c.stroke_preserve(); fill(c, col)
def gloss(c, x, y, rx, ry, rot=-0.6, a=0.5):
    c.save(); c.translate(x, y); c.rotate(rot); c.scale(1, ry/rx); c.arc(0, 0, rx, 0, 2*PI); c.restore(); fill(c, (1, 1, 1, a))

def key_icon(c, w, h, col):
    c.save(); c.translate(w/2, h/2); c.rotate(-PI/4); c.translate(-w/2, -h/2)
    c.new_sub_path(); c.arc(40, 64, 26, 0, 2*PI); c.new_sub_path(); c.arc_negative(40, 64, 10, 2*PI, 0)
    c.set_fill_rule(cairo.FILL_RULE_EVEN_ODD); outline_fill(c, col); c.set_fill_rule(cairo.FILL_RULE_WINDING)
    c.move_to(64, 56); c.line_to(116, 56); c.line_to(116, 74); c.line_to(106, 74); c.line_to(106, 86); c.line_to(94, 86); c.line_to(94, 74); c.line_to(86, 74); c.line_to(86, 84); c.line_to(76, 84); c.line_to(76, 72); c.line_to(64, 72); c.close_path(); outline_fill(c, col)
    c.restore()
SPRITES.append(("Key_Gold", 128, 128, None, lambda c, w, h: key_icon(c, w, h, '#ffc93c')))
SPRITES.append(("Key_Silver", 128, 128, None, lambda c, w, h: key_icon(c, w, h, '#dfe4ec')))

def potion(c, w, h, col):
    c.move_to(52, 14); c.line_to(76, 14); c.line_to(76, 40); c.curve_to(112, 52, 112, 118, 64, 118); c.curve_to(16, 118, 16, 52, 52, 40); c.close_path()
    outline_fill(c, '#e8f3fb')
    c.save(); c.move_to(52, 14); c.line_to(76, 14); c.line_to(76, 40); c.curve_to(112, 52, 112, 118, 64, 118); c.curve_to(16, 118, 16, 52, 52, 40); c.close_path(); c.clip()
    c.rectangle(0, 66, w, h); fill(c, col); c.rectangle(0, 66, w, 6); fill(c, shade(col, 0.35)); c.restore()
    rrect(c, 46, 6, 36, 16, 5); outline_fill(c, '#b26b34', 6)
    gloss(c, 42, 82, 9, 20, 0.2, 0.55)
for nm, col in [('Red', '#e5484d'), ('Blue', '#3b86e8'), ('Green', '#3fbf5f')]:
    SPRITES.append((f"Potion_{nm}", 128, 128, None, (lambda col: lambda c, w, h: potion(c, w, h, col))(col)))

@sprite("Shield_Item", 128, 128, None)
def _(c, w, h):
    c.move_to(64, 10); c.curve_to(84, 22, 104, 24, 112, 24); c.curve_to(112, 78, 96, 104, 64, 120); c.curve_to(32, 104, 16, 78, 16, 24); c.curve_to(24, 24, 44, 22, 64, 10); c.close_path(); outline_fill(c, '#3b86e8')
    c.move_to(64, 24); c.curve_to(78, 32, 92, 34, 98, 34); c.curve_to(98, 74, 86, 94, 64, 106); c.close_path(); fill(c, shade('#3b86e8', -0.2))
    star_path(c, 64, 62, 24, 11); fill(c, '#ffc93c')

def medal(c, w, h, base, rim):
    c.move_to(36, 4); c.line_to(58, 4); c.line_to(72, 50); c.line_to(50, 50); c.close_path(); outline_fill(c, '#e5484d', 6)
    c.move_to(92, 4); c.line_to(70, 4); c.line_to(56, 50); c.line_to(78, 50); c.close_path(); outline_fill(c, '#3b86e8', 6)
    c.arc(64, 82, 38, 0, 2*PI); outline_fill(c, rim, 8); c.arc(64, 82, 28, 0, 2*PI); fill(c, base)
    star_path(c, 64, 83, 18, 8); fill(c, rim); gloss(c, 50, 68, 9, 5, -0.6, 0.55)
for nm, (b, r) in COINS.items():
    SPRITES.append((f"Medal_{nm}", 128, 128, None, (lambda b, r: lambda c, w, h: medal(c, w, h, b, r))(b, r)))

@sprite("Crown", 128, 128, None)
def _(c, w, h):
    c.move_to(14, 40); c.line_to(40, 64); c.line_to(64, 24); c.line_to(88, 64); c.line_to(114, 40); c.line_to(104, 100); c.line_to(24, 100); c.close_path(); outline_fill(c, '#ffc93c')
    rrect(c, 22, 96, 84, 18, 5); outline_fill(c, '#f5a524', 6)
    for x, y in [(14, 38), (64, 22), (114, 38)]: c.arc(x, y, 9, 0, 2*PI); outline_fill(c, '#e5484d', 5)
    c.arc(64, 78, 9, 0, 2*PI); fill(c, '#3aa6f0')

@sprite("Bomb", 128, 128, None)
def _(c, w, h):
    c.arc(58, 76, 44, 0, 2*PI); outline_fill(c, '#343a4a')
    c.save(); c.translate(80, 34); c.rotate(0.6); rrect(c, -12, -10, 24, 22, 4); c.restore(); outline_fill(c, '#6b7280', 6)
    c.move_to(88, 26); c.curve_to(96, 12, 108, 18, 110, 8); c.set_source_rgba(*hexc(OUTLINE)); c.set_line_width(5); c.stroke()
    star_path(c, 112, 10, 12, 5, 6); fill(c, '#ffc93c')
    gloss(c, 40, 58, 12, 7, -0.7, 0.35)

@sprite("Timer", 128, 128, None)
def _(c, w, h):
    rrect(c, 54, 6, 20, 16, 4); outline_fill(c, '#e5484d', 6)
    c.arc(64, 72, 48, 0, 2*PI); outline_fill(c, '#e5484d'); c.arc(64, 72, 36, 0, 2*PI); fill(c, '#fffaf0')
    c.move_to(64, 72); c.line_to(64, 46); c.move_to(64, 72); c.line_to(82, 80)
    c.set_source_rgba(*hexc(OUTLINE)); c.set_line_width(7); c.set_line_cap(cairo.LINE_CAP_ROUND); c.stroke()
    c.arc(64, 72, 6, 0, 2*PI); fill(c, OUTLINE)

@sprite("Ticket", 128, 128, None)
def _(c, w, h):
    c.save(); c.translate(64, 64); c.rotate(-0.25); c.translate(-64, -64)
    c.move_to(12, 36); c.line_to(116, 36); c.line_to(116, 54); c.arc_negative(116, 64, 10, -PI/2, PI/2); c.line_to(116, 92); c.line_to(12, 92); c.line_to(12, 74); c.arc_negative(12, 64, 10, PI/2, -PI/2); c.close_path()
    outline_fill(c, '#f5b424')
    for y in range(42, 90, 10): c.rectangle(84, y, 4, 5); fill(c, OUTLINE)
    star_path(c, 48, 64, 18, 8); fill(c, '#fffaf0'); c.restore()

@sprite("Padlock_Gold", 128, 128, None)
def _(c, w, h):
    c.arc(64, 54, 28, PI, 2*PI); c.line_to(92, 64); c.move_to(36, 64); c.line_to(36, 54)
    c.set_source_rgba(*hexc(OUTLINE)); c.set_line_width(22); c.set_line_cap(cairo.LINE_CAP_ROUND); c.stroke()
    c.arc(64, 54, 28, PI, 2*PI); c.line_to(92, 64); c.move_to(36, 64); c.line_to(36, 54); c.set_source_rgba(*hexc('#9aa1ad')); c.set_line_width(12); c.stroke()
    rrect(c, 20, 58, 88, 62, 12); outline_fill(c, '#ffc93c')
    c.arc(64, 82, 9, 0, 2*PI); fill(c, OUTLINE); c.rectangle(60, 84, 8, 20); fill(c, OUTLINE)

@sprite("Lightbulb", 128, 128, None)
def _(c, w, h):
    c.move_to(46, 92); c.curve_to(46, 74, 22, 66, 22, 46); c.curve_to(22, 20, 44, 6, 64, 6); c.curve_to(84, 6, 106, 20, 106, 46); c.curve_to(106, 66, 82, 74, 82, 92); c.close_path()
    outline_fill(c, '#ffd23f'); gloss(c, 46, 34, 11, 7, -0.8, 0.6)
    rrect(c, 44, 92, 40, 26, 6); outline_fill(c, '#9aa1ad', 6)
    c.move_to(46, 104); c.line_to(82, 104); c.set_source_rgba(*hexc(OUTLINE)); c.set_line_width(4); c.stroke()

# ---------- v1.1 additions: controls ----------
def toggle_track(c, w, h, col):
    rrect(c, 0, 0, w, h, h/2); fill(c, OUTLINE); rrect(c, 4, 4, w-8, h-8, h/2-4); fill(c, col)
    rrect(c, 4, 4, w-8, 10, 6); fill(c, (0, 0, 0, 0.18))
SPRITES.append(("Toggle_Track_On", 112, 60, (30, 30, 30, 30), lambda c, w, h: toggle_track(c, w, h, PALETTE['green'])))
SPRITES.append(("Toggle_Track_Off", 112, 60, (30, 30, 30, 30), lambda c, w, h: toggle_track(c, w, h, '#4a5163')))
@sprite("Toggle_Knob", 60, 60, None)
def _(c, w, h):
    c.arc(30, 32, 26, 0, 2*PI); fill(c, OUTLINE); c.arc(30, 30, 22, 0, 2*PI); fill(c, '#ffffff'); c.arc(30, 34, 16, 0, PI); fill(c, (0, 0, 0, 0.06))
@sprite("Checkbox_Check", 72, 72, None)
def _(c, w, h):
    c.move_to(14, 38); c.line_to(30, 54); c.line_to(60, 16); c.set_line_cap(cairo.LINE_CAP_ROUND); c.set_line_join(cairo.LINE_JOIN_ROUND)
    c.set_source_rgba(*hexc(OUTLINE)); c.set_line_width(18); c.stroke_preserve(); c.set_source_rgba(*hexc(PALETTE['green'])); c.set_line_width(10); c.stroke()
@sprite("Radio_Off", 64, 64, None)
def _(c, w, h): c.arc(32, 32, 28, 0, 2*PI); fill(c, OUTLINE); c.arc(32, 32, 23, 0, 2*PI); fill(c, '#fffaf0')
@sprite("Radio_On", 64, 64, None)
def _(c, w, h):
    c.arc(32, 32, 28, 0, 2*PI); fill(c, OUTLINE); c.arc(32, 32, 23, 0, 2*PI); fill(c, '#fffaf0'); c.arc(32, 32, 13, 0, 2*PI); fill(c, PALETTE['blue'])
@sprite("Slider_Handle", 72, 72, None)
def _(c, w, h):
    c.arc(36, 38, 32, 0, 2*PI); fill(c, OUTLINE); c.arc(36, 36, 27, 0, 2*PI); fill(c, '#fffaf0'); c.arc(36, 36, 14, 0, 2*PI); fill(c, PALETTE['yellow'])
@sprite("Badge_Dot", 40, 40, None)
def _(c, w, h): c.arc(20, 20, 18, 0, 2*PI); fill(c, '#ffffff'); c.arc(20, 20, 14, 0, 2*PI); fill(c, PALETTE['red'])
@sprite("Badge_Count", 72, 48, (24, 24, 24, 24))
def _(c, w, h): rrect(c, 0, 0, w, h, 24); fill(c, '#ffffff'); rrect(c, 4, 4, w-8, h-8, 20); fill(c, PALETTE['red'])
def tab(c, w, h, face, line):
    c.new_sub_path(); c.arc(w-28, 28, 22, -PI/2, 0); c.line_to(w-6, h); c.line_to(6, h); c.arc(28, 28, 22, PI, 1.5*PI); c.close_path()
    c.set_source_rgba(*hexc(OUTLINE)); c.set_line_width(8); c.stroke_preserve(); fill(c, face)
    rrect(c, 14, 12, w-28, 14, 7); fill(c, (1, 1, 1, line))
SPRITES.append(("Tab_Active", 192, 80, (32, 8, 32, 32), lambda c, w, h: tab(c, w, h, '#f4ecdc', 0.6)))
SPRITES.append(("Tab_Inactive", 192, 80, (32, 8, 32, 32), lambda c, w, h: tab(c, w, h, '#9aa1ad', 0.2)))
@sprite("Input_Field", 192, 72, (28, 28, 28, 28))
def _(c, w, h):
    rrect(c, 0, 0, w, h, 20); fill(c, OUTLINE); rrect(c, 4, 4, w-8, h-8, 16); fill(c, '#ffffff'); rrect(c, 4, 4, w-8, 10, 8); fill(c, (0, 0, 0, 0.08))
def level_node(c, w, h, base, locked):
    c.arc(64, 68, 54, 0, 2*PI); fill(c, OUTLINE); c.arc(64, 68, 49, 0, 2*PI); fill(c, shade(base, -0.3)); c.arc(64, 62, 46, 0, 2*PI); fill(c, base)
    gloss(c, 46, 40, 16, 8, -0.5, 0.25)
    if locked:
        c.arc(64, 52, 14, PI, 2*PI); c.set_source_rgba(1, 1, 1, 1); c.set_line_width(8); c.stroke()
        rrect(c, 44, 52, 40, 30, 6); fill(c, '#ffffff')
SPRITES.append(("Level_Node", 128, 128, None, lambda c, w, h: level_node(c, w, h, PALETTE['blue'], False)))
SPRITES.append(("Level_Node_Done", 128, 128, None, lambda c, w, h: level_node(c, w, h, PALETTE['green'], False)))
SPRITES.append(("Level_Node_Locked", 128, 128, None, lambda c, w, h: level_node(c, w, h, PALETTE['grey'], True)))
@sprite("Speech_Bubble", 160, 128, None)
def _(c, w, h):
    rrect(c, 6, 6, 148, 92, 26); c.move_to(40, 94); c.line_to(30, 122); c.line_to(70, 96)
    c.set_line_join(cairo.LINE_JOIN_ROUND); c.set_source_rgba(*hexc(OUTLINE)); c.set_line_width(8); c.stroke_preserve(); fill(c, '#ffffff')
    rrect(c, 8, 8, 144, 88, 24); c.move_to(42, 92); c.line_to(32, 116); c.line_to(68, 94); c.close_path(); fill(c, '#ffffff')
@sprite("Spinner", 128, 128, None)
def _(c, w, h):
    for i in range(12):
        a = i*PI/6; c.move_to(64+30*math.cos(a), 64+30*math.sin(a)); c.line_to(64+52*math.cos(a), 64+52*math.sin(a))
        c.set_source_rgba(1, 1, 1, 0.15+0.85*i/11); c.set_line_width(12); c.set_line_cap(cairo.LINE_CAP_ROUND); c.stroke()
@sprite("Divider", 256, 12, (8, 0, 8, 0))
def _(c, w, h): rrect(c, 0, 2, w, 8, 4); fill(c, (0, 0, 0, 0.18))

# ---------- v1.1 additions: white icons ----------
@icon("Leaderboard")
def _(c, w, h):
    for x, y in [(36, 30), (12, 50), (60, 62)]: rrect(c, x, y, 24, 84-y, 4); fill_w(c)
    star_path(c, 48, 16, 11, 5); fill_w(c)
@icon("Mail")
def _(c, w, h):
    rrect(c, 10, 22, 76, 54, 8); c.set_source_rgba(1, 1, 1, 1); c.set_line_width(9); c.stroke()
    c.move_to(14, 28); c.line_to(48, 54); c.line_to(82, 28); stroke_w(c, 9)
@icon("Bell")
def _(c, w, h):
    c.move_to(14, 70); c.curve_to(24, 62, 24, 52, 24, 42); c.curve_to(24, 22, 36, 14, 48, 14); c.curve_to(60, 14, 72, 22, 72, 42); c.curve_to(72, 52, 72, 62, 82, 70); c.close_path(); fill_w(c)
    c.arc(48, 78, 9, 0, PI); fill_w(c); c.arc(48, 12, 6, 0, 2*PI); fill_w(c)
@icon("Calendar")
def _(c, w, h):
    rrect(c, 12, 18, 72, 66, 8); c.set_source_rgba(1, 1, 1, 1); c.set_line_width(9); c.stroke()
    c.rectangle(12, 18, 72, 20); fill_w(c); c.move_to(32, 10); c.line_to(32, 24); c.move_to(64, 10); c.line_to(64, 24); stroke_w(c, 8)
    for x in (30, 48, 66):
        for y in (52, 68): c.rectangle(x-5, y-5, 10, 10); fill_w(c)
@icon("Clock")
def _(c, w, h):
    c.arc(48, 48, 34, 0, 2*PI); stroke_w(c, 10); c.move_to(48, 28); c.line_to(48, 50); c.line_to(62, 60); stroke_w(c, 9)
@icon("Shield")
def _(c, w, h):
    c.move_to(48, 10); c.curve_to(62, 18, 74, 20, 82, 20); c.curve_to(82, 58, 70, 76, 48, 88); c.curve_to(26, 76, 14, 58, 14, 20); c.curve_to(22, 20, 34, 18, 48, 10); c.close_path(); fill_w(c)
@icon("Hint")
def _(c, w, h):
    c.move_to(36, 66); c.curve_to(36, 54, 18, 48, 18, 34); c.curve_to(18, 16, 34, 6, 48, 6); c.curve_to(62, 6, 78, 16, 78, 34); c.curve_to(78, 48, 60, 54, 60, 66); c.close_path(); fill_w(c)
    rrect(c, 34, 72, 28, 8, 3); fill_w(c); rrect(c, 38, 84, 20, 7, 3); fill_w(c)
@icon("Search")
def _(c, w, h): c.arc(40, 40, 24, 0, 2*PI); stroke_w(c, 11); c.move_to(58, 58); c.line_to(80, 80); stroke_w(c, 14)
@icon("Edit")
def _(c, w, h):
    c.move_to(62, 14); c.line_to(82, 34); c.line_to(36, 80); c.line_to(12, 84); c.line_to(16, 60); c.close_path(); fill_w(c)
@icon("Trash")
def _(c, w, h):
    c.move_to(14, 24); c.line_to(82, 24); stroke_w(c, 9); rrect(c, 36, 10, 24, 12, 4); fill_w(c)
    c.move_to(22, 32); c.line_to(74, 32); c.line_to(68, 86); c.line_to(28, 86); c.close_path(); fill_w(c)
@icon("Exit")
def _(c, w, h):
    c.move_to(46, 14); c.line_to(16, 14); c.line_to(16, 82); c.line_to(46, 82); stroke_w(c, 10)
    c.move_to(36, 48); c.line_to(80, 48); stroke_w(c, 10); c.move_to(64, 30); c.line_to(82, 48); c.line_to(64, 66); stroke_w(c, 10)
@icon("Video")
def _(c, w, h):
    rrect(c, 8, 24, 58, 48, 10); fill_w(c); c.move_to(70, 40); c.line_to(88, 28); c.line_to(88, 68); c.line_to(70, 56); c.close_path(); fill_w(c)
@icon("Globe")
def _(c, w, h):
    c.arc(48, 48, 36, 0, 2*PI); stroke_w(c, 8)
    c.save(); c.translate(48, 48); c.scale(0.45, 1); c.arc(0, 0, 36, 0, 2*PI); c.restore(); stroke_w(c, 7)
    c.move_to(12, 48); c.line_to(84, 48); stroke_w(c, 7)
@icon("Unlock")
def _(c, w, h):
    c.arc(30, 36, 16, PI, 2*PI); c.line_to(46, 44); stroke_w(c, 10)
    rrect(c, 30, 44, 56, 40, 8); fill_w(c)
@icon("ArrowUp")
def _(c, w, h): c.move_to(18, 58); c.line_to(48, 28); c.line_to(78, 58); stroke_w(c, 14)
@icon("ArrowDown")
def _(c, w, h): c.move_to(18, 38); c.line_to(48, 68); c.line_to(78, 38); stroke_w(c, 14)
@icon("Download")
def _(c, w, h):
    c.move_to(48, 10); c.line_to(48, 58); stroke_w(c, 11); c.move_to(28, 40); c.line_to(48, 60); c.line_to(68, 40); stroke_w(c, 11)
    c.move_to(14, 66); c.line_to(14, 82); c.line_to(82, 82); c.line_to(82, 66); stroke_w(c, 10)
@icon("Camera")
def _(c, w, h):
    rrect(c, 8, 26, 80, 56, 10); c.rectangle(32, 16, 32, 14); c.new_sub_path(); c.arc_negative(48, 54, 17, 2*PI, 0)
    c.set_fill_rule(cairo.FILL_RULE_EVEN_ODD); fill_w(c); c.set_fill_rule(cairo.FILL_RULE_WINDING); c.arc(48, 54, 9, 0, 2*PI); fill_w(c)
@icon("Chat")
def _(c, w, h):
    rrect(c, 10, 14, 76, 54, 16); fill_w(c); c.move_to(24, 62); c.line_to(20, 86); c.line_to(46, 64); c.close_path(); fill_w(c)
@icon("Flag")
def _(c, w, h):
    c.move_to(20, 10); c.line_to(20, 88); stroke_w(c, 9)
    c.move_to(24, 14); c.curve_to(44, 4, 56, 26, 80, 16); c.line_to(80, 52); c.curve_to(56, 62, 44, 40, 24, 50); c.close_path(); fill_w(c)
@icon("Coin")
def _(c, w, h): c.arc(48, 48, 36, 0, 2*PI); stroke_w(c, 9); star_path(c, 48, 49, 17, 8); fill_w(c)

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
W, H = 2048, 1024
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
