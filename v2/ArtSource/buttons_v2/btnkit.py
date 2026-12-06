"""Procedural V2 button kit: chunky cartoon buttons (outline, 3D lip, dashed stitch, gloss)."""
import math, os
import numpy as np
from scipy import ndimage
from PIL import Image, ImageDraw, ImageFont, ImageFilter

SS = 4  # supersampling factor
HERE = os.path.dirname(os.path.abspath(__file__))
FONT_PATH = os.path.join(HERE, "fonts", "LilitaOne-Regular.ttf")

OUTLINE = (66, 30, 12)
CREAM = (255, 247, 222)
WHITE = (255, 255, 255)

THEMES = {
    #           face top         face bottom      lip              lip line         stitch
    "yellow": ((255, 216, 70), (255, 182, 22), (232, 122, 22), (168, 78, 10), (196, 112, 18)),
    "green":  ((156, 232, 76), (92, 196, 42), (60, 150, 30), (38, 104, 18), (52, 138, 28)),
    "blue":   ((100, 206, 252), (38, 150, 228), (22, 100, 182), (14, 70, 136), (20, 92, 162)),
    "pink":   ((255, 116, 176), (238, 60, 132), (190, 30, 96), (138, 18, 68), (255, 178, 210)),
    "red":    ((255, 118, 104), (232, 62, 56), (170, 36, 36), (120, 24, 24), (158, 36, 36)),
    "gray":   ((196, 204, 216), (152, 162, 178), (106, 114, 128), (74, 80, 92), (112, 120, 134)),
    "teal":   ((88, 224, 216), (30, 182, 186), (16, 126, 136), (10, 90, 100), (14, 118, 128)),
    "orange": ((255, 176, 66), (250, 122, 22), (200, 76, 12), (148, 50, 6), (186, 78, 10)),
    "wood":   ((240, 222, 178), (212, 186, 136), (156, 118, 72), (112, 82, 46), (150, 116, 72)),
}


def _np(m):
    return np.asarray(m) > 127


def _img(a):
    return Image.fromarray((a.astype(np.uint8) * 255))


def dilate(a, d):
    if d <= 0:
        return a.copy()
    return ndimage.distance_transform_edt(~a) <= d


def smooth(a, r):
    """Round sharp corners of a mask (blur + threshold)."""
    if r <= 0:
        return a
    return _np(_img(a).filter(ImageFilter.GaussianBlur(r)))


