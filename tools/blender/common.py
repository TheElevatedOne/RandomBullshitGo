# Shared helpers for the icon models: scene setup, materials, primitives, camera and lights.
import bpy, bmesh, math
from mathutils import Vector, Matrix, Euler

def new_scene(name):
    sc = bpy.data.scenes.get(name)
    if sc:
        for o in list(sc.objects):
            bpy.data.objects.remove(o, do_unlink=True)
    else:
        sc = bpy.data.scenes.new(name)
    r = sc.render
    r.engine = 'BLENDER_EEVEE'
    r.resolution_x = r.resolution_y = 512
    r.resolution_percentage = 100
    r.film_transparent = True
    r.image_settings.file_format = 'PNG'
    r.image_settings.color_mode = 'RGBA'
    try:
        sc.view_settings.view_transform = 'Standard'
    except Exception:
        pass
    r.use_freestyle = False
    r.line_thickness_mode = 'ABSOLUTE'
    r.line_thickness = 2.2
    vl = sc.view_layers[0]
    vl.use_freestyle = False
    fs = vl.freestyle_settings
    if not fs.linesets:
        fs.linesets.new("Outline")
    ls = fs.linesets[0]
    ls.select_by_visibility = True
    ls.select_silhouette = True
    ls.select_border = True
    ls.select_crease = False
    ls.linestyle.color = (0.02, 0.02, 0.03)
    ls.linestyle.thickness = 2.2
    w = bpy.data.worlds.get(name + "World") or bpy.data.worlds.new(name + "World")
    w.use_nodes = True
    bg = w.node_tree.nodes.get("Background")
    bg.inputs[0].default_value = (0.4, 0.42, 0.48, 1)
    bg.inputs[1].default_value = 0.7
    sc.world = w
    return sc

def mat(name, color, metal=0.0, rough=0.5, emit=None, strength=0.0, alpha=1.0, transmission=0.0, grime=0.55, grime_scale=6.0):
    # Matte, worn surfaces like the game's icons: roughness is raised, metal lowered, and a noise texture
    # darkens the base colour in patches.
    m = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    m.use_nodes = True
    nt = m.node_tree
    for n in list(nt.nodes):
        if n.type not in ('BSDF_PRINCIPLED', 'OUTPUT_MATERIAL'):
            nt.nodes.remove(n)
    p = nt.nodes.get("Principled BSDF")
    if alpha >= 1.0:
        rough = max(rough, 0.55)
        metal = min(metal, 0.6)
    p.inputs["Base Color"].default_value = (*color, 1)
    if grime > 0:
        noise = nt.nodes.new("ShaderNodeTexNoise")
        noise.inputs["Scale"].default_value = grime_scale
        noise.inputs["Detail"].default_value = 8.0
        ramp = nt.nodes.new("ShaderNodeValToRGB")
        ramp.color_ramp.elements[0].position = 0.4
        ramp.color_ramp.elements[0].color = (grime, grime, grime, 1)
        ramp.color_ramp.elements[1].position = 0.7
        ramp.color_ramp.elements[1].color = (0, 0, 0, 1)
        mix = nt.nodes.new("ShaderNodeMix")
        mix.data_type = 'RGBA'
        mix.blend_type = 'MULTIPLY'
        mix.inputs[6].default_value = (*color, 1)
        mix.inputs[7].default_value = (0.3, 0.26, 0.24, 1)
        nt.links.new(noise.outputs["Fac"], ramp.inputs["Fac"])
        nt.links.new(ramp.outputs["Color"], mix.inputs[0])
        nt.links.new(mix.outputs[2], p.inputs["Base Color"])
    p.inputs["Metallic"].default_value = metal
    p.inputs["Roughness"].default_value = rough
    if emit:
        p.inputs["Emission Color"].default_value = (*emit, 1)
        p.inputs["Emission Strength"].default_value = strength
    p.inputs["Alpha"].default_value = alpha
    p.inputs["Transmission Weight"].default_value = transmission
    if alpha < 1.0:
        try:
            m.surface_render_method = 'BLENDED'
        except Exception:
            pass
    return m

def obj_from_bm(sc, name, bm, material=None, smooth=False, parent=None):
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me)
    bm.free()
    if smooth:
        for p in me.polygons:
            p.use_smooth = True
    ob = bpy.data.objects.new(name, me)
    sc.collection.objects.link(ob)
    if material:
        me.materials.append(material)
    if parent:
        ob.parent = parent
    return ob

def cylinder(sc, name, r, depth, seg=48, material=None, loc=(0,0,0), rot=(0,0,0), r2=None, smooth=True, bevel=0.0):
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=seg, radius1=r, radius2=r if r2 is None else r2, depth=depth)
    ob = obj_from_bm(sc, name, bm, material, smooth)
    ob.location = loc; ob.rotation_euler = rot
    if bevel:
        add_bevel(ob, bevel)
    return ob

