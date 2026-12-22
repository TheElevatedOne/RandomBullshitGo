# Abnormal Duplicator: a twisted printer with a glitching print and a second chamber budding off.
sc = new_scene("AbnormalDuplicator")
if bpy.context.window:
    bpy.context.window.scene = sc
metal = mat("ad_metal", (0.16, 0.17, 0.2), 0.7, 0.55)
metal2 = mat("ad_metal2", (0.32, 0.33, 0.36), 0.9, 0.3)
orange = mat("ad_orange", (1.0, 0.42, 0.05), 0.2, 0.35, emit=(1.0, 0.4, 0.05), strength=0.8)
beam = mat("ad_beam", (1.0, 0.6, 0.2), 0.0, 0.2, emit=(1.0, 0.55, 0.15), strength=2.5)
purple = mat("ad_purple", (0.35, 0.05, 0.85), 0.0, 0.3, emit=(0.45, 0.1, 1.0), strength=0.7)
glass = mat("ad_glass", (0.45, 0.7, 0.85), 0.0, 0.15, alpha=0.42)
cube_m = mat("ad_item", (1.0, 0.75, 0.2), 0.3, 0.3, emit=(1.0, 0.6, 0.1), strength=0.6)

root = bpy.data.objects.new("AbnormalDuplicatorRoot", None)
sc.collection.objects.link(root)

def subdivided_box(name, size, m, loc, cuts=6):
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    bmesh.ops.subdivide_edges(bm, edges=bm.edges[:], cuts=cuts, use_grid_fill=True)
    bmesh.ops.scale(bm, vec=Vector(size), verts=bm.verts)
    ob = obj_from_bm(sc, name, bm, m)
    ob.location = loc
    return ob

# Twisted, lopsided chassis.
base = subdivided_box("Chassis", (1.7, 1.35, 0.75), metal, (0, 0, 0.55))
add_bevel(base, 0.05)
tw = base.modifiers.new("Twist", 'SIMPLE_DEFORM'); tw.deform_method = 'TWIST'; tw.angle = math.radians(24); tw.deform_axis = 'Z'
bend = base.modifiers.new("Bend", 'SIMPLE_DEFORM'); bend.deform_method = 'BEND'; bend.angle = math.radians(12); bend.deform_axis = 'Y'
# Glowing orange vents on the front, following the twist.
for k, (x, z) in enumerate(((-0.45, 0.62), (0.0, 0.62), (0.45, 0.62))):
    v = subdivided_box(f"Vent{k}", (0.3, 0.06, 0.1), orange, (x, -0.66, z), 2)
# Uneven legs.
for i, (x, y, h) in enumerate(((0.7, 0.55, 0.38), (-0.7, 0.55, 0.22), (0.7, -0.55, 0.28), (-0.72, -0.5, 0.45), (0.05, -0.62, 0.15))):
    cylinder(sc, f"Leg{i}", 0.08 if i < 4 else 0.05, h, 16, metal2, (x, y, 0.2 - h / 2 + 0.02), (0.08 * (i % 2 - 0.5), 0.12 * (i % 3 - 1), 0), bevel=0.01)

# Print chamber, slightly crooked.
chamber = bpy.data.objects.new("Chamber", None)
sc.collection.objects.link(chamber)
chamber.location = (0.05, 0.0, 0.95)
chamber.rotation_euler = (math.radians(6), math.radians(-9), 0)
def ch(ob):
    ob.parent = chamber
    return ob
g = ch(cylinder(sc, "Glass", 0.52, 1.05, 64, glass, (0, 0, 0.55)))
gb = bmesh.new(); gb.from_mesh(g.data)
bmesh.ops.delete(gb, geom=[f for f in gb.faces if len(f.verts) > 4], context='FACES')
gb.to_mesh(g.data); gb.free()
ch(torus(sc, "RingLow", 0.53, 0.06, orange, (0, 0, 0.04)))
ch(torus(sc, "RingHigh", 0.53, 0.06, orange, (0, 0, 1.07)))
ch(cylinder(sc, "Cap", 0.6, 0.22, 64, metal, (0, 0, 1.18), bevel=0.04))
dome = ch(sphere(sc, "Dome", 0.55, metal2, (0, 0, 1.28), (1, 1, 0.45)))
ch(cylinder(sc, "Nozzle", 0.13, 0.32, 24, metal2, (0, 0, 0.92), r2=0.03, smooth=True))
ch(cylinder(sc, "Beam", 0.025, 0.42, 16, beam, (0, 0, 0.6)))
# The item being printed, glitching into offset copies.
item = ch(box(sc, "PrintedItem", (0.32, 0.32, 0.32), cube_m, (0, 0, 0.3), (math.radians(20), math.radians(15), math.radians(35)), bevel=0.03))
for i, (dx, dz, m) in enumerate(((0.16, 0.36, purple), (-0.13, 0.26, orange), (0.09, 0.18, purple), (-0.18, 0.42, cube_m))):
    ch(box(sc, f"Glitch{i}", (0.34, 0.34, 0.035), m, (dx, -0.03 * i, dz), (0, 0, math.radians(35 + 12 * i))))
# A nozzle arm sticking out the wrong way, pointing up.
arm = ch(torus(sc, "Arm", 0.35, 0.05, metal2, (0.62, 0, 1.2), (math.radians(90), 0, 0), 32, 12, (math.pi, 2 * math.pi)))
ch(cylinder(sc, "WrongNozzle", 0.03, 0.22, 16, metal2, (0.97, 0, 1.3), r2=0.1))
ch(sphere(sc, "WrongGlow", 0.07, purple, (0.97, 0, 1.43)))

# A second, smaller chamber budding off the side: the duplicator duplicating itself.
bud = bpy.data.objects.new("Bud", None)
sc.collection.objects.link(bud)
bud.location = (-1.05, -0.25, 0.75)
bud.rotation_euler = (0, math.radians(-28), math.radians(10))
def bd(ob):
    ob.parent = bud
    return ob
bd(sphere(sc, "BudGlass", 0.32, glass, (0, 0, 0.3)))
bd(torus(sc, "BudRing", 0.25, 0.045, purple, (0, 0, 0.08)))
bd(box(sc, "BudItem", (0.17, 0.17, 0.17), purple, (0, 0, 0.3), (math.radians(30), math.radians(40), 0), bevel=0.02))
bd(cylinder(sc, "BudStem", 0.1, 0.3, 16, metal2, (0, 0, -0.08), bevel=0.01))
# A cable from the bud back into the chassis.
torus(sc, "Cable", 0.38, 0.035, orange, (-0.72, -0.35, 0.95), (math.radians(80), math.radians(20), 0), 32, 10, (0, math.pi))

for o in sc.objects:
    if o.type == 'MESH' and o.active_material == glass:
        o.visible_shadow = False
glass.surface_render_method = 'BLENDED'
sc.view_layers[0].update()
setup_camera_and_lights(sc, direction=(1.0, -1.3, 0.7), margin=1.1, roll=-6)
result = {"objects": len(sc.objects)}