class Button:
    def __init__(self, w, h, theme="yellow", shape="rrect", radius=None, lip=None,
                 outline=6, stitch=True, gloss=True, ticks=True):
        self.w, self.h = w, h
        self.W, self.H = w * SS, h * SS
        self.t = THEMES[theme]
        self.shape = shape
        self.ow = outline * SS
        mn = min(w, h)
        m = outline + 3
        self.box = [m * SS, m * SS, (w - m) * SS, (h - m) * SS]
        if shape == "banner":  # leave room for ribbon tails
            self.box[0] += int(w * 0.09) * SS
            self.box[2] -= int(w * 0.09) * SS
            self.box[1] += int(h * 0.06) * SS
            self.box[3] -= int(h * 0.06) * SS
        bh = (self.box[3] - self.box[1]) / SS
        bw = (self.box[2] - self.box[0]) / SS
        self.lip = int((lip if lip is not None else min(bw, bh) * 0.08) * SS)
        if shape == "circle":
            self.radius = bw * SS / 2
        elif shape == "banner":
            self.radius = (radius if radius is not None else bh * 0.14) * SS
        else:
            self.radius = (radius if radius is not None else min(bw, bh) * 0.24) * SS
        self.stitch, self.gloss, self.ticks = stitch, gloss, ticks
        self.img = Image.new("RGBA", (self.W, self.H), (0, 0, 0, 0))
        self._yy, self._xx = np.mgrid[0:self.H, 0:self.W]

    # ---------- helpers ----------
    def mask(self):
        return Image.new("L", (self.W, self.H), 0)

    def fill(self, a, color, alpha=255):
        if alpha >= 255:
            self.img.paste(Image.new("RGBA", (self.W, self.H), tuple(color) + (255,)), (0, 0), _img(a))
        else:
            self.overlay(_img(a), color, alpha)

    def overlay(self, mask_img, color, alpha=255):
        """Alpha-composite a solid color through a (soft) L mask, preserving underlying alpha."""
        m = np.asarray(mask_img, np.float32) * (alpha / 255.0)
        layer = np.zeros((self.H, self.W, 4), np.uint8)
        layer[..., :3] = color
        layer[..., 3] = m.astype(np.uint8)
        self.img = Image.alpha_composite(self.img, Image.fromarray(layer))

    def rrect(self, box, r):
        m = self.mask()
        ImageDraw.Draw(m).rounded_rectangle([int(v) for v in box], int(r), fill=255)
        return _np(m)

    @property
    def face_box(self):
        L, T, R, B = self.box
        return (L, T, R, B - self.lip)

    # ---------- body ----------
    def body(self):
        top, bot, lipc, lipline, stitchc = self.t
        L, T, R, B = self.box
        fL, fT, fR, fB = self.face_box
        r = self.radius
        if self.shape == "banner":
            self._banner_tails()
        face = self.rrect((fL, fT, fR, fB), r)
        lip = self.rrect((L, T + self.lip, R, B), r)
        self.face = face
        body = face | lip
        self.fill(dilate(body, self.ow), OUTLINE)
        self.fill(lip, lipc)
        if self.ticks:
            d = ImageDraw.Draw(self.img)
            step = max(self.lip * 2.4, (R - L) / 9)
            x = L + r * 0.75
            tw = max(SS * 2, int(self.lip * 0.12))
            while x < R - r * 0.6:
                d.line((x, fB + self.lip * 0.25, x, B - self.lip * 0.2), fill=lipline + (255,), width=tw)
                x += step
        # face vertical gradient
        g = np.zeros((self.H, self.W, 4), np.uint8)
        t = np.clip((np.arange(self.H) - fT) / max(1, fB - fT), 0, 1)[:, None]
        for i in range(3):
            g[..., i] = (top[i] * (1 - t) + bot[i] * t).astype(np.uint8)
        g[..., 3] = 255
        self.img.paste(Image.fromarray(g), (0, 0), _img(face))
        # line between face and lip
        sep = dilate(face, max(SS * 2, self.ow * 0.4)) & ~face & lip
        self.fill(sep, lipline)
        # soft top inner highlight band
        band = face & ~np.roll(face, int(self.lip * 0.45), axis=0)
        self.fill(band, WHITE, 70)
        if self.shape == "banner":
            self._wood_grain()
        if self.stitch:
            self._stitch(stitchc)
        return self

    def _banner_tails(self):
        top, bot, lipc, lipline, _ = self.t
        L, T, R, B = self.box
        h = B - T
        tails = self.mask()
        d = ImageDraw.Draw(tails)
        w = self.W
        y0, y1 = T + h * 0.22, B - h * 0.02
        ext = max(self.ow + SS * 4, L - h * 0.32)
        d.polygon([(L + h * 0.2, y0), (ext, y0 - h * 0.05), (ext + h * 0.22, (y0 + y1) / 2), (ext, y1 + h * 0.03), (L + h * 0.2, y1)], fill=255)
        ext2 = min(self.W - self.ow - SS * 4, R + h * 0.32)
        d.polygon([(R - h * 0.2, y0), (ext2, y0 - h * 0.05), (ext2 - h * 0.22, (y0 + y1) / 2), (ext2, y1 + h * 0.03), (R - h * 0.2, y1)], fill=255)
        tails = smooth(_np(tails), SS * 1.5)
        self.fill(dilate(tails, self.ow), OUTLINE)
        self.fill(tails, lipc)
        fold = tails & ~np.roll(tails, int(h * 0.1), axis=0)
        self.fill(fold, bot)

    def _wood_grain(self):
        top, bot, lipc, lipline, _ = self.t
        fL, fT, fR, fB = self.face_box
        rng = np.random.default_rng(7)
        d = ImageDraw.Draw(self.img)
        grain = self.mask()
        gd = ImageDraw.Draw(grain)
        for k in range(5):
            y = fT + (fB - fT) * (0.18 + 0.16 * k) + rng.uniform(-6, 6) * SS
            x0 = fL + (fR - fL) * rng.uniform(0.04, 0.3)
            x1 = fR - (fR - fL) * rng.uniform(0.04, 0.3)
            gd.line((x0, y, x1, y + rng.uniform(-3, 3) * SS), fill=255, width=int(SS * 2.2))
        a = _np(grain) & self.face
        self.fill(a, lipc, 120)

    def _stitch(self, color):
        fL, fT, fR, fB = self.face_box
        mn = min(fR - fL, fB - fT)
        inset = mn * 0.085 if self.shape != "circle" else mn * 0.07
        x0, y0, x1, y1 = fL + inset, fT + inset, fR - inset, fB - inset
        sr = max(0, min(self.radius - inset, (x1 - x0) / 2, (y1 - y0) / 2))
        pts = []

        def arc(cx, cy, a0, a1):
            for k in range(90):
                a = math.radians(a0 + (a1 - a0) * k / 89)
                pts.append((cx + sr * math.cos(a), cy + sr * math.sin(a)))
        arc(x1 - sr, y0 + sr, -90, 0)
        arc(x1 - sr, y1 - sr, 0, 90)
        arc(x0 + sr, y1 - sr, 90, 180)
        arc(x0 + sr, y0 + sr, 180, 270)
        pts.append(pts[0])
        dense = []
        for (ax, ay), (bx, by) in zip(pts, pts[1:]):
            n = max(1, int(math.hypot(bx - ax, by - ay) / 3))
            for k in range(n):
                dense.append((ax + (bx - ax) * k / n, ay + (by - ay) * k / n))
        dense.append(dense[0])
        u = min(self.w, self.h) * SS
        dash, gap, wd = u * 0.055, u * 0.035, max(SS * 2, int(u * 0.013))
        m = self.mask()
        d = ImageDraw.Draw(m)
        acc = 0.0
        for (ax, ay), (bx, by) in zip(dense, dense[1:]):
            if (acc % (dash + gap)) < dash:
                d.line((ax, ay, bx, by), fill=255, width=wd)
            acc += math.hypot(bx - ax, by - ay)
        m = m.filter(ImageFilter.GaussianBlur(SS * 0.5))
        self.overlay(m, color, 235)

    def add_gloss(self):
        fL, fT, fR, fB = self.face_box
        mn = min(fR - fL, fB - fT)
        hl = Image.new("RGBA", (self.W, self.H), (0, 0, 0, 0))
        hd = ImageDraw.Draw(hl)
        if self.shape == "circle":
            ox, oy = fL + mn * 0.2, fT + mn * 0.13
        else:
            ox, oy = fL + mn * 0.09, fT + mn * 0.08
        ew, eh = mn * 0.26, mn * 0.15
        hd.ellipse((ox, oy, ox + ew, oy + eh), fill=(255, 255, 255, 150))
        hl = hl.rotate(28, center=(ox + ew / 2, oy + eh / 2))
        hd = ImageDraw.Draw(hl)
        dx, dy = ox + ew * 1.12, oy + eh * 0.05
        hd.ellipse((dx, dy, dx + mn * 0.065, dy + mn * 0.065), fill=(255, 255, 255, 170))
        alpha = np.asarray(hl)[..., 3].copy()
        alpha[~self.face] = 0
        arr = np.asarray(hl).copy()
        arr[..., 3] = alpha
        self.img = Image.alpha_composite(self.img, Image.fromarray(arr))

    # ---------- content ----------
    def stamp(self, parts, outline=None, shadow=True, shade=True):
        """parts: list of (bool mask, rgb, outlined?)."""
        ow = self.ow if outline is None else outline * SS
        union = np.zeros((self.H, self.W), bool)
        for m, _, o in parts:
            if o:
                union |= m
        if not union.any():
            ow = 0
        outl = dilate(union, ow) if ow > 0 else union
        allm = outl.copy()
        for m, _, _ in parts:
            allm |= m
        if shadow:
            sh = np.roll(allm, int(self.lip * 0.42 + SS * 2), axis=0) & ~allm & self.face
            shim = _img(sh).filter(ImageFilter.GaussianBlur(SS * 0.8))
            self.overlay(shim, self.t[3], 120)
        if ow > 0:
            self.fill(outl, OUTLINE)
        for i, (m, c, o) in enumerate(parts):
            if i > 0 and o and ow > 0:
                self.fill(dilate(m, ow * 0.6) & union, OUTLINE)
            self.fill(m, c)
            if shade:
                k = max(SS * 2, int(min(self.w, self.h) * SS * 0.03))
                lower = m & ~np.roll(m, -k, axis=0)
                darker = tuple(int(v * 0.86) for v in c)
                self.fill(lower, darker)

    def content(self, rows, color=CREAM, outline=None, gap=0.06, center=None, maxw=0.8):
        """rows: list of rows; each row is a list of ('text', str, height) or ('icon', fn, size, kwargs)."""
        fL, fT, fR, fB = self.face_box
        fw, fh = fR - fL, fB - fT
        cx0 = (fL + fR) / 2 if center is None else fL + fw * center[0]
        cy0 = (fT + fB) / 2 if center is None else fT + fh * center[1]
        # measure
        measured = []
        for row in rows:
            items = []
            for el in row:
                if el[0] == "text":
                    hgt = el[2] * fh
                    font = ImageFont.truetype(FONT_PATH, int(hgt * 1.36))
                    bb = font.getbbox(el[1])
                    items.append(["text", el[1], font, bb, bb[2] - bb[0], bb[3] - bb[1]])
                else:
                    s = el[2] * min(fw, fh)
                    items.append(["icon", el[1], s, el[3] if len(el) > 3 else {}, s * el[4] if len(el) > 4 else s, s])
            gp = gap * fh
            rw = sum(i[4] for i in items) + gp * (len(items) - 1)
            # shrink to fit width
            if rw > fw * maxw:
                k = fw * maxw / rw
                for it in items:
                    if it[0] == "text":
                        it[2] = ImageFont.truetype(FONT_PATH, max(8, int(it[2].size * k)))
                        it[3] = it[2].getbbox(it[1])
                        it[4], it[5] = it[3][2] - it[3][0], it[3][3] - it[3][1]
                    else:
                        it[2] *= k
                        it[4] *= k
                        it[5] *= k
                rw = sum(i[4] for i in items) + gp * (len(items) - 1)
            measured.append((items, rw, max(i[5] for i in items)))
        total_h = sum(m[2] for m in measured) + gap * fh * 0.9 * (len(measured) - 1)
        parts = []
        y = cy0 - total_h / 2
        for items, rw, rh in measured:
            x = cx0 - rw / 2
            cy = y + rh / 2
            for it in items:
                if it[0] == "text":
                    m = self.mask()
                    bb = it[3]
                    ImageDraw.Draw(m).text((x - bb[0], cy - (bb[1] + bb[3]) / 2), it[1], font=it[2], fill=255)
                    parts.append((_np(m), color, True))
                else:
                    parts += it[1](self, x + it[4] / 2, cy, it[2], **it[3])
                x += it[4] + gap * fh
            y += rh + gap * fh * 0.9
        self.stamp(parts, outline=outline)
        return self

    # ---------- output ----------
    def finish(self):
        if self.gloss:
            self.add_gloss()
        return self.img.resize((self.w, self.h), Image.LANCZOS)


