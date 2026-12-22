# Builds the three icon models, renders them and writes the item icons to assets/.
#
#   blender -b -P tools/blender/build_icons.py          (headless, from the repo root)
#
# It can also run inside an open Blender (for example through the MCP add-on) with ROOT set to the repo path.
# Each model gets its own scene. The scenes are saved to art/icons.blend.
import os
import bpy
import numpy as np

ROOT = globals().get("ROOT") or os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
HERE = os.path.join(ROOT, "tools", "blender")
ASSETS = os.path.join(ROOT, "assets")
ICON_SIZE = 256
# Outline colours sampled from the game's own icons (Battery, Focused Convergence, Recycler).
UNCOMMON = (123, 203, 66)
LUNAR = (74, 235, 255)
EQUIPMENT = (247, 170, 57)
MODELS = (
    ("atomic_clock.py", "AtomicClock", "AtomicClock.png", UNCOMMON),
    ("titans_blindfold.py", "TitansBlindfold", "TitansBlindfold.png", LUNAR),
    ("abnormal_duplicator.py", "AbnormalDuplicator", "AbnormalDuplicator.png", EQUIPMENT),
)
# Outline widths at the 512 px render: a dark band against the object, then the bright tier colour.
DARK_WIDTH = 5
BRIGHT_WIDTH = 9

def run(name, namespace):
    with open(os.path.join(HERE, name)) as f:
        exec(compile(f.read(), name, "exec"), namespace)

def dilate(alpha, radius):
    out = alpha.copy()
    h, w = alpha.shape
    for dy in range(-radius, radius + 1):
        for dx in range(-radius, radius + 1):
            if dx * dx + dy * dy > radius * radius:
                continue
            shifted = np.zeros_like(alpha)
            ys, yd = (slice(dy, h), slice(0, h - dy)) if dy >= 0 else (slice(0, h + dy), slice(-dy, h))
            xs, xd = (slice(dx, w), slice(0, w - dx)) if dx >= 0 else (slice(0, w + dx), slice(-dx, w))
            shifted[ys, xs] = alpha[yd, xd]
            np.maximum(out, shifted, out=out)
    return out

def over(top, bottom):
    a = top[..., 3:4] + bottom[..., 3:4] * (1 - top[..., 3:4])
    rgb = np.where(a > 0, (top[..., :3] * top[..., 3:4] + bottom[..., :3] * bottom[..., 3:4] * (1 - top[..., 3:4])) / np.maximum(a, 1e-6), 0)
    return np.concatenate([rgb, a], axis=-1)

def layer(alpha, rgb):
    out = np.zeros(alpha.shape + (4,))
    out[..., :3] = rgb
    out[..., 3] = alpha
    return out

def save_icon(src, dst, tier, used=False):
    img = bpy.data.images.load(src, check_existing=False)
    w, h = img.size
    px = np.array(img.pixels[:]).reshape(h, w, 4)
    if used:
        # Like the game's broken Delicate Watch: the same picture, darkened, without an outline.
        grey = px[..., :3].mean(axis=-1, keepdims=True)
        px[..., :3] = (px[..., :3] * 0.5 + grey * 0.5) * 0.45
    else:
        # Glass and other see-through parts count as solid for the outline.
        alpha = np.clip(px[..., 3] * 3.0, 0.0, 1.0)
        color = np.array(tier) / 255.0
        bright = layer(dilate(alpha, DARK_WIDTH + BRIGHT_WIDTH), color)
        dark = layer(dilate(alpha, DARK_WIDTH), color * 0.28)
        px = over(px, over(dark, bright))
    img.pixels[:] = px.ravel()
    img.scale(ICON_SIZE, ICON_SIZE)
    img.filepath_raw = dst
    img.file_format = 'PNG'
    img.save()
    bpy.data.images.remove(img)

written = []
for script, scene, icon, tier in MODELS:
    ns = {"__name__": "icon_model"}
    run("common.py", ns)
    run(script, ns)
    sc = bpy.data.scenes[scene]
    full = os.path.join(bpy.app.tempdir, scene + "_full.png")
    sc.render.filepath = full
    bpy.ops.render.render(write_still=True, scene=scene)
    save_icon(full, os.path.join(ASSETS, icon), tier)
    written.append(icon)
    if scene == "AbnormalDuplicator":
        save_icon(full, os.path.join(ASSETS, "AbnormalDuplicatorUsed.png"), tier, used=True)
        written.append("AbnormalDuplicatorUsed.png")

os.makedirs(os.path.join(ROOT, "art"), exist_ok=True)
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(ROOT, "art", "icons.blend"), copy=True)
result = {"icons": written}
print("Wrote", ", ".join(written))
