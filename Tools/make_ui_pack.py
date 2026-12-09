#!/usr/bin/env python3
"""
Generates DungeonRanger's UI/HUD asset pack ("Ranger's Iron"): blackened-iron frames with
antique-gold trim, ember accents and painted-glass orbs, in the spirit of action-RPG HUDs.
Everything is drawn from code (signed-distance shapes, seeded value noise), so the pack is
original and reproducible: same seed, same pixels.

Output: Assets/Resources/UI/RangerPack/*.png (straight alpha, sRGB). Textures are authored at
2x the size they are drawn in GUI units (PrototypeUITheme draws them at 0.5 scale).

Usage: python3 Tools/make_ui_pack.py
"""
import math
import os
import random
import struct
import zlib

SEED = 4127
OUT = os.path.join(os.path.dirname(__file__), "..", "Assets", "Resources", "UI", "RangerPack")

# ---------------------------------------------------------------- palette (sRGB 0..1)
IRON_DARK = (0.10, 0.10, 0.12)
IRON = (0.24, 0.24, 0.27)
IRON_LIGHT = (0.50, 0.50, 0.54)
GOLD_DARK = (0.42, 0.29, 0.10)
GOLD = (0.80, 0.62, 0.28)
GOLD_LIGHT = (1.00, 0.88, 0.55)
FILL = (0.085, 0.07, 0.06)
OUTLINE = (0.02, 0.02, 0.025)


def clamp(x, lo=0.0, hi=1.0):
    return lo if x < lo else hi if x > hi else x


def lerp(a, b, t):
    return a + (b - a) * t


def mix(c1, c2, t):
    return (lerp(c1[0], c2[0], t), lerp(c1[1], c2[1], t), lerp(c1[2], c2[2], t))


def smooth(e0, e1, x):
    t = clamp((x - e0) / (e1 - e0)) if e1 != e0 else (1.0 if x >= e1 else 0.0)
    return t * t * (3 - 2 * t)


# ---------------------------------------------------------------- noise
class Noise:
    def __init__(self, seed, cell):
        rng = random.Random(seed)
        self.cell = cell
        self.grid = [[rng.random() for _ in range(80)] for _ in range(80)]

    def __call__(self, x, y):
        gx, gy = x / self.cell, y / self.cell
        x0, y0 = int(math.floor(gx)), int(math.floor(gy))
        fx, fy = gx - x0, gy - y0
        fx, fy = fx * fx * (3 - 2 * fx), fy * fy * (3 - 2 * fy)
        g = self.grid
        a = g[y0 % 80][x0 % 80]
        b = g[y0 % 80][(x0 + 1) % 80]
        c = g[(y0 + 1) % 80][x0 % 80]
        d = g[(y0 + 1) % 80][(x0 + 1) % 80]
        return lerp(lerp(a, b, fx), lerp(c, d, fx), fy)


def fbm(noises, x, y):
    total, amp, norm = 0.0, 1.0, 0.0
    for n in noises:
        total += n(x, y) * amp
        norm += amp
        amp *= 0.5
    return total / norm


# ---------------------------------------------------------------- canvas
class Canvas:
    def __init__(self, w, h):
        self.w, self.h = w, h
        self.px = [[0.0, 0.0, 0.0, 0.0] for _ in range(w * h)]

    def blend(self, x, y, color, alpha):
        if alpha <= 0.0:
            return
        p = self.px[y * self.w + x]
        a = clamp(alpha)
        out_a = a + p[3] * (1 - a)
        if out_a <= 0:
            return
        for i in range(3):
            p[i] = (color[i] * a + p[i] * p[3] * (1 - a)) / out_a
        p[3] = out_a

    def paint(self, fn):
        """fn(x+0.5, y+0.5) -> (color, alpha) or None."""
        for y in range(self.h):
            for x in range(self.w):
                r = fn(x + 0.5, y + 0.5)
                if r is not None:
                    self.blend(x, y, r[0], r[1])

    def save(self, name):
        os.makedirs(OUT, exist_ok=True)
        raw = bytearray()
        for y in range(self.h):
            raw.append(0)
            for x in range(self.w):
                p = self.px[y * self.w + x]
                raw += bytes(int(round(clamp(v) * 255)) for v in p)
        def chunk(tag, data):
            c = struct.pack(">I", len(data)) + tag + data
            return c + struct.pack(">I", zlib.crc32(tag + data) & 0xFFFFFFFF)
        png = b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", struct.pack(">IIBBBBB", self.w, self.h, 8, 6, 0, 0, 0))
        png += chunk(b"IDAT", zlib.compress(bytes(raw), 9)) + chunk(b"IEND", b"")
        with open(os.path.join(OUT, name + ".png"), "wb") as f:
            f.write(png)
        print("wrote", name, self.w, "x", self.h)


