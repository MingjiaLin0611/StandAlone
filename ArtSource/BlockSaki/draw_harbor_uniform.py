"""Paint the harbor sentry's uniform on the BlockSaki classic 64px skin atlas."""
from pathlib import Path

from PIL import Image, ImageDraw

texture = Image.new("RGBA", (64, 64))
paint = ImageDraw.Draw(texture)


def rect(x, y, w, h, color):
    paint.rectangle((x, y, x + w - 1, y + h - 1), fill=color)


def cuboid(x, y, w, d, bands):
    rect(x + d, y, w, d, bands[0][1])
    rect(x + d + w, y, w, d, bands[-1][1])
    row = y + d
    for height, color in bands:
        rect(x, row, (w + d) * 2, height, color)
        row += height


# Navy watch cap, ribbed brim, weathered face.
navy, rib, skin, shadow = "#293740", "#454e54", "#ba8a6a", "#796052"
cuboid(0, 0, 8, 8, [(3, navy), (1, rib), (4, shadow)])
for x in range(0, 32, 3):
    rect(x, 10, 1, 2, "#37454b")
rect(8, 12, 8, 4, skin)
for x in (9, 13):
    rect(x, 12, 2, 1, "#403c39")
rect(11, 13, 2, 1, "#a5765c")
rect(10, 15, 4, 1, shadow)
for x in (5, 17):
    rect(x, 12, 2, 2, skin)

# Faded harbor jacket, webbing and two front pockets.
coat, seam, canvas, belt = "#54634f", "#394c42", "#707762", "#393c38"
cuboid(16, 16, 8, 4, [(2, coat), (7, canvas), (1, belt), (2, coat)])
for x in (20, 26):
    rect(x, 20, 2, 4, seam)
for x in (20, 25):
    rect(x, 25, 3, 3, "#555e4b")
    rect(x, 25, 3, 1, "#839079")
rect(23, 29, 2, 1, "#a6a295")
rect(32, 23, 8, 1, seam)
for x, y in ((40, 16), (32, 48)):
    cuboid(x, y, 4, 4, [(6, coat), (1, seam), (2, coat), (1, belt), (2, "#504d45")])
    rect(x + 1, y + 6, 3, 2, "#c89048")
    rect(x + 1, y + 7, 3, 1, "#f4c578")

# Heavy trousers and scuffed rubber boots.
for x, y in ((0, 16), (16, 48)):
    cuboid(x, y, 4, 4, [(6, "#414c48"), (1, "#38433f"), (2, "#4e5950"),
                          (2, "#353a38"), (1, "#272c2b")])
    rect(x + 4, y + 9, 4, 2, "#56605a")
    rect(x + 4, y + 14, 4, 1, "#4b504b")

dest = Path(__file__).resolve().parents[2] / "StandAlone/Assets/Art/Character/BlockSaki/HarborUniform.png"
texture.save(dest)
