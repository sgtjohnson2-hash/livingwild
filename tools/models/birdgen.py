"""Generates Living Wild's birds and bats: shapes, textures, entity types and lang entries.

Run:  python3 tools/models/birdgen.py      (needs Pillow)
Every model is our own design built from code (see shapekit.py); nothing is copied from vanilla or other mods.
Models face -X, 16 units per block, ground at y=0, centred on x=8, z=8. One shape per body plan; each kind
gets its own painted texture (and its own female texture where the sexes differ), and its size per kind.
"""
import json, math, os, sys
sys.path.insert(0, os.path.dirname(__file__))
from shapekit import El, Model, anim, merge

HERE = os.path.dirname(__file__)
A = os.path.join(HERE, "..", "..", "src", "LivingWild.Mod", "assets", "livingwild")
D = "livingwild"
TAU = 2 * math.pi


def w(rel, obj):
    p = os.path.join(A, rel)
    os.makedirs(os.path.dirname(p), exist_ok=True)
    with open(p, "w") as f:
        json.dump(obj, f, indent=1)


# ------------------------------------------------------------------ body plans (model units)
# L,W,H body; leg = leg height; head cube; beak (len, h, w); tail (len, w); wing (chord, span inner, span outer);
# neck = (len up) for long-necked birds; upright tilts the body (owls); ears for bats.
PLANS = {
    "songbird": dict(L=6, W=4, H=4, leg=2, head=3, beak=(1.5, 1, 1), tail=(4, 2.5), wing=(4, 3.5, 3), neck=0),
    "corvid":   dict(L=8, W=5, H=5, leg=3, head=4, beak=(3, 1.5, 1.5), tail=(6, 3), wing=(5, 5, 5), neck=0),
    "dove":     dict(L=8, W=6, H=6, leg=1.5, head=3.5, beak=(1.5, 1, 1), tail=(5, 3.5), wing=(5, 5, 4), neck=0),
    "gamebird": dict(L=10, W=8, H=7, leg=3, head=4, beak=(1.5, 1.5, 1.5), tail=(5, 5), wing=(5, 4, 3), neck=0),
    "duck":     dict(L=11, W=7, H=5, leg=2, head=4, beak=(3.5, 1.2, 2.5), tail=(3, 4), wing=(5, 6, 5), neck=2),
    "goose":    dict(L=13, W=9, H=7, leg=4, head=4, beak=(3.5, 1.8, 2.5), tail=(4, 5), wing=(6, 8, 7), neck=7),
    "wader":    dict(L=9, W=6, H=6, leg=14, head=4, beak=(7, 1, 1), tail=(4, 4), wing=(6, 8, 7), neck=8),
    "raptor":   dict(L=9, W=6, H=6, leg=3, head=4.5, beak=(2, 2, 1.5), tail=(7, 4), wing=(6, 9, 7), neck=0),
    "owl":      dict(L=8, W=8, H=10, leg=2, head=7, beak=(1, 1.5, 1), tail=(3, 4), wing=(6, 7, 6), neck=0),
    "seabird":  dict(L=10, W=6, H=6, leg=2.5, head=4, beak=(3.5, 1.3, 1.2), tail=(4, 4), wing=(5, 10, 8), neck=0),
    "bat":      dict(L=5, W=4, H=4, leg=1, head=3, beak=(1, 1, 1.2), tail=(0, 0), wing=(5, 5, 6), neck=0, ears=True),
}
FOLD = 78  # degrees the wings are swept back along the body at rest


def build(plan):
    P = PLANS[plan]
    L, W, H, leg, hd = P["L"], P["W"], P["H"], P["leg"], P["head"]
    bat = P.get("ears", False)
    root = El("Origin", (8, 0, 8), (8, 0, 8), "none", None, pivot=(8, 0, 8), hidden=True)
    x0, x1 = 8 - L / 2, 8 + L / 2
    z0, z1 = 8 - W / 2, 8 + W / 2
    y0, y1 = leg, leg + H
    body = El("Body", (x0, y0, z0), (x1, y1, z1), "back", root, pivot=(8, y0 + H / 2, 8))
    El("Breast", (x0 - 0.3, y0 + 0.4, z0 + 0.4), (x0 + L * 0.45, y1 - H * 0.35, z1 - 0.4), "breast", body)
    # neck and head
    if P["neck"]:
        nk = P["neck"]
        neck = El("Neck", (x0 + 0.2, y1 - 1.5, 8 - 1), (x0 + 2.2, y1 - 1.5 + nk, 8 + 1), "neck", body,
                  pivot=(x0 + 1.2, y1 - 1.5, 8))
        hy0 = y1 - 1.5 + nk - hd * 0.5
        head = El("Head", (x0 - hd * 0.55, hy0, 8 - hd / 2 * 0.85), (x0 - hd * 0.55 + hd, hy0 + hd, 8 + hd / 2 * 0.85), "head", neck,
                  pivot=(x0 + 1.2, hy0 + hd * 0.3, 8))
        hx0 = x0 - hd * 0.55
    else:
        hy0 = y1 - hd * (0.5 if plan != "owl" else 0.25)
        hx0 = x0 - hd * (0.6 if plan != "owl" else 0.1)
        head = El("Head", (hx0, hy0, 8 - hd / 2), (hx0 + hd, hy0 + hd, 8 + hd / 2), "head", body,
                  pivot=(hx0 + hd * 0.7, hy0 + hd * 0.2, 8))
    hw = (head.to[2] - head.frm[2])
    El("Cap", (hx0 + 0.3, head.to[1] - 0.2, head.frm[2] + 0.3), (head.to[0] - 0.3, head.to[1] + 0.3, head.to[2] - 0.3), "cap", head)
    El("Cheeks", (hx0 - 0.15, head.frm[1] + hd * 0.25, head.frm[2] - 0.15), (hx0 + hd * 0.6, head.frm[1] + hd * 0.65, head.to[2] + 0.15), "cheek", head)
    ey = head.frm[1] + hd * 0.6
    for side, zz in (("L", head.to[2]), ("R", head.frm[2] - 0.4)):
        El(f"{side} Eye", (hx0 + hd * 0.2, ey, zz), (hx0 + hd * 0.2 + max(0.8, hd * 0.2), ey + max(0.8, hd * 0.2), zz + 0.4), "eye", head)
    bl, bh, bw = P["beak"]
    by = head.frm[1] + hd * (0.35 if plan != "owl" else 0.45)
    beak = El("Beak", (hx0 - bl, by, 8 - bw / 2), (hx0, by + bh, 8 + bw / 2), "beak", head, pivot=(hx0, by + bh / 2, 8))
    if plan in ("raptor", "owl"):
        El("BeakHook", (hx0 - bl - 0.4, by - 0.6, 8 - bw / 2 + 0.2), (hx0 - bl + 0.6, by + 0.2, 8 + bw / 2 - 0.2), "beak", beak)
    if bat:
        for side, zz in (("L", head.to[2] - 1), ("R", head.frm[2])):
            El(f"{side} Ear", (hx0 + hd * 0.4, head.to[1] - 0.2, zz), (hx0 + hd * 0.4 + 1, head.to[1] + 2, zz + 1), "wing", head)
    if plan == "owl":
        for side, zz in (("L", head.to[2] - 1.5), ("R", head.frm[2] + 0.5)):
            El(f"{side} Tuft", (hx0 + hd * 0.5, head.to[1] - 0.2, zz), (hx0 + hd * 0.5 + 1, head.to[1] + 1.2, zz + 1), "tuft", head)
    # tail
    tl, tw = P["tail"]
    if tl:
        ty = y1 - 1.2 if plan not in ("gamebird", "owl") else y0 + H * 0.4
        El("Tail", (x1 - 0.5, ty, 8 - tw / 2), (x1 - 0.5 + tl, ty + 0.6, 8 + tw / 2), "tail", body,
           pivot=(x1 - 0.5, ty + 0.3, 8), rot=(0, 0, -12 if plan != "duck" else 20))
    # wings: span along Z, chord along X, at the shoulder; rest pose swept back along the flank
    ch, s1, s2 = P["wing"]
    wy = y1 - 0.6
    wx0 = x0 + L * 0.2
    for side, sgn in (("L", 1), ("R", -1)):
        zb = z1 if sgn > 0 else z0
        if sgn > 0:
            up = El(f"{side} WingUp", (wx0, wy, zb), (wx0 + ch, wy + 0.5, zb + s1), "wing", body,
                    pivot=(wx0 + 0.5, wy + 0.25, zb), rot=(0, FOLD, 0))
            El(f"{side} WingTip", (wx0 + 0.3, wy + 0.05, zb + s1), (wx0 + ch * 0.8 + 0.3, wy + 0.45, zb + s1 + s2), "wingtip", up,
               pivot=(wx0 + 0.5, wy + 0.25, zb + s1), rot=(0, 12, 0))
        else:
            up = El(f"{side} WingUp", (wx0, wy, zb - s1), (wx0 + ch, wy + 0.5, zb), "wing", body,
                    pivot=(wx0 + 0.5, wy + 0.25, zb), rot=(0, -FOLD, 0))
            El(f"{side} WingTip", (wx0 + 0.3, wy + 0.05, zb - s1 - s2), (wx0 + ch * 0.8 + 0.3, wy + 0.45, zb - s1), "wingtip", up,
               pivot=(wx0 + 0.5, wy + 0.25, zb - s1), rot=(0, -12, 0))
    # legs and feet
    lw = 0.8 if leg < 10 else 0.7
    for side, zz in (("L", 8 + W * 0.22), ("R", 8 - W * 0.22)):
        lx = 8 + L * 0.05
        lg = El(f"{side} Leg", (lx - lw / 2, 0.3, zz - lw / 2), (lx + lw / 2, y0 + 0.5, zz + lw / 2), "leg", body,
                pivot=(lx, y0 + 0.3, zz))
        El(f"{side} Foot", (lx - 1.6, 0, zz - 0.8), (lx + 0.6, 0.3, zz + 0.8), "leg", lg, pivot=(lx, 0.3, zz))
    return root


