"""Small modelling toolkit shared by the build scripts. Everything is real geometry with bevels; colours live in named materials."""
import bpy, bmesh, math, os
from mathutils import Vector, Matrix, Euler

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(HERE, '..', 'Assets', 'Resources')

# name: (hex, roughness, metallic, glow)
COLOURS = {
    'Skin': ('#e8b48c', .6, 0, 0), 'Hair': ('#4a2a1e', .55, 0, 0), 'Top': ('#3a6ea5', .75, 0, 0), 'Pants': ('#34405e', .8, 0, 0),
    'Shoes': ('#2a2026', .5, 0, 0), 'Ink': ('#2a1620', .35, 0, 0), 'White': ('#fffaf0', .5, 0, 0), 'Blush': ('#e88a7d', .8, 0, 0),
    'Red': ('#d8322a', .4, 0, 0), 'DarkRed': ('#a3211f', .45, 0, 0), 'Mustard': ('#ffc22e', .45, 0, 0), 'Teal': ('#0e6b70', .5, 0, 0),
    'DeepTeal': ('#0a4a50', .55, 0, 0), 'Aqua': ('#8fd3c8', .4, 0, 0), 'Cream': ('#fff1d6', .5, 0, 0), 'Steel': ('#c3ccd2', .3, 0, 0),
    'DarkSteel': ('#6f7b85', .35, 0, 0), 'Black': ('#26222b', .5, 0, 0), 'Brick': ('#b5533c', .7, 0, 0), 'BrickDark': ('#a1462f', .7, 0, 0),
    'Grout': ('#7d3525', .9, 0, 0), 'Tile': ('#f3f6f4', .25, 0, 0), 'TileLine': ('#c9d6d4', .8, 0, 0), 'Wood': ('#b9793f', .6, 0, 0),
    'DarkWood': ('#7b4a2a', .6, 0, 0), 'Asphalt': ('#4b4a5a', .95, 0, 0), 'Paint': ('#f2ead8', .9, 0, 0), 'Walk': ('#cfc6bb', .9, 0, 0),
    'WalkLine': ('#b0a69b', .9, 0, 0), 'Grass': ('#6fae4f', .95, 0, 0), 'Leaf': ('#4f9a48', .8, 0, 0), 'LeafLight': ('#79bd55', .8, 0, 0),
    'Bun': ('#d98f45', .6, 0, 0), 'BunLight': ('#f0c284', .7, 0, 0), 'Meat': ('#6b3a26', .7, 0, 0), 'Cheese': ('#ffb52b', .5, 0, 0),
    'Lettuce': ('#8ccc4c', .6, 0, 0), 'Tomato': ('#e2462f', .4, 0, 0), 'Fry': ('#ffcf5a', .6, 0, 0), 'Sausage': ('#b5452f', .4, 0, 0),
    'Pink': ('#ff9fb6', .35, 0, 0), 'Blue': ('#3f8fd2', .4, 0, 0), 'Purple': ('#7a4fa0', .5, 0, 0), 'Glass': ('#bfe6ee', .1, 0, 0),
    'Screen': ('#bff3ff', .3, 0, 1.6), 'Lamp': ('#ffd98a', .3, 0, 3), 'Fire': ('#ff7a2a', .5, 0, 2.5), 'Tear': ('#6fc3f2', .1, 0, 0),
    # the forest
    'ElfGreen': ('#4f9a4a', .7, 0, 0), 'ElfDark': ('#2c4a3a', .75, 0, 0), 'ElfCape': ('#1c6650', .8, 0, 0), 'Leather': ('#8a5430', .6, 0, 0), 'LeatherDark': ('#5c3622', .6, 0, 0),
    'Gold': ('#f4c04a', .3, 0, 0), 'Gem': ('#5af0bd', .15, 0, 1.4), 'Lip': ('#c74f5f', .4, 0, 0), 'Iris': ('#2fae74', .2, 0, 0), 'Shade': ('#7fae7a', .8, 0, 0), 'Rope': ('#d9bd86', .8, 0, 0),
    'Moss': ('#5b9a45', .95, 0, 0), 'MossDark': ('#4a8440', .95, 0, 0), 'Path': ('#c9a873', .95, 0, 0), 'Stone': ('#9a9893', .85, 0, 0), 'StoneDark': ('#6a6678', .85, 0, 0),
    'Rag': ('#8c6b3f', .9, 0, 0), 'RagPatch': ('#b98a4a', .9, 0, 0), 'Bark': ('#7a5a3e', .85, 0, 0), 'BarkDark': ('#5f4029', .85, 0, 0), 'Pine': ('#3e6b45', .85, 0, 0), 'PineLight': ('#467750', .85, 0, 0), 'LeafDeep': ('#3f7f42', .85, 0, 0),
    'Magic': ('#a86bff', .3, 0, 2.2), 'MagicLight': ('#e3ccff', .3, 0, 2.6), 'Warn': ('#ff5a3c', .5, 0, .9), 'Glow': ('#c8ff8a', .3, 0, 2.4), 'Void': ('#3b1d6b', .9, 0, .5),
}

