"""Renders the app icon: rounded tile in Rayburst's brand purple with a speed curve.

Each size in the .ico is drawn separately instead of downscaled, so the 16px entry
uses a bolder, simpler curve that still reads on a taskbar.

Run with any Python 3 that has Pillow + numpy:
    python make_icon.py
Writes assets/icon.png (1024), assets/icon-256.png and RayburstSpeedFloat.ico.
"""

import os
import struct

import numpy as np
from PIL import Image, ImageDraw, ImageFilter

# Rayburst brand purple (#9E74D5) as the middle tone of a diagonal gradient.
TOP_LEFT = np.array([186, 141, 243])
BOTTOM_RIGHT = np.array([120, 79, 190])
RADIUS_RATIO = 0.225

# Normalised curve points (x, y in 0..1). Two profiles: the small one drops detail
# so the glyph survives 16-24 px.
DETAIL_POINTS = [(0.13, 0.70), (0.34, 0.60), (0.47, 0.66), (0.63, 0.46), (0.79, 0.52), (0.87, 0.34)]
BOLD_POINTS = [(0.14, 0.68), (0.40, 0.55), (0.62, 0.60), (0.86, 0.32)]
BASELINE_RATIO = 0.80

SIZES = [(16, 16), (20, 20), (24, 24), (32, 32), (40, 40), (48, 48), (64, 64), (128, 128), (256, 256)]


def diagonal_gradient(size):
    y, x = np.mgrid[0:size, 0:size]
    t = (x + y) / (2.0 * size - 2.0)
    rgb = TOP_LEFT[None, None, :] + (BOTTOM_RIGHT - TOP_LEFT)[None, None, :] * t[..., None]
    return Image.fromarray(rgb.astype(np.uint8), "RGB").convert("RGBA")


def rounded_mask(size, radius):
    mask = Image.new("L", (size, size), 0)
    ImageDraw.Draw(mask).rounded_rectangle([0, 0, size - 1, size - 1], radius=radius, fill=255)
    return mask


def render(size, bold):
    ss = 4
    s = size * ss
    radius = int(s * RADIUS_RATIO)

    tile = diagonal_gradient(s)
    tile.putalpha(rounded_mask(s, radius))

    glow = Image.new("L", (s, s), 0)
    ImageDraw.Draw(glow).ellipse([-s * 0.35, -s * 0.55, s * 0.95, s * 0.55], fill=70)
    glow = glow.filter(ImageFilter.GaussianBlur(s * 0.10))
    tile = Image.composite(Image.new("RGBA", (s, s), (255, 255, 255, 255)), tile, glow.point(lambda v: v // 3))

    points = [(x * s, y * s) for x, y in (BOLD_POINTS if bold else DETAIL_POINTS)]
    line_w = int(s * (0.085 if bold else 0.052))
    dot_r = int(s * (0.0 if bold else 0.030))

    if not bold:
        area = Image.new("RGBA", (s, s), (0, 0, 0, 0))
        ImageDraw.Draw(area).polygon(
            points + [(points[-1][0], BASELINE_RATIO * s), (points[0][0], BASELINE_RATIO * s)],
            fill=(255, 255, 255, 46),
        )
        tile = Image.alpha_composite(tile, area)

    line = Image.new("RGBA", (s, s), (0, 0, 0, 0))
    ld = ImageDraw.Draw(line)
    ld.line(points, fill=(255, 255, 255, 242), width=line_w, joint="curve")
    half = line_w / 2.0
    for px, py in (points[0], points[-1]):
        ld.ellipse([px - half, py - half, px + half, py + half], fill=(255, 255, 255, 242))
    if dot_r:
        ld.ellipse([points[-1][0] - dot_r, points[-1][1] - dot_r,
                    points[-1][0] + dot_r, points[-1][1] + dot_r], fill=(255, 255, 255, 255))
    tile = Image.alpha_composite(tile, line)

    tile.putalpha(rounded_mask(s, radius))
    return tile.resize((size, size), Image.LANCZOS)


def write_ico(path, images):
    """Minimal ICO writer: one PNG-compressed entry per size (Vista+)."""
    blobs = []
    for img in images:
        buf = os.path.join(os.environ.get("TEMP", "."), "_ico_tmp.png")
        img.save(buf, format="PNG")
        with open(buf, "rb") as f:
            blobs.append(f.read())
        os.remove(buf)

    header = struct.pack("<HHH", 0, 1, len(images))
    offset = len(header) + 16 * len(images)
    entries, data = b"", b""
    for img, blob in zip(images, blobs):
        w = 0 if img.width >= 256 else img.width
        h = 0 if img.height >= 256 else img.height
        entries += struct.pack("<BBBBHHII", w, h, 0, 0, 1, 32, len(blob), offset)
        offset += len(blob)
        data += blob
    with open(path, "wb") as f:
        f.write(header + entries + data)


def main():
    here = os.path.dirname(os.path.abspath(__file__))
    root = os.path.dirname(here)

    render(1024, bold=False).save(os.path.join(here, "icon.png"))
    render(256, bold=False).save(os.path.join(here, "icon-256.png"))

    images = [render(w, bold=(w <= 32)) for w, _ in SIZES]
    write_ico(os.path.join(root, "RayburstSpeedFloat.ico"), images)
    print("wrote assets/icon.png, assets/icon-256.png, RayburstSpeedFloat.ico")


if __name__ == "__main__":
    main()
