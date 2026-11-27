"""Draw Saki's six base cuboids in the Classic 64 x 64 player skin layout."""
from pathlib import Path

from PIL import Image, ImageDraw

DEST = Path(__file__).resolve().parents[2] / "StandAlone/Assets/Art/Character/BlockSaki/SakiSkin.png"

HAIR = "#a8c4e0"
HAIR_SHADE = "#8faecc"
SKIN = "#f6d9c7"
SHIRT = "#f3efea"
SKIRT = "#85818a"
SHOES = "#45434c"
INK = "#504a56"

skin = Image.new("RGBA", (64, 64))
draw = ImageDraw.Draw(skin)


def fill(x, y, width, height, color):
    draw.rectangle((x, y, x + width - 1, y + height - 1), fill=color)


def box(x, y, width, depth, height, bands, top, bottom):
    """Horizontal bands wrap all four sides. The two caps occupy their own UVs."""
    fill(x + depth, y, width, depth, top)
    fill(x + depth + width, y, width, depth, bottom)
    row = y + depth
    for rows, color in bands:
        fill(x, row, 2 * (width + depth), rows, color)
        row += rows
    assert row == y + depth + height


# Hair ends at the head. An asymmetric fringe and two amber eyes carry the face.
box(0, 0, 8, 8, 8, [(8, HAIR)], HAIR, HAIR_SHADE)
fill(8, 10, 8, 6, SKIN)
fill(8, 10, 2, 2, HAIR)
fill(10, 10, 3, 1, HAIR)
fill(15, 10, 1, 3, HAIR)
for eye_x, iris_x in ((9, 10), (13, 13)):
    fill(eye_x, 12, 2, 1, "#fffaec")
    fill(iris_x, 12, 1, 1, "#9a6a36")
fill(11, 14, 2, 1, "#d59e92")
for side_x in (0, 16, 24):
    fill(side_x, 15, 8, 1, HAIR_SHADE)

# The blouse and skirt are flat bands. The ribbon is two marks on the torso.
box(16, 16, 8, 4, 12, [(9, SHIRT), (3, SKIRT)], SHIRT, SKIRT)
fill(23, 20, 2, 1, SKIN)
fill(22, 21, 4, 1, INK)
fill(23, 22, 2, 1, INK)

for arm_x, arm_y in ((40, 16), (32, 48)):
    box(arm_x, arm_y, 4, 4, 12, [(9, SHIRT), (3, SKIN)], SHIRT, SKIN)
for leg_x, leg_y in ((0, 16), (16, 48)):
    box(leg_x, leg_y, 4, 4, 12, [(5, SKIRT), (5, SKIN), (2, SHOES)], SKIRT, SHOES)

skin.save(DEST)