# ---------------------------------------------------------------- shapes (signed distance, <0 inside)
def sd_round_rect(x, y, x0, y0, x1, y1, r):
    cx, cy = (x0 + x1) / 2, (y0 + y1) / 2
    hx, hy = (x1 - x0) / 2 - r, (y1 - y0) / 2 - r
    qx, qy = abs(x - cx) - hx, abs(y - cy) - hy
    outside = math.hypot(max(qx, 0), max(qy, 0))
    return outside + min(max(qx, qy), 0) - r


def sd_circle(x, y, cx, cy, r):
    return math.hypot(x - cx, y - cy) - r


def cover(d):
    """Antialiased coverage of a shape from its signed distance."""
    return clamp(0.5 - d)


def point_in_poly(x, y, pts):
    inside = False
    j = len(pts) - 1
    for i in range(len(pts)):
        xi, yi = pts[i]
        xj, yj = pts[j]
        if (yi > y) != (yj > y) and x < (xj - xi) * (y - yi) / (yj - yi + 1e-9) + xi:
            inside = not inside
        j = i
    return inside


def poly_cover(x, y, pts, ss=4):
    hits = 0
    for sy in range(ss):
        for sx in range(ss):
            if point_in_poly(x - 0.5 + (sx + 0.5) / ss, y - 0.5 + (sy + 0.5) / ss, pts):
                hits += 1
    return hits / (ss * ss)


# ---------------------------------------------------------------- materials
NOISE_FINE = [Noise(SEED + i, c) for i, c in enumerate((3.0, 1.5))]
NOISE_HAMMER = [Noise(SEED + 10 + i, c) for i, c in enumerate((9.0, 4.5, 2.2))]


def iron_at(x, y, depth, band, light_dir=(-0.7, -0.7)):
    """Beveled, hammered iron. depth = distance inside the band's outer edge, band = width."""
    n = fbm(NOISE_HAMMER, x, y)
    base = mix(IRON_DARK, IRON, 0.55 + 0.6 * (n - 0.5))
    t = depth / max(band, 1e-3)
    # rim light on the outer edge, shadow toward the inner edge
    rim = (1 - smooth(0.0, 0.25, t)) * 0.55
    inner = smooth(0.65, 1.0, t) * 0.5
    c = mix(base, IRON_LIGHT, rim)
    c = mix(c, IRON_DARK, inner)
    grain = (fbm(NOISE_FINE, x, y) - 0.5) * 0.08
    return (clamp(c[0] + grain), clamp(c[1] + grain), clamp(c[2] + grain * 1.1))


def gold_at(y, y0, y1, bright=0.0):
    t = clamp((y - y0) / max(y1 - y0, 1e-3))
    c = mix(GOLD_LIGHT, GOLD, smooth(0.0, 0.45, t))
    c = mix(c, GOLD_DARK, smooth(0.55, 1.0, t))
    return mix(c, GOLD_LIGHT, bright)


def stud(c, cx, cy, r, gold=True):
    def fn(x, y):
        d = sd_circle(x, y, cx, cy, r)
        a = cover(d)
        if a <= 0:
            return None
        # dome shading: light from top-left
        nx, ny = (x - cx) / r, (y - cy) / r
        z = math.sqrt(max(0.0, 1 - nx * nx - ny * ny))
        lit = clamp(0.35 + 0.65 * (-0.55 * nx - 0.6 * ny + 0.55 * z))
        lo, hi = (GOLD_DARK, GOLD_LIGHT) if gold else (IRON_DARK, IRON_LIGHT)
        col = mix(lo, hi, lit)
        spec = max(0.0, 1 - math.hypot(nx + 0.35, ny + 0.4) / 0.35) * 0.8
        col = mix(col, (1, 1, 0.92), spec)
        return col, a
    # dark socket ring first
    c.paint(lambda x, y: (OUTLINE, cover(sd_circle(x, y, cx, cy, r + 1.6)) * 0.85))
    c.paint(fn)