def box(sc, name, size, material=None, loc=(0,0,0), rot=(0,0,0), bevel=0.0):
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    bmesh.ops.scale(bm, vec=Vector(size), verts=bm.verts)
    ob = obj_from_bm(sc, name, bm, material)
    ob.location = loc; ob.rotation_euler = rot
    if bevel:
        add_bevel(ob, bevel)
    return ob

def sphere(sc, name, r, material=None, loc=(0,0,0), scale=(1,1,1), seg=32):
    bm = bmesh.new()
    bmesh.ops.create_uvsphere(bm, u_segments=seg, v_segments=seg // 2, radius=r)
    ob = obj_from_bm(sc, name, bm, material, True)
    ob.location = loc; ob.scale = scale
    return ob

def torus(sc, name, R, r, material=None, loc=(0,0,0), rot=(0,0,0), seg=64, minor=16, arc=(0, 2*math.pi)):
    bm = bmesh.new()
    full = abs(arc[1] - arc[0] - 2*math.pi) < 1e-6
    n = seg if full else seg + 1
    rings = []
    for i in range(n):
        a = arc[0] + (arc[1] - arc[0]) * i / seg
        ring = []
        for j in range(minor):
            b = 2 * math.pi * j / minor
            x = (R + r * math.cos(b)) * math.cos(a)
            y = (R + r * math.cos(b)) * math.sin(a)
            z = r * math.sin(b)
            ring.append(bm.verts.new((x, y, z)))
        rings.append(ring)
    pairs = [(i, (i + 1) % n) for i in range(n if full else n - 1)]
    for i, k in pairs:
        for j in range(minor):
            bm.faces.new((rings[i][j], rings[k][j], rings[k][(j+1) % minor], rings[i][(j+1) % minor]))
    if not full:
        bm.faces.new(list(reversed(rings[0]))); bm.faces.new(rings[-1])
    ob = obj_from_bm(sc, name, bm, material, True)
    ob.location = loc; ob.rotation_euler = rot
    return ob

def add_bevel(ob, width, segments=3):
    m = ob.modifiers.new("Bevel", 'BEVEL')
    m.width = width; m.segments = segments; m.limit_method = 'ANGLE'
    return m

def light(sc, name, kind, energy, loc, target=(0,0,0), size=2.0, color=(1,1,1)):
    ld = bpy.data.lights.get(name) or bpy.data.lights.new(name, kind)
    ld.energy = energy; ld.color = color
    if kind == 'AREA':
        ld.size = size
    ob = bpy.data.objects.new(name, ld)
    sc.collection.objects.link(ob)
    ob.location = loc
    d = Vector(target) - Vector(loc)
    ob.rotation_euler = d.to_track_quat('-Z', 'Y').to_euler()
    return ob

def setup_camera_and_lights(sc, direction=(1.0, -1.2, 0.8), margin=1.12, target=None, roll=0.0):
    pts = []
    for o in sc.objects:
        if o.type == 'MESH':
            for c in o.bound_box:
                pts.append(o.matrix_world @ Vector(c))
    lo = Vector((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts)))
    hi = Vector((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts)))
    center = (lo + hi) / 2 if target is None else Vector(target)
    d = Vector(direction).normalized()
    cd = bpy.data.cameras.get(sc.name + "Cam") or bpy.data.cameras.new(sc.name + "Cam")
    cd.type = 'ORTHO'
    cam = bpy.data.objects.new(sc.name + "Cam", cd)
    sc.collection.objects.link(cam)
    cam.location = center + d * 20
    q = (-d).to_track_quat('-Z', 'Y')
    from mathutils import Quaternion
    q = q @ Quaternion((0, 0, 1), math.radians(roll))
    cam.rotation_euler = q.to_euler()
    # Fit: project the bounding points onto the camera plane.
    sc.camera = cam
    sc.view_layers[0].update()
    inv = cam.rotation_euler.to_matrix().inverted()
    xs, ys = [], []
    for p in pts:
        q = inv @ (p - center)
        xs.append(q.x); ys.append(q.y)
    span = max(max(xs) - min(xs), max(ys) - min(ys))
    cd.ortho_scale = span * margin
    off = inv.inverted() @ Vector(((max(xs) + min(xs)) / 2, (max(ys) + min(ys)) / 2, 0))
    cam.location = center + off + d * 20
    cd.clip_end = 100
    # Soft key from the upper left, as in the game's icons, a cool fill and a gentle rim.
    light(sc, sc.name + "Key", 'AREA', 650, center + Vector((-3, -6, 6)), center, 8)
    light(sc, sc.name + "Fill", 'AREA', 220, center + Vector((6, -3, 1)), center, 8, (0.8, 0.88, 1.0))
    light(sc, sc.name + "Rim", 'AREA', 450, center + Vector((-1, 6, 5)), center, 5)
    return cam

def render(sc, path):
    sc.render.filepath = path
    bpy.ops.render.render(write_still=True, scene=sc.name)
