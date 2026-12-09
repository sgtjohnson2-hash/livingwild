"""Tiny toolkit for writing Vintage Story entity shapes from code.

Elements are declared in absolute model coordinates (pixels, 16 per block, the model faces -X, ground at y=0,
centred on x=8, z=8). The kit converts them to VS's parent-relative layout, packs a box-UV atlas, paints
the atlas procedurally per material, and writes keyframed animations sampled from Python functions.
Everything here is our own work; no vanilla or third-party shape data is copied.
"""
import json, math, random
from PIL import Image

SIDES = ["north", "east", "south", "west", "up", "down"]


class El:
    def __init__(self, name, frm, to, mat="fur", parent=None, pivot=None, rot=(0, 0, 0), aps=None,
                 hidden=False, step_parent=None):
        self.name, self.frm, self.to, self.mat = name, list(map(float, frm)), list(map(float, to)), mat
        self.parent, self.rot, self.aps, self.hidden = parent, rot, aps or [], hidden
        self.pivot = list(map(float, pivot)) if pivot else [(a + b) / 2 for a, b in zip(self.frm, self.to)]
        self.children = []
        self.step_parent = step_parent
        self.uv = {}
        if parent is not None:
            parent.children.append(self)

    def size(self):
        return [b - a for a, b in zip(self.frm, self.to)]

    def face_dims(self, side):
        dx, dy, dz = self.size()
        return {"north": (dx, dy), "south": (dx, dy), "east": (dz, dy), "west": (dz, dy),
                "up": (dx, dz), "down": (dx, dz)}[side]