def save_png(img, path, budget_kb=100):
    img.save(path, optimize=True)
    if os.path.getsize(path) > budget_kb * 1024:
        q = img.quantize(colors=256, method=Image.Quantize.FASTOCTREE, dither=Image.Dither.NONE)
        q.save(path, optimize=True)
    return os.path.getsize(path)


# ================= icons =================
# each: fn(btn, cx, cy, s, **kw) -> list of (mask, rgb, outlined)

def _poly(b, pts, r=0):
    m = b.mask()
    ImageDraw.Draw(m).polygon(pts, fill=255)
    return smooth(_np(m), r)


def _lines(b, pts, w, r=0):
    m = b.mask()
    d = ImageDraw.Draw(m)
    d.line(pts, fill=255, width=int(w), joint="curve")
    for (x, y) in (pts[0], pts[-1]):
        d.ellipse((x - w / 2, y - w / 2, x + w / 2, y + w / 2), fill=255)
    return smooth(_np(m), r)


def _circle(b, cx, cy, r):
    return (b._xx - cx) ** 2 + (b._yy - cy) ** 2 <= r * r


def icon_arrow(b, cx, cy, s, dir="left", color=WHITE):
    p = [(-0.46, 0), (-0.02, -0.42), (-0.02, -0.17), (0.44, -0.17), (0.44, 0.17), (-0.02, 0.17), (-0.02, 0.42)]
    if dir == "right":
        p = [(-x, y) for x, y in p]
    return [(_poly(b, [(cx + x * s, cy + y * s) for x, y in p], s * 0.025), color, True)]


