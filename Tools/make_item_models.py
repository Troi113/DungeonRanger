"""Generates DungeonRanger's own low-poly item models (original work, no third-party assets):
cloth armor, leather armor, mail armor and a scroll, as flat-shaded OBJ + MTL files in
Assets/Resources/Items/<Name>/. Same convention as the Poly Pizza items: upright (+Y), longest
side 1, resting on y = 0, front facing +Z.

Run from the project root:  python3 Tools/make_item_models.py
"""
import math
import os

OUT = os.path.join("Assets", "Resources", "Items")


class Mesh:
    def __init__(self):
        self.verts = []
        self.normals = []
        self.faces = []  # (material, [(v, n), ...])
        self.materials = {}

    def material(self, name, rgb):
        self.materials[name] = rgb

    def quad(self, mat, a, b, c, d):
        self.poly(mat, [a, b, c, d])

    def poly(self, mat, pts):
        # Flat shading: every face gets its own vertices and one normal.
        ux, uy, uz = (pts[1][i] - pts[0][i] for i in range(3))
        vx, vy, vz = (pts[2][i] - pts[0][i] for i in range(3))
        n = (uy * vz - uz * vy, uz * vx - ux * vz, ux * vy - uy * vx)
        length = math.sqrt(sum(c * c for c in n)) or 1.0
        self.normals.append(tuple(c / length for c in n))
        ni = len(self.normals)
        idx = []
        for p in pts:
            self.verts.append(p)
            idx.append((len(self.verts), ni))
        self.faces.append((mat, idx))

    def frustum(self, mat, center, bottom, top, height, shift_top=(0.0, 0.0)):
        """A box whose bottom is bottom=(w, d) and top is top=(w, d), `height` tall, faces outward."""
        cx, cy, cz = center
        bw, bd = bottom[0] / 2, bottom[1] / 2
        tw, td = top[0] / 2, top[1] / 2
        sx, sz = shift_top
        b = [(cx - bw, cy, cz - bd), (cx + bw, cy, cz - bd), (cx + bw, cy, cz + bd), (cx - bw, cy, cz + bd)]
        t = [(cx - tw + sx, cy + height, cz - td + sz), (cx + tw + sx, cy + height, cz - td + sz),
             (cx + tw + sx, cy + height, cz + td + sz), (cx - tw + sx, cy + height, cz + td + sz)]
        self.quad(mat, b[3], b[2], b[1], b[0])          # bottom
        self.quad(mat, t[0], t[1], t[2], t[3])          # top
        for i in range(4):
            j = (i + 1) % 4
            self.quad(mat, b[i], b[j], t[j], t[i])

    def box(self, mat, center, size):
        cx, cy, cz = center
        self.frustum(mat, (cx, cy - size[1] / 2, cz), (size[0], size[2]), (size[0], size[2]), size[1])

    def cylinder_x(self, mat, x0, x1, radius, y, z, sides=8):
        """A cylinder lying along X from x0 to x1, centered on (y, z)."""
        ring = [(math.cos(2 * math.pi * k / sides + math.pi / sides), math.sin(2 * math.pi * k / sides + math.pi / sides)) for k in range(sides)]
        a = [(x0, y + radius * s, z + radius * c) for c, s in ring]
        b = [(x1, y + radius * s, z + radius * c) for c, s in ring]
        for k in range(sides):
            j = (k + 1) % sides
            self.quad(mat, a[k], a[j], b[j], b[k])
        self.poly(mat, list(reversed(a)))
        self.poly(mat, b)

    def normalize(self):
        """Longest side 1, centered on x/z, resting on y = 0."""
        xs, ys, zs = zip(*self.verts)
        size = max(max(xs) - min(xs), max(ys) - min(ys), max(zs) - min(zs))
        cx, cz, by = (max(xs) + min(xs)) / 2, (max(zs) + min(zs)) / 2, min(ys)
        self.verts = [((x - cx) / size, (y - by) / size, (z - cz) / size) for x, y, z in self.verts]

    def write(self, folder, name):
        path = os.path.join(OUT, folder)
        os.makedirs(path, exist_ok=True)
        self.normalize()
        with open(os.path.join(path, name + ".mtl"), "w") as f:
            for mat, rgb in self.materials.items():
                f.write(f"newmtl {mat}\n  Kd {rgb[0]:.3f} {rgb[1]:.3f} {rgb[2]:.3f}\n\n")
        with open(os.path.join(path, name + ".obj"), "w") as f:
            f.write(f"# DungeonRanger original low-poly model: {name}\nmtllib {name}.mtl\no {name}\n")
            for v in self.verts:
                f.write(f"v {v[0]:.5f} {v[1]:.5f} {v[2]:.5f}\n")
            for n in self.normals:
                f.write(f"vn {n[0]:.5f} {n[1]:.5f} {n[2]:.5f}\n")
            current = None
            for mat, idx in self.faces:
                if mat != current:
                    f.write(f"usemtl {mat}\n")
                    current = mat
                f.write("f " + " ".join(f"{v}//{n}" for v, n in idx) + "\n")
        print("wrote", os.path.join(path, name + ".obj"), len(self.verts), "verts")