class Model:
    def __init__(self, root, tex_w, tex_h, scale=4, textures=None):
        self.root, self.tw, self.th, self.scale = root, tex_w, tex_h, scale
        self.textures = textures or {"skin": "placeholder"}

    def all(self):
        out = []

        def walk(e):
            out.append(e)
            for c in e.children:
                walk(c)
        walk(self.root)
        return out

    # ---------- UV packing (shelf packer in pixel space) ----------
    def pack(self):
        S = self.scale
        W, H = self.tw * S, self.th * S
        rects = []
        for e in self.all():
            if e.hidden:
                continue
            for s in SIDES:
                w, h = e.face_dims(s)
                if w <= 0.001 or h <= 0.001:
                    continue
                rects.append((e, s, max(1, math.ceil(w * S)), max(1, math.ceil(h * S))))
        rects.sort(key=lambda r: -r[3])
        x = y = 0
        row_h = 0
        pad = 2
        for e, s, pw, ph in rects:
            if x + pw + pad > W:
                x, y, row_h = 0, y + row_h + pad, 0
            if y + ph > H:
                raise RuntimeError(f"atlas {self.tw}x{self.th} too small")
            e.uv[s] = (x, y, pw, ph)
            x += pw + pad
            row_h = max(row_h, ph)
        return y + row_h

    # ---------- shape JSON ----------
    def element_json(self, e, parent_from):
        rel = lambda v: [round(a - b, 4) for a, b in zip(v, parent_from)]
        S = self.scale
        faces = {}
        for s in SIDES:
            if s in e.uv and not e.hidden:
                x, y, pw, ph = e.uv[s]
                w, h = e.face_dims(s)
                faces[s] = {"texture": "#skin", "uv": [round(x / S, 4), round(y / S, 4),
                                                       round(x / S + w, 4), round(y / S + h, 4)]}
            else:
                faces[s] = {"texture": "#skin", "uv": [0, 0, 1, 1], "enabled": False}
        j = {"name": e.name, "from": rel(e.frm), "to": rel(e.to), "rotationOrigin": rel(e.pivot), "faces": faces}
        if e.step_parent:
            j["stepParentName"] = e.step_parent
        for ax, v in zip("XYZ", e.rot):
            if v:
                j["rotation" + ax] = v
        if e.aps:
            j["attachmentpoints"] = [{"code": c, "posX": str(round(p[0] - e.frm[0], 4)),
                                      "posY": str(round(p[1] - e.frm[1], 4)), "posZ": str(round(p[2] - e.frm[2], 4)),
                                      "rotationX": "0.0", "rotationY": "0.0", "rotationZ": "0.0"} for c, p in e.aps]
        if e.children:
            j["children"] = [self.element_json(c, e.frm) for c in e.children]
        return j

    def shape_json(self, animations):
        # a keyframe naming an element the shape lacks crashes VS at load (Shape.FreeRAMServer NRE)
        names = {e.name for e in self.all()}
        for a in animations:
            for kf in a["keyframes"]:
                kf["elements"] = {k: v for k, v in kf["elements"].items() if k in names}
        return {
            "textureWidth": self.tw, "textureHeight": self.th,
            "textureSizes": {k: [self.tw, self.th] for k in self.textures},
            "textures": self.textures,
            "elements": [self.element_json(self.root, [0, 0, 0])],
            "animations": animations,
        }

    # ---------- texture painting ----------
    def paint(self, palette, seed, path, detail):
        """palette: material -> (r,g,b). detail(img_px, e, side, rect, palette, rng) may add marks."""
        S = self.scale
        img = Image.new("RGBA", (self.tw * S, self.th * S), (0, 0, 0, 0))
        px = img.load()
        rng = random.Random(seed)
        for e in self.all():
            if e.hidden:
                continue
            base = palette.get(e.mat, (255, 0, 255))
            for s, (x0, y0, pw, ph) in e.uv.items():
                shade = {"up": 1.08, "down": 0.9, "north": 0.97, "south": 0.97, "east": 1.0, "west": 1.0}[s]
                for yy in range(ph):
                    for xx in range(pw):
                        n = rng.uniform(-1, 1)
                        k = shade
                        if e.mat in palette.get("_furry", ()):  # dorsal darkening + streaks
                            k *= 1.0 - 0.12 * (1 - yy / max(1, ph - 1)) if s not in ("up", "down") else 1.0
                            k *= 1 + 0.10 * n + (0.08 if (xx + (yy // 3)) % 5 == 0 else 0)
                        else:
                            k *= 1 + 0.05 * n
                        if s == "down" and e.mat in palette.get("_bellied", ()):
                            c = palette["belly"]
                        else:
                            c = base
                        px[x0 + xx, y0 + yy] = tuple(max(0, min(255, int(ch * k))) for ch in c) + (255,)
                if detail:
                    detail(px, e, s, (x0, y0, pw, ph), palette, rng)
        img.save(path)


# ---------- animation sampling ----------
AXES = ("offsetX", "offsetY", "offsetZ", "rotationX", "rotationY", "rotationZ")


def full(poses):
    """VS 1.22 crashes (Nullable object must have a value) when a keyframe sets only some axes of a transform,
    so every element in every keyframe gets all offset and rotation axes."""
    return {el: {k: round(ch.get(k, 0.0), 3) for k in AXES} for el, ch in poses.items()}


def anim(name, code, frames, step, fn, on_end="Repeat", on_stop="EaseOut", elements=()):
    """fn(t in [0,1)) -> {element: {rotationZ:..., offsetY:...}}; sampled every `step` frames."""
    kfs = []
    f = 0
    last = frames - 1 if on_end in ("Hold", "Stop", "EaseOut") else frames
    while f < frames:
        t = f / (frames if on_end == "Repeat" else max(1, frames - 1))
        poses = fn(t)
        kfs.append({"frame": f, "elements": full(poses)})
        f += step
    if on_end != "Repeat" and kfs[-1]["frame"] != frames - 1:
        poses = fn(1.0)
        kfs.append({"frame": frames - 1, "elements": full(poses)})
    return {"name": name, "code": code, "quantityframes": frames, "onActivityStopped": on_stop,
            "onAnimationEnd": on_end, "keyframes": kfs}


def merge(*dicts):
    out = {}
    for d in dicts:
        for el, ch in d.items():
            tgt = out.setdefault(el, {})
            for k, v in ch.items():
                tgt[k] = tgt.get(k, 0) + v
    return out


def mirror_z(z0, z1):
    return 16 - z1, 16 - z0
