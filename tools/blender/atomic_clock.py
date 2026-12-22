# Atomic Clock: a radioactive waste barrel with a stopwatch sitting in the leaking goo.
sc = new_scene("AtomicClock")
if bpy.context.window:
    bpy.context.window.scene = sc
yellow = mat("ac_paint", (0.95, 0.68, 0.03), 0.35, 0.42)
dark = mat("ac_dark", (0.03, 0.03, 0.03), 0.0, 0.5)
steel = mat("ac_steel", (0.55, 0.5, 0.35), 0.9, 0.35)
goo = mat("ac_goo", (0.1, 0.9, 0.05), 0.0, 0.15, emit=(0.15, 1.0, 0.05), strength=1.1)
silver = mat("ac_silver", (0.85, 0.86, 0.9), 1.0, 0.2)
face = mat("ac_face", (0.95, 0.95, 0.92), 0.0, 0.35)
red = mat("ac_red", (0.85, 0.05, 0.03), 0.0, 0.4)

R, H = 0.85, 2.3
cylinder(sc, "Barrel", R, H, 64, yellow, (0, 0, H / 2), bevel=0.03)
for i, z in enumerate((0.03, H * 0.35, H * 0.65, H - 0.03)):
    torus(sc, f"Rib{i}", R + 0.005, 0.045, steel if i in (0, 3) else yellow, (0, 0, z))
cylinder(sc, "Lid", R * 0.93, 0.04, 64, steel, (0, 0, H - 0.005))
cylinder(sc, "Bung", 0.12, 0.08, 24, steel, (-0.45, 0.35, H + 0.02))

# Radiation trefoil wrapped around the barrel, facing the camera.
theta0 = math.atan2(-1.2, 1.0)
def wrap(x, y, out=0.012):
    a = theta0 + x / R
    return ((R + out) * math.cos(a), (R + out) * math.sin(a), H / 2 - 0.06 + y)
bm = bmesh.new()
def polar_patch(r1, r2, a1, a2, rs=4, as_=14):
    grid = []
    for i in range(rs + 1):
        rr = r1 + (r2 - r1) * i / rs
        row = []
        for j in range(as_ + 1):
            aa = a1 + (a2 - a1) * j / as_
            # Decal space: x along the barrel's circumference, y up.
            row.append(bm.verts.new(wrap(rr * math.cos(aa), rr * math.sin(aa))))
        grid.append(row)
    for i in range(rs):
        for j in range(as_):
            bm.faces.new((grid[i][j], grid[i][j + 1], grid[i + 1][j + 1], grid[i + 1][j]))
s = 0.82
for k in range(3):
    c = math.radians(90 + 120 * k)
    polar_patch(0.13 * s, 0.4 * s, c - math.radians(30), c + math.radians(30))
polar_patch(0.0, 0.09 * s, 0, 2 * math.pi, 2, 24)
bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5)
for f in bm.faces:
    f.normal_update()
tre = obj_from_bm(sc, "Trefoil", bm, dark, True)

# Glowing waste: a puddle on the lid and drips over the rim.
sphere(sc, "GooPuddle", 0.62, goo, (0.15, -0.1, H + 0.02), (1.0, 0.9, 0.12))
sphere(sc, "GooBlob", 0.25, goo, (0.45, -0.45, H + 0.06), (1.0, 1.0, 0.35))
for i, (deg, length) in enumerate(((-12, 0.6), (-88, 0.75), (-28, 0.35), (-105, 0.4))):
    a = math.radians(deg)
    x, y = (R + 0.01) * math.cos(a), (R + 0.01) * math.sin(a)
    sphere(sc, f"Drip{i}", 0.09, goo, (x, y, H - length / 2), (0.75, 0.75, length / 0.18))
    sphere(sc, f"DripTip{i}", 0.11, goo, (x * 1.01, y * 1.01, H - length), (1, 1, 1.15))

# Stopwatch sitting in the goo, tilted toward the camera.
n = (Vector((1.0, -1.2, 0.0)).normalized() * 0.9 + Vector((0, 0, 1))).normalized()
watch = bpy.data.objects.new("Stopwatch", None)
sc.collection.objects.link(watch)
watch.location = (0.1, -0.05, H + 0.3)
watch.rotation_euler = n.to_track_quat('Z', 'Y').to_euler()
W = 0.5
cylinder(sc, "WatchBody", W, 0.2, 64, silver, (0, 0, 0), bevel=0.04).parent = watch
torus(sc, "WatchBezel", W, 0.045, silver, (0, 0, 0.1)).parent = watch
cylinder(sc, "WatchFace", W * 0.9, 0.02, 64, face, (0, 0, 0.1)).parent = watch
for i in range(12):
    a = 2 * math.pi * i / 12
    rr = W * 0.75
    b = box(sc, f"Tick{i}", (0.025, 0.08 if i % 3 == 0 else 0.05, 0.01), dark, (rr * math.sin(a), rr * math.cos(a), 0.115), (0, 0, -a))
    b.parent = watch
for name, length, ang, width, m in (("HandMin", 0.36, math.radians(-50), 0.03, dark), ("HandSec", 0.4, math.radians(110), 0.018, red)):
    h = box(sc, name, (width, length, 0.01), m, (math.sin(-ang) * length / 2 * -1, math.cos(ang) * length / 2, 0.125), (0, 0, ang))
    h.location = (-math.sin(ang) * length / 2, math.cos(ang) * length / 2, 0.125)
    h.parent = watch
cylinder(sc, "HandPin", 0.035, 0.03, 16, red, (0, 0, 0.13)).parent = watch
cylinder(sc, "Stem", 0.05, 0.14, 16, silver, (0, W + 0.06, 0), (math.radians(90), 0, 0)).parent = watch
cylinder(sc, "Crown", 0.09, 0.08, 24, silver, (0, W + 0.15, 0), (math.radians(90), 0, 0), bevel=0.02).parent = watch
torus(sc, "Loop", 0.12, 0.03, silver, (0, W + 0.3, 0), (0, 0, 0)).parent = watch
cylinder(sc, "SideButton", 0.04, 0.1, 16, silver, (0.38, 0.38, 0), (math.radians(90), 0, math.radians(-45))).parent = watch

sc.view_layers[0].update()
setup_camera_and_lights(sc, direction=(1.0, -1.2, 0.7), margin=1.1, roll=-14)
result = {"objects": len(sc.objects)}