def torso(mesh, body, trim, cuff, height, waist, chest, sleeve_len, collar):
    """Torso-and-up armor ending cleanly at the waist: chest, angled sleeves with cuffs, and collar."""
    depth = 0.36
    # Upper torso (narrower waist flaring up to the chest/shoulders).
    mesh.frustum(body, (0, 0, 0), (waist, depth), (chest, depth * 0.96), height)
    # Two-segment angled sleeves (upper arm + forearm/cuff).
    for side in (-1, 1):
        sx = side * (chest * 0.5 + sleeve_len * 0.28)
        mesh.frustum(body, (sx, height - 0.32, 0), (0.20, 0.24), (0.24, 0.28), 0.30, shift_top=(-side * 0.10, 0))
        fx = side * (chest * 0.5 + sleeve_len * 0.56)
        mesh.frustum(cuff, (fx, height - 0.58, 0.02), (0.17, 0.21), (0.20, 0.24), 0.28, shift_top=(-side * 0.07, -0.02))
    # Stand-up collar ring.
    mesh.frustum(trim, (0, height - 0.005, 0), (collar, 0.20), (collar * 0.88, 0.17), 0.07)


def cloth_armor():
    m = Mesh()
    m.material("cloth", (0.82, 0.75, 0.60))
    m.material("cloth_dark", (0.58, 0.50, 0.38))
    m.material("rope", (0.48, 0.36, 0.22))
    torso(m, "cloth", "cloth_dark", "cloth_dark", 0.78, 0.62, 0.78, 0.34, 0.30)
    # V-neck opening detail and wrapped rope sash at the waist.
    m.box("cloth_dark", (0, 0.68, 0.18), (0.08, 0.16, 0.03))
    m.frustum("rope", (0, 0.02, 0), (0.66, 0.40), (0.64, 0.39), 0.09)
    m.box("rope", (0.12, 0.06, 0.20), (0.09, 0.09, 0.04))
    m.write("ClothArmor", "cloth_armor")


def leather_armor():
    m = Mesh()
    m.material("leather", (0.46, 0.27, 0.15))
    m.material("leather_dark", (0.28, 0.16, 0.09))
    m.material("buckle", (0.84, 0.66, 0.24))
    torso(m, "leather", "leather_dark", "leather_dark", 0.78, 0.64, 0.80, 0.34, 0.32)
    # Layered shoulder pauldrons.
    for side in (-1, 1):
        m.frustum("leather_dark", (side * 0.42, 0.64, 0), (0.32, 0.42), (0.24, 0.34), 0.13, shift_top=(-side * 0.04, 0))
        m.frustum("leather", (side * 0.46, 0.56, 0), (0.28, 0.36), (0.26, 0.34), 0.09, shift_top=(-side * 0.03, 0))
    # Waist belt with brass buckle and diagonal chest strap.
    m.frustum("leather_dark", (0, 0.02, 0), (0.68, 0.41), (0.66, 0.40), 0.10)
    m.box("buckle", (0, 0.07, 0.21), (0.11, 0.10, 0.03))
    for i in range(5):
        t = i / 4.0
        m.box("leather_dark", (-0.22 + t * 0.44, 0.64 - t * 0.42, 0.19), (0.14, 0.09, 0.03))
    m.box("buckle", (-0.04, 0.46, 0.205), (0.10, 0.09, 0.03))
    m.write("LeatherArmor", "leather_armor")


def mail_armor():
    m = Mesh()
    m.material("mail", (0.62, 0.66, 0.72))
    m.material("mail_dark", (0.38, 0.42, 0.48))
    m.material("leather", (0.36, 0.22, 0.12))
    m.material("buckle", (0.76, 0.80, 0.86))
    torso(m, "mail", "mail_dark", "mail_dark", 0.80, 0.66, 0.82, 0.36, 0.32)
    # Segmented steel shoulder pauldrons.
    for side in (-1, 1):
        m.frustum("mail", (side * 0.44, 0.66, 0), (0.34, 0.44), (0.24, 0.34), 0.14, shift_top=(-side * 0.05, 0))
        m.frustum("mail_dark", (side * 0.48, 0.56, 0), (0.30, 0.38), (0.28, 0.36), 0.10, shift_top=(-side * 0.03, 0))
    # Heavy brown leather belt with steel buckle.
    m.frustum("leather", (0, 0.02, 0), (0.70, 0.42), (0.68, 0.41), 0.10)
    m.box("buckle", (0, 0.07, 0.215), (0.12, 0.10, 0.03))
    m.write("MailArmor", "mail_armor")


def scroll():
    m = Mesh()
    m.material("parchment", (0.90, 0.82, 0.62))
    m.material("wood", (0.40, 0.24, 0.12))
    m.material("ribbon", (0.70, 0.12, 0.10))
    m.material("seal", (0.85, 0.65, 0.20))
    # The rolled sheet lying along X, wooden rod ends, a red ribbon and wax seal.
    m.cylinder_x("parchment", -0.42, 0.42, 0.13, 0.15, 0.0, 10)
    m.cylinder_x("wood", -0.5, -0.42, 0.06, 0.15, 0.0, 8)
    m.cylinder_x("wood", 0.42, 0.5, 0.06, 0.15, 0.0, 8)
    m.cylinder_x("wood", -0.56, -0.5, 0.08, 0.15, 0.0, 8)
    m.cylinder_x("wood", 0.5, 0.56, 0.08, 0.15, 0.0, 8)
    m.cylinder_x("ribbon", -0.05, 0.05, 0.14, 0.15, 0.0, 10)
    m.box("seal", (0.0, 0.15, 0.15), (0.1, 0.1, 0.03))
    # A loose flap of the sheet curling off the roll.
    m.quad("parchment", (-0.38, 0.04, 0.06), (0.38, 0.04, 0.06), (0.38, 0.0, 0.3), (-0.38, 0.0, 0.3))
    m.quad("parchment", (-0.38, 0.0, 0.3), (0.38, 0.0, 0.3), (0.38, 0.04, 0.06), (-0.38, 0.04, 0.06))
    m.write("Scroll", "scroll")


if __name__ == "__main__":
    cloth_armor()
    leather_armor()
    mail_armor()
    scroll()
