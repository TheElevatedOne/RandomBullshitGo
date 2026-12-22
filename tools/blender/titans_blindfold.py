# Titan's Blindfold: a Cyclops-style visor with a black frame and a glowing yellow lens.
sc = new_scene("TitansBlindfold")
if bpy.context.window:
    bpy.context.window.scene = sc
frame = mat("tb_frame", (0.025, 0.025, 0.03), 0.6, 0.45)
gunmetal = mat("tb_gunmetal", (0.12, 0.13, 0.17), 0.8, 0.35)
strap = mat("tb_strap", (0.06, 0.07, 0.12), 0.0, 0.7)
lens = mat("tb_lens", (0.95, 0.66, 0.02), 0.2, 0.05, emit=(1.0, 0.7, 0.05), strength=0.35)
glow = mat("tb_glow", (1.0, 0.5, 0.3), 0.0, 0.1, emit=(1.0, 0.35, 0.15), strength=3.0)

RX, RY = 1.0, 0.72
def band(name, a1, a2, top, bottom, out=0.0, seg=72, m=None, thick=0.06, smooth=True):
    bm = bmesh.new()
    cols = []
    for i in range(seg + 1):
        a = a1 + (a2 - a1) * i / seg
        k = 1.0 + out
        x, y = RX * k * math.cos(a), RY * k * math.sin(a)
        cols.append((bm.verts.new((x, y, top(a))), bm.verts.new((x, y, bottom(a)))))
    for i in range(seg):
        t0, b0 = cols[i]; t1, b1 = cols[i + 1]
        bm.faces.new((b0, b1, t1, t0))
    ob = obj_from_bm(sc, name, bm, m, smooth)
    so = ob.modifiers.new("Solidify", 'SOLIDIFY'); so.thickness = thick; so.offset = 1.0
    add_bevel(ob, 0.012, 2)
    return ob

front = -math.pi / 2
def gauss(a, c, w):
    return math.exp(-((a - c) / w) ** 2)
# Black frame: flat top, a nose notch at the bottom, tapering toward the temples.
def frame_top(a):
    return 0.34 - 0.16 * (1 - gauss(a, front, 1.1))
def frame_bottom(a):
    return -0.32 + 0.16 * (1 - gauss(a, front, 1.1)) + 0.16 * gauss(a, front, 0.17)
band("Frame", front - math.radians(112), front + math.radians(112), frame_top, frame_bottom, 0.0, 96, frame, 0.07)
# Gunmetal inner housing the lens sits in.
band("Housing", front - math.radians(78), front + math.radians(78),
     lambda a: 0.27 - 0.08 * (1 - gauss(a, front, 0.9)), lambda a: -0.25 + 0.08 * (1 - gauss(a, front, 0.9)) + 0.15 * gauss(a, front, 0.16), 0.035, 80, gunmetal, 0.04)
# Yellow lens slit.
band("Lens", front - math.radians(72), front + math.radians(72),
     lambda a: 0.21 - 0.08 * (1 - gauss(a, front, 0.85)), lambda a: -0.19 + 0.08 * (1 - gauss(a, front, 0.85)) + 0.13 * gauss(a, front, 0.15),
     0.075, 80, lens, 0.03)
# Dark strap around the back.
band("Strap", front + math.radians(110), front + math.radians(250),
     lambda a: 0.12, lambda a: -0.12, -0.01, 48, strap, 0.04)
# Hinges at the temples.
for side in (-1, 1):
    a = front + side * math.radians(108)
    x, y = RX * 1.04 * math.cos(a), RY * 1.04 * math.sin(a)
    cylinder(sc, f"Hinge{side}", 0.06, 0.3, 24, gunmetal, (x, y, 0.0), bevel=0.01)
    torus(sc, f"HingeRing{side}", 0.065, 0.015, frame, (x, y, 0.1))
    torus(sc, f"HingeRing2{side}", 0.065, 0.015, frame, (x, y, -0.1))
# Small studs along the frame.
for side in (-1, 1):
    a = front + side * math.radians(88)
    x, y = RX * 1.075 * math.cos(a), RY * 1.075 * math.sin(a)
    sphere(sc, f"Stud{side}", 0.035, gunmetal, (x, y, 0.0))

sc.view_layers[0].update()
setup_camera_and_lights(sc, direction=(0.55, -1.5, 0.75), margin=1.1, roll=30)
result = {"objects": len(sc.objects)}
