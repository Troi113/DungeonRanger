#!/usr/bin/env python3
"""
Generates "Ranger Carved", the game's original typeface (Regular + Bold TTF).

Every glyph is a skeleton of pen strokes drawn with a slanted broad nib (thick/thin
contrast like a chisel-cut inscription), plus wedge serifs on stem ends. Stroke hulls
are unioned with skia-pathops and written with fontTools.

  pip install fonttools skia-pathops
  python3 Tools/make_font.py            -> Assets/Resources/UI/Fonts/RangerCarved-*.ttf
"""
import math
import os
import sys

import pathops
from fontTools.fontBuilder import FontBuilder
from fontTools.pens.ttGlyphPen import TTGlyphPen

OUT = os.path.join(os.path.dirname(__file__), "..", "Assets", "Resources", "UI", "Fonts")
CAP, XH, ASC, DESC = 700, 480, 740, -220
NIB_ANGLE = math.radians(32)
FACET = 22.5        # degrees per straight facet on curves
CONDENSE = 0.84     # horizontal squeeze of every skeleton


# ---------- skeleton helpers ----------
def L(*pts):
    return {"pts": [tuple(map(float, p)) for p in pts], "serif": True}


def A(cx, cy, rx, ry, a0, a1, serif=False):
    steps = max(2, round(abs(a1 - a0) / FACET))  # faceted curves read as chisel cuts
    pts = []
    for i in range(steps + 1):
        a = math.radians(a0 + (a1 - a0) * i / steps)
        pts.append((cx + rx * math.cos(a), cy + ry * math.sin(a)))
    return {"pts": pts, "serif": serif}


def J(*parts):
    """Join strokes into one continuous stroke (serifs follow the ends' own flags)."""
    pts = []
    for p in parts:
        pts.extend(p["pts"] if not pts or p["pts"][0] != pts[-1] else p["pts"][1:])
    return {"pts": pts, "serif": parts[0]["serif"] or parts[-1]["serif"]}


def O(cx, cy, rx, ry):
    return A(cx, cy, rx, ry, 90, 450)


def DOT(x, y):
    return {"pts": [(x, y - 22.0), (x, y + 22.0)], "serif": False}


def scale(strokes, sx, sy, dx=0.0, dy=0.0):
    return [{"pts": [(x * sx + dx, y * sy + dy) for x, y in s["pts"]], "serif": s["serif"]} for s in strokes]


# ---------- glyph skeletons ----------
G = {}
# Capitals
G["A"] = [L((0, 0), (290, CAP), (580, 0)), L((130, 230), (450, 230))]
G["A"][1]["serif"] = False
G["B"] = [L((0, 0), (0, CAP)), J(L((0, CAP), (300, CAP)), A(300, 535, 175, 165, 90, -90), L((300, 370), (0, 370))),
          J(L((0, 370), (320, 370)), A(320, 185, 200, 185, 90, -90), L((320, 0), (0, 0)))]
G["C"] = [A(320, 350, 310, 350, 48, 312)]
G["D"] = [L((0, 0), (0, CAP)), J(L((0, CAP), (230, CAP)), A(230, 350, 340, 350, 90, -90), L((230, 0), (0, 0)))]
G["E"] = [L((0, 0), (0, CAP)), L((0, CAP), (470, CAP)), L((0, 370), (380, 370)), L((0, 0), (490, 0))]
G["F"] = [L((0, 0), (0, CAP)), L((0, CAP), (470, CAP)), L((0, 370), (380, 370))]
G["G"] = [J(A(320, 350, 310, 350, 48, 340), L((611, 290), (611, 40))), L((380, 290), (611, 290))]
G["G"][1]["serif"] = False
G["H"] = [L((0, 0), (0, CAP)), L((540, 0), (540, CAP)), L((0, 370), (540, 370))]
G["H"][2]["serif"] = False
G["I"] = [L((0, 0), (0, CAP))]
G["J"] = [J(L((380, CAP), (380, 190)), A(200, 190, 180, 190, 0, -180))]
G["K"] = [L((0, 0), (0, CAP)), L((500, CAP), (0, 290)), L((170, 420), (530, 0))]
G["K"][1]["serif"] = True
G["L"] = [L((0, 0), (0, CAP)), L((0, 0), (470, 0))]
G["M"] = [L((0, 0), (40, CAP), (330, 120), (620, CAP), (660, 0))]
G["N"] = [L((0, 0), (0, CAP), (540, 0), (540, CAP))]
G["O"] = [O(340, 350, 340, 350)]
G["P"] = [L((0, 0), (0, CAP)), J(L((0, CAP), (300, CAP)), A(300, 520, 190, 180, 90, -90), L((300, 340), (0, 340)))]
G["Q"] = [O(340, 350, 340, 350), L((360, 140), (700, -150))]
G["R"] = [L((0, 0), (0, CAP)), J(L((0, CAP), (300, CAP)), A(300, 525, 190, 175, 90, -90), L((300, 350), (0, 350))),
          L((230, 350), (560, 0))]
