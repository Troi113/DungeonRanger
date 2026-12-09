#!/usr/bin/env python3
"""
Generates the DungeonRanger wordmark and the application icon from the Ranger Carved typeface.

Wordmark: beveled, worn bronze letters with a blackened-iron rim and a fire glow behind
(heavy, forged metal title in the spirit of classic dark-fantasy / demon-shooter logos; original art).
Icon: an iron medallion with a gold rim, a dungeon arch, a drawn bow and an ember glow.

  pip install numpy pillow
  python3 Tools/make_font.py && python3 Tools/make_logo.py
"""
import math
import os

import numpy as np
from PIL import Image, ImageChops, ImageDraw, ImageFilter, ImageFont

ROOT = os.path.join(os.path.dirname(__file__), "..")
FONT = os.path.join(ROOT, "Assets", "Resources", "UI", "Fonts", "RangerCarved-Bold.ttf")
OUT = os.path.join(ROOT, "Assets", "Resources", "UI", "Logo")
ICON_OUT = os.path.join(ROOT, "Assets", "Art", "Icon")
ART_OUT = os.path.join(ROOT, "Assets", "Art", "Logo")
RNG = np.random.default_rng(4127)


# ---------- helpers ----------
def blur(a, r):
    img = Image.fromarray(np.clip(a * 255, 0, 255).astype(np.uint8))
    return np.asarray(img.filter(ImageFilter.GaussianBlur(r)), dtype=np.float32) / 255.0


def grow(a, r):
    img = Image.fromarray(np.clip(a * 255, 0, 255).astype(np.uint8))
    size = r * 2 + 1
    return np.asarray(img.filter(ImageFilter.MaxFilter(size)), dtype=np.float32) / 255.0