# ---------------------------------------------------------------- frames
def framed_box(w, h, radius, band, gold_w, gold_gap, fill_alpha, stud_r, stud_inset, fill_color=FILL,
               fill_top=None, gold_bright=0.0, inner_glow=None):
    c = Canvas(w, h)
    m = 1.0  # outer margin for the dark outline
    def fn(x, y):
        d_out = sd_round_rect(x, y, m, m, w - m, h - m, radius)
        a_out = cover(d_out + 1.2)  # outline slightly bigger
        if a_out <= 0:
            return None
        depth = -d_out
        # layers from outside in
        if depth < 0.6:
            return OUTLINE, a_out
        gi0 = band + gold_gap
        if depth < band:
            return iron_at(x, y, depth, band), 1.0
        if depth < gi0:
            return mix(IRON_DARK, OUTLINE, 0.5), 1.0
        if depth < gi0 + gold_w:
            # gold line, lit by its vertical position inside the line's thickness
            t = (depth - gi0) / gold_w
            col = mix(GOLD_LIGHT, GOLD_DARK, t) if y < h / 2 else mix(GOLD, GOLD_DARK, 0.3 + 0.7 * t)
            return mix(col, GOLD_LIGHT, gold_bright), 1.0
        # fill
        inner_d = depth - (gi0 + gold_w)
        top = fill_top if fill_top else fill_color
        base = mix(top, fill_color, clamp(y / h))
        n = (fbm(NOISE_HAMMER, x * 1.3, y * 1.3) - 0.5) * 0.05
        base = (clamp(base[0] + n), clamp(base[1] + n), clamp(base[2] + n))
        shadow = (1 - smooth(0.0, 10.0, inner_d)) * 0.55
        base = mix(base, OUTLINE, shadow)
        if inner_glow:
            g = (1 - smooth(0.0, inner_glow[1], inner_d)) * inner_glow[2]
            base = mix(base, inner_glow[0], g)
        return base, fill_alpha
    c.paint(fn)
    if stud_r > 0:
        for sx, sy in ((stud_inset, stud_inset), (w - stud_inset, stud_inset), (stud_inset, h - stud_inset), (w - stud_inset, h - stud_inset)):
            stud(c, sx, sy, stud_r)
    return c


def corner_filigree(c, size, reach, thick):
    """Small gold brackets hugging each corner (kept inside the 9-slice corner)."""
    w, h = c.w, c.h
    for fx, fy in ((0, 0), (1, 0), (0, 1), (1, 1)):
        ox = w - size if fx else size
        oy = h - size if fy else size
        sx = -1 if fx else 1
        sy = -1 if fy else 1
        pts_h = [(ox, oy), (ox + sx * reach, oy), (ox + sx * (reach - thick), oy + sy * thick), (ox, oy + sy * thick)]
        pts_v = [(ox, oy), (ox, oy + sy * reach), (ox + sx * thick, oy + sy * (reach - thick)), (ox + sx * thick, oy)]
        for pts in (pts_h, pts_v):
            xs = [p[0] for p in pts]
            ys = [p[1] for p in pts]
            x0, x1, y0, y1 = int(min(xs)) - 1, int(max(xs)) + 2, int(min(ys)) - 1, int(max(ys)) + 2
            for y in range(max(0, y0), min(h, y1)):
                for x in range(max(0, x0), min(w, x1)):
                    a = poly_cover(x + 0.5, y + 0.5, pts)
                    if a > 0:
                        c.blend(x, y, gold_at(y + 0.5, min(ys), max(ys)), a)


def make_panel():
    c = framed_box(128, 128, radius=14, band=15, gold_w=3, gold_gap=2, fill_alpha=0.95, stud_r=6.5, stud_inset=13)
    corner_filigree(c, 22, 16, 3)
    c.save("panel")


def make_plate():
    c = framed_box(64, 64, radius=9, band=7, gold_w=2, gold_gap=1, fill_alpha=0.9, stud_r=3.2, stud_inset=7)
    c.save("plate")