G["S"] = [J(A(280, 530, 250, 170, 25, 270), A(280, 180, 270, 180, 90, -155))]
G["T"] = [L((0, CAP), (580, CAP)), L((290, CAP), (290, 0))]
G["T"][0]["serif"] = False
G["U"] = [J(L((0, CAP), (0, 260)), A(290, 260, 290, 260, 180, 360), L((580, 260), (580, CAP)))]
G["V"] = [L((0, CAP), (290, 0), (580, CAP))]
G["W"] = [L((0, CAP), (190, 0), (380, 560), (570, 0), (760, CAP))]
G["X"] = [L((0, CAP), (560, 0)), L((560, CAP), (0, 0))]
G["Y"] = [L((0, CAP), (290, 360), (580, CAP)), L((290, 360), (290, 0))]
G["Z"] = [L((20, CAP), (530, CAP), (0, 0), (550, 0))]
G["Z"][0]["serif"] = False

# Lowercase
G["a"] = [O(215, 240, 215, 240), L((430, XH), (430, 0))]
G["b"] = [L((0, ASC), (0, 0)), O(240, 240, 240, 240)]
G["c"] = [A(240, 240, 235, 240, 45, 315)]
G["d"] = [O(230, 240, 230, 240), L((470, ASC), (470, 0))]
G["e"] = [J(L((8, 250), (470, 250)), A(240, 240, 232, 240, 3, 318))]
G["e"][0]["serif"] = False
G["f"] = [J(A(300, 590, 130, 150, 30, 180), L((170, 590), (170, 0))), L((40, XH), (330, XH))]
G["f"][1]["serif"] = False
G["g"] = [O(220, 250, 215, 230), J(L((435, XH), (435, -40)), A(225, -40, 210, 170, 0, -165))]
G["h"] = [L((0, ASC), (0, 0)), J(A(225, 280, 225, 200, 180, 0), L((450, 280), (450, 0)))]
G["i"] = [L((0, XH), (0, 0)), DOT(0, 640)]
G["j"] = [J(L((120, XH), (120, -70)), A(0, -70, 120, 140, 0, -160)), DOT(120, 640)]
G["k"] = [L((0, ASC), (0, 0)), L((380, XH), (0, 170)), L((130, 280), (410, 0))]
G["l"] = [L((0, ASC), (0, 0))]
G["m"] = [L((0, XH), (0, 0)), J(A(175, 300, 175, 180, 180, 0), L((350, 300), (350, 0))),
          J(A(525, 300, 175, 180, 180, 0), L((700, 300), (700, 0)))]
G["n"] = [L((0, XH), (0, 0)), J(A(225, 280, 225, 200, 180, 0), L((450, 280), (450, 0)))]
G["o"] = [O(240, 240, 240, 240)]
G["p"] = [L((0, XH), (0, DESC)), O(240, 240, 240, 240)]
G["q"] = [O(230, 240, 230, 240), L((470, XH), (470, DESC))]
G["r"] = [L((0, XH), (0, 0)), A(210, 290, 210, 180, 180, 55)]
G["s"] = scale(G["S"], 0.8, XH / CAP)
G["t"] = [J(L((150, 640), (150, 100)), A(270, 100, 120, 100, 180, 320)), L((20, XH), (330, XH))]
G["t"][1]["serif"] = False
G["u"] = [J(L((0, XH), (0, 210)), A(215, 210, 215, 210, 180, 360)), L((430, XH), (430, 0))]
G["v"] = [L((0, XH), (240, 0), (480, XH))]
G["w"] = [L((0, XH), (160, 0), (320, 390), (480, 0), (640, XH))]
G["x"] = [L((0, XH), (460, 0)), L((460, XH), (0, 0))]
G["y"] = [L((0, XH), (240, 0)), L((480, XH), (150, DESC))]
G["z"] = [L((20, XH), (440, XH), (0, 0), (460, 0))]
G["z"][0]["serif"] = False

