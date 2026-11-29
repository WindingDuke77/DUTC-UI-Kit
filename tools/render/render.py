"""Draws sprite JSON (from the runner) the way Space Engineers draws LCD sprites.

No game files are stored here: fonts and textures are read from your own install
(the SEBin environment variable, set by preview.ps1, points at the game's Bin64 folder).

How the game lays sprites out, which this reproduces:
  * TEXTURE: Position is the centre; LEFT/RIGHT alignment shifts it by half the width;
    rotation is clockwise radians; texture is stretched to Size and tinted by Color.
  * TEXT: laid out in a box Size.X wide (default: texture width); CENTER/RIGHT shift the
    box left by half/all of that width, then align the line inside it. Font scale is
    RotationOrScale * 0.77837836 (= 28.8px line at scale 1), 1px extra letter spacing,
    kerning applied while drawing but not when measuring the line for alignment, and each
    glyph sits at y + (lsb + heightOffset + 3.8333) * scale.
Usage: python render.py <json dir> <png dir>
"""
import json, math, os, sys
import xml.etree.ElementTree as ET
from PIL import Image

SE = os.path.join(os.environ["SEBin"], os.pardir, "Content")
SS = 2  # supersampling factor
FONT_XML = {"White": r"Fonts\white\FontDataPA.xml", "Monospace": r"Fonts\monospace\FontDataPA.xml"}
TEXTURES = {
    "SquareSimple": r"Textures\GUI\Blank.dds", "Circle": r"Textures\Sprites\Circle.dds",
    "CircleHollow": r"Textures\Sprites\Circle_Hollow.dds", "SemiCircle": r"Textures\Sprites\Semi_Circle.dds",
    "Triangle": r"Textures\Sprites\Triangle.dds", "RightTriangle": r"Textures\Sprites\Right_Triangle.dds",
    "SquareHollow": r"Textures\Sprites\Square_Hollow.dds", "Danger": r"Textures\Sprites\DangerZone.dds",
}
FONT_SCALE = 0.7783783674240112


class Font:
    def __init__(self, xml_path):
        ns = {"b": "http://xna.microsoft.com/bitmapfont"}
        root = ET.parse(os.path.join(SE, xml_path)).getroot()
        self.base = int(root.get("base")); self.line_height = int(root.get("height"))
        folder = os.path.dirname(os.path.join(SE, xml_path))
        self.bitmaps = {}
        for b in root.find("b:bitmaps", ns):
            im = Image.open(os.path.join(folder, b.get("name"))); im.load()
            self.bitmaps[int(b.get("id"))] = im.convert("RGBA")
        self.glyphs = {}
        for g in root.find("b:glyphs", ns):
            ch = chr(int(g.get("code"), 16))
            x, y = map(int, (g.get("loc") or g.get("origin")).split(","))
            w, h = map(int, g.get("size").split("x"))
            self.glyphs[ch] = dict(bm=int(g.get("bm")), x=x, y=y, w=w, h=h, aw=int(g.get("aw")),
                                   lsb=int(g.get("lsb")), ho=int(g.get("ho") or 0))
        self.kern = {}
        kp = root.find("b:kernpairs", ns)
        if kp is not None:
            for k in kp:
                self.kern[(k.get("left")[0], k.get("right")[0])] = int(k.get("adjust"))
        self.spacing = 1
        self.cache = {}

    def glyph(self, c):
        if c in self.glyphs: return self.glyphs[c]
        if not c.isspace() and ord(c) >= 32: return self.glyphs.get("\u25a1")
        return None

    def bitmap(self, c, g):
        if c not in self.cache:
            self.cache[c] = self.bitmaps[g["bm"]].crop((g["x"], g["y"], g["x"] + g["w"], g["y"] + g["h"]))
        return self.cache[c]


fonts = {}
textures = {}


def font(name):
    name = name if name in FONT_XML else "White"
    if name not in fonts: fonts[name] = Font(FONT_XML[name])
    return fonts[name]


def texture(name):
    if name not in textures:
        path = TEXTURES.get(name)
        if path is None:
            print("  unknown texture", name, "- drawn as square"); path = TEXTURES["SquareSimple"]
        im = Image.open(os.path.join(SE, path)); im.load(); textures[name] = im.convert("RGBA")
    return textures[name]


def tint(im, color):
    r, g, b, a = [c / 255.0 for c in color]
    bands = im.split()
    out = [bands[0].point(lambda v: v * r), bands[1].point(lambda v: v * g),
           bands[2].point(lambda v: v * b), bands[3].point(lambda v: v * a)]
    return Image.merge("RGBA", out)