def make_buttons():
    leather_top, leather = (0.25, 0.18, 0.12), (0.11, 0.08, 0.06)
    ember_top, ember = (0.62, 0.22, 0.09), (0.26, 0.06, 0.03)
    specs = {
        "button": dict(fill_top=leather_top, fill_color=leather),
        "button_hover": dict(fill_top=(0.36, 0.26, 0.16), fill_color=(0.17, 0.12, 0.08), gold_bright=0.45,
                             inner_glow=((1.0, 0.75, 0.35), 22.0, 0.16)),
        "button_pressed": dict(fill_top=(0.07, 0.05, 0.04), fill_color=(0.16, 0.12, 0.08), gold_bright=0.1),
        "button_primary": dict(fill_top=ember_top, fill_color=ember, gold_bright=0.15),
        "button_primary_hover": dict(fill_top=(0.82, 0.33, 0.12), fill_color=(0.38, 0.09, 0.03), gold_bright=0.6,
                                     inner_glow=((1.0, 0.8, 0.4), 22.0, 0.2)),
        "button_disabled": dict(fill_top=(0.16, 0.16, 0.16), fill_color=(0.08, 0.08, 0.08)),
    }
    for name, spec in specs.items():
        c = framed_box(128, 56, radius=10, band=5, gold_w=2, gold_gap=1, fill_alpha=1.0, stud_r=0, stud_inset=0, **spec)
        c.save(name)


def make_slots():
    for name, bright, glow in (("slot", 0.0, None), ("slot_selected", 0.7, ((1.0, 0.72, 0.3), 18.0, 0.4))):
        c = framed_box(96, 96, radius=10, band=6, gold_w=2, gold_gap=1, fill_alpha=0.92, stud_r=0, stud_inset=0,
                       fill_top=(0.03, 0.03, 0.035), fill_color=(0.09, 0.075, 0.065), gold_bright=bright, inner_glow=glow)
        corner_filigree(c, 10, 14, 3)
        c.save(name)


def make_keycap():
    c = framed_box(40, 40, radius=7, band=3, gold_w=1.5, gold_gap=0.5, fill_alpha=1.0, stud_r=0, stud_inset=0,
                   fill_top=(0.2, 0.19, 0.2), fill_color=(0.08, 0.08, 0.09))
    c.save("keycap")


def make_bar():
    c = Canvas(64, 28)
    def fn(x, y):
        d = sd_round_rect(x, y, 1, 1, 63, 27, 8)
        a = cover(d + 1)
        if a <= 0:
            return None
        depth = -d
        if depth < 0.6:
            return OUTLINE, a
        if depth < 4:
            return iron_at(x, y, depth, 4), 1.0
        if depth < 5:
            return mix(GOLD_DARK, GOLD, 0.4 if y < 14 else 0.0), 1.0
        shade = 1 - smooth(0, 6, depth - 5)
        return mix((0.03, 0.025, 0.02), OUTLINE, shade), 1.0
    c.paint(fn)
    c.save("bar_frame")

    f = Canvas(16, 32)
    def fill(x, y):
        t = y / 32
        v = 1.0 - 0.45 * smooth(0.15, 1.0, t)
        hi = (1 - smooth(0.0, 0.22, t)) * 0.35
        v = clamp(v + hi)
        return (v, v, v), 1.0
    f.paint(fill)
    f.save("bar_fill")