# Figures
G["0"] = [O(280, 350, 280, 350)]
G["1"] = [L((90, 560), (270, CAP), (270, 0))]
G["2"] = [J(A(270, 490, 245, 210, 160, -28), L((486, 391), (0, 0), (530, 0)))]
G["3"] = [J(A(260, 530, 230, 170, 160, -90), A(270, 190, 270, 190, 90, -160))]
G["4"] = [L((390, 0), (390, CAP), (0, 210), (560, 210))]
G["4"][0]["serif"] = True
G["5"] = [J(L((490, CAP), (90, CAP), (70, 400)), A(270, 220, 270, 220, 138, -155))]
G["6"] = [O(280, 230, 270, 230), L((15, 250), (130, 560), (430, CAP))]
G["6"][1]["serif"] = False
G["7"] = [L((0, CAP), (550, CAP), (190, 0))]
G["8"] = [O(280, 530, 220, 170), O(280, 190, 270, 190)]
G["9"] = [O(280, 470, 270, 230), L((545, 450), (430, 140), (130, 0))]
G["9"][1]["serif"] = False

# Punctuation and symbols
G["."] = [DOT(0, 22)]
G[","] = [L((40, 40), (0, -130))]
G[":"] = [DOT(0, 22), DOT(0, 400)]
G[";"] = [L((40, 40), (0, -130)), DOT(40, 400)]
G["!"] = [L((0, CAP), (0, 200)), DOT(0, 22)]
G["?"] = [J(A(230, 520, 230, 180, 160, -70), L((309, 351), (230, 200))), DOT(230, 22)]
G["'"] = [{"pts": [(0, CAP), (0, 520)], "serif": False}]
G['"'] = [{"pts": [(0, CAP), (0, 520)], "serif": False}, {"pts": [(150, CAP), (150, 520)], "serif": False}]
G["-"] = [{"pts": [(0, 270), (260, 270)], "serif": False}]
G["–"] = [{"pts": [(0, 270), (500, 270)], "serif": False}]
G["—"] = [{"pts": [(0, 270), (900, 270)], "serif": False}]
G["_"] = [{"pts": [(0, -60), (520, -60)], "serif": False}]
G["+"] = [{"pts": [(0, 300), (420, 300)], "serif": False}, {"pts": [(210, 90), (210, 510)], "serif": False}]
G["="] = [{"pts": [(0, 380), (420, 380)], "serif": False}, {"pts": [(0, 200), (420, 200)], "serif": False}]
G["/"] = [{"pts": [(0, -80), (380, ASC)], "serif": False}]
G["\\"] = [{"pts": [(380, -80), (0, ASC)], "serif": False}]
G["("] = [A(300, 320, 260, 450, 112, 248)]
G[")"] = [A(-60, 320, 260, 450, 68, -68)]
G["["] = [{"pts": [(200, ASC), (0, ASC), (0, -100), (200, -100)], "serif": False}]
G["]"] = [{"pts": [(0, ASC), (200, ASC), (200, -100), (0, -100)], "serif": False}]
G["<"] = [{"pts": [(420, 520), (0, 300), (420, 80)], "serif": False}]
G[">"] = [{"pts": [(0, 520), (420, 300), (0, 80)], "serif": False}]
G["*"] = [{"pts": [(150, CAP), (150, 420)], "serif": False}, {"pts": [(20, 630), (280, 490)], "serif": False},
          {"pts": [(20, 490), (280, 630)], "serif": False}]
G["#"] = [{"pts": [(160, 0), (260, CAP)], "serif": False}, {"pts": [(380, 0), (480, CAP)], "serif": False},
          {"pts": [(40, 470), (580, 470)], "serif": False}, {"pts": [(10, 230), (550, 230)], "serif": False}]