def icon_triangle(b, cx, cy, s, dir="up", color=WHITE):
    ang = {"up": -90, "right": 0, "down": 90, "left": 180}[dir]
    pts = []
    for k in range(3):
        a = math.radians(ang + k * 120)
        pts.append((cx + 0.46 * s * math.cos(a), cy + 0.46 * s * math.sin(a)))
    # nudge centroid for visual balance
    off = {"up": (0, 0.06), "down": (0, -0.06), "left": (0.06, 0), "right": (-0.06, 0)}[dir]
    pts = [(x + off[0] * s, y + off[1] * s) for x, y in pts]
    return [(_poly(b, pts, s * 0.04), color, True)]


def icon_chevron(b, cx, cy, s, dir="right", color=CREAM):
    k = 1 if dir == "right" else -1
    pts = [(cx - 0.16 * s * k, cy - 0.34 * s), (cx + 0.16 * s * k, cy), (cx - 0.16 * s * k, cy + 0.34 * s)]
    return [(_lines(b, pts, s * 0.22), color, True)]


def icon_gear(b, cx, cy, s, color=WHITE, teeth=8):
    ro, rr, rh = 0.5 * s, 0.39 * s, 0.15 * s
    per = 360 / teeth
    pts = []
    for k in range(1440):
        a = k * 360 / 1440
        ph = (a % per) / per
        if ph < 0.30: r = ro
        elif ph < 0.42: r = ro - (ro - rr) * (ph - 0.30) / 0.12
        elif ph < 0.88: r = rr
        else: r = rr + (ro - rr) * (ph - 0.88) / 0.12
        ar = math.radians(a - per * 0.15 - 90)
        pts.append((cx + r * math.cos(ar), cy + r * math.sin(ar)))
    g = _poly(b, pts, s * 0.018) & ~_circle(b, cx, cy, rh)
    return [(g, color, True)]


