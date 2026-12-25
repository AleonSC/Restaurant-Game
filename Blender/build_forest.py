"""The clearing on the other side of the walk-in, laid out to the same numbers as Assets/Scripts/Sim/Glade.cs.
The scenery in library/ comes from the Model-Storage repo (Custom Story Maker) and is repainted here in the game's own flat colours."""
import sys, os, random; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from kit import *

X = lambda u: u / 70 - 8
Y = lambda v: 6 - v / 70
CX, CY, RX, RY = X(560), Y(450), 485 / 70, 325 / 70
REPAINT = {'547F38': 'Leaf', '5E8C3E': 'LeafLight', '6C9A46': 'LeafLight', '3E6B45': 'Pine', '467750': 'PineLight', '7A5A3E': 'Bark', '6B4C34': 'Bark', '5F4029': 'BarkDark', 'A9784D': 'Wood', 'C9935A': 'Wood', 'D2AE7C': 'BunLight',
           'F0E8D6': 'Cream', 'FFF8EA': 'White', 'F2F2F2': 'White', 'C8402F': 'Red', 'D6573F': 'Tomato', 'B57EDC': 'Purple', 'D9534F': 'Pink', 'E8C547': 'Mustard', '85837F': 'Stone', '8E8C88': 'Stone', '9A9893': 'Stone',
           '5FD7F0': 'Magic', '7B4FE0': 'MagicLight', '6A6678': 'StoneDark', 'D8B04A': 'Gold', '9A6B42': 'Wood'}
SEEN = {}

def library(name, keep=1, paint={}):
    """A library model as one mesh with this game's materials, thinned to keep (0..1) of its faces."""
    key = (name, keep, tuple(paint.items()))
    if key not in SEEN:
        before = set(bpy.data.objects); bpy.ops.import_scene.fbx(filepath=os.path.join(HERE, 'library', name + '.fbx')); new = [o for o in bpy.data.objects if o not in before]; parts = []
        for o in new:
            if o.type != 'MESH': continue
            if keep < 1: m = o.modifiers.new('d', 'DECIMATE'); m.ratio = keep; bpy.context.view_layer.update()
            me = bpy.data.meshes.new_from_object(o.evaluated_get(bpy.context.evaluated_depsgraph_get())); me.transform(o.matrix_world)
            names = [paint.get(h, REPAINT[h]) for h in (s.material.name.split()[1][:6] for s in o.material_slots)]; uniq = sorted(set(names)); ids = [uniq.index(names[p.material_index]) for p in me.polygons]; me.materials.clear()
            for n in uniq: me.materials.append(mat(n))
            for p, i in zip(me.polygons, ids): p.material_index = i
            parts.append(me)
        for o in new: bpy.data.objects.remove(o)
        SEEN[key] = parts
    return SEEN[key]

def place(name, x, y, s=1, turn=0, z=0, keep=1, only=None, skip=None, **paint):
    out = []
    for me in library(name, keep, paint):
        me = me.copy(); me.transform(Matrix.Translation((x, y, z)) @ Matrix.Rotation(math.radians(turn), 4, 'Z') @ Matrix.Scale(s, 4))
        if only or skip:
            bm = bmesh.new(); bm.from_mesh(me); names = [m.name for m in me.materials]
            bmesh.ops.delete(bm, geom=[f for f in bm.faces if names[f.material_index] not in only] if only else [f for f in bm.faces if names[f.material_index] in skip], context='FACES'); bm.to_mesh(me); bm.free()
        o = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(o); out.append(o)
    return out

def blob(x, y, rx, ry, z, m, wob=.05, n=48, seed=0, thick=.03):
    """A flat patch with an uneven edge."""
    r = random.Random(seed); ph = [r.random() * 6 for _ in range(4)]; bm = bmesh.new()
    ring_ = [(math.cos(a), math.sin(a), 1 + wob * (math.sin(a * 3 + ph[0]) + .7 * math.sin(a * 5 + ph[1]) + .5 * math.sin(a * 8 + ph[2]))) for a in [math.tau * k / n for k in range(n)]]
    top = [bm.verts.new((x + c * rx * k, y + s * ry * k, z)) for c, s, k in ring_]; low = [bm.verts.new((x + c * rx * k * 1.01, y + s * ry * k * 1.01, z - thick)) for c, s, k in ring_]
    bm.faces.new(top)
    for k in range(n): bm.faces.new((low[k], low[(k + 1) % n], top[(k + 1) % n], top[k]))
    return finish(bm, 'blob', m, smooth=False)

