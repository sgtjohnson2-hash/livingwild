"""Renders a VS shape JSON (optionally posed at an animation frame, optionally with tack shapes) to PNG.
Usage: preview.py shape.json texture.png out.png [anim_code frame] [--tack tack1.json tack2.json]
For checking our generated models only; approximate (rotation order X, Y, Z about rotationOrigin)."""
import json, sys, math
import numpy as np
from PIL import Image
import matplotlib
matplotlib.use("Agg")
import matplotlib.pyplot as plt
from mpl_toolkits.mplot3d.art3d import Poly3DCollection


def rot(rx, ry, rz):
    rx, ry, rz = map(math.radians, (rx, ry, rz))
    X = np.array([[1, 0, 0], [0, math.cos(rx), -math.sin(rx)], [0, math.sin(rx), math.cos(rx)]])
    Y = np.array([[math.cos(ry), 0, math.sin(ry)], [0, 1, 0], [-math.sin(ry), 0, math.cos(ry)]])
    Z = np.array([[math.cos(rz), -math.sin(rz), 0], [math.sin(rz), math.cos(rz), 0], [0, 0, 1]])
    return X @ Y @ Z


def M(R=np.eye(3), t=(0, 0, 0)):
    m = np.eye(4); m[:3, :3] = R; m[:3, 3] = t; return m


def pose_at(shape, code, frame):
    if not code:
        return {}
    a = [x for x in shape["animations"] if x["code"] == code][0]
    kfs = a["keyframes"]
    prev = max([k for k in kfs if k["frame"] <= frame], key=lambda k: k["frame"])
    return prev["elements"]


def main():
    args = sys.argv[1:]
    tacks = []
    if "--tack" in args:
        i = args.index("--tack"); tacks = args[i + 1:]; args = args[:i]
    shape_p, tex_p, out = args[:3]
    code, frame = (args[3], int(args[4])) if len(args) > 4 else (None, 0)
    shape = json.load(open(shape_p))
    tex = Image.open(tex_p).convert("RGB")
    sx = tex.width / shape["textureWidth"]; sy = tex.height / shape["textureHeight"]
    pose = pose_at(shape, code, frame)
    polys, cols = [], []
    frames = {}

    # attach tack elements under their step parents
    extra = {}
    for tp in tacks:
        t = json.load(open(tp))
        for e in t["elements"]:
            e["_tack"] = True
            extra.setdefault(e["stepParentName"], []).append(e)

    def face_quads(f, t):
        x0, y0, z0 = f; x1, y1, z1 = t
        return {"north": [(x1, y0, z0), (x0, y0, z0), (x0, y1, z0), (x1, y1, z0)],
                "south": [(x0, y0, z1), (x1, y0, z1), (x1, y1, z1), (x0, y1, z1)],
                "east": [(x1, y0, z1), (x1, y0, z0), (x1, y1, z0), (x1, y1, z1)],
                "west": [(x0, y0, z0), (x0, y0, z1), (x0, y1, z1), (x0, y1, z0)],
                "up": [(x0, y1, z0), (x0, y1, z1), (x1, y1, z1), (x1, y1, z0)],
                "down": [(x0, y0, z0), (x1, y0, z0), (x1, y0, z1), (x0, y0, z1)]}

    def walk(e, W):
        p = pose.get(e["name"], {})
        ro = np.array(e.get("rotationOrigin", [0, 0, 0]), float)
        R = rot(e.get("rotationX", 0) + p.get("rotationX", 0), e.get("rotationY", 0) + p.get("rotationY", 0),
                e.get("rotationZ", 0) + p.get("rotationZ", 0))
        off = (p.get("offsetX", 0), p.get("offsetY", 0), p.get("offsetZ", 0))
        L = M(t=off) @ M(t=ro) @ M(R) @ M(t=-ro)
        We = W @ L
        for side, q in face_quads(e["from"], e["to"]).items():
            fc = e["faces"].get(side, {})
            if fc.get("enabled") is False:
                continue
            pts = [(We @ np.array([*v, 1]))[:3] for v in q]
            if e.get("_tack"):
                col = (0.45, 0.3, 0.18) if "leather" in fc.get("texture", "") else (0.75, 0.6, 0.3)
            else:
                u0, v0, u1, v1 = fc["uv"]
                box = (int(min(u0, u1) * sx), int(min(v0, v1) * sy), max(int(max(u0, u1) * sx), int(min(u0, u1) * sx) + 1),
                       max(int(max(v0, v1) * sy), int(min(v0, v1) * sy) + 1))
                c = np.array(tex.crop(box)).reshape(-1, 3).mean(0) / 255
                col = tuple(c)
            polys.append([(x, z, y) for x, y, z in pts]); cols.append(col)
        Wc = We @ M(t=e["from"])
        for c in e.get("children", []) + extra.get(e["name"], []):
            walk(c, Wc)

    for e in shape["elements"]:
        walk(e, np.eye(4))
    fig = plt.figure(figsize=(14, 9))
    for i, (el, az) in enumerate([(15, -60), (0, -90), (35, 200), (90, -90)]):
        ax = fig.add_subplot(2, 2, i + 1, projection="3d")
        ax.add_collection3d(Poly3DCollection(polys, facecolors=cols, edgecolors=(0, 0, 0, 0.15), linewidths=0.3))
        ax.set_xlim(-24, 28); ax.set_ylim(-18, 34); ax.set_zlim(0, 30)
        ax.set_box_aspect((52, 52, 30), zoom=1.6)
        ax.view_init(elev=el, azim=az); ax.set_axis_off()
    plt.tight_layout(); plt.savefig(out, dpi=90)


main()
