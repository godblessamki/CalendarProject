"""Drawing helpers for build.py: SVG boxes, connectors and small HTML pieces."""
from html import escape as e

PINK, CYAN, ORANGE, YELLOW = "#FF3EA5", "#2DE2E6", "#FF8A3D", "#FFD166"
TEXT, MUTED, NIGHT, PANEL = "#F7F1FF", "#C9B8E0", "#1A1033", "#261845"
DELETE = {"cascade": PINK, "restrict": CYAN, "setnull": YELLOW}


def t(x, y, s, size=11, fill=TEXT, anchor="start", cls="", weight=400):
    return (f'<text x="{x}" y="{y}" font-size="{size}" fill="{fill}" text-anchor="{anchor}" '
            f'font-weight="{weight}" class="{cls}">{e(s)}</text>')


def svg(w, h, body, label):
    return f'<svg class="dia" viewBox="0 0 {w} {h}" width="{w}" height="{h}" role="img" aria-label="{e(label)}">{body}</svg>'


def rect(x, y, w, h, fill=PANEL, stroke="rgba(255,255,255,.2)", r=8, extra=""):
    return f'<rect x="{x}" y="{y}" width="{w}" height="{h}" rx="{r}" fill="{fill}" stroke="{stroke}" {extra}/>'


def header(x, y, w, h, title, color, r=8):
    return (f'<path d="M{x},{y+h} V{y+r} Q{x},{y} {x+r},{y} H{x+w-r} Q{x+w},{y} {x+w},{y+r} V{y+h} Z" fill="{color}"/>'
            + t(x + 10, y + h - 8, title, 13, NIGHT, cls="anton"))


class Table:
    """Database table: rows are (column, type, key) with key in '', PK, FK."""
    RH, HD = 20, 27

    def __init__(self, x, y, w, name, rows, color):
        self.x, self.y, self.w, self.name, self.rows, self.color = x, y, w, name, rows, color
        self.h = self.HD + self.RH * len(rows) + 4
        self.cx, self.right, self.bottom = x + w / 2, x + w, y + self.h

    def row(self, col):
        i = [r[0] for r in self.rows].index(col)
        return self.y + self.HD + self.RH * (i + .5) + 2

    def draw(self):
        o = rect(self.x, self.y, self.w, self.h) + header(self.x, self.y, self.w, self.HD, self.name, self.color)
        for i, (c, ty, key) in enumerate(self.rows):
            y = self.y + self.HD + self.RH * i + 2
            if i % 2:
                o += f'<rect x="{self.x+1}" y="{y}" width="{self.w-2}" height="{self.RH}" fill="rgba(255,255,255,.04)"/>'
            if key:
                o += t(self.x + 8, y + 14, key, 8.5, YELLOW if key == "PK" else CYAN, weight=700)
            o += t(self.x + 27, y + 14, c, 10.5, weight=600 if key else 400)
            o += t(self.right - 8, y + 14, ty, 9, MUTED, "end")
        return o


class Cls:
    """UML class: sections are lists of member strings, separated by a rule."""
    RH, HD = 17, 27

    def __init__(self, x, y, w, name, sections, color, stereo="", dashed=False):
        self.x, self.y, self.w, self.name, self.sections = x, y, w, name, sections
        self.color, self.stereo, self.dashed = color, stereo, dashed
        self.h = self.HD + sum(self.RH * len(s) + 8 for s in sections)
        self.cx, self.right, self.bottom = x + w / 2, x + w, y + self.h

    def draw(self):
        o = rect(self.x, self.y, self.w, self.h, extra='stroke-dasharray="5 4"' if self.dashed else "")
        o += header(self.x, self.y, self.w, self.HD, self.name, self.color)
        if self.stereo:
            o += t(self.right - 8, self.y + 18, f"«{self.stereo}»", 9, NIGHT, "end", weight=600)
        y = self.y + self.HD
        for n, s in enumerate(self.sections):
            if n:
                o += f'<path d="M{self.x},{y} H{self.right}" stroke="rgba(255,255,255,.2)"/>'
            for i, m in enumerate(s):
                o += t(self.x + 9, y + 4 + self.RH * i + 12, m, 10.2)
            y += self.RH * len(s) + 8
        return o