def inside(x, y, k=1): return ((x - CX) / (RX * k)) ** 2 + ((y - CY) / (RY * k)) ** 2 < 1
def on_path(x, y, r=1.0): return abs(y - Y(470)) < r and abs(x) > 5 or abs(x) < r and y < CY

def ground():
    p = [box((60, 46, .2), (0, 0, -.14), 'MossDark', 0), blob(CX, CY, RX * 1.1, RY * 1.13, .0, 'Grass', .035, 72, 3)]
    for k, (x, y, rx, ry) in enumerate(((-3.2, 1.0, 1.5, .9), (3.4, -1.9, 1.7, .9), (.6, -2.9, 1.3, .6), (-4.2, -2.2, 1.1, .7), (4.0, 1.7, 1.1, .6), (-.4, .9, 1.6, .8))): p.append(blob(x, y, rx, ry, .004, 'LeafLight', .07, 36, 10 + k, .003))
    for k in range(9): p.append(blob(-14 + k * 1.02, Y(470) + .16 * math.sin(k * 1.3), .82, .5 - .03 * max(0, k - 5), .008 + k * .002, 'Path', .06, 24, 40 + k, .02)); p.append(blob(14 - k * 1.02, Y(470) + .16 * math.cos(k * 1.1), .82, .5 - .03 * max(0, k - 5), .008 + k * .002, 'Path', .06, 24, 60 + k, .02))
    for k in range(6): p.append(blob(.2 * math.sin(k * 1.4), -9.6 + k * .95, .62, .7, .008 + k * .002, 'Path', .06, 24, 80 + k, .02))
    p.append(blob(X(560), Y(150), 1.7, 1.0, .01, 'Stone', .04, 30, 5, .012))
    r = random.Random(8)
    for k in range(170):                                                                                    # tufts
        x, y = r.uniform(-12, 12), r.uniform(-7.5, 7)
        if on_path(x, y, .8) or abs(x) < 1.7 and y > 3: continue
        m = 'Leaf' if inside(x, y, 1.05) else 'Moss'; h = r.uniform(.09, .17)
        p += [cyl(.022, h, (x + dx, y, h / 2), m, r2=.002, bevel=0, rot=(0, dx * 420, 0), n=5) for dx in (-.035, 0, .035)]
    join(p, 'Ground')

def woods():
    r = random.Random(4); trees, low = [], []
    def grows(x, y, gap, taken=[]):
        if any((x - a) ** 2 + (y - b) ** 2 < (gap + c) ** 2 for a, b, c in taken): return False
        taken.append((x, y, gap)); return True
    spots = [(-5.0, 4.6), (-7.4, 2.9), (4.9, 4.7), (7.5, 3.1), (-9.2, .9), (9.3, 1.1), (-2.7, 5.5), (2.8, 5.6), (-9.6, -4.6), (9.7, -4.6)]
    for x, y in spots: grows(x, y, .9); trees += place('Tree', x, y, r.uniform(.85, 1.12), r.uniform(0, 360))
    for k in range(400):
        x, y = r.uniform(-13.5, 13.5), r.uniform(-5.5, 11)
        if inside(x, y, 1.28) or on_path(x, y, 1.5) or y < 1.5 and abs(x) < 9.6 or not grows(x, y, .72): continue
        trees += place('Pine tree', x, y, r.uniform(.8, 1.25), r.uniform(0, 360))
    for k in range(260):
        x, y = r.uniform(-11, 11), r.uniform(-7.4, 5)
        if inside(x, y, 1.13) or on_path(x, y, 1.15) or abs(x) < 2.2 and y > 3 or not grows(x, y, .5): continue
        kind = r.choice(('Bush', 'Bush', 'Bush', 'Flowers', 'Flowers', 'Mushrooms', 'Rocks'))
        low += place(kind, x, y, {'Bush': r.uniform(.7, 1.05), 'Flowers': 1, 'Mushrooms': r.uniform(.7, 1.1), 'Rocks': .5}[kind], r.uniform(0, 360) if kind != 'Mushrooms' else r.uniform(-30, 30), keep={'Mushrooms': .09, 'Flowers': .12}.get(kind, 1))
    join(trees, 'Trees'); join(low, 'Bushes')