def icon_pause(b, cx, cy, s, color=CREAM):
    bw, bh, gp = 0.27 * s, 0.84 * s, 0.14 * s
    m = b.rrect((cx - gp / 2 - bw, cy - bh / 2, cx - gp / 2, cy + bh / 2), bw * 0.45) | \
        b.rrect((cx + gp / 2, cy - bh / 2, cx + gp / 2 + bw, cy + bh / 2), bw * 0.45)
    return [(m, color, True)]


def _ellipse_rot(b, cx, cy, rx, ry, deg):
    a = math.radians(deg)
    pts = [(cx + rx * math.cos(t) * math.cos(a) - ry * math.sin(t) * math.sin(a),
            cy + rx * math.cos(t) * math.sin(a) + ry * math.sin(t) * math.cos(a))
           for t in np.linspace(0, 2 * math.pi, 120)]
    return _poly(b, pts)


def icon_music(b, cx, cy, s, color=WHITE):
    h1 = (cx - 0.22 * s, cy + 0.30 * s)
    h2 = (cx + 0.24 * s, cy + 0.20 * s)
    rx, ry = 0.17 * s, 0.13 * s
    m = _ellipse_rot(b, *h1, rx, ry, -22) | _ellipse_rot(b, *h2, rx, ry, -22)
    sw = 0.085 * s
    s1x, s2x = h1[0] + rx * 0.82, h2[0] + rx * 0.82
    top1, top2 = cy - 0.36 * s, cy - 0.46 * s
    m |= b.rrect((s1x - sw, top1, s1x, h1[1]), 0) | b.rrect((s2x - sw, top2, s2x, h2[1]), 0)
    bt = 0.17 * s
    m |= _poly(b, [(s1x - sw, top1), (s2x, top2), (s2x, top2 + bt), (s1x - sw, top1 + bt)])
    return [(smooth(m, s * 0.012), color, True)]


def icon_speaker(b, cx, cy, s, color=WHITE, waves=2):
    x = cx - 0.12 * s
    m = b.rrect((x - 0.34 * s, cy - 0.15 * s, x - 0.12 * s, cy + 0.15 * s), 0.04 * s)
    m |= _poly(b, [(x - 0.14 * s, cy - 0.15 * s), (x + 0.12 * s, cy - 0.4 * s), (x + 0.12 * s, cy + 0.4 * s), (x - 0.14 * s, cy + 0.15 * s)])
    m = smooth(m, s * 0.02)
    wm = b.mask()
    d = ImageDraw.Draw(wm)
    for i in range(waves):
        r = (0.2 + 0.17 * i) * s
        ax = x + 0.1 * s
        d.arc((ax - r, cy - r, ax + r, cy + r), -48, 48, fill=255, width=int(0.085 * s))
    w = smooth(_np(wm), s * 0.02)
    return [(m | w, color, True)]