# ------------------------------------------------------------------ animations
def animations(plan):
    P = PLANS[plan]
    bat = plan == "bat"
    big = plan in ("goose", "wader", "raptor", "seabird")
    WINGS = ("L WingUp", "R WingUp", "L WingTip", "R WingTip")

    def folded():
        return {}

    def spread(flap, tip=0.0):
        # cancel the fold, then flap about the body's long axis (X)
        return {"L WingUp": {"rotationY": -FOLD, "rotationX": -flap}, "R WingUp": {"rotationY": FOLD, "rotationX": flap},
                "L WingTip": {"rotationY": -12, "rotationX": -tip}, "R WingTip": {"rotationY": 12, "rotationX": tip}}

    def tucked_legs():
        return {"L Leg": {"rotationZ": -70}, "R Leg": {"rotationZ": -70}}

    def idle(t):
        b = math.sin(t * TAU)
        return {"Body": {"offsetY": 0.05 * b}, "Head": {"rotationY": 10 * math.sin(t * TAU * 2) if t > 0.5 else 0}}

    def walk(t):
        s = math.sin(t * TAU)
        return {"L Leg": {"rotationZ": 30 * s}, "R Leg": {"rotationZ": -30 * s},
                "Body": {"offsetY": 0.15 * abs(s)}, "Head": {"offsetX": -0.3 * s}}

    def hop(t):
        a = abs(math.sin(t * TAU))
        return {"Body": {"offsetY": 1.2 * a}, "L Leg": {"rotationZ": -20 * a}, "R Leg": {"rotationZ": -20 * a}}

    def fly(t):
        f = math.sin(t * TAU)
        amp = 30 if big else 45
        return merge(spread(amp * f, amp * 0.5 * math.sin(t * TAU - 0.8)), tucked_legs(),
                     {"Body": {"offsetY": -0.3 * f}, "Tail": {"rotationZ": 4 * f}})

    def glide(t):
        f = math.sin(t * TAU)
        return merge(spread(6 + 3 * f, -4), tucked_legs(), {"Body": {"rotationX": 4 * f}})

    def peck(t):
        d = max(0, math.sin(t * TAU))
        return {"Head": {"rotationZ": 55 * d} if not P["neck"] else {}, "Neck": {"rotationZ": 70 * d} if P["neck"] else {},
                "Body": {"rotationZ": 12 * d}}

    def sleep(t):
        base = {"Body": {"offsetY": -P["leg"] * 0.8 if P["leg"] < 6 else -1.5, "rotationZ": 0},
                "L Leg": {"rotationZ": -60 if P["leg"] < 6 else 0}, "R Leg": {"rotationZ": -60 if P["leg"] < 6 else 0}}
        base["Head"] = {"rotationY": 150 if not bat else 0, "rotationZ": -10}
        if P["neck"]:
            base["Neck"] = {"rotationZ": -60}
        base["Body"]["offsetY"] += 0.05 * math.sin(t * TAU)
        return base

    def die(t):
        return {"Origin": {"rotationX": 90 * min(1, t * 1.6), "offsetY": 0}, "L WingUp": {"rotationY": -FOLD * 0.6 * t}, "R WingUp": {"rotationY": FOLD * 0.6 * t}}

    def hurt(t):
        return {"Body": {"rotationX": 12 * math.sin(t * math.pi)}}

    def swim(t):
        s = math.sin(t * TAU)
        return {"Body": {"offsetY": -P["leg"] + 0.05 * s}, "L Leg": {"rotationZ": 40 * s - 60}, "R Leg": {"rotationZ": -40 * s - 60}}

    out = [
        anim("idle", "idle", 60, 6, idle),
        anim("walk", "walk", 20, 2, walk),
        anim("hop", "hop", 16, 2, hop),
        anim("fly", "fly", 12 if not big else 20, 1, fly),
        anim("glide", "glide", 60, 6, glide),
        anim("peck", "peck", 30, 3, peck, on_end="Repeat"),
        anim("sleep", "sleep", 60, 10, sleep),
        anim("die", "die", 20, 2, die, on_end="Hold", on_stop="Stop"),
        anim("hurt", "hurt", 10, 1, hurt, on_end="EaseOut"),
        anim("swim", "swim", 30, 3, swim),
    ]
    return out