def paste(canvas, im, x, y, clip):
    """alpha-composite im with its top-left at (x, y) supersampled px, honouring clip."""
    x, y = int(round(x)), int(round(y))
    x0, y0, x1, y1 = 0, 0, canvas.width, canvas.height
    if clip: x0, y0, x1, y1 = clip
    left, top = max(x, x0), max(y, y0)
    right, bottom = min(x + im.width, x1), min(y + im.height, y1)
    if right <= left or bottom <= top: return
    piece = im.crop((left - x, top - y, right - x, bottom - y))
    canvas.alpha_composite(piece, (left, top))


def draw_texture(canvas, sp, tex_size, clip):
    size = sp.get("size") or tex_size
    pos = list(sp.get("pos") or [tex_size[0] / 2, tex_size[1] / 2])
    color = sp.get("color") or [255, 255, 255, 255]
    if sp["align"] == 0: pos[0] += size[0] * 0.5
    elif sp["align"] == 1: pos[0] -= size[0] * 0.5
    w, h = max(1, int(round(abs(size[0]) * SS))), max(1, int(round(abs(size[1]) * SS)))
    im = tint(texture(sp["data"]).resize((w, h), Image.BILINEAR), color)
    rot = sp.get("rot") or 0
    if abs(rot) > 1e-5:
        im = im.rotate(-math.degrees(rot), resample=Image.BICUBIC, expand=True)
    paste(canvas, im, pos[0] * SS - im.width / 2, pos[1] * SS - im.height / 2, clip)


def draw_text(canvas, sp, tex_size, clip):
    text = sp.get("data") or ""
    if not text: return
    f = font(sp.get("font") or "White")
    size = sp.get("size") or tex_size
    pos = list(sp.get("pos") or [tex_size[0] / 2, tex_size[1] / 2])
    color = sp.get("color") or [255, 255, 255, 255]
    align = sp["align"]
    if align == 1: pos[0] -= size[0]
    elif align == 2: pos[0] -= size[0] * 0.5
    box_w = int(round(size[0]))
    s = (sp.get("rot") or 0) * FONT_SCALE
    if s == 0: return
    spacing = f.spacing * s

    def line_len(start):
        n = 0.0
        for i in range(start, len(text)):
            if text[i] == "\n":
                return n + (i - start) * spacing
            g = f.glyph(text[i])
            if g: n += g["aw"] * s
            if i == len(text) - 1: n += (i - start) * spacing
        return n

    def align_off(start):
        if align == 0: return 0.0
        rest = box_w - line_len(start)
        return rest / 2 if align == 2 else rest

    x = pos[0] + align_off(0)
    line, last = 0, "\0"
    for j, c in enumerate(text):
        if c == "\n":
            line += 1; x = pos[0] + align_off(j + 1); continue
        g = f.glyph(c)
        if g is None: continue
        x += f.kern.get((last, c), 0) * s
        last = c
        y = pos[1] + (g["lsb"] + g["ho"] + 3.8333333 + line * f.line_height) * s
        x += g["lsb"] * s
        if g["w"] and g["h"]:
            gw, gh = max(1, int(round(g["w"] * s * SS))), max(1, int(round(g["h"] * s * SS)))
            im = tint(f.bitmap(c, g).resize((gw, gh), Image.BILINEAR), color)
            paste(canvas, im, x * SS, y * SS, clip)
        x += (g["aw"] - g["lsb"]) * s
        if j < len(text) - 1: x += spacing


def render(path_json, path_png):
    data = json.load(open(path_json))
    tex_size = data["size"]
    canvas = Image.new("RGBA", (int(tex_size[0] * SS), int(tex_size[1] * SS)), (0, 0, 0, 255))
    clip = None
    for sp in data["sprites"]:
        t = sp["type"]  # SpriteType: TEXTURE = 0, TEXT = 2, CLIP_RECT = 4
        if t == 0: draw_texture(canvas, sp, tex_size, clip)
        elif t == 2: draw_text(canvas, sp, tex_size, clip)
        elif t == 4:
            if sp.get("pos") and sp.get("size"):
                x, y = sp["pos"]; w, h = sp["size"]
                clip = (int(x * SS), int(y * SS), int((x + w) * SS), int((y + h) * SS))
            else:
                clip = None
    canvas.resize((int(tex_size[0]), int(tex_size[1])), Image.BOX).convert("RGB").save(path_png)


if __name__ == "__main__":
    src, dst = sys.argv[1], sys.argv[2]
    os.makedirs(dst, exist_ok=True)
    for name in sorted(os.listdir(src)):
        if name.endswith(".json"):
            render(os.path.join(src, name), os.path.join(dst, name[:-5] + ".png"))
            print("rendered", name[:-5])