def icon_phone_vibrate(b, cx, cy, s, color=WHITE):
    body = b.rrect((cx - 0.19 * s, cy - 0.38 * s, cx + 0.19 * s, cy + 0.38 * s), 0.08 * s)
    screen = b.rrect((cx - 0.12 * s, cy - 0.28 * s, cx + 0.12 * s, cy + 0.24 * s), 0.03 * s)
    zz = b.mask()
    d = ImageDraw.Draw(zz)
    for side in (-1, 1):
        xb = cx + side * 0.34 * s
        pts = [(xb + (0.05 * s if k % 2 else -0.05 * s) * side, cy + (-0.27 + 0.135 * k) * s) for k in range(5)]
        d.line(pts, fill=255, width=int(0.065 * s), joint="curve")
    zzm = smooth(_np(zz), s * 0.015)
    return [(body | zzm, color, True), (screen, (200, 232, 255), False)]


def icon_x(b, cx, cy, s, color=WHITE):
    k = 0.3 * s
    m = _lines(b, [(cx - k, cy - k), (cx + k, cy + k)], 0.22 * s) | _lines(b, [(cx - k, cy + k), (cx + k, cy - k)], 0.22 * s)
    return [(m, color, True)]


def icon_plus(b, cx, cy, s, color=WHITE):
    t, l = 0.26 * s, 0.4 * s
    m = b.rrect((cx - t / 2, cy - l, cx + t / 2, cy + l), t * 0.3) | b.rrect((cx - l, cy - t / 2, cx + l, cy + t / 2), t * 0.3)
    return [(m, color, True)]


def icon_check(b, cx, cy, s, color=WHITE):
    return [(_lines(b, [(cx - 0.36 * s, cy + 0.0 * s), (cx - 0.1 * s, cy + 0.27 * s), (cx + 0.38 * s, cy - 0.3 * s)], 0.2 * s), color, True)]


def icon_lock(b, cx, cy, s, color=(74, 86, 104), outlined=False):
    ring = b.mask()
    r = 0.22 * s
    ImageDraw.Draw(ring).arc((cx - r, cy - 0.38 * s, cx + r, cy - 0.38 * s + 2 * r), 180, 360, fill=255, width=int(0.1 * s))
    sh = _np(ring)
    leg = 0.1 * s
    sh |= b.rrect((cx - r, cy - 0.38 * s + r - 1, cx - r + leg, cy), 0) | b.rrect((cx + r - leg, cy - 0.38 * s + r - 1, cx + r, cy), 0)
    body = b.rrect((cx - 0.34 * s, cy - 0.06 * s, cx + 0.34 * s, cy + 0.44 * s), 0.09 * s)
    hole = _circle(b, cx, cy + 0.13 * s, 0.075 * s) | _poly(b, [(cx - 0.04 * s, cy + 0.14 * s), (cx + 0.04 * s, cy + 0.14 * s), (cx + 0.055 * s, cy + 0.3 * s), (cx - 0.055 * s, cy + 0.3 * s)])
    return [((sh | body) & ~hole, color, outlined)]


def icon_star(b, cx, cy, s, color=(255, 214, 60), inner=0.45, rot=-90):
    pts = []
    for k in range(10):
        r = 0.5 * s if k % 2 == 0 else 0.5 * s * inner
        a = math.radians(rot + k * 36)
        pts.append((cx + r * math.cos(a), cy + r * math.sin(a)))
    return _poly(b, pts, s * 0.02)