# ------------------------------------------------------------------ kinds: palettes (r,g,b), sizes, climate
def C(h):
    h = h.lstrip("#")
    return tuple(int(h[i:i + 2], 16) for i in (0, 2, 4))


def pal(back, belly, head=None, wing=None, tip=None, tail=None, breast=None, cap=None, cheek=None, beak="#3a3530",
        leg="#5a4a40", eye="#151210", neck=None, tuft=None, spots=None, bars=None):
    head = head or back
    return {"back": C(back), "belly": C(belly), "head": C(head), "wing": C(wing or back), "wingtip": C(tip or wing or back),
            "tail": C(tail or back), "breast": C(breast or belly), "cap": C(cap or head), "cheek": C(cheek or head),
            "beak": C(beak), "leg": C(leg), "eye": C(eye), "neck": C(neck or head), "tuft": C(tuft or head),
            "_spots": C(spots) if spots else None, "_bars": C(bars) if bars else None}


# name, size (x model), climate dict, male palette, female palette or None, english name
T = lambda name, size, climate, male, female=None: dict(name=name, size=size, climate=climate, m=male, f=female)
TEMP = dict(minTemp=-6, maxTemp=24, minRain=0.25)
KINDS = {
    "songbird": {
        "sparrow": T("House sparrow", 1.0, dict(minTemp=-8, maxTemp=30, minRain=0.15), pal("#7a5a3c", "#b8ad9c", head="#77736c", cap="#6e6a66", cheek="#c9c0b2", bars="#3a2a1c", tip="#4a3626", breast="#a8a090"),
                     pal("#8a6e50", "#c2b6a2", head="#9a8a72", bars="#4c3a2a")),
        "finch": T("Chaffinch", 1.0, dict(minTemp=-6, maxTemp=24, minRain=0.3, minForest=0.2), pal("#6e5a4a", "#c49488", head="#6a7a8c", breast="#c47e6c", tip="#2a2a2a", bars="#e8e4d8"),
                   pal("#7a7058", "#bab0a0", breast="#a8a08c", tip="#3a3a32", bars="#ddd8c8")),
        "robin": T("Robin", 1.0, dict(minTemp=-6, maxTemp=22, minRain=0.3, minForestOrShrubs=0.3), pal("#7a6a52", "#d8d0c0", breast="#d0602a", cheek="#d0602a")),
        "blackbird": T("Blackbird", 1.3, dict(minTemp=-6, maxTemp=24, minRain=0.3, minForestOrShrubs=0.3), pal("#1c1a1c", "#262426", beak="#e8a820", eye="#e8a820"),
                       pal("#4a3a2e", "#6a5440", beak="#8a7040")),
        "thrush": T("Song thrush", 1.2, dict(minTemp=-6, maxTemp=22, minRain=0.35, minForest=0.3), pal("#7a6650", "#e6dcc4", spots="#4a3a2a")),
        "lark": T("Skylark", 1.05, dict(minTemp=-6, maxTemp=26, minRain=0.15, maxForest=0.3), pal("#8a7458", "#d8ccb0", bars="#4a3a28", tuft="#6a5844")),
        "swallow": T("Swallow", 1.0, dict(minTemp=2, maxTemp=30, minRain=0.25), pal("#1c2a4a", "#e8dcc8", cheek="#a83a2a", tail="#18223c", tip="#141c30")),
        "warbler": T("Warbler", 0.9, dict(minTemp=0, maxTemp=28, minRain=0.35, minForestOrShrubs=0.3), pal("#7a7a4a", "#dcd8a0", tip="#5a5a3a")),
        "starling": T("Starling", 1.25, dict(minTemp=-6, maxTemp=28, minRain=0.2), pal("#1e2026", "#26282e", spots="#d8d0b0", beak="#d8b020")),
        "bunting": T("Snow bunting", 1.05, dict(minTemp=-20, maxTemp=4, minRain=0.1), pal("#e8e4dc", "#f4f2ee", tip="#1e1e1e", bars="#1e1e1e", head="#f0eee8"),
                     pal("#b8a088", "#ece6dc", tip="#3a3230", head="#c8b498")),
        "tit": T("Great tit", 0.95, dict(minTemp=-8, maxTemp=24, minRain=0.3, minForest=0.3), pal("#6a7a4a", "#e0d040", head="#141414", cheek="#f4f4f0", breast="#d8c838", tip="#4a5a6a")),
    },
    "corvid": {
        "crow": T("Carrion crow", 1.0, dict(minTemp=-10, maxTemp=28, minRain=0.15), pal("#16161a", "#1c1c20", beak="#141414", leg="#141414")),
        "raven": T("Raven", 1.4, dict(minTemp=-25, maxTemp=24, minRain=0.05), pal("#121218", "#18181e", beak="#121212", leg="#121212")),
        "magpie": T("Magpie", 0.95, dict(minTemp=-10, maxTemp=24, minRain=0.2, minForestOrShrubs=0.2), pal("#141418", "#f2f2ee", wing="#1a2a4a", tip="#f0f0ec", tail="#1a3a2a", beak="#111111", leg="#111111")),
        "jay": T("Jay", 0.9, dict(minTemp=-6, maxTemp=24, minRain=0.35, minForest=0.4), pal("#b08a7a", "#d0b4a6", tip="#2a5ab0", bars="#141414", tail="#141414", cap="#e0d8d0", cheek="#141414")),
        "rook": T("Rook", 1.0, dict(minTemp=-8, maxTemp=24, minRain=0.25, maxForest=0.6), pal("#141420", "#1a1a26", beak="#9a9a96", cheek="#a8a6a0")),
    },
    "dove": {
        "rockdove": T("Rock dove", 1.0, dict(minTemp=-6, maxTemp=32, minRain=0.1), pal("#8a8e98", "#9ca0aa", neck="#4a7a6a", head="#6a6e7a", bars="#2a2a30", tip="#3a3a40", leg="#c05050")),
        "woodpigeon": T("Woodpigeon", 1.15, dict(minTemp=-6, maxTemp=24, minRain=0.3, minForest=0.3), pal("#7a7e8c", "#b89ca0", breast="#b89098", neck="#e8e8e4", tip="#2a2a30", leg="#c05050")),
        "turtledove": T("Turtle dove", 0.85, dict(minTemp=4, maxTemp=32, minRain=0.2), pal("#a07050", "#d4b8b0", spots="#2a1a12", head="#8a8a96", leg="#a04848")),
    },
    "gamebird": {
        "grouse": T("Black grouse", 1.0, dict(minTemp=-15, maxTemp=14, minRain=0.3, minForest=0.2, maxForest=0.7), pal("#1a1a26", "#24243a", tail="#141420", cheek="#c02020", tip="#e8e8e8"),
                    pal("#7a5a3a", "#9a7a56", bars="#3a2818")),
        "ptarmigan": T("Ptarmigan", 0.8, dict(minTemp=-30, maxTemp=4, minRain=0.1, maxForest=0.3), pal("#f2f2ee", "#f8f8f6", tip="#f0f0ea", cheek="#c02020", tail="#1a1a1a")),
        "pheasant": T("Pheasant", 1.1, dict(minTemp=-6, maxTemp=26, minRain=0.3, minForestOrShrubs=0.3), pal("#a8582a", "#8a4422", head="#1a4a3a", cheek="#c02020", spots="#2a1a10", tail="#9a7a4a", bars="#3a2a14", cap="#1a3a2e"),
                      pal("#9a8058", "#b4a07c", spots="#4a3a22", tail="#8a7048")),
        "partridge": T("Grey partridge", 0.75, dict(minTemp=-8, maxTemp=24, minRain=0.2, maxForest=0.3), pal("#8a7a68", "#9ca0a4", head="#c0784a", breast="#8a90a0", bars="#6a3a22")),
        "quail": T("Quail", 0.5, dict(minTemp=0, maxTemp=30, minRain=0.15, maxForest=0.3), pal("#8a6e4a", "#c8b088", bars="#3a2a18", cap="#3a2a18")),
        "turkey": T("Wild turkey", 1.9, dict(minTemp=-8, maxTemp=28, minRain=0.3, minForest=0.4), pal("#3a2a1e", "#2a2018", head="#8aa0c0", neck="#c03030", cheek="#c03030", bars="#8a6a3a", tail="#5a4028", leg="#c0a090"),
                    pal("#4a3a2a", "#3a2e22", head="#8a8a96", bars="#7a5a3a", leg="#c0a090")),
        "capercaillie": T("Capercaillie", 1.6, dict(minTemp=-20, maxTemp=12, minRain=0.35, minForest=0.6), pal("#2a2a30", "#1a1a1e", breast="#2a4a3a", cheek="#c02020", tail="#1a1a1e", bars="#e8e8e8"),
                          pal("#8a6040", "#b08a5a", bars="#3a2818", breast="#c08a50")),
    },
    "duck": {
        "mallard": T("Mallard", 1.0, dict(minTemp=-12, maxTemp=28, minRain=0.2), pal("#8a8478", "#b8b4ae", head="#1a5a3a", neck="#1a5a3a", breast="#6a3a2a", tip="#2a4ab0", beak="#d8c030", leg="#e08020", tail="#f0f0f0"),
                     pal("#7a5e40", "#9a7e5c", spots="#3a2818", tip="#2a4ab0", beak="#c08040", leg="#e08020")),
        "teal": T("Teal", 0.65, dict(minTemp=-12, maxTemp=26, minRain=0.25), pal("#8a8a8a", "#d8ccb8", head="#8a3a22", cheek="#1a6a3a", tip="#1a7a4a", spots="#2a2a2a", leg="#6a6a6a"),
                  pal("#7a6046", "#9a8060", spots="#3a2818", tip="#1a7a4a", leg="#6a6a6a")),
        "eider": T("Eider", 1.3, dict(minTemp=-25, maxTemp=10, minRain=0.1), pal("#f0f0ea", "#141414", head="#f0f0ea", cap="#141414", cheek="#a8d0a0", breast="#e8d8c0", tip="#141414", beak="#a0a880", leg="#7a8a6a"),
                    pal("#6a4a2e", "#5a4028", bars="#2a1a10", beak="#7a7a6a", leg="#7a8a6a")),
        "merganser": T("Goosander", 1.15, dict(minTemp=-15, maxTemp=20, minRain=0.3, minForest=0.2), pal("#2a2a30", "#f0e8dc", head="#1a3a30", wing="#e8e8e4", tip="#1a1a1a", beak="#c02a20", leg="#e06030"),
                        pal("#8a8c94", "#e8e4dc", head="#8a3a20", beak="#c02a20", leg="#e06030")),
        "woodduck": T("Wood duck", 0.85, dict(minTemp=-6, maxTemp=28, minRain=0.4, minForest=0.4), pal("#3a2a3a", "#d8c8a8", head="#1a4a3a", cap="#3a2a6a", cheek="#f0f0f0", breast="#8a3a2a", tip="#2a3a8a", beak="#d04030", eye="#c02020"),
                       pal("#6a5e56", "#a89a8c", head="#6a6a6a", cheek="#f0f0f0", tip="#2a3a8a")),
    },
    "goose": {
        "greylag": T("Greylag goose", 1.0, dict(minTemp=-10, maxTemp=22, minRain=0.2), pal("#7a7a72", "#bab6ac", bars="#c8c4b8", beak="#e09040", leg="#e0a0a0", tail="#f0f0ec")),
        "canada": T("Canada goose", 1.1, dict(minTemp=-15, maxTemp=24, minRain=0.2), pal("#6a5e50", "#d0c8b8", head="#141414", neck="#141414", cheek="#f4f4f0", beak="#141414", leg="#1a1a1a", breast="#c8bcaa")),
        "snowgoose": T("Snow goose", 0.9, dict(minTemp=-25, maxTemp=10, minRain=0.1), pal("#f4f4f2", "#f8f8f6", tip="#141414", beak="#e08090", leg="#e08090")),
        "swan": T("Mute swan", 1.5, dict(minTemp=-10, maxTemp=24, minRain=0.3), pal("#f6f6f4", "#fafaf8", beak="#e06020", leg="#2a2a2a", cheek="#141414")),
    },
    "wader": {
        "heron": T("Grey heron", 1.0, dict(minTemp=-6, maxTemp=30, minRain=0.3), pal("#8a8e96", "#d8d8d8", head="#f0f0ee", cap="#1a1a1a", neck="#e0e0de", tip="#2a2a2e", beak="#d8b040", leg="#9a8a60")),
        "egret": T("Egret", 0.85, dict(minTemp=8, maxTemp=34, minRain=0.35), pal("#f6f6f4", "#fafaf8", beak="#e8c020", leg="#1a1a1a")),
        "stork": T("White stork", 1.15, dict(minTemp=2, maxTemp=30, minRain=0.25, maxForest=0.5), pal("#f4f4f2", "#f6f6f4", tip="#141414", beak="#d02a20", leg="#d0402a")),
        "crane": T("Common crane", 1.2, dict(minTemp=-6, maxTemp=24, minRain=0.3), pal("#8a8e94", "#9a9ea4", head="#141414", cap="#c02020", cheek="#f0f0ee", neck="#1a1a1a", tip="#2a2a2e", beak="#5a5a50", leg="#2a2a2a")),
        "flamingo": T("Flamingo", 1.1, dict(minTemp=14, maxTemp=36, minRain=0.05, maxRain=0.6), pal("#f0a0a8", "#f4b4b8", tip="#141414", beak="#2a2a2a", leg="#e07a88", wing="#e05a70")),
    },
    "raptor": {
        "goshawk": T("Goshawk", 1.0, dict(minTemp=-15, maxTemp=24, minRain=0.3, minForest=0.4), pal("#4a525c", "#dcdad4", bars="#3a3a3e", cheek="#2a2a2e", beak="#2a2a2a", leg="#e0c040", eye="#e08020")),
        "buzzard": T("Buzzard", 1.05, dict(minTemp=-8, maxTemp=26, minRain=0.2, maxForest=0.8), pal("#5a4230", "#c8b49a", spots="#5a3e28", beak="#2a2a2a", leg="#e0c040")),
        "eagle": T("Golden eagle", 1.6, dict(minTemp=-20, maxTemp=26, minRain=0.05, minY=1.0), pal("#4a3220", "#3e2a1c", head="#b08040", neck="#b08040", tip="#1e1610", beak="#2a2a2a", leg="#e0c040")),
        "seaeagle": T("Sea eagle", 1.7, dict(minTemp=-20, maxTemp=20, minRain=0.2), pal("#5a4630", "#4e3c28", head="#d8ccb0", tail="#f4f4f0", tip="#1e1610", beak="#e0c040", leg="#e0c040")),
        "falcon": T("Peregrine", 0.85, dict(minTemp=-20, maxTemp=32, minRain=0.05), pal("#40485a", "#e8e4dc", head="#1e2230", cheek="#1e2230", bars="#2a2a30", beak="#2a2a2a", leg="#e0c040")),
        "kite": T("Red kite", 1.1, dict(minTemp=-6, maxTemp=26, minRain=0.25, maxForest=0.7), pal("#9a4a26", "#b06a3a", head="#c8c4bc", tip="#1e1a18", tail="#c0602a", spots="#3a2010", beak="#e0c040", leg="#e0c040")),
        "vulture": T("Griffon vulture", 1.9, dict(minTemp=4, maxTemp=36, minRain=0.0, maxRain=0.5, minY=0.95), pal("#a88a6a", "#b89a78", head="#e8e0d8", neck="#f0ece6", tip="#2a2018", beak="#c8c0b0", leg="#8a8a8a")),
        "osprey": T("Osprey", 1.15, dict(minTemp=-10, maxTemp=30, minRain=0.25), pal("#3a2e24", "#f4f2ee", head="#f0eeea", cheek="#2a2420", tip="#2a2018", beak="#1a1a1a", leg="#b0b8b8", eye="#e0c040")),
    },
    "owl": {
        "barnowl": T("Barn owl", 0.85, dict(minTemp=-4, maxTemp=32, minRain=0.15), pal("#c89a5a", "#f4ece0", head="#d8a860", cheek="#f8f4ee", spots="#5a5048", beak="#d8c8b8", leg="#e8e0d4", tuft="#d8a860")),
        "tawny": T("Tawny owl", 1.0, dict(minTemp=-12, maxTemp=24, minRain=0.35, minForest=0.4), pal("#8a5a34", "#c49a70", cheek="#b88a60", bars="#4a2e18", spots="#4a2e18", beak="#c8c0a0", tuft="#8a5a34")),
        "longeared": T("Long-eared owl", 0.85, dict(minTemp=-15, maxTemp=24, minRain=0.25, minForest=0.3), pal("#8a6a48", "#d0a878", cheek="#c88a40", bars="#3a2818", tuft="#3a2818", eye="#e07010")),
        "snowy": T("Snowy owl", 1.3, dict(minTemp=-35, maxTemp=2, minRain=0.05, maxForest=0.2), pal("#f4f4f0", "#f8f8f6", spots="#4a4a48", beak="#2a2a2a", eye="#e8c020", tuft="#f4f4f0"),
                     pal("#eaeae4", "#f2f2ee", spots="#2a2a28", beak="#2a2a2a", eye="#e8c020", tuft="#eaeae4")),
        "eagleowl": T("Eagle owl", 1.45, dict(minTemp=-25, maxTemp=28, minRain=0.05, minY=0.95), pal("#7a5a38", "#c09a68", bars="#2a1a10", spots="#2a1a10", tuft="#3a2818", eye="#e86a10")),
    },
    "seabird": {
        "gull": T("Herring gull", 1.0, dict(minTemp=-10, maxTemp=26, minRain=0.1), pal("#a8b0b8", "#f6f6f4", head="#f6f6f4", tip="#141414", beak="#e8c020", leg="#e0a0a0")),
        "tern": T("Arctic tern", 0.6, dict(minTemp=-15, maxTemp=14, minRain=0.1), pal("#c8ccd4", "#eeeef0", head="#e8e8ea", cap="#141414", tail="#f4f4f4", beak="#d02a20", leg="#d02a20")),
        "puffin": T("Puffin", 0.65, dict(minTemp=-12, maxTemp=12, minRain=0.2), pal("#141418", "#f6f6f4", head="#141418", cheek="#f0f0ee", beak="#e06020", leg="#e06020")),
        "gannet": T("Gannet", 1.3, dict(minTemp=-6, maxTemp=18, minRain=0.2), pal("#f4f4f2", "#f8f8f6", head="#e8d090", tip="#141414", beak="#b8bcc0", leg="#3a3a3a")),
        "cormorant": T("Cormorant", 1.15, dict(minTemp=-8, maxTemp=30, minRain=0.15), pal("#1a1e1a", "#222622", bars="#3a4030", cheek="#e8e8e0", beak="#3a3a30", leg="#141414", eye="#2a8a4a")),
    },
    "bat": {
        "pipistrelle": T("Pipistrelle", 0.8, dict(minTemp=-6, maxTemp=30, minRain=0.2), pal("#6a4a34", "#8a6a50", wing="#2a2018", tip="#2a2018", beak="#2a2018", leg="#2a2018")),
        "noctule": T("Noctule", 1.1, dict(minTemp=-8, maxTemp=28, minRain=0.25, minForest=0.3), pal("#9a6a3a", "#a87a4a", wing="#2a2018", tip="#2a2018", beak="#2a2018", leg="#2a2018")),
        "horseshoe": T("Horseshoe bat", 0.95, dict(minTemp=0, maxTemp=30, minRain=0.2), pal("#8a7a66", "#b0a08a", wing="#4a3a30", tip="#4a3a30", beak="#a07060", leg="#3a2a20")),
        "longeared": T("Long-eared bat", 0.85, dict(minTemp=-8, maxTemp=26, minRain=0.3, minForest=0.3), pal("#8a7460", "#c0b0a0", wing="#5a4a40", tip="#5a4a40", beak="#5a4a40", leg="#3a2a20")),
        "fruitbat": T("Fruit bat", 2.2, dict(minTemp=18, maxTemp=38, minRain=0.4), pal("#3a2a1e", "#5a3e26", head="#8a5a2a", neck="#b07a3a", wing="#1e1612", tip="#1e1612", beak="#1e1612", leg="#1e1612")),
    },
}
# Bats' long ears: drawn bigger on long-eared bats by the size of the plan's ears (texture only).