G["%"] = [O(110, 560, 110, 140), O(470, 140, 110, 140), {"pts": [(0, 0), (580, CAP)], "serif": False}]
G["&"] = [{"pts": [(560, 0), (140, 520)] + A(250, 580, 120, 120, 200, -20)["pts"] + [(150, 340)]
           + A(240, 180, 240, 180, 145, 360)["pts"][1:] + [(560, 300)], "serif": False}]
G["$"] = scale(G["S"], 0.8, 0.86, 0, 50) + [{"pts": [(224, -60), (224, 760)], "serif": False}]
G["@"] = [O(330, 300, 180, 190), A(330, 300, 330, 400, 0, 330), {"pts": [(510, 480), (510, 140), (620, 120)], "serif": False}]
G["·"] = [DOT(0, 330)]
G["•"] = [{"pts": [(0, 300), (60, 360)], "serif": False}, {"pts": [(60, 300), (0, 360)], "serif": False}]
G["×"] = [{"pts": [(0, 90), (360, 450)], "serif": False}, {"pts": [(360, 90), (0, 450)], "serif": False}]
G["°"] = [O(110, 600, 100, 100)]
G["…"] = [DOT(0, 22), DOT(200, 22), DOT(400, 22)]
G["’"] = G[","] and [L((40, CAP), (0, 520))]
G["‘"] = [L((0, 520), (40, CAP))]
G["“"] = [L((0, 520), (40, CAP)), L((160, 520), (200, CAP))]
G["”"] = [L((40, CAP), (0, 520)), L((200, CAP), (160, 520))]
G["|"] = [{"pts": [(0, -120), (0, ASC)], "serif": False}]
G["~"] = [{"pts": A(110, 260, 110, 60, 180, 0)["pts"] + A(330, 260, 110, 60, 180, 360)["pts"][1:], "serif": False}]
G["^"] = [{"pts": [(0, 420), (200, CAP), (400, 420)], "serif": False}]
G["{"] = [{"pts": [(220, ASC), (110, ASC - 60), (110, 370), (0, 320), (110, 270), (110, -40), (220, -100)], "serif": False}]
G["}"] = [{"pts": [(0, ASC), (110, ASC - 60), (110, 370), (220, 320), (110, 270), (110, -40), (0, -100)], "serif": False}]


# ---------- outline construction ----------
def hull(points):
    pts = sorted(set(points))
    if len(pts) <= 2:
        return pts

    def cross(o, a, b):
        return (a[0] - o[0]) * (b[1] - o[1]) - (a[1] - o[1]) * (b[0] - o[0])

    lower, upper = [], []
    for p in pts:
        while len(lower) >= 2 and cross(lower[-2], lower[-1], p) <= 0:
            lower.pop()
        lower.append(p)
    for p in reversed(pts):
        while len(upper) >= 2 and cross(upper[-2], upper[-1], p) <= 0:
            upper.pop()
        upper.append(p)
    return lower[:-1] + upper[:-1]


def add_poly(path, poly):
    if len(poly) < 3:
        return
    area = sum(a[0] * b[1] - b[0] * a[1] for a, b in zip(poly, poly[1:] + poly[:1]))
    if area < 0:
        poly = poly[::-1]  # one winding for every piece, so overlaps union instead of cancelling
    pen = path.getPen()
    pen.moveTo(poly[0])
    for p in poly[1:]:
        pen.lineTo(p)
    pen.closePath()


def glyph_path(strokes, nib_w, nib_h, serif_len):
    strokes = scale(strokes, CONDENSE, 1.0)
    ux, uy = math.cos(NIB_ANGLE), math.sin(NIB_ANGLE)
    vx, vy = -uy, ux
    corners = [(sx * nib_w / 2 * ux + sy * nib_h / 2 * vx, sx * nib_w / 2 * uy + sy * nib_h / 2 * vy)
               for sx in (-1, 1) for sy in (-1, 1)]
    path = pathops.Path()
    for stroke in strokes:
        pts = stroke["pts"]
        segs = list(zip(pts, pts[1:])) or [(pts[0], pts[0])]
        for a, b in segs:
            add_poly(path, hull([(a[0] + cx, a[1] + cy) for cx, cy in corners] + [(b[0] + cx, b[1] + cy) for cx, cy in corners]))
        if stroke["serif"] and len(pts) >= 2:
            for end, nxt in ((pts[0], pts[1]), (pts[-1], pts[-2])):
                dx, dy = nxt[0] - end[0], nxt[1] - end[1]
                if abs(dy) < 1 or abs(dx) > 0.65 * abs(dy):
                    continue
                d = 1 if dy > 0 else -1           # direction into the stem
                edge = end[1] - d * nib_h * 0.6   # outer edge of the stroke end
                t = nib_h * 0.75
                add_poly(path, [(end[0] - serif_len, edge), (end[0] + serif_len, edge),
                                (end[0] + serif_len * 0.45, edge + d * t), (end[0] + nib_w * 0.18, edge + d * t * 5.0),
                                (end[0] - nib_w * 0.18, edge + d * t * 5.0), (end[0] - serif_len * 0.45, edge + d * t)])
    path.simplify(fix_winding=True)
    return path