def icon_shop(b, cx, cy, s, color=None):
    parts = []
    # bushes
    bush = _circle(b, cx - 0.38 * s, cy + 0.32 * s, 0.1 * s) | _circle(b, cx - 0.27 * s, cy + 0.36 * s, 0.08 * s) | \
        _circle(b, cx + 0.38 * s, cy + 0.32 * s, 0.1 * s) | _circle(b, cx + 0.27 * s, cy + 0.36 * s, 0.08 * s)
    house = b.rrect((cx - 0.31 * s, cy - 0.08 * s, cx + 0.31 * s, cy + 0.4 * s), 0.03 * s)
    door = b.rrect((cx - 0.12 * s, cy + 0.08 * s, cx + 0.12 * s, cy + 0.4 * s), 0.04 * s)
    aw = _poly(b, [(cx - 0.4 * s, cy - 0.06 * s), (cx - 0.33 * s, cy - 0.28 * s), (cx + 0.33 * s, cy - 0.28 * s), (cx + 0.4 * s, cy - 0.06 * s)])
    n = 5
    for k in range(n):
        x = cx - 0.4 * s + 0.8 * s * (k + 0.5) / n
        aw |= _circle(b, x, cy - 0.06 * s, 0.4 * s / n)
    stripes = np.zeros_like(aw)
    for k in range(n):
        if k % 2 == 0:
            x0 = cx - 0.4 * s + 0.8 * s * k / n
            stripes |= (b._xx >= x0) & (b._xx < x0 + 0.8 * s / n)
    coin = _circle(b, cx, cy - 0.33 * s, 0.15 * s)
    star = icon_star(b, cx, cy - 0.33 * s, 0.17 * s)
    parts.append((house, (255, 236, 190), True))
    parts.append((door, (96, 184, 244), True))
    parts.append((door & (b._xx - b._yy > cx - cy + 0.08 * s) & (b._xx - b._yy < cx - cy + 0.14 * s), (200, 236, 255), False))
    parts.append((aw, (255, 250, 236), True))
    parts.append((aw & stripes, (232, 56, 60), False))
    parts.append((coin, (255, 196, 36), True))
    parts.append((star, (255, 236, 130), False))
    parts.insert(0, (bush, (120, 200, 56), True))
    return parts


# ================= extra icons / assets (pause popup v2) =================
THEMES["cream"] = ((255, 251, 240), (255, 240, 212), (226, 192, 144), (180, 140, 90), (222, 196, 156))


def icon_play(b, cx, cy, s, color=WHITE):
    return icon_triangle(b, cx, cy, s * 0.95, dir="right", color=color)


def icon_restart(b, cx, cy, s, color=WHITE):
    """Circular arrow, gap at the top-right, head pointing clockwise into the gap."""
    r = 0.33 * s
    w = 0.14 * s
    a0, a1 = 0, 285  # PIL arc: degrees clockwise from 3 o'clock
    m = b.mask()
    ImageDraw.Draw(m).arc((cx - r, cy - r, cx + r, cy + r), a0, a1, fill=255, width=int(w))
    arc = smooth(_np(m), s * 0.012)
    rc = r - w / 2
    a = math.radians(a1)
    px, py = cx + rc * math.cos(a), cy + rc * math.sin(a)
    tx, ty = -math.sin(a), math.cos(a)   # clockwise tangent (screen space, y down)
    nx, ny = math.cos(a), math.sin(a)
    half, L = 0.2 * s, 0.24 * s
    head = _poly(b, [(px + nx * half, py + ny * half), (px - nx * half, py - ny * half),
                     (px + tx * L, py + ty * L)], s * 0.015)
    return [(arc | head, color, True)]


def icon_home(b, cx, cy, s, color=WHITE):
    roof = _poly(b, [(cx - 0.46 * s, cy - 0.02 * s), (cx, cy - 0.44 * s), (cx + 0.46 * s, cy - 0.02 * s),
                     (cx + 0.36 * s, cy + 0.06 * s), (cx, cy - 0.3 * s), (cx - 0.36 * s, cy + 0.06 * s)], s * 0.025)
    body = b.rrect((cx - 0.3 * s, cy - 0.1 * s, cx + 0.3 * s, cy + 0.42 * s), 0.05 * s)
    door = b.rrect((cx - 0.09 * s, cy + 0.12 * s, cx + 0.09 * s, cy + 0.42 * s), 0.04 * s)
    return [((roof | body) & ~door, color, True)]


def with_slash(fn):
    """Wrap an icon: grey it slightly and add a red diagonal slash (the 'off' state)."""
    def f(b, cx, cy, s, **kw):
        parts = fn(b, cx, cy, s, **kw)
        k = 0.42 * s
        slash = _lines(b, [(cx - k, cy - k), (cx + k, cy + k)], 0.13 * s)
        return parts + [(slash, (236, 76, 64), True)]
    return f


def text_image(text, h, fill=(255, 216, 70), pad=None):
    """Standalone outlined title text (no button)."""
    font = ImageFont.truetype(FONT_PATH, int(h * SS * 1.36))
    bb = font.getbbox(text)
    tw, th = bb[2] - bb[0], bb[3] - bb[1]
    pad = pad if pad is not None else int(h * 0.22)
    w = int(tw / SS) + pad * 2
    hh = int(th / SS) + pad * 2
    b = Button(w, hh, theme="yellow", stitch=False, gloss=False, ticks=False)
    b.face = np.ones((b.H, b.W), bool)
    m = b.mask()
    ImageDraw.Draw(m).text(((b.W - tw) / 2 - bb[0], (b.H - th) / 2 - bb[1] - pad * SS * 0.15), text, font=font, fill=255)
    b.lip = int(h * SS * 0.12)
    b.ow = int(max(4, h * 0.075) * SS)
    b.t = THEMES["orange"]
    b.stamp([(_np(m), fill, True)])
    return b.img.resize((w, hh), Image.LANCZOS)