# model size of each plan at size 1, in blocks (hitbox) and base scale of the shape
HIT = {"songbird": (0.3, 0.3), "corvid": (0.45, 0.4), "dove": (0.4, 0.35), "gamebird": (0.55, 0.5), "duck": (0.6, 0.5),
       "goose": (0.8, 0.9), "wader": (0.6, 1.3), "raptor": (0.6, 0.6), "owl": (0.55, 0.75), "seabird": (0.6, 0.5), "bat": (0.3, 0.3)}
KG = {"songbird": 0.03, "corvid": 0.5, "dove": 0.3, "gamebird": 1.0, "duck": 1.1, "goose": 3.3, "wader": 1.5, "raptor": 1.1,
      "owl": 0.5, "seabird": 1.0, "bat": 0.02}


def detail(px, e, side, rect, pal_, rng):
    x0, y0, pw, ph = rect
    if e.mat in ("back", "belly", "breast") and pal_.get("_spots") and side in ("north", "south", "east", "west", "down"):
        c = pal_["_spots"] + (255,)
        for _ in range(max(2, pw * ph // 14)):
            xx, yy = rng.randrange(pw), rng.randrange(ph)
            px[x0 + xx, y0 + yy] = c
    if e.mat in ("wing", "back", "tail") and pal_.get("_bars"):
        c = pal_["_bars"] + (255,)
        for yy in range(0, ph, 3):
            for xx in range(pw):
                if (xx + yy) % 4 < 2:
                    px[x0 + xx, y0 + yy] = c
    if e.mat == "wingtip" and side in ("up", "down"):
        # dark primaries at the trailing edge
        for xx in range(pw):
            for yy in range(ph):
                if xx > pw * 0.6:
                    r, g, b, a = px[x0 + xx, y0 + yy]
                    px[x0 + xx, y0 + yy] = (int(r * 0.7), int(g * 0.7), int(b * 0.7), a)
    if e.mat == "eye" and side in ("north", "south", "east", "west"):
        for yy in range(ph):
            for xx in range(pw):
                if abs(xx - pw / 2 + 0.5) < pw / 4 and abs(yy - ph / 2 + 0.5) < ph / 4:
                    px[x0 + xx, y0 + yy] = (12, 10, 8, 255)


def chick_palette(p):
    q = dict(p)
    down = tuple(min(255, int(c * 0.6 + 200 * 0.4)) for c in p["belly"])
    for k in ("back", "head", "cap", "cheek", "neck", "breast", "wing", "wingtip", "tail", "tuft"):
        q[k] = tuple(min(255, int(a * 0.55 + b * 0.45)) for a, b in zip(p[k], down))
    q["_spots"] = None; q["_bars"] = None
    return q


def drops(plan, size):
    kg = KG[plan] * size ** 3
    if plan == "bat":
        return []
    meat = max(0.25, min(6, kg * 1.2))
    out = [{"type": "item", "code": "game:poultry-raw", "quantity": {"avg": round(meat, 2), "var": round(meat * 0.2, 2)}},
           {"type": "item", "code": "game:feather", "quantity": {"avg": round(max(2, min(24, 6 + kg * 4)), 1), "var": 2}}]
    return out


def entity(plan, kinds, days_to_fledge):
    P = PLANS[plan]
    hx, hy = HIT[plan]
    water = plan in ("duck", "goose", "seabird")
    bat = plan == "bat"
    tex = {}
    for k, v in kinds.items():
        tex[f"*-{k}-*-female"] = {"base": f"{D}:entity/bird/{plan}/{k}" + ("-female" if v["f"] else "")}
        tex[f"*-{k}-*"] = {"base": f"{D}:entity/bird/{plan}/{k}"}
    young = "pup" if bat else "chick"
    tex_chick = {f"*-{k}-{young}-*": {"base": f"{D}:entity/bird/{plan}/{k}-chick"} for k in kinds}
    texture_by_type = {**tex_chick, **tex}
    size_by_type, hit_by_type, drops_by_type, health_by_type, climate_by_type = {}, {}, {}, {}, {}
    for k, v in kinds.items():
        s = v["size"]
        size_by_type[f"*-{k}-{young}-*"] = round(s * 0.55, 3)
        size_by_type[f"*-{k}-*"] = s
        hit_by_type[f"*-{k}-{young}-*"] = {"x": round(hx * s * 0.55, 3), "y": round(hy * s * 0.55, 3)}
        hit_by_type[f"*-{k}-*"] = {"x": round(hx * s, 3), "y": round(hy * s, 3)}
        d = drops(plan, s)
        drops_by_type[f"*-{k}-{young}-*"] = [dict(x, quantity={"avg": max(0.25, x["quantity"]["avg"] * 0.3), "var": 0}) for x in d][:1]
        drops_by_type[f"*-{k}-*"] = d
        hp = round(max(1, min(20, 1.5 + KG[plan] * s ** 3 * 3)), 1)
        health_by_type[f"*-{k}-{young}-*"] = max(1, round(hp * 0.4, 1))
        health_by_type[f"*-{k}-*"] = hp
        climate_by_type[f"*-{k}-adult-*"] = {"climate": v["climate"]}
    flee = ["player", "wolf-*", "fox-*", "hyena-*", "bear-*", "livingwild:raptor-*", "livingwild:owl-*"]
    if plan in ("raptor", "owl"):
        flee = ["player", "wolf-*", "bear-*", "hyena-*"]
    # flight settings per plan (read by the livingwild.flight behaviour)
    flight = {
        "speed": {"songbird": 0.022, "corvid": 0.026, "dove": 0.03, "gamebird": 0.028, "duck": 0.034, "goose": 0.034,
                  "wader": 0.024, "raptor": 0.03, "owl": 0.024, "seabird": 0.03, "bat": 0.026}[plan],
        "cruise": {"songbird": 6, "corvid": 12, "dove": 10, "gamebird": 3, "duck": 10, "goose": 18, "wader": 10,
                   "raptor": 26, "owl": 8, "seabird": 14, "bat": 6}[plan],
        "soars": plan in ("raptor", "seabird", "wader") or plan == "corvid",
        "landsOnWater": water,
        "nocturnal": plan in ("owl", "bat"),
        "fleeRange": {"raptor": 10, "owl": 8, "goose": 12, "wader": 16, "duck": 14}.get(plan, 9),
        "flightChance": {"gamebird": 0.15, "bat": 2.0, "songbird": 0.6}.get(plan, 0.5),
        "glideAnim": "glide" if plan not in ("bat", "songbird", "gamebird") else "fly",
    }
    tasks = [
        {"code": "fleeentity", "entityCodes": flee, "priority": 1.6, "movespeed": 0.035, "seekingRange": 6, "animation": "walk", "animationSpeed": 2},
        {"code": "idle", "animation": "sleep", "priority": 1.4, "priorityForCancel": 1.5, "minduration": 30000, "maxduration": 120000,
         "mincooldown": 2000, "maxcooldown": 8000,
         "duringDayTimeFrames": [{"fromHour": 10, "toHour": 18}] if P and (bat or plan == "owl") else [{"fromHour": 21, "toHour": 24}, {"fromHour": 0, "toHour": 5}],
         "stopOnHurt": True},
        {"code": "idle", "animation": "peck", "priority": 1.2, "minduration": 1500, "maxduration": 5000, "mincooldown": 3000, "maxcooldown": 12000, "stopOnHurt": True},
        {"code": "wander", "animation": "walk" if plan not in ("songbird",) else "hop", "priority": 1.0, "movespeed": 0.006 if plan != "songbird" else 0.01,
         "animationSpeed": 1.4, "preferredLightLevel": 15, "maxDistanceToSpawn": 12},
        {"code": "lookaround", "priority": 0.5},
    ]
    if not water:
        tasks.insert(1, {"code": "getoutofwater", "priority": 1.5, "movespeed": 0.02, "animation": "walk", "animationSpeed": 1.5})
    chick_tasks = [
        {"code": "fleeentity", "entityCodes": flee, "priority": 1.6, "movespeed": 0.02, "seekingRange": 5, "animation": "walk", "animationSpeed": 2.5},
        {"code": "getoutofwater", "priority": 1.5, "movespeed": 0.015, "animation": "walk", "animationSpeed": 1.5},
        {"code": "stayclosetoentity", "priority": 1.4, "entityCode": f"{D}:{plan}-*-adult-female", "movespeed": 0.012,
         "maxDistance": 4, "searchRange": 20, "animation": "walk", "animationSpeed": 2},
        {"code": "idle", "animation": "sleep", "priority": 1.2, "minduration": 20000, "maxduration": 60000, "mincooldown": 5000, "maxcooldown": 20000, "stopOnHurt": True},
        {"code": "idle", "animation": "peck", "priority": 1.1, "minduration": 1500, "maxduration": 4000, "mincooldown": 4000, "maxcooldown": 10000},
        {"code": "wander", "animation": "walk", "priority": 1.0, "movespeed": 0.005, "animationSpeed": 1.6, "maxDistanceToSpawn": 6},
    ]
    anims_client = [
        {"code": "idle", "animation": "idle", "blendMode": "AddAverage", "triggeredBy": {"defaultAnim": True}},
        {"code": "walk", "animation": "walk", "blendMode": "Average", "animationSpeed": 1.5},
        {"code": "hop", "animation": "hop", "blendMode": "Average", "animationSpeed": 1.5},
        {"code": "fly", "animation": "fly", "blendMode": "Average", "weight": 10, "supressDefaultAnimation": True},
        {"code": "glide", "animation": "glide", "blendMode": "Average", "weight": 10, "supressDefaultAnimation": True},
        {"code": "peck", "animation": "peck", "blendMode": "Average"},
        {"code": "sleep", "animation": "sleep", "blendMode": "Average", "easeInSpeed": 4, "easeOutSpeed": 4, "weight": 5},
        {"code": "swim", "animation": "swim", "blendMode": "Average", "triggeredBy": {"onControls": ["swim"]}},
        {"code": "hurt", "animation": "hurt", "blendMode": "AddAverage", "weight": 10, "animationSpeed": 2},
        {"code": "die", "animation": "die", "blendMode": "Average", "weight": 20, "triggeredBy": {"onControls": ["dead"]}},
    ]
    hours = round(days_to_fledge * 24)
    return {
        "code": plan,
        "class": "EntityAgent",
        "variantgroups": [{"code": "type", "states": list(kinds)}, {"code": "age", "states": ["adult", "chick"] if not bat else ["adult", "pup"]},
                          {"code": "gender", "states": ["male", "female"]}],
        "tags": ["animal", "huntable", "habitat-land", "livingwild-flier"],
        "weight": 2,
        "hitboxSizeByType": hit_by_type,
        "deadHitboxSizeByType": {k: {"x": v["x"], "y": round(v["y"] * 0.5, 3)} for k, v in hit_by_type.items()},
        "eyeHeight": round(hy * 0.8, 2),
        "attributes": {
            "livingwildFlight": flight, "livingwildPlan": plan,
            "creatureDiet": {"foodCategories": ["Grain", "Fruit", "Protein"], "foodTags": ["seed", "berry"]},
        },
        "client": {
            "renderer": "Shape",
            "shape": {"base": f"{D}:entity/bird/{plan}"},
            "texturesByType": {k: {"skin": v} for k, v in texture_by_type.items()},
            "sizeByType": size_by_type,
            "behaviors": [{"code": "repulseagents"}, {"code": "controlledphysics", "stepHeight": 1.1251}, {"code": "floatupwhenstuck", "onlyWhenDead": True},
                          {"code": "interpolateposition"}, {"code": "harvestable"}, {"code": "health"}],
            "animations": anims_client,
        },
        "server": {
            "behaviorsByType": {
                "*-adult-*": [
                    {"code": "repulseagents"}, {"code": "controlledphysics", "stepHeight": 1.1251},
                    {"code": "health", "currenthealthByType": health_by_type, "maxhealthByType": health_by_type},
                    {"code": "deaddecay", "hoursToDecay": 48}, {"code": "floatupwhenstuck", "onlyWhenDead": True},
                    {"code": "harvestable", "dropsByType": drops_by_type},
                ] + ([] if water else [{"code": "breathe"}]) + [
                    {"code": "emotionstates", "states": [{"code": "fleeondamage", "chance": 1, "slot": 0, "priority": 2, "accumType": "max"},
                                                          {"code": "alarmherdondamage", "chance": 1, "slot": 1, "priority": 1, "accumType": "max"}]},
                    {"code": "taskai", "aiCreatureType": "LandCreature", "aitasks": tasks},
                    {"code": "livingwild.flight"},
                ],
                "*": [
                    {"code": "repulseagents"}, {"code": "controlledphysics", "stepHeight": 1.1251},
                    {"code": "health", "currenthealthByType": health_by_type, "maxhealthByType": health_by_type},
                    {"code": "deaddecay", "hoursToDecay": 24}, {"code": "floatupwhenstuck", "onlyWhenDead": True},
                    {"code": "harvestable", "dropsByType": drops_by_type}, {"code": "breathe"},
                    {"code": "grow", "hoursToGrow": hours, "adultEntityCodesByType": {f"*-{k}-*-{g}": [f"{D}:{plan}-{k}-adult-{g}"] for k in kinds for g in ("male", "female")}},
                    {"code": "emotionstates", "states": [{"code": "fleeondamage", "chance": 1, "slot": 0, "priority": 2, "accumType": "max"}]},
                    {"code": "taskai", "aiCreatureType": "LandCreature", "aitasks": chick_tasks},
                ],
            },
            # Climate only: the game never spawns these by itself; Living Wild stocks them from this.
            "spawnconditionsByType": {**climate_by_type, "*": None},
        },
        "sounds": {},
    }


# fledging time in game days ~ the C# profiles' WeaningDays scaled (real days / 365 * 108 days a year in vanilla)
FLEDGE_REAL = {"songbird": 16, "corvid": 32, "dove": 22, "gamebird": 30, "duck": 50, "goose": 70, "wader": 50, "raptor": 60,
               "owl": 55, "seabird": 45, "bat": 30}


def main():
    total = 0
    lang = {}
    for plan, kinds in KINDS.items():
        root = build(plan)
        m = Model(root, 32, 32, scale=4, textures={"skin": f"{D}:entity/bird/{plan}/{list(kinds)[0]}"})
        size = 32
        while True:
            try:
                m.tw = m.th = size
                m.pack()
                break
            except RuntimeError:
                size *= 2
        m.textures = {"skin": f"{D}:entity/bird/{plan}/{list(kinds)[0]}"}
        w(f"shapes/entity/bird/{plan}.json", m.shape_json(animations(plan)))
        tdir = os.path.join(A, "textures", "entity", "bird", plan)
        os.makedirs(tdir, exist_ok=True)
        for i, (k, v) in enumerate(kinds.items()):
            m.paint(v["m"], 1000 + i, os.path.join(tdir, f"{k}.png"), detail)
            if v["f"]:
                m.paint(v["f"], 2000 + i, os.path.join(tdir, f"{k}-female.png"), detail)
            m.paint(chick_palette(v["f"] or v["m"]), 3000 + i, os.path.join(tdir, f"{k}-chick.png"), detail)
            for age, word in (("adult", ""), ("chick", " chick" if plan != "bat" else " pup")):
                for g in ("male", "female"):
                    lang[f"{D}:item-creature-{plan}-{k}-{'pup' if plan == 'bat' and age == 'chick' else age}-{g}"] = v["name"] + word
            total += 1
        fledge = FLEDGE_REAL[plan] / 365 * 108
        w(f"entities/bird/{plan}.json", entity(plan, kinds, fledge))
    lpath = os.path.join(A, "lang", "en.json")
    old = json.load(open(lpath)) if os.path.exists(lpath) else {}
    old.update({k.replace(f"{D}:", ""): v for k, v in lang.items()})
    w("lang/en.json", old)
    print(f"{total} kinds in {len(KINDS)} body plans")


if __name__ == "__main__":
    main()


# ------------------------------------------------------------------ the wild nest block
def nest():
    """A cup of twigs and grass with 0-4 eggs; our own boxes and pixels."""
    from PIL import Image
    import random
    rng = random.Random(7)
    tdir = os.path.join(A, "textures", "block")
    os.makedirs(tdir, exist_ok=True)
    img = Image.new("RGBA", (16, 16))
    for y in range(16):
        for x in range(16):
            base = (112, 88, 56) if (x + y * 3) % 5 else (86, 66, 40)
            k = rng.uniform(0.8, 1.15)
            img.putpixel((x, y), tuple(min(255, int(c * k)) for c in base) + (255,))
    img.save(os.path.join(tdir, "wildnest-twigs.png"))
    egg = Image.new("RGBA", (16, 16))
    for y in range(16):
        for x in range(16):
            k = rng.uniform(0.92, 1.04)
            c = (226, 218, 196) if rng.random() > 0.08 else (150, 130, 100)
            egg.putpixel((x, y), tuple(min(255, int(v * k)) for v in c) + (255,))
    egg.save(os.path.join(tdir, "wildnest-egg.png"))

    def box(name, frm, to, tex):
        faces = {s: {"texture": "#" + tex, "uv": [0, 0, 16, 16]} for s in ("north", "east", "south", "west", "up", "down")}
        return {"name": name, "from": frm, "to": to, "faces": faces}
    rim = [box("Base", [3, 0, 3], [13, 1, 13], "twigs"),
           box("RimN", [2, 1, 2], [14, 3.5, 4], "twigs"), box("RimS", [2, 1, 12], [14, 3.5, 14], "twigs"),
           box("RimW", [2, 1, 4], [4, 3.5, 12], "twigs"), box("RimE", [12, 1, 4], [14, 3, 12], "twigs")]
    spots = [([5, 1, 5], [7.5, 3, 7.5]), ([8.5, 1, 5.5], [11, 3, 8]), ([5.5, 1, 8.5], [8, 3, 11]), ([8.5, 1, 8.5], [11, 3, 11])]
    for n in range(5):
        els = rim + [box(f"Egg{i}", f, t, "egg") for i, (f, t) in enumerate(spots[:n])]
        w(f"shapes/block/wildnest-{n}.json", {"textureWidth": 16, "textureHeight": 16,
                                              "textures": {"twigs": f"{D}:block/wildnest-twigs", "egg": f"{D}:block/wildnest-egg"},
                                              "elements": els})
    w("blocktypes/wildnest.json", {
        "code": "wildnest",
        "class": "LivingWildNest",
        "variantgroups": [{"code": "eggs", "states": ["0", "1", "2", "3", "4"]}],
        "shapeByType": {"*-" + str(n): {"base": f"{D}:block/wildnest-{n}"} for n in range(5)},
        "textures": {"twigs": {"base": f"{D}:block/wildnest-twigs"}, "egg": {"base": f"{D}:block/wildnest-egg"}},
        "blockmaterial": "Plant",
        "drawtype": "json",
        "sidesolid": {"all": False}, "sideopaque": {"all": False},
        "lightAbsorption": 0,
        "replaceable": 4000,
        "resistance": 0.3,
        "collisionbox": {"x1": 0.125, "y1": 0, "z1": 0.125, "x2": 0.875, "y2": 0.22, "z2": 0.875},
        "selectionbox": {"x1": 0.125, "y1": 0, "z1": 0.125, "x2": 0.875, "y2": 0.22, "z2": 0.875},
        "dropsByType": {
            "*-0": [{"type": "item", "code": "game:stick", "quantity": {"avg": 1}}],
            **{f"*-{n}": [{"type": "item", "code": "game:stick", "quantity": {"avg": 1}},
                          {"type": "item", "code": "game:egg-chicken-raw", "quantity": {"avg": n}}] for n in range(1, 5)},
        },
        "sounds": {"place": "game:block/plant", "break": "game:block/plant", "hit": "game:block/plant"},
        "creativeinventory": {"general": ["*"]},
        "materialDensity": 200,
    })
    lpath = os.path.join(A, "lang", "en.json")
    lang = json.load(open(lpath))
    for n in range(5):
        lang[f"block-wildnest-{n}"] = "Wild bird's nest" + ("" if n == 0 else f" ({n} egg{'s' if n > 1 else ''})")
    w("lang/en.json", lang)


nest()