def path(pts, color, dash="", width=1.8, marker=""):
    d = "M" + " L".join(f"{x},{y}" for x, y in pts)
    m = f'marker-end="url(#{marker})"' if marker else ""
    return f'<path d="{d}" fill="none" stroke="{color}" stroke-width="{width}" stroke-linejoin="round" stroke-dasharray="{dash}" {m}/>'


def _unit(a, b):
    dx, dy = b[0] - a[0], b[1] - a[1]
    n = (dx * dx + dy * dy) ** .5 or 1
    return dx / n, dy / n


def one(pts, color, optional=False):
    """'Exactly one' bar (or a circle and bar for zero-or-one) at the start of the line."""
    (x, y), (ux, uy) = pts[0], _unit(pts[0], pts[1])
    bx, by = x + ux * 6, y + uy * 6
    o = f'<path d="M{bx-uy*5},{by+ux*5} L{bx+uy*5},{by-ux*5}" stroke="{color}" stroke-width="1.8"/>'
    if optional:
        o += f'<circle cx="{x+ux*12}" cy="{y+uy*12}" r="3.4" fill="{NIGHT}" stroke="{color}" stroke-width="1.5"/>'
    return o


def many(pts, color):
    """Crow's foot at the end of the line."""
    (x, y), (ux, uy) = pts[-1], _unit(pts[-1], pts[-2])
    ax, ay = x + ux * 9, y + uy * 9
    return (f'<path d="M{ax},{ay} L{x-uy*5},{y+ux*5} M{ax},{ay} L{x+uy*5},{y-ux*5}" stroke="{color}" stroke-width="1.6"/>')


def rel(pts, kind, optional=False):
    c = DELETE[kind]
    return path(pts, c) + one(pts, c, optional) + many(pts, c)


def diamond(pts, color, filled=True):
    (x, y), (ux, uy) = pts[0], _unit(pts[0], pts[1])
    p = [(x, y), (x + ux * 6 - uy * 4, y + uy * 6 + ux * 4), (x + ux * 12, y + uy * 12), (x + ux * 6 + uy * 4, y + uy * 6 - ux * 4)]
    return f'<polygon points="{" ".join(f"{a},{b}" for a, b in p)}" fill="{color if filled else NIGHT}" stroke="{color}" stroke-width="1.4"/>'


MARKERS = "".join(
    f'<marker id="{n}-{k}" viewBox="0 0 10 10" refX="9" refY="5" markerWidth="{s}" markerHeight="{s}" orient="auto-start-reverse">'
    f'<path d="{d}" fill="{c if f else NIGHT}" stroke="{c}" stroke-width="1.2"/></marker>'
    for k, c in dict(pink=PINK, cyan=CYAN, orange=ORANGE, yellow=YELLOW, muted=MUTED).items()
    for n, d, f, s in (("arr", "M0,1 L9,5 L0,9 Z", True, 7), ("tri", "M0,0 L9,5 L0,10 Z", False, 11)))
DEFS = f'<svg width="0" height="0" style="position:absolute"><defs>{MARKERS}</defs></svg>'


def table(head, rows, widths=None, cls=""):
    col = "".join(f'<col style="width:{w}">' for w in widths) if widths else ""
    return (f'<table class="{cls}"><colgroup>{col}</colgroup><thead><tr>' + "".join(f"<th>{h}</th>" for h in head)
            + "</tr></thead><tbody>" + "".join("<tr>" + "".join(f"<td>{c}</td>" for c in r) + "</tr>" for r in rows) + "</tbody></table>")
