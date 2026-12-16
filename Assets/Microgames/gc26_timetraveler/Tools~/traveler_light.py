"""A little sunlight on the traveler: her frames a step brighter (the dark cape and boots most of all), a warm
edge on the side of the sun (upper right), and the soft glow drawn behind her (slot traveler_light).
Frames that are already lit are left alone, so it is safe to run twice.
To start from new frames: save them over the old ones and run this.
Run:  python Tools~/traveler_light.py      (needs Pillow, numpy)
"""
import glob
import math

import numpy as np
from PIL import Image

from world_backdrops import ROOT, SLOTS

UNLIT = (15, 12, 44)        # the cape's darkest blue, present in every frame as it was drawn
SUN = np.array([255, 214, 140.])


def light(path):
    im = np.array(Image.open(path).convert("RGBA")).astype(float)
    solid = im[..., 3] > 0
    if not (solid & (im[..., :3] == UNLIT).all(-1)).any():
        return False
    rgb = 255 * (im[..., :3] / 255) ** 0.78                     # lifts the darks, keeps the whites
    rgb += np.array([10, 7, 4]) * solid[..., None]
    h, w = solid.shape
    padded = np.pad(solid, 1)
    open_side = ~padded[0:h, 2:w + 2] | ~padded[1:h + 1, 2:w + 2]   # nothing to the upper right or to the right
    edge = solid & open_side
    rgb[edge] = rgb[edge] * 0.5 + SUN * 0.5
    im[..., :3] = np.where(solid[..., None], rgb, im[..., :3])
    Image.fromarray(im.clip(0, 255).round().astype("uint8"), "RGBA").save(path)
    return True


def glow(size=112):
    im = Image.new("RGBA", (size, size))
    for y in range(size):
        for x in range(size):
            d = math.hypot(x - size / 2 + .5, y - size / 2 + .5) / (size / 2)
            step = (1 - d) * 5 + (0.25 if (x + y) % 2 else -0.25)     # five rings with dithered borders
            if step > 0.5:
                im.putpixel((x, y), (255, 238, 190, min(5, round(step)) * 14))
    im.save(f"{SLOTS}/traveler_light.png")


if __name__ == "__main__":
    frames = [f for f in sorted(glob.glob(f"{ROOT}/Resources/gc26_timetraveler/Traveler/*.png")) if "_aura" not in f]
    print("lit", sum(light(f) for f in frames), "of", len(frames), "frames")
    glow()