def scenery():
    p = place('Tree stump', X(300) + .05, Y(335), .92, 20, keep=.5) + place('Rocks', X(838) + .1, Y(345) + .1, .68, 15) + place('Fallen log', X(280), Y(604), .76, -10, keep=.6) + place('Campfire', X(846), Y(606), .9, 0, keep=.6)
    cx, cy = X(1000), Y(232)                                                                                 # nobody has ever read these
    p += place('Treasure chest', cx, cy, 1.05, -14); p.append(text('SUGGESTIONS', .155, (cx - .08, cy - .35, .24), 'Cream', rot=(90, 0, -14), font='Shrikhand.ttf'))
    for x, y, words, t in ((X(100), Y(355), 'MANAGER', 0), (X(1022), Y(352), 'MANAGER', 0)):
        k = 1 if x < 0 else -1; p += [cyl(.06, 1.5, (x, y, .75), 'BarkDark', r2=.05), box((1.25, .07, .36), (x, y - .07, 1.2), 'Wood', .03, rot=(0, -3 * k, 0)), cyl(.25, .07, (x + k * .66, y - .07, 1.2), 'Wood', bevel=.01, rot=(90, 90 if k > 0 else -90, 0), n=3), text(words, .2, (x, y - .115, 1.2), 'Cream', rot=(90, -3 * k, 0), font='Shrikhand.ttf')]
    join(p, 'Scenery')
    flame = lambda x, y, h, w, m, lean=0: lathe([(.001, 0), (w * .75, h * .08), (w, h * .24), (w * .8, h * .45), (w * .42, h * .7), (w * .14, h * .9), (.001, h)], (x, y, 0), m, n=12, rot=(0, lean, 0))
    join([flame(0, .04, .78, .19, 'Fire'), flame(.15, .02, .5, .12, 'Fire', 14), flame(-.15, 0, .56, .13, 'Fire', -12), flame(.02, -.12, .46, .11, 'Lamp', 3), flame(-.09, -.12, .3, .08, 'Lamp', -10)], 'Fire')
    join(place('Portal', X(560), Y(120), 1, 0, skip=('Magic', 'MagicLight')), 'PortalFrame')
    join(place('Portal', X(560), Y(120), 1, 0, only=('Magic',)), 'PortalRunes')

def swirl(r, depth=0):
    """The way through: a glowing disc with arms, centred on the origin and facing the camera, so it can spin."""
    p = [cyl(r, .05, (0, 0, 0), 'Magic', bevel=.01, rot=(90, 0, 0), n=40)]
    for k in range(5):
        a0 = math.tau * k / 5; p.append(tube([(r * q * math.cos(a0 + q * 2.6), -.04, r * q * math.sin(a0 + q * 2.6)) for q in [.06 + .15 * j for j in range(7)]], [.035 * r, .05 * r, .06 * r, .06 * r, .05 * r, .035 * r, .006], 'MagicLight', n=8))
    return p