def reset():
    bpy.ops.wm.read_factory_settings(use_empty=True)

def lin(hex_):
    c = [int(hex_[i:i + 2], 16) / 255 for i in (1, 3, 5)]
    return [x / 12.92 if x <= .04045 else ((x + .055) / 1.055) ** 2.4 for x in c] + [1]

def mat(name):
    m = bpy.data.materials.get(name)
    if m: return m
    hex_, rough, metal, glow = COLOURS[name]
    m = bpy.data.materials.new(name)
    if not m.node_tree: m.use_nodes = True
    b = next(n for n in m.node_tree.nodes if n.type == 'BSDF_PRINCIPLED')
    b.inputs['Base Color'].default_value = lin(hex_); b.inputs['Roughness'].default_value = rough; b.inputs['Metallic'].default_value = metal
    if glow:
        b.inputs['Emission Color'].default_value = lin(hex_); b.inputs['Emission Strength'].default_value = glow
    m.diffuse_color = lin(hex_)
    return m

def finish(bm, name, material, bevel=0, seg=3, smooth=True, loc=(0, 0, 0), rot=(0, 0, 0), scale=(1, 1, 1)):
    if bevel: 
        bmesh.ops.bevel(bm, geom=[e for e in bm.edges if e.calc_face_angle(0) > .6], offset=bevel, segments=seg, profile=.5, affect='EDGES', clamp_overlap=True)
    M = Matrix.Translation(loc) @ Euler([math.radians(a) for a in rot]).to_matrix().to_4x4() @ Matrix.Diagonal((*scale, 1))
    bm.transform(M)
    if M.determinant() < 0: bmesh.ops.reverse_faces(bm, faces=bm.faces)
    me = bpy.data.meshes.new(name); bm.to_mesh(me); bm.free()
    me.materials.append(mat(material))
    for p in me.polygons: p.use_smooth = smooth
    ob = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(ob)
    return ob

def box(size, loc, material, bevel=.02, rot=(0, 0, 0), name='box', seg=2):
    bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1); bmesh.ops.scale(bm, vec=size, verts=bm.verts)
    return finish(bm, name, material, min(bevel, min(size) * .49), seg, True, loc, rot)

def cyl(r, h, loc, material, r2=None, bevel=.01, rot=(0, 0, 0), n=24, name='cyl', seg=2, scale=(1, 1, 1)):
    bm = bmesh.new(); bmesh.ops.create_cone(bm, cap_ends=True, segments=n, radius1=r, radius2=r if r2 is None else r2, depth=h)
    return finish(bm, name, material, 0 if not bevel else min(bevel, h * .49), seg, True, loc, rot, scale)