def noise(h, w, scale, octaves=4):
    total = np.zeros((h, w), np.float32)
    amp, norm = 1.0, 0.0
    for o in range(octaves):
        s = max(1, int(scale / (2 ** o)))
        small = RNG.random((h // s + 2, w // s + 2)).astype(np.float32)
        img = Image.fromarray((small * 255).astype(np.uint8)).resize((w + s * 2, h + s * 2), Image.BICUBIC)
        total += amp * np.asarray(img, np.float32)[:h, :w] / 255.0
        norm += amp
        amp *= 0.5
    return total / norm


def ramp(t, stops):
    t = np.clip(t, 0, 1)
    xs = np.array([s[0] for s in stops], np.float32)
    out = np.zeros(t.shape + (3,), np.float32)
    for c in range(3):
        out[..., c] = np.interp(t, xs, np.array([s[1][c] for s in stops], np.float32))
    return out / 255.0


def shade(height, strength):
    gy, gx = np.gradient(height)
    nx, ny, nz = -gx * strength, -gy * strength, np.ones_like(height)
    length = np.sqrt(nx * nx + ny * ny + nz * nz)
    nx, ny, nz = nx / length, ny / length, nz / length
    lx, ly, lz = -0.45, -0.65, 0.62
    ll = math.sqrt(lx * lx + ly * ly + lz * lz)
    diffuse = (nx * lx + ny * ly + nz * lz) / ll
    # Blinn specular with the viewer straight on.
    hx, hy, hz = lx / ll, ly / ll, lz / ll + 1
    hl = math.sqrt(hx * hx + hy * hy + hz * hz)
    spec = np.clip((nx * hx + ny * hy + nz * hz) / hl, 0, 1) ** 40
    return diffuse, spec, ny


BRONZE = [(0.0, (18, 9, 4)), (0.25, (70, 32, 10)), (0.48, (150, 74, 22)), (0.66, (222, 138, 48)),
          (0.82, (255, 206, 120)), (1.0, (255, 246, 214))]
IRON = [(0.0, (6, 5, 5)), (0.4, (28, 24, 22)), (0.7, (64, 56, 50)), (1.0, (150, 136, 120))]
FIRE = [(0.0, (0, 0, 0)), (0.3, (120, 16, 4)), (0.6, (235, 80, 12)), (0.85, (255, 170, 50)), (1.0, (255, 236, 160))]


def metal(mask, bevel, colors, strength, grain, band):
    """Bevel a mask into lit metal; returns rgb."""
    height = blur(mask, bevel) * mask
    diffuse, spec, ny = shade(height, strength)
    h, w = mask.shape
    rows = np.linspace(0, 1, h, dtype=np.float32)[:, None]
    # Reflected "horizon": bright above, dark below, like polished metal under torchlight.
    horizon = 0.55 + 0.45 * np.tanh((band - rows) * 6)
    t = 0.5 * np.clip(diffuse, 0, 1) + 0.38 * horizon + 0.12 * ny * -1
    t += (noise(h, w, 18) - 0.5) * grain
    rgb = ramp(t, colors) + spec[..., None] * 0.55
    return np.clip(rgb, 0, 1)


def over(dst_rgb, dst_a, src_rgb, src_a):
    a = src_a + dst_a * (1 - src_a)
    rgb = (src_rgb * src_a[..., None] + dst_rgb * dst_a[..., None] * (1 - src_a[..., None])) / np.maximum(a, 1e-5)[..., None]
    return rgb, a


def save(rgb, a, path, size=None):
    img = Image.fromarray(np.dstack([np.clip(rgb, 0, 1) * 255, np.clip(a, 0, 1) * 255]).astype(np.uint8))
    if size:
        img = img.resize(size, Image.LANCZOS)
    os.makedirs(os.path.dirname(path), exist_ok=True)
    img.save(path)
    print("wrote", os.path.relpath(path, ROOT), img.size)


# ---------- wordmark ----------
def text_mask(w, h, parts):
    """parts: (text, size, dy) laid out left to right, centered."""
    img = Image.new("L", (w, h), 0)
    d = ImageDraw.Draw(img)
    fonts = [ImageFont.truetype(FONT, s) for _, s, _ in parts]
    widths = [d.textlength(t, font=f) for (t, _, _), f in zip(parts, fonts)]
    x = (w - sum(widths)) / 2
    base = h * 0.66
    for (t, s, dy), f, tw in zip(parts, fonts, widths):
        asc, _ = f.getmetrics()
        d.text((x, base - asc * 0.80 + dy), t, font=f, fill=255)
        x += tw
    return np.asarray(img, np.float32) / 255.0


def wordmark():
    W, H = 3300, 760
    big, small = 330, 250
    mask = text_mask(W, H, [("D", big, -50), ("UNGEON", small, 0), ("R", big, -50), ("ANGER", small, 0)])
    # Cracks and chips cut into the face.
    cracks = (noise(H, W, 6, 2) > 0.80).astype(np.float32) * (noise(H, W, 60, 2) > 0.62)
    face = np.clip(mask - cracks * 0.9, 0, 1)

    rim = grow(mask, 16)
    outer = grow(mask, 30)

    rgb = np.zeros((H, W, 3), np.float32)
    a = np.zeros((H, W), np.float32)

    # Fire glow licking upward from behind the letters.
    flame_src = blur(outer, 26)
    rise = np.zeros_like(flame_src)
    for k in range(1, 9):
        shifted = np.roll(flame_src, -k * 12, axis=0)
        rise = np.maximum(rise, shifted * (1 - k / 10))
    flicker = noise(H, W, 40, 3)
    streak = np.asarray(Image.fromarray((noise(H, W // 6, 30, 2) * 255).astype(np.uint8)).resize((W, H)), np.float32) / 255
    heat = np.clip((rise * 1.3) * (0.45 + 0.9 * flicker * streak), 0, 1)
    heat = blur(heat, 8)
    fire_rgb = ramp(heat * 1.1, FIRE)
    fire_a = np.clip(heat * 1.4, 0, 0.95)
    rgb, a = over(rgb, a, fire_rgb, fire_a)

    # Drop shadow, iron rim, then the bronze face.
    shadow = blur(np.roll(np.roll(rim, 14, 0), 8, 1), 12)
    rgb, a = over(rgb, a, np.zeros_like(rgb), shadow * 0.85)
    rgb, a = over(rgb, a, metal(rim, 10, IRON, 6, 0.25, 0.35), rim)
    inner_shadow = blur(mask, 5)
    rgb, a = over(rgb, a, np.zeros_like(rgb), np.clip(inner_shadow * 1.2, 0, 1) * 0.6)
    bronze = metal(face, 9, BRONZE, 9, 0.22, 0.42)
    # Soot in the recesses.
    soot = np.clip(1 - blur(face, 3) * 1.15, 0, 1)
    bronze *= (1 - 0.5 * soot)[..., None]
    rgb, a = over(rgb, a, bronze, face)

    ys, xs = np.nonzero(a > 0.02)
    y0, y1, x0, x1 = max(ys.min() - 10, 0), min(ys.max() + 10, H), max(xs.min() - 10, 0), min(xs.max() + 10, W)
    rgb, a = rgb[y0:y1, x0:x1], a[y0:y1, x0:x1]
    save(rgb, a, os.path.join(ART_OUT, "DungeonRanger-Wordmark.png"))
    save(rgb, a, os.path.join(OUT, "wordmark.png"), (920, round(920 * rgb.shape[0] / rgb.shape[1])))  # 2x of its menu size
    return rgb, a


# ---------- application icon ----------
def icon():
    S = 1024
    yy, xx = np.mgrid[0:S, 0:S].astype(np.float32)
    cx = cy = S / 2
    r = np.sqrt((xx - cx) ** 2 + (yy - cy) ** 2)

    def disc(radius, soft=1.5):
        return np.clip((radius - r) / soft, 0, 1)

    rgb = np.zeros((S, S, 3), np.float32)
    a = np.zeros((S, S), np.float32)

    outer, ring, field = disc(500), disc(466), disc(430)
    rgb, a = over(rgb, a, np.zeros_like(rgb), blur(disc(505), 8) * 0.9)
    rgb, a = over(rgb, a, metal(outer, 14, BRONZE, 10, 0.2, 0.4), outer)
    rgb, a = over(rgb, a, metal(ring, 8, IRON, 8, 0.3, 0.35), ring)

    # Dungeon field: dark stone with an ember-lit arch.
    stone = noise(S, S, 50, 4)
    glow = np.clip(1 - np.sqrt((xx - cx) ** 2 + ((yy - S * 0.62) * 1.2) ** 2) / 420, 0, 1) ** 1.6
    field_rgb = ramp(0.15 + stone * 0.25 + glow * 0.75, FIRE) * 0.55 + ramp(stone * 0.6, IRON) * 0.45
    rgb, a = over(rgb, a, field_rgb, field)

    # Arch (iron) inside the field.
    arch_img = Image.new("L", (S, S), 0)
    d = ImageDraw.Draw(arch_img)
    d.rectangle([250, 450, 330, 860], fill=255)
    d.rectangle([694, 450, 774, 860], fill=255)
    d.pieslice([250, 190, 774, 714], 180, 360, fill=255)
    d.pieslice([330, 270, 694, 634], 180, 360, fill=0)
    for k in range(9):  # voussoir joints
        ang = math.radians(180 + k * 22.5)
        d.line([cx + 182 * math.cos(ang), 452 + 182 * math.sin(ang), cx + 262 * math.cos(ang), 452 + 262 * math.sin(ang)], fill=0, width=6)
    arch = (np.asarray(arch_img, np.float32) / 255) * field
    rgb, a = over(rgb, a, metal(arch, 7, IRON, 7, 0.35, 0.3), arch * 0.95)

    # Bow and arrow (bronze), drawn as a supersampled mask.
    ss = 2
    bow_img = Image.new("L", (S * ss, S * ss), 0)
    d = ImageDraw.Draw(bow_img)
    P = lambda x, y: (x * ss, y * ss)
    pts = []
    for i in range(41):
        t = i / 40
        ang = math.radians(-62 + 124 * t)
        pts.append(P(cx - 70 + 300 * math.cos(ang) * 0.62, cy + 30 + 330 * math.sin(ang)))
    for i in range(len(pts) - 1):
        wid = int((30 + 34 * math.sin(math.pi * i / 40)) * ss)
        d.line([pts[i], pts[i + 1]], fill=255, width=wid)
    d.line([pts[0], P(cx - 150, cy + 30), pts[-1]], fill=255, width=8 * ss)  # string, drawn back
    d.line([P(cx - 175, cy + 30), P(cx + 300, cy + 30)], fill=255, width=20 * ss)  # shaft
    d.polygon([P(cx + 290, cy + 4), P(cx + 360, cy + 30), P(cx + 290, cy + 56)], fill=255)  # head
    for k in range(3):  # fletching
        x = cx - 175 + k * 22
        d.polygon([P(x, cy + 30), P(x + 40, cy + 30), P(x + 14, cy - 8)], fill=255)
        d.polygon([P(x, cy + 30), P(x + 40, cy + 30), P(x + 14, cy + 68)], fill=255)
    bow = np.asarray(bow_img.resize((S, S), Image.LANCZOS), np.float32) / 255 * field
    rgb, a = over(rgb, a, np.zeros_like(rgb), blur(grow(bow, 6), 6) * 0.8)
    rgb, a = over(rgb, a, metal(bow, 5, BRONZE, 10, 0.15, 0.45), bow)

    # Embers.
    for _ in range(60):
        ex, ey = RNG.uniform(140, 884), RNG.uniform(160, 880)
        if (ex - cx) ** 2 + (ey - cy) ** 2 > 400 ** 2:
            continue
        er = RNG.uniform(2, 6)
        e = np.clip(1 - np.sqrt((xx - ex) ** 2 + (yy - ey) ** 2) / (er * 3), 0, 1) ** 2
        rgb = np.clip(rgb + e[..., None] * np.array([1.0, 0.55, 0.15]) * 0.9, 0, 1)

    # Inner rim shadow and studs on the bronze ring.
    rim_shadow = np.clip((r - 380) / 50, 0, 1) * field
    rgb *= (1 - 0.55 * rim_shadow)[..., None]
    for k in range(8):
        ang = math.radians(k * 45 + 22.5)
        sx, sy = cx + 483 * math.cos(ang), cy + 483 * math.sin(ang)
        stud = np.clip((13 - np.sqrt((xx - sx) ** 2 + (yy - sy) ** 2)) / 1.5, 0, 1)
        rgb, a = over(rgb, a, metal(stud, 4, IRON, 6, 0.1, 0.3), stud)

    save(rgb, a, os.path.join(ICON_OUT, "AppIcon.png"))
    save(rgb, a, os.path.join(OUT, "app_icon_256.png"), (256, 256))


if __name__ == "__main__":
    wordmark()
    icon()