def bits():
    """Everything the game moves about. Each is centred on the origin."""
    join(swirl(.98), 'Swirl')
    # her hands, for the bit seen through her eyes. The palm is at the origin and the arm comes back towards the camera
    arm = lambda s: [tube([(s * .1, -.86, -.2), (s * .05, -.46, -.09), (s * .012, -.16, -.015)], [.1, .088, .074], 'DeepTeal'), ring(.076, .012, (s * .012, -.165, -.016), 'Mustard', rot=(80, 0, 0)), ring(.08, .01, (s * .017, -.2, -.024), 'Mustard', rot=(80, 0, 0)), tube([(s * .012, -.18, -.02), (0, -.07, 0)], [.058, .054], 'Skin')]
    join(arm(1) + [ball(.074, (0, 0, 0), 'Skin', scale=(.92, 1.05, 1)), tube([(-.045, -.01, .035), (-.075, .035, .07)], [.027, .023], 'Skin')], 'HandReach')
    board = join([box((.34, .022, .46), (.03, .05, .1), 'Wood', .012), box((.29, .01, .37), (.03, .035, .075), 'White', .003), box((.14, .035, .05), (.03, .03, .31), 'Steel', .01)] + [box((.21 - .05 * (k % 2), .004, .012), (.02 - .02 * (k % 2), .029, .2 - k * .05), 'DarkSteel', 0) for k in range(5)], 'b'); board.data.transform(Matrix.Rotation(math.radians(-38), 4, 'X'))
    join(arm(-1) + [ball(.074, (-.1, 0, -.05), 'Skin', scale=(.92, 1.05, 1)), tube([(-.1, -.03, -.01), (-.045, -.045, .035)], [.028, .024], 'Skin'), board], 'HandClipboard')
    join([cyl(.012, .74, (0, 0, 0), 'Wood', bevel=0, rot=(90, 0, 0), n=8), cyl(.032, .11, (0, -.41, 0), 'Steel', r2=.001, bevel=0, rot=(90, 0, 0), n=8)] + [box((.075, .17, .006), (0, .3, 0), 'Mustard', 0, rot=(0, t, 0)) for t in (0, 90)], 'Arrow')
    join([ball(.105, (0, 0, 0), 'Tomato', scale=(1, 1, .88))] + [box((.07, .022, .012), (.034 * math.cos(a), .034 * math.sin(a), .095), 'Leaf', .002, rot=(0, 0, math.degrees(a))) for a in [math.tau * k / 5 for k in range(5)]], 'Tomato')
    ball(.1, (0, 0, 0), 'Glow', n=10, name='Spark'); ball(.16, (0, 0, 0), 'White', n=12, name='Puff')
    bm = bmesh.new(); v = [bm.verts.new(((.13 if k % 2 == 0 else .06) * math.sin(math.tau * k / 10), -.02, (.13 if k % 2 == 0 else .06) * math.cos(math.tau * k / 10))) for k in range(10)]
    r = bmesh.ops.extrude_face_region(bm, geom=[bm.faces.new(v)]); bmesh.ops.translate(bm, vec=(0, .04, 0), verts=[g for g in r['geom'] if isinstance(g, bmesh.types.BMVert)]); bmesh.ops.recalc_face_normals(bm, faces=bm.faces); finish(bm, 'Star', 'Gold', smooth=False)
    def flat(r0, r1, m, name, n=56):
        bm = bmesh.new(); a, b = [[bm.verts.new((q * math.cos(math.tau * k / n), q * math.sin(math.tau * k / n), .012)) for k in range(n)] for q in (r0, r1)]
        for k in range(n): bm.faces.new((a[k], b[k], b[(k + 1) % n], a[(k + 1) % n]))
        bmesh.ops.solidify(bm, geom=bm.faces[:], thickness=.01); bmesh.ops.recalc_face_normals(bm, faces=bm.faces); finish(bm, name, m, smooth=False)
    flat(.94, 1, 'Warn', 'WarnRing')                                                                   # 1 m across the middle: scale it to the reach
    join([box((.05, 1, .012), (s * .475, -.5, .006), 'Warn', 0) for s in (-1, 1)], 'WarnLane')               # 1 m long, 1 m wide, going forward
    bm = bmesh.new(); pts = [(-.42, 0), (0, -.34), (.42, 0), (.42, -.16), (0, -.5), (-.42, -.16)]; lo = [bm.verts.new((x, y, .012)) for x, y in pts]; bm.faces.new((lo[0], lo[1], lo[4], lo[5])); bm.faces.new((lo[1], lo[2], lo[3], lo[4])); bmesh.ops.solidify(bm, geom=bm.faces[:], thickness=.01); bmesh.ops.recalc_face_normals(bm, faces=bm.faces); finish(bm, 'WarnArrow', 'Warn', smooth=False)
    flat(.9, 1, 'Glow', 'AimRing')
    band = [ring(.72, .017, (0, 0, z), 'Gem', rot=(0, 0, 200), n=30, arc=140) for z in (.42, .8, 1.18)] + [tube([(.72 * math.sin(math.radians(a)), -.72 * math.cos(math.radians(a)), z) for z in (.36, .8, 1.24)], .012, 'Gem', n=6) for a in (-60, -20, 20, 60)]
    join(band, 'Shield')

if __name__ == '__main__':
    reset(); ground(); woods(); scenery(); bits(); export('Forest')
    for o in sorted(bpy.data.objects, key=lambda o: o.name): print('FOREST', o.name, len(o.data.polygons), [m.name for m in o.data.materials])