def make_orb():
    size, cx, cy = 256, 128, 128
    r_hole, r_ring = 96, 124
    frame = Canvas(size, size)
    def ring(x, y):
        dist = math.hypot(x - cx, y - cy)
        if dist > r_ring + 1.5 or dist < r_hole - 1.5:
            return None
        a = cover(dist - r_ring) * cover(r_hole - dist)
        depth = r_ring - dist
        band = r_ring - r_hole
        ang = math.atan2(y - cy, x - cx)
        if depth < 1.0:
            return OUTLINE, a
        if depth < 4.0:
            return gold_at(-math.sin(ang), -1, 1), a
        if depth < band - 5:
            col = iron_at(x, y, depth - 4, band - 9)
            lit = 0.5 + 0.5 * (-math.cos(ang + 0.8))
            return mix(col, IRON_LIGHT, lit * 0.18), a
        if depth < band - 1.5:
            return gold_at(math.sin(ang), -1, 1), a
        return OUTLINE, a
    frame.paint(ring)
    for k in range(4):
        ang = math.radians(45 + 90 * k)
        stud(frame, cx + math.cos(ang) * (r_hole + r_ring) / 2, cy + math.sin(ang) * (r_hole + r_ring) / 2, 7)
    frame.save("orb_frame")

    rng = random.Random(SEED + 99)
    swirl = [Noise(SEED + 50 + i, c) for i, c in enumerate((22.0, 11.0, 5.0))]
    for name, deep, bright in (("orb_health", (0.32, 0.01, 0.02), (0.95, 0.18, 0.12)),
                               ("orb_empty", (0.03, 0.02, 0.025), (0.11, 0.08, 0.08))):
        orb = Canvas(size, size)
        def fn(x, y, deep=deep, bright=bright):
            d = sd_circle(x, y, cx, cy, r_hole + 2)
            a = cover(d)
            if a <= 0:
                return None
            nx, ny = (x - cx) / (r_hole + 2), (y - cy) / (r_hole + 2)
            z = math.sqrt(max(0.0, 1 - nx * nx - ny * ny))
            lit = clamp(0.25 + 0.75 * (0.25 * -nx + 0.45 * -ny + 0.6 * z))
            n = fbm(swirl, x + 30 * math.sin(y / 40), y)
            col = mix(deep, bright, clamp(lit * 0.85 + (n - 0.5) * 0.5))
            rim = smooth(0.75, 1.0, math.hypot(nx, ny))
            col = mix(col, OUTLINE, rim * 0.6)
            return col, a
        orb.paint(fn)
        orb.save(name)

    glass = Canvas(size, size)
    def gl(x, y):
        d = sd_circle(x, y, cx, cy, r_hole + 2)
        if d > 0:
            return None
        # crescent highlight upper-left
        h1 = sd_circle(x, y, cx - 22, cy - 30, 70)
        h2 = sd_circle(x, y, cx - 4, cy - 6, 78)
        cres = clamp(-h1 / 30) * clamp(h2 / 18)
        spot = max(0.0, 1 - math.hypot(x - (cx - 40), y - (cy - 48)) / 16)
        a = cres * 0.5 + spot * 0.75
        return (1, 0.97, 0.92), a
    glass.paint(gl)
    glass.save("orb_glass")


def make_banner():
    w, h = 256, 64
    c = Canvas(w, h)
    tip = 30
    outer = [(0, h / 2), (tip, 4), (w - tip, 4), (w, h / 2), (w - tip, h - 4), (tip, h - 4)]
    inner = [(7, h / 2), (tip + 3, 9), (w - tip - 3, 9), (w - 7, h / 2), (w - tip - 3, h - 9), (tip + 3, h - 9)]
    core = [(12, h / 2), (tip + 5, 12), (w - tip - 5, 12), (w - 12, h / 2), (w - tip - 5, h - 12), (tip + 5, h - 12)]
    for y in range(h):
        for x in range(w):
            px, py = x + 0.5, y + 0.5
            a = poly_cover(px, py, outer, 3)
            if a <= 0:
                continue
            c.blend(x, y, OUTLINE, a)
            g = poly_cover(px, py, inner, 3)
            if g > 0:
                c.blend(x, y, gold_at(py, 9, h - 9), g)
            k = poly_cover(px, py, core, 3)
            if k > 0:
                t = py / h
                col = mix((0.2, 0.06, 0.04), (0.08, 0.025, 0.02), t)
                n = (fbm(NOISE_HAMMER, px, py) - 0.5) * 0.06
                c.blend(x, y, (clamp(col[0] + n), clamp(col[1] + n), clamp(col[2] + n)), k)
    c.save("banner")


def make_divider():
    w, h = 256, 20
    c = Canvas(w, h)
    cx, cy = w / 2, h / 2
    def fn(x, y):
        fade = clamp(1 - abs(x - cx) / (w / 2)) ** 0.6
        line = cover(abs(y - cy) - 1.2) * fade
        dia = poly_cover(x, y, [(cx, cy - 8), (cx + 12, cy), (cx, cy + 8), (cx - 12, cy)], 3)
        a = max(line, dia)
        if a <= 0:
            return None
        return gold_at(y, cy - 8, cy + 8), a
    c.paint(fn)
    c.save("divider")


def make_glow():
    c = Canvas(128, 128)
    c.paint(lambda x, y: ((1, 1, 1), math.exp(-((x - 64) ** 2 + (y - 64) ** 2) / (2 * 22.0 ** 2))))
    c.save("glow")
    v = Canvas(256, 256)
    def vig(x, y):
        nx, ny = (x - 128) / 128, (y - 128) / 128
        d = math.hypot(nx * 0.9, ny)
        return OUTLINE, smooth(0.45, 1.25, d) * 0.95
    v.paint(vig)
    v.save("vignette")


# ---------------------------------------------------------------- glyphs (parchment with dark outline)
PARCH = (0.96, 0.89, 0.72)