def ball(r, loc, material, scale=(1, 1, 1), rot=(0, 0, 0), n=20, name='ball'):
    bm = bmesh.new(); bmesh.ops.create_uvsphere(bm, u_segments=n, v_segments=max(6, n * 2 // 3), radius=r)
    return finish(bm, name, material, 0, 0, True, loc, rot, scale)

def ring(r, thick, loc, material, rot=(0, 0, 0), scale=(1, 1, 1), n=28, m=8, arc=360, name='ring'):
    bm = bmesh.new(); rows = []; full = arc >= 360; steps = n if full else n + 1
    for i in range(steps):
        a = math.radians(arc) * i / n
        rows.append([bm.verts.new(((r + thick * math.cos(b)) * math.cos(a), (r + thick * math.cos(b)) * math.sin(a), thick * math.sin(b))) for b in [math.tau * k / m for k in range(m)]])
    for i in range(n if full else n):
        A, B = rows[i], rows[(i + 1) % steps]
        for k in range(m): bm.faces.new((A[k], B[k], B[(k + 1) % m], A[(k + 1) % m]))
    if not full: bm.faces.new(rows[0]); bm.faces.new(rows[-1][::-1])
    return finish(bm, name, material, 0, 0, True, loc, rot, scale)

def tube(points, radii, material, n=14, name='tube'):
    """Rounded tube through points, for limbs and hair."""
    pts = [Vector(p) for p in points]; radii = radii if hasattr(radii, '__len__') else [radii] * len(pts)
    path, rs = [], []
    d0, d1 = (pts[0] - pts[1]).normalized(), (pts[-1] - pts[-2]).normalized()
    for k in range(4): a = math.pi / 2 * k / 4; path.append(pts[0] + d0 * radii[0] * math.cos(a)); rs.append(max(.001, radii[0] * math.sin(a)))
    path += pts; rs += radii
    for k in range(3, -1, -1): a = math.pi / 2 * k / 4; path.append(pts[-1] + d1 * radii[-1] * math.cos(a)); rs.append(max(.001, radii[-1] * math.sin(a)))
    bm = bmesh.new(); rows = []; up = None
    for i, p in enumerate(path):
        t = (path[min(i + 1, len(path) - 1)] - path[max(i - 1, 0)]).normalized()
        if up is None: up = t.orthogonal().normalized()
        up = (up - t * up.dot(t)).normalized(); side = t.cross(up)
        rows.append([bm.verts.new(p + (up * math.cos(a) + side * math.sin(a)) * rs[i]) for a in [math.tau * k / n for k in range(n)]])
    for A, B in zip(rows, rows[1:]):
        for k in range(n): bm.faces.new((A[k], A[(k + 1) % n], B[(k + 1) % n], B[k]))
    bm.faces.new(rows[0][::-1]); bm.faces.new(rows[-1])
    return finish(bm, name, material)

def lathe(profile, loc, material, n=28, scale=(1, 1, 1), rot=(0, 0, 0), name='lathe'):
    """Spin an (r, z) outline around the vertical axis."""
    bm = bmesh.new(); rows = [[bm.verts.new((max(r, .0005) * math.cos(a), max(r, .0005) * math.sin(a), z)) for a in [math.tau * k / n for k in range(n)]] for r, z in profile]
    for A, B in zip(rows, rows[1:]):
        for k in range(n): bm.faces.new((A[k], A[(k + 1) % n], B[(k + 1) % n], B[k]))
    bm.faces.new(rows[0][::-1]); bm.faces.new(rows[-1])
    return finish(bm, name, material, 0, 0, True, loc, rot, scale)

def text(body, size, loc, material, rot=(90, 0, 0), font=None, depth=.012, name='text', align='CENTER'):
    cu = bpy.data.curves.new(name, 'FONT'); cu.body = body; cu.size = size; cu.extrude = depth; cu.align_x = align; cu.align_y = 'CENTER'; cu.resolution_u = 3
    if font: cu.font = bpy.data.fonts.load(os.path.join(OUT, 'Fonts', font), check_existing=True)
    ob = bpy.data.objects.new(name, cu); bpy.context.scene.collection.objects.link(ob); bpy.context.view_layer.update()
    me = bpy.data.meshes.new_from_object(ob.evaluated_get(bpy.context.evaluated_depsgraph_get())); bpy.data.objects.remove(ob)
    me.transform(Matrix.Translation(loc) @ Euler([math.radians(a) for a in rot]).to_matrix().to_4x4()); me.materials.clear(); me.materials.append(mat(material))
    o = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(o); return o

def tiles(x0, x1, y0, y1, nx, ny, pick, grout, gap=.012, name='tiles', upright=None):
    """Flat grid of tiles with real grout lines. pick(i, j) gives the material. upright = y position to stand it up as a wall."""
    bm = bmesh.new(); mats = []; idx = lambda m: mats.index(m) if m in mats else (mats.append(m) or len(mats) - 1)
    P = (lambda u, v, d=0: (u, upright - d, v)) if upright is not None else (lambda u, v, d=0: (u, v, d))
    f = bm.faces.new([bm.verts.new(P(u, v)) for u, v in ((x0, y0), (x1, y0), (x1, y1), (x0, y1))]); f.material_index = idx(grout)
    w, h = (x1 - x0) / nx, (y1 - y0) / ny
    for i in range(nx):
        for j in range(ny):
            a, b, c, d = x0 + i * w + gap / 2, x0 + (i + 1) * w - gap / 2, y0 + j * h + gap / 2, y0 + (j + 1) * h - gap / 2
            f = bm.faces.new([bm.verts.new(P(u, v, .006)) for u, v in ((a, c), (b, c), (b, d), (a, d))]); f.material_index = idx(pick(i, j))
    me = bpy.data.meshes.new(name); bm.to_mesh(me); bm.free()
    for m in mats: me.materials.append(mat(m))
    ob = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(ob); return ob

def join(obs, name):
    """Merge into one mesh, keeping each part's material."""
    obs = [o for o in obs if o]; mats = []; bm = bmesh.new()
    for o in obs:
        remap = []
        for m in o.data.materials:
            if m not in mats: mats.append(m)
            remap.append(mats.index(m))
        start = len(bm.faces); bm.from_mesh(o.data); bm.faces.ensure_lookup_table()
        for f in bm.faces[start:]: f.material_index = remap[f.material_index]
    me = bpy.data.meshes.new(name); bm.to_mesh(me); bm.free()
    for m in mats: me.materials.append(m)
    for o in obs: bpy.data.objects.remove(o)
    ob = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(ob); return ob

def tidy_normals():
    """Keep flat faces flat and round bevels round."""
    for o in bpy.context.scene.objects:
        if o.type == 'MESH':
            me = o.data
            me.set_sharp_from_angle(angle=math.radians(50))

def export(name, anim=False):
    tidy_normals()
    for m in list(bpy.data.meshes):
        if not m.users: bpy.data.meshes.remove(m)
    os.makedirs(os.path.join(OUT, 'Models'), exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(HERE, name + '.blend'), compress=True)
    bpy.ops.export_scene.fbx(filepath=os.path.join(OUT, 'Models', name + '.fbx'), object_types={'ARMATURE', 'MESH', 'EMPTY'}, apply_scale_options='FBX_SCALE_UNITS',
        axis_forward='-Z', axis_up='Y', use_mesh_modifiers=False, mesh_smooth_type='OFF', add_leaf_bones=False,
        bake_anim=anim, bake_anim_use_all_actions=anim, bake_anim_use_nla_strips=False, bake_anim_force_startend_keying=True, bake_anim_simplify_factor=.2)
    b = os.path.join(HERE, name + '.blend1')
    if os.path.exists(b): os.remove(b)

def studio(eye, target, res, lens=50, samples=10, transparent=False, sun=3.2, sky='#dfeaf5', ambient=.9, ortho=None):
    s = bpy.context.scene
    try: bpy.ops.preferences.addon_enable(module='cycles')
    except Exception: pass
    s.render.engine = 'CYCLES'; s.cycles.samples = samples; s.cycles.use_denoising = True; s.cycles.max_bounces = 4
    s.render.resolution_x, s.render.resolution_y = res; s.render.film_transparent = transparent; s.view_settings.view_transform = 'Standard'
    cam = bpy.data.objects.new('Cam', bpy.data.cameras.new('Cam')); s.collection.objects.link(cam); s.camera = cam; cam.data.lens = lens
    if ortho: cam.data.type = 'ORTHO'; cam.data.ortho_scale = ortho
    cam.location = eye; cam.rotation_euler = (Vector(target) - Vector(eye)).to_track_quat('-Z', 'Y').to_euler()
    l = bpy.data.objects.new('Sun', bpy.data.lights.new('Sun', 'SUN')); l.data.energy = sun; l.data.angle = .12; l.rotation_euler = (math.radians(42), math.radians(18), math.radians(28)); s.collection.objects.link(l)
    w = bpy.data.worlds.new('W'); s.world = w
    if not w.node_tree: w.use_nodes = True
    bg = next(n for n in w.node_tree.nodes if n.type == 'BACKGROUND'); bg.inputs[0].default_value = lin(sky); bg.inputs[1].default_value = ambient
    return cam

def shoot(path):
    bpy.context.scene.render.filepath = path; bpy.ops.render.render(write_still=True)