def flat_pill(w, h, color, radius=None):
    img = Image.new("RGBA", (w * SS, h * SS), (0, 0, 0, 0))
    r = (radius if radius is not None else h / 2) * SS
    ImageDraw.Draw(img).rounded_rectangle((0, 0, w * SS - 1, h * SS - 1), int(r), fill=tuple(color) + (255,))
    return img.resize((w, h), Image.LANCZOS)


# ================= extra icons (win / lose / confirm / settings popups) =================
def icon_star_white(b, cx, cy, s, color=WHITE):
    return [(icon_star(b, cx, cy + 0.03 * s, s * 1.02, inner=0.48), color, True)]


def icon_video(b, cx, cy, s, color=WHITE):
    body = b.rrect((cx - 0.44 * s, cy - 0.3 * s, cx + 0.2 * s, cy + 0.3 * s), 0.09 * s)
    lens = _poly(b, [(cx + 0.16 * s, cy - 0.06 * s), (cx + 0.46 * s, cy - 0.25 * s),
                     (cx + 0.46 * s, cy + 0.25 * s), (cx + 0.16 * s, cy + 0.06 * s)], s * 0.02)
    tri = _poly(b, [(cx - 0.2 * s, cy - 0.15 * s), (cx + 0.02 * s, cy), (cx - 0.2 * s, cy + 0.15 * s)], s * 0.012)
    return [((body | lens) & ~tri, color, True)]


def icon_grid(b, cx, cy, s, color=WHITE):
    m = np.zeros((b.H, b.W), bool)
    c, g = 0.25 * s, 0.07 * s
    for i in range(3):
        for j in range(3):
            x = cx + (i - 1) * (c + g)
            y = cy + (j - 1) * (c + g)
            m |= b.rrect((x - c / 2, y - c / 2, x + c / 2, y + c / 2), c * 0.28)
    return [(m, color, True)]


def icon_undo(b, cx, cy, s, color=WHITE):
    w = 0.13 * s
    r = 0.25 * s
    ax, ay = cx + 0.1 * s, cy + 0.06 * s     # arc centre (right half circle)
    m = b.mask()
    d = ImageDraw.Draw(m)
    d.arc((ax - r, ay - r, ax + r, ay + r), -90, 90, fill=255, width=int(w))
    top = ay - r + w / 2
    bot = ay + r - w / 2
    d.line((ax, top, cx - 0.12 * s, top), fill=255, width=int(w))
    d.line((ax, bot, cx - 0.3 * s, bot), fill=255, width=int(w))
    x = cx - 0.3 * s
    d.ellipse((x - w / 2, bot - w / 2, x + w / 2, bot + w / 2), fill=255)
    body = smooth(_np(m), s * 0.01)
    hx = cx - 0.12 * s
    head = _poly(b, [(hx, top - 0.2 * s), (hx, top + 0.2 * s), (hx - 0.26 * s, top)], s * 0.015)
    return [(body | head, color, True)]


def rays_image(size=512, color=(255, 236, 150), n=16):
    S = size * SS
    img = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    c = S / 2
    for k in range(n):
        a0 = 360 / n * k
        d.pieslice((0, 0, S - 1, S - 1), a0, a0 + 360 / n * 0.5, fill=color + (255,))
    # radial fade
    yy, xx = np.mgrid[0:S, 0:S]
    rr = np.sqrt((xx - c) ** 2 + (yy - c) ** 2) / c
    fade = np.clip(1.0 - rr, 0, 1) ** 1.2
    arr = np.asarray(img).astype(np.float32)
    arr[..., 3] *= fade * 0.85
    glow = (np.clip(1.0 - rr * 1.6, 0, 1) ** 2) * 200
    arr[..., 3] = np.maximum(arr[..., 3], glow)
    arr[..., :3] = np.where(glow[..., None] > arr[..., 3:4] * 0.99, np.array(color, np.float32), arr[..., :3])
    return Image.fromarray(arr.clip(0, 255).astype(np.uint8)).resize((size, size), Image.LANCZOS)