def glyph(name, polys=(), circles=(), rings=(), bars=(), holes=()):
    s = 64
    c = Canvas(s, s)
    def inside(x, y):
        a = 0.0
        for p in polys:
            a = max(a, poly_cover(x, y, p, 3))
        for (cx, cy, r) in circles:
            a = max(a, cover(sd_circle(x, y, cx, cy, r)))
        for (cx, cy, r, t) in rings:
            a = max(a, cover(abs(math.hypot(x - cx, y - cy) - r) - t))
        for (x0, y0, x1, y1, r) in bars:
            a = max(a, cover(sd_round_rect(x, y, x0, y0, x1, y1, r)))
        for p in holes:
            a = min(a, 1 - poly_cover(x, y, p, 3))
        return a
    cov = [[inside(x + 0.5, y + 0.5) for x in range(s)] for y in range(s)]
    for y in range(s):
        for x in range(s):
            o = 0.0
            for dy in range(-3, 4):
                for dx in range(-3, 4):
                    if dx * dx + dy * dy <= 9 and 0 <= x + dx < s and 0 <= y + dy < s:
                        o = max(o, cov[y + dy][x + dx])
            if o > 0:
                c.blend(x, y, OUTLINE, o * 0.9)
            if cov[y][x] > 0:
                col = mix(PARCH, (0.78, 0.62, 0.36), y / s)
                c.blend(x, y, col, cov[y][x])
    c.save("glyph_" + name)


def make_glyphs():
    chev = lambda ox: [(ox, 14), (ox + 12, 14), (ox + 26, 32), (ox + 12, 50), (ox, 50), (ox + 14, 32)]
    glyph("dash", polys=[chev(10), chev(28)])
    glyph("bag", polys=[[(20, 24), (44, 24), (52, 50), (46, 56), (18, 56), (12, 50)]],
          bars=[(24, 14, 40, 26, 4)], rings=[(32, 13, 6, 2)])
    star = []
    for i in range(10):
        r = 24 if i % 2 == 0 else 10
        ang = -math.pi / 2 + i * math.pi / 5
        star.append((32 + r * math.cos(ang), 34 + r * math.sin(ang)))
    glyph("star", polys=[star])
    # recurve bow: a thick arc (left) with a taut string and a nocked arrow
    arc = []
    for i in range(25):
        ang = math.radians(-70 + 140 * i / 24)
        arc.append((40 - 26 * math.cos(ang), 32 + 26 * math.sin(ang)))
    for i in range(24, -1, -1):
        ang = math.radians(-70 + 140 * i / 24)
        arc.append((40 - 20 * math.cos(ang), 32 + 20 * math.sin(ang)))
    string = [(30.2, 7.5), (32.2, 7.5), (32.2, 56.5), (30.2, 56.5)]
    arrow = [(14, 30.5), (50, 30.5), (50, 33.5), (14, 33.5)]
    head = [(48, 26), (58, 32), (48, 38)]
    glyph("bow", polys=[arc, string, arrow, head])
    glyph("pause", bars=[(18, 14, 28, 50, 3), (36, 14, 46, 50, 3)])
    glyph("menu", bars=[(14, 16, 50, 23, 3), (14, 29, 50, 36, 3), (14, 42, 50, 49, 3)])
    # a sword pointing up-right: blade, crossguard, grip, pommel
    blade = [(44, 10), (54, 10), (54, 20), (30, 44), (20, 34)]
    guard = [(12, 34), (18, 28), (36, 46), (30, 52)]
    grip = [(16, 44), (22, 50), (14, 58), (8, 52)]
    glyph("sword", polys=[blade, guard, grip], circles=[(9, 57, 4)])
    eye = lambda cx: [(cx - 6, 26), (cx + 6, 26), (cx + 5, 34), (cx - 5, 34)]
    glyph("skull", circles=[(32, 28, 18)], bars=[(21, 36, 43, 54, 4)],
          holes=[eye(25), eye(39), [(32, 37), (35, 43), (29, 43)], [(27, 46), (29, 46), (29, 54), (27, 54)], [(35, 46), (37, 46), (37, 54), (35, 54)]])


def main():
    make_panel()
    make_plate()
    make_buttons()
    make_slots()
    make_keycap()
    make_bar()
    make_orb()
    make_banner()
    make_divider()
    make_glow()
    make_glyphs()


if __name__ == "__main__":
    main()
