"""python -I tools/make_icon.py
Draws release/icon.png (256x256) with code alone: lines of a log, most of them faded out, under a crossed-out speech mark."""
import os
from PIL import Image, ImageDraw

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
K = 4  # drawn 4 times bigger, then shrunk, so the edges are smooth
N = 256 * K
s = lambda *v: [x * K for x in v]
im = Image.new("RGB", (N, N), (13, 16, 20))
d = ImageDraw.Draw(im)
for i in range(0, N, 32 * K):  # a faint grid
    d.line([(i, 0), (i, N)], fill=(24, 30, 37), width=K)
    d.line([(0, i), (N, i)], fill=(24, 30, 37), width=K)
ORANGE, FADED, RED = (240, 150, 70), (52, 58, 66), (232, 86, 72)
# log lines: a few kept (orange), most faded
for row, (w, kept) in enumerate([(150, True), (120, False), (170, False), (90, False), (140, True), (160, False), (110, False)]):
    y = 40 + row * 28
    d.rounded_rectangle(s(36, y, 36 + w, y + 12), radius=6 * K, fill=ORANGE if kept else FADED)
# a speech bubble, crossed out
d.ellipse(s(132, 120, 228, 200), outline=ORANGE, width=8 * K)
d.polygon(s(150, 190, 140, 222, 172, 198), fill=ORANGE)
d.line(s(126, 214, 234, 106), fill=RED, width=12 * K)
im.resize((256, 256), Image.LANCZOS).save(os.path.join(ROOT, "release", "icon.png"))
print("icon", os.path.join(ROOT, "release", "icon.png"))