CHAR_NAMES = {" ": "space"}


def glyph_name(ch):
    if ch in CHAR_NAMES:
        return CHAR_NAMES[ch]
    if ch.isalnum() and ch.isascii():
        return ch if not ch.isdigit() else "digit" + ch
    return "uni%04X" % ord(ch)


def build(style, nib_w, nib_h, serif_len, track):
    glyph_order = [".notdef", "space"]
    cmap = {32: "space"}
    glyphs, metrics = {}, {}

    pen = TTGlyphPen(None)
    glyphs[".notdef"] = pen.glyph()
    metrics[".notdef"] = (500, 0)
    glyphs["space"] = TTGlyphPen(None).glyph()
    metrics["space"] = (int(260 + track), 0)

    for ch, strokes in G.items():
        name = glyph_name(ch)
        path = glyph_path(strokes, nib_w, nib_h, serif_len)
        xmin, ymin, xmax, ymax = path.bounds
        lsb = 40 + track / 2
        shift = lsb - xmin
        tpen = TTGlyphPen(None)
        moved = pathops.Path()
        path.draw(_Offset(moved.getPen(), shift))
        moved.draw(tpen)
        glyphs[name] = tpen.glyph()
        metrics[name] = (int(round(xmax - xmin + 2 * lsb)), int(round(lsb)))
        glyph_order.append(name)
        cmap[ord(ch)] = name

    fb = FontBuilder(1000, isTTF=True)
    fb.setupGlyphOrder(glyph_order)
    fb.setupCharacterMap(cmap)
    fb.setupGlyf(glyphs)
    fb.setupHorizontalMetrics(metrics)
    fb.setupHorizontalHeader(ascent=860, descent=-260)
    family = "Ranger Carved"
    fb.setupNameTable({"familyName": family, "styleName": style,
                       "uniqueFontIdentifier": f"RangerCarved-{style}", "fullName": f"{family} {style}",
                       "psName": f"RangerCarved-{style}", "version": "Version 1.0",
                       "copyright": "Original typeface generated for DungeonRanger by Tools/make_font.py"})
    fb.setupOS2(sTypoAscender=860, sTypoDescender=-260, sTypoLineGap=0, usWinAscent=900, usWinDescent=300,
                sxHeight=XH, sCapHeight=CAP, usWeightClass=700 if style == "Bold" else 400,
                fsSelection=0x20 if style == "Bold" else 0x40, achVendID="DGRN")
    fb.setupPost()
    fb.setupHead(unitsPerEm=1000, macStyle=1 if style == "Bold" else 0)
    os.makedirs(OUT, exist_ok=True)
    out = os.path.join(OUT, f"RangerCarved-{style}.ttf")
    fb.save(out)
    print("wrote", os.path.relpath(out), len(glyph_order), "glyphs")


class _Offset:
    def __init__(self, pen, dx):
        self.pen, self.dx = pen, dx

    def moveTo(self, p): self.pen.moveTo((p[0] + self.dx, p[1]))
    def lineTo(self, p): self.pen.lineTo((p[0] + self.dx, p[1]))
    def curveTo(self, *ps): self.pen.curveTo(*[(p[0] + self.dx, p[1]) for p in ps])
    def qCurveTo(self, *ps): self.pen.qCurveTo(*[(p[0] + self.dx, p[1]) if p else p for p in ps])
    def closePath(self): self.pen.closePath()
    def endPath(self): self.pen.endPath()


if __name__ == "__main__":
    build("Regular", nib_w=118, nib_h=20, serif_len=78, track=24)
    build("Bold", nib_w=160, nib_h=30, serif_len=100, track=34)
