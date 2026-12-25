"""One rigged character with every hairstyle, outfit, face and prop. The game shows and hides parts by name, so everyone in it is this model."""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from kit import *

# ---------- skeleton (facing -Y, character's right is -X) ----------
BONES = {  # name: (head, tail, parent)
    'Root': ((0, 0, 0), (0, 0, .15), None),
    'Hips': ((0, 0, .40), (0, 0, .54), 'Root'),
    'Spine': ((0, 0, .54), (0, 0, .82), 'Hips'),
    'Head': ((0, 0, .84), (0, 0, 1.40), 'Spine'),
    'ArmR': ((-.185, 0, .755), (-.245, 0, .60), 'Spine'), 'ForearmR': ((-.245, 0, .60), (-.275, -.01, .44), 'ArmR'),
    'ArmL': ((.185, 0, .755), (.245, 0, .60), 'Spine'), 'ForearmL': ((.245, 0, .60), (.275, -.01, .44), 'ArmL'),
    'LegR': ((-.095, 0, .40), (-.095, 0, .02), 'Hips'), 'LegL': ((.095, 0, .40), (.095, 0, .02), 'Hips'),
}

def skeleton():
    arm = bpy.data.objects.new('Rig', bpy.data.armatures.new('Rig')); bpy.context.scene.collection.objects.link(arm)
    bpy.context.view_layer.objects.active = arm; bpy.ops.object.mode_set(mode='EDIT')
    for n, (h, t, p) in BONES.items():
        b = arm.data.edit_bones.new(n); b.head, b.tail = h, t
        if p: b.parent = arm.data.edit_bones[p]
    bpy.ops.object.mode_set(mode='OBJECT'); return arm

def wear(ob, bone):
    """Attach a finished part to a bone, or to several with a weight function."""
    if callable(bone):
        for v in ob.data.vertices:
            for b, w in bone(v.co).items():
                if w > 0: (ob.vertex_groups.get(b) or ob.vertex_groups.new(name=b)).add([v.index], w, 'REPLACE')
    else: ob.vertex_groups.new(name=bone).add(range(len(ob.data.vertices)), 1, 'REPLACE')
    ob.parent = RIG; m = ob.modifiers.new('Rig', 'ARMATURE'); m.object = RIG; return ob

HC = Vector((0, 0, 1.12)); HR = .285         # head centre and radius
def on_face(x, z, out=0):                    # point on the front of the head
    k = 1 - (x / HR) ** 2 - ((z - HC.z) / (HR * .95)) ** 2
    return (x, -(HR * .97 * math.sqrt(max(k, 0)) + out), z)

def body():
    parts = []
    for s in (-1, 1):
        parts.append(tube([(s * .095, 0, .38), (s * .097, 0, .12)], [.088, .075], 'Pants'))
        parts.append(ball(.092, (s * .1, -.035, .055), 'Shoes', scale=(.92, 1.45, .62)))
        parts.append(tube([(s * .18, 0, .75), (s * .215, 0, .675), (s * .243, 0, .605)], [.07, .07, .068], 'Top'))
        parts.append(tube([(s * .24, 0, .612), (s * .262, -.005, .52), (s * .273, -.01, .47)], [.052, .05, .046], 'Skin'))
        parts.append(ball(.066, (s * .277, -.012, .425), 'Skin', scale=(.9, 1, 1.05)))
    parts.append(lathe([(.02, .335), (.14, .345), (.185, .39), (.192, .46), (.19, .47)], (0, 0, 0), 'Pants', scale=(1, .84, 1)))
    parts.append(lathe([(.19, .455), (.2, .47), (.198, .56), (.19, .66), (.172, .74), (.13, .80), (.07, .825), (.02, .83)], (0, 0, 0), 'Top', scale=(1, .84, 1)))
    parts.append(cyl(.075, .1, (0, 0, .845), 'Skin'))
    ob = join(parts, 'Body')
    def w(co):
        s = 'R' if co.x < 0 else 'L'; ax = abs(co.x)
        if co.z < .34 or (co.z < .40 and ax > .02 and False): return {'Leg' + s: 1}
        on_arm = ax > .2 - .0 * co.z and co.z < .83 and ax > .155 + max(0, (.76 - co.z)) * .18 and ax > (.205 if co.z < .7 else .16)
        if on_arm:
            t = min(1, max(0, (.635 - co.z) / .07)); return {'Arm' + s: 1 - t, 'Forearm' + s: t}
        if co.z < .47: t = min(1, max(0, (co.z - .34) / .08)); return {'Hips': t, 'Leg' + s: (1 - t) } if co.z < .42 else {'Hips': 1}
        t = min(1, max(0, (co.z - .47) / .12)); return {'Hips': 1 - t, 'Spine': t}
    return wear(ob, w)

def head():
    p = [ball(HR, HC, 'Skin', scale=(1, .97, .95), n=32), ball(.034, on_face(0, 1.085, .008), 'Skin', scale=(1, .8, .85))]
    for s in (-1, 1): p.append(ball(.055, (s * .28, .01, 1.1), 'Skin', scale=(.55, .9, 1.1)))
    wear(join(p, 'HeadMesh'), 'Head')
    wear(join([ball(.042, on_face(s * .165, 1.045, -.012), 'Blush', scale=(1.1, .35, .7), rot=(0, 0, s * 34)) for s in (-1, 1)], 'Blush'), 'Head')
    eyes = []
    for s in (-1, 1):
        eyes += [ball(.036, on_face(s * .098, 1.135, -.006), 'Ink', scale=(.86, .42, 1.28), rot=(0, 0, s * 18)), ball(.0125, on_face(s * .098 + .011, 1.155, .012), 'White', scale=(1, .5, 1))]
    wear(join(eyes, 'Eyes_Open'), 'Head')
    arc = lambda x, z, r, a0, rot=0, t=.0085, sweep=140: tube([on_face(x + r * math.cos(math.radians(a0 + sweep * k / 6)), z + r * math.sin(math.radians(a0 + sweep * k / 6)), .003) for k in range(7)], t, 'Ink', n=8)
    wear(join([arc(s * .098, 1.15, .04, 200) for s in (-1, 1)], 'Eyes_Closed'), 'Head')
    line = lambda pts, t: tube([on_face(x, z, .004) for x, z in pts], t, 'Ink', n=8)
    brow = lambda inner, outer: join([line([(s * .06, 1.215 + inner), (s * .1, 1.224 + (inner + outer) / 2), (s * .143, 1.215 + outer)], .0105) for s in (-1, 1)], 'b')
    for n, i, o in (('Brows_Calm', .014, -.004), ('Brows_Angry', -.03, .018), ('Brows_Sad', .028, -.018)):
        b = brow(i, o); b.name = n; b.data.name = n; wear(b, 'Head')
    m = lambda n, ob: (setattr(ob, 'name', n), wear(ob, 'Head'))
    m('Mouth_Smile', arc(0, 1.035, .062, 200)); m('Mouth_Flat', line([(-.045, 1.0), (0, .998), (.045, 1.0)], .009))
    m('Mouth_Sad', arc(0, .965, .05, 25, sweep=130))
    m('Mouth_Open', join([ball(.05, on_face(0, .995, -.008), 'Ink', scale=(.95, .4, .85)), ball(.03, on_face(0, .975, .004), 'Tomato', scale=(1, .4, .6))], 'Mouth_Open'))
    wear(join([ball(.022, on_face(s * .135, 1.05, .006), 'Tear', scale=(.8, .6, 1.35)) for s in (-1, 1)] + [ball(.016, on_face(.16, .985, .006), 'Tear', scale=(.8, .6, 1.35))], 'Tears'), 'Head')
    wear(join([ring(.062, .0085, (s * .1, -.292, 1.13), 'Black', rot=(90, 0, s * 14)) for s in (-1, 1)] + [tube([(-.04, -.305, 1.14), (.04, -.305, 1.14)], .007, 'Black', n=8)]
        + [tube([(s * .16, -.275, 1.135), (s * .28, -.05, 1.13)], .007, 'Black', n=8) for s in (-1, 1)], 'Glasses'), 'Head')

def shell(r, hairline, back, material='Hair', y=.012, z=.012, puff=(1, 1, 1)):
    """Hair cap: a sphere cut along a hairline. hairline(x) = lowest z in front, back = lowest z behind."""
    bm = bmesh.new(); bmesh.ops.create_uvsphere(bm, u_segments=40, v_segments=26, radius=r)
    bmesh.ops.scale(bm, vec=puff, verts=bm.verts); bmesh.ops.translate(bm, vec=HC + Vector((0, y, z)), verts=bm.verts)
    def cut(co):
        f = min(1, max(0, (-co.y + .02) / .16)); return hairline(co.x) * f + back * (1 - f)
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if v.co.z < cut(v.co) - .035], context='VERTS')
    for v in bm.verts:
        c = cut(v.co)
        if v.co.z < c: v.co.z = c; d = v.co - HC; d.z = 0; v.co -= d.normalized() * .012
    edge = [e for e in bm.edges if e.is_boundary]
    ret = bmesh.ops.extrude_edge_only(bm, edges=edge)
    for v in [g for g in ret['geom'] if isinstance(g, bmesh.types.BMVert)]: d = v.co - HC; v.co -= d.normalized() * .05
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return finish(bm, 'hair', material)

def hair():
    H = lambda n, *p: wear(join(list(p), 'Hair_' + n), 'Head')
    side = lambda x: 1.235 + .05 * math.sin((x + .1) * 9) - abs(x) * .22         # side-swept fringe
    parted = lambda x: 1.29 - (abs(x) / .28) ** 2 * .19
    high = lambda x: 1.27 - (abs(x) / .28) ** 2 * .10
    H('Short', shell(.305, side, 1.0), ball(.11, (.1, -.17, 1.37), 'Hair', scale=(1.5, 1, .65), rot=(-20, 0, 12)))
    H('Buzz', shell(.293, high, 1.02))
    H('Bald', tube([(-.28, .06, 1.12), (-.2, .22, 1.1), (0, .295, 1.09), (.2, .22, 1.1), (.28, .06, 1.12)], .035, 'Hair'))
    H('Bun', shell(.303, parted, .98), ball(.125, (0, .12, 1.475), 'Hair', scale=(1, 1, .9)), ring(.075, .022, (0, .1, 1.4), 'Mustard', rot=(20, 0, 0)))
    H('Ponytail', shell(.303, side, .98), tube([(0, .27, 1.27), (0, .4, 1.2), (.01, .43, 1.02), (.0, .39, .84)], [.055, .085, .08, .03], 'Hair'), ring(.052, .02, (0, .29, 1.265), 'Mustard', rot=(70, 0, 0)))
    locks = lambda low, w: [tube([(s * .275, -.03, 1.2), (s * .3, .0, 1.05), (s * .275, .01, low)], [.06, .07, w], 'Hair') for s in (-1, 1)]
    H('Long', shell(.308, parted, .95), *locks(.74, .045), lathe([(.2, .68), (.27, .72), (.295, .9), (.29, 1.1), (.2, 1.2)], (0, .075, 0), 'Hair', scale=(1, .72, 1)))
    H('Bob', shell(.31, side, .93), *locks(.95, .065), lathe([(.2, .89), (.28, .915), (.31, 1.0), (.3, 1.12), (.2, 1.2)], (0, .06, 0), 'Hair', scale=(1, .82, 1)))
    import random; rnd = random.Random(4); curls = [shell(.3, high, 1.0)]
    for i in range(46):
        a, z = rnd.uniform(0, math.tau), rnd.uniform(0, 1); v = Vector((math.cos(a) * math.sqrt(1 - z * z), math.sin(a) * math.sqrt(1 - z * z), z))
        p = HC + v * .3
        if p.y < -.1 and p.z < 1.28: continue
        if p.z < 1.12 and p.y < .02: continue
        curls.append(ball(rnd.uniform(.07, .095), p, 'Hair', n=12))
    H('Curly', *curls)
    H('Spiky', shell(.3, high, 1.02), *[cyl(.075, .19, HC + Vector((math.sin(a) * .22, -.03 + b, .255 - abs(a) * .09)), 'Hair', r2=.008, bevel=0, n=12, rot=(-14 - b * 90, math.degrees(a) * .8, 0)) for a in (-1.0, -.55, -.1, .35, .8) for b in (-.12, .06)])
    H('Karen', shell(.315, lambda x: 1.27 + x * .28, .95, puff=(1.02, 1, 1.05)), *[tube([(s * .27, -.08, 1.24), (s * .325, -.05, 1.08), (s * .27, -.09, .93)], [.06, .085, .03], 'Hair') for s in (-1, 1)],
        *[ball(.09, (x, .22, z), 'Hair', scale=(1, 1, .8)) for x, z in ((-.12, 1.3), (.12, 1.3), (0, 1.38), (0, 1.2))])
    wear(join([shell(.297, lambda x: 0, 0, y=-.006, z=-.004)], 'tmp'), 'Head'); bpy.data.objects.remove(bpy.data.objects['tmp'])
    beard = [ball(.085, (x, -.205 + abs(x) * .55, .93 + abs(x) * .38), 'Hair', scale=(1, .8, .9), n=14) for x in (-.2, -.13, -.06, 0, .06, .13, .2)]
    beard.append(tube([on_face(-.075, 1.035, .012), on_face(-.03, 1.052, .02), on_face(.03, 1.052, .02), on_face(.075, 1.035, .012)], [.012, .021, .021, .012], 'Hair', n=10))
    wear(join(beard, 'Beard'), 'Head')

def clothes():
    band = lambda r, z0, z1: lathe([(r - .02, z0), (r, z0 + .005), (r, z1 - .005), (r - .02, z1)], (0, .008, 0), 'Red', scale=(1, .985, 1), n=40)
    wear(join([band(.322, 1.262, 1.335), ball(.215, (0, .33, 1.262), 'DarkRed', scale=(1.12, .8, .085), rot=(14, 0, 0), n=28), ball(.03, (0, -.327, 1.298), 'Mustard', scale=(1, .4, 1))], 'Hat_Visor'), 'Head')
    puff = [ball(.115, (math.cos(a) * .15, .02 + math.sin(a) * .15, 1.53), 'White', scale=(1, 1, .95), n=16) for a in [math.tau * k / 7 for k in range(7)]]
    wear(join([lathe([(.2, 1.36), (.215, 1.365), (.222, 1.47), (.2, 1.49)], (0, .02, 0), 'White')] + puff + [ball(.18, (0, .02, 1.58), 'White', scale=(1, 1, .7))], 'Hat_Chef'), 'Head')
    for n, c, tie in (('Apron_Red', 'Red', 'DarkRed'), ('Apron_Dark', 'Black', 'DarkSteel')):
        wear(join([shell_panel(c), ring(.2, .013, (0, 0, .53), tie, scale=(1, .86, 1))], n), torso)
    # manager: open blazer, badge on a lanyard, headset
    blazer = [lathe([(.205, .40), (.215, .43), (.212, .56), (.202, .66), (.185, .735), (.15, .785)], (0, .006, 0), 'DeepTeal', scale=(1, .88, 1))]
    b = join(blazer, 'bl'); bm = bmesh.new(); bm.from_mesh(b.data)
    bmesh.ops.delete(bm, geom=[f for f in bm.faces if f.calc_center_median().y < -.05 and abs(f.calc_center_median().x) < .035 + max(0, f.calc_center_median().z - .5) * .22], context='FACES'); bm.to_mesh(b.data); bm.free()
    sleeves = [tube([(s * .18, 0, .757), (s * .215, 0, .675), (s * .247, 0, .595), (s * .262, -.004, .53)], [.079, .079, .075, .068], 'DeepTeal') for s in (-1, 1)]
    strap = [tube([(s * .06, -.02, .835), (s * .055, -.135, .76), (s * .02, -.172, .62)], .008, 'Red', n=8) for s in (-1, 1)]
    badge = [box((.075, .012, .095), (0, -.186, .575), 'White', .006), box((.075, .014, .024), (0, -.187, .61), 'Red', .003), ball(.014, (0, -.192, .585), 'Skin', scale=(1, .5, 1))]
    def w(co):
        s = 'R' if co.x < 0 else 'L'; ax = abs(co.x)
        if ax > (.215 if co.z < .66 else .165) and co.z < .84 and not (co.z < .52 and ax < .23): t = min(1, max(0, (.635 - co.z) / .07)); return {'Arm' + s: 1 - t, 'Forearm' + s: t}
        return torso(co)
    wear(join([b] + sleeves + strap + badge, 'Manager_Outfit'), w)
    wear(join([ring(.312, .014, (0, .02, 1.12), 'Black', rot=(90, 0, 0), arc=180), ball(.06, (.305, .02, 1.1), 'Black', scale=(.5, 1, 1.1)), ball(.05, (-.305, .02, 1.1), 'Black', scale=(.5, 1, 1.1)),
        tube([(.31, -.02, 1.07), (.27, -.2, 1.0), (.14, -.3, .985)], .009, 'Black', n=8), ball(.022, (.13, -.303, .985), 'Red')], 'Headset'), 'Head')

HAND = lambda S: Vector((-.277 if S == 'R' else .277, -.03, .425))
def fantasy():
    """Goblins are the same people in worse moods: new ears, nose, teeth and laundry. Ears_Elf is for the manager, afterwards."""
    for n, pts, r in (('Ears_Goblin', [(.24, .0, 1.09), (.36, .02, 1.12), (.5, .05, 1.17), (.63, .09, 1.2)], [.06, .085, .055, .005]), ('Ears_Elf', [(.25, .0, 1.1), (.32, .02, 1.16), (.4, .05, 1.26), (.47, .08, 1.36)], [.05, .055, .036, .004])):
        p = []
        for s in (-1, 1):
            p.append(tube([(s * x, y, z) for x, y, z in pts], r, 'Skin')); p.append(tube([(s * (x - .01), y - (.05 if k < 2 else .035), z) for k, (x, y, z) in enumerate(pts[:3])], [q * .5 for q in r[:3]], 'Blush'))
        wear(join(p, n), 'Head')
    wear(join([tube([on_face(0, 1.11, .0), on_face(0, 1.07, .06), on_face(0, 1.035, .115)], [.035, .05, .012], 'Skin')] + [ball(.012, on_face(.05, 1.09, .012), 'Skin')], 'Nose_Goblin'), 'Head')
    wear(join([cyl(.014, .05, on_face(s * .035, 1.005, .008), 'White', r2=.003, bevel=0, n=10) for s in (-1, 1)], 'Tusks'), 'Head')
    rags = [lathe([(.232, .33), (.225, .42), (.21, .56), (.2, .66), (.182, .735), (.15, .78)], (0, .006, 0), 'Rag', scale=(1, .88, 1)), ring(.208, .02, (0, 0, .47), 'Leather', scale=(1.04, .9, 1)), box((.075, .03, .06), (0, -.195, .47), 'Gold', .01)]
    bm = bmesh.new(); bm.from_mesh(rags[0].data)
    for v in bm.verts:
        if v.co.z < .35: v.co.z += .045 * math.sin(math.atan2(v.co.y, v.co.x) * 7)
    bm.to_mesh(rags[0].data); bm.free()
    wear(join(rags + [box((.07, .02, .07), (.1, -.178, .6), 'RagPatch', .004, rot=(0, 12, 28))], 'Outfit_Goblin'), torso)
    wear(join([box((.05, .022, .045), (0, -.17, .765), 'Red', .008), tube([(0, -.18, .75), (0, -.205, .64), (0, -.212, .52), (0, -.21, .47)], [.018, .03, .04, .004], 'Red', n=10)], 'Tie'), torso)
    pts = [(math.cos(a) * r, math.sin(a) * r, z) for k in range(10) for a, r, z in [(math.tau * k / 10, .2, .15 if k % 2 == 0 else .07)]]
    bm = bmesh.new(); lo = [bm.verts.new((x, y, 0)) for x, y, z in pts]; hi = [bm.verts.new((x * 1.08, y * 1.08, z)) for x, y, z in pts]
    for k in range(10): bm.faces.new((lo[k], lo[(k + 1) % 10], hi[(k + 1) % 10], hi[k]))
    bmesh.ops.solidify(bm, geom=bm.faces[:], thickness=.022); bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    wear(join([finish(bm, 'c', 'Gold', loc=(0, .02, 1.315), smooth=False), ring(.2, .018, (0, .02, 1.32), 'Gold')] + [ball(.024, (x * 1.08, y * 1.08 + .02, 1.315 + z), 'Gem' if k % 4 else 'Red') for k, (x, y, z) in enumerate(pts) if k % 2 == 0], 'Crown'), 'Head')
    club = [cyl(.024, .3, (0, 0, .1), 'DarkWood', r2=.032, bevel=.006, n=12), ball(.085, (0, 0, .36), 'Wood', scale=(1, 1, 1.45)), ring(.05, .012, (0, 0, .24), 'Steel')] + [cyl(.016, .05, (.082 * math.cos(a), .082 * math.sin(a), z), 'Steel', r2=.002, bevel=0, rot=(0, 90, math.degrees(a)), n=8) for a, z in ((0, .36), (2.1, .4), (4.2, .33), (1, .3), (5.2, .43))]
    club = join(club, 'k'); club.data.transform(Matrix.Translation(HAND('R')) @ Matrix.Rotation(math.radians(72), 4, 'X') @ Matrix.Scale(1.4, 4)); wear(join([club], 'Prop_Club'), 'ForearmR')
    tom = join([ball(.075, (0, 0, 0), 'Tomato', scale=(1, 1, .88)), leaf5()], 'k'); tom.data.transform(Matrix.Translation(HAND('R') + Vector((0, -.05, -.03)))); wear(join([tom], 'Prop_Tomato'), 'ForearmR')

def leaf5(): return join([box((.05, .016, .008), (.024 * math.cos(a), .024 * math.sin(a), .068), 'Leaf', .002, rot=(0, 0, math.degrees(a))) for a in [math.tau * k / 5 for k in range(5)]], 'l')

def torso(co): t = min(1, max(0, (co.z - .47) / .12)); return {'Hips': 1 - t, 'Spine': t}

def shell_panel(m):
    bm = bmesh.new(); n = 22; zs = [.30, .36, .44, .52, .60, .68, .745]; g = []
    for z in zs:
        half = 62 if z < .53 else 40 - (z - .53) * 40; rad = .216 if z > .4 else .216 + (.4 - z) * .12
        g.append([bm.verts.new((rad * math.sin(math.radians(a)), -(rad * .865) * math.cos(math.radians(a)) - .004, z)) for a in [half * (2 * k / n - 1) for k in range(n + 1)]])
    for A, B in zip(g, g[1:]):
        for k in range(n): bm.faces.new((A[k], A[k + 1], B[k + 1], B[k]))
    r = bmesh.ops.solidify(bm, geom=bm.faces[:], thickness=.012); bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return finish(bm, 'apron', m)

def props():
    hr, hl = Vector((-.277, -.012, .425)), Vector((.277, -.012, .425))
    P = lambda n, bone, *p: wear(join(list(p), 'Prop_' + n), bone)
    # Built around a hanging hand: when the forearm swings up to the face, these face the right way.
    P('Phone', 'ForearmR', box((.085, .022, .16), hr + Vector((.0, -.03, -.095)), 'Black', .012), box((.07, .006, .135), hr + Vector((.0, -.018, -.095)), 'Screen', .003))
    P('Clipboard', 'ForearmL', box((.17, .018, .23), hl + Vector((0, -.06, -.02)), 'Wood', .01), box((.145, .008, .19), hl + Vector((0, -.072, -.03)), 'White', .003), box((.07, .02, .03), hl + Vector((0, -.074, .085)), 'Steel', .006),
        *[box((.1, .004, .01), hl + Vector((0, -.078, z)), 'DarkSteel', 0) for z in (.03, .0, -.03, -.06, -.09)])
    P('Tray', 'ForearmR', cyl(.19, .02, hr + Vector((0, -.07, -.13)), 'Steel', bevel=.006, rot=(90, 0, 0)), ring(.19, .011, hr + Vector((0, -.078, -.13)), 'Steel', rot=(90, 0, 0)))
    P('Snack', 'ForearmR', box((.075, .05, .08), hr + Vector((0, -.01, -.075)), 'Red', .008), *[box((.014, .014, .08), hr + Vector((x, y - .01, -.13)), 'Fry', .003) for x in (-.026, -.009, .009, .026) for y in (-.012, .012)])
    P('Spatula', 'ForearmR', tube([hr + Vector((0, 0, -.02)), hr + Vector((0, -.02, -.2))], .011, 'Black', n=8), box((.08, .012, .1), hr + Vector((0, -.025, -.25)), 'Steel', .005))

# ---------- animation ----------
def pose(rig, bone, r=(0, 0, 0), loc=None, frame=0):
    """Rotate a bone by r degrees around the character's own X (nod), Y (tilt) and Z (turn) axes."""
    pb = rig.pose.bones[bone]; rest = pb.bone.matrix_local.to_3x3()
    q = (rest.inverted() @ Euler([math.radians(a) for a in r]).to_matrix() @ rest).to_quaternion()
    pb.rotation_mode = 'QUATERNION'
    if pb.rotation_quaternion.dot(q) < 0: q.negate()
    pb.rotation_quaternion = q; pb.keyframe_insert('rotation_quaternion', frame=frame)
    if loc is not None: pb.location = rest.inverted() @ Vector(loc); pb.keyframe_insert('location', frame=frame)

def clip(name, length, fn):
    """fn(t) with t in 0..1 returns {bone: rotation}; 'Hips@' moves the hips. Sampled so the loop closes."""
    act = bpy.data.actions.new(name); RIG.animation_data_create(); RIG.animation_data.action = act; act.use_fake_user = True
    for f in range(0, length + 1, 2):
        p = fn(f / length)
        for b in BONES:
            if b == 'Root': continue
            pose(RIG, b, p.get(b, (0, 0, 0)), p.get('Hips@', (0, 0, 0)) if b == 'Hips' else None, f)
    RIG.animation_data.action = None
    for pb in RIG.pose.bones: pb.rotation_quaternion = (1, 0, 0, 0); pb.location = (0, 0, 0)

S = lambda t, k=1, o=0: math.sin(math.tau * (t * k + o))
# Arms: x < 0 swings forward and up. y > 0 lifts the right arm out sideways (left arm mirrored). Forearms add to that.
def animations():
    clip('Idle', 48, lambda t: {'Hips@': (0, 0, S(t) * .006), 'Spine': (S(t) * 1.5, 0, 0), 'Head': (-7 + S(t, 1, .2) * 1.5, 0, S(t) * 3), 'ArmR': (0, 4 + S(t) * 2, 0), 'ArmL': (0, -4 - S(t) * 2, 0), 'ForearmR': (-8, 0, 0), 'ForearmL': (-8, 0, 0)})
    clip('Walk', 24, lambda t: {'Hips@': (0, 0, abs(S(t)) * .035), 'Hips': (0, S(t) * 3, S(t) * 6), 'Spine': (4, 0, -S(t) * 8), 'LegR': (S(t) * 36, 0, 0), 'LegL': (-S(t) * 36, 0, 0),
        'ArmR': (-S(t) * 34, 6, 0), 'ArmL': (S(t) * 34, -6, 0), 'ForearmR': (-28, 0, 0), 'ForearmL': (-28, 0, 0), 'Head': (-9, 0, S(t) * 2)})
    clip('Clipboard', 48, lambda t: {'Hips@': (0, 0, S(t) * .006), 'ArmL': (-32, 0, -6), 'ForearmL': (-62, 0, -34), 'ArmR': (0, 5 + S(t) * 2, 0), 'ForearmR': (-10, 0, 0), 'Head': (-6, 0, S(t) * 8), 'Spine': (S(t) * 1.2, 0, 0)})
    clip('ClipboardWalk', 24, lambda t: {'Hips@': (0, 0, abs(S(t)) * .035), 'Hips': (0, S(t) * 3, S(t) * 6), 'Head': (-9, 0, 0), 'Spine': (5, 0, -S(t) * 6), 'LegR': (S(t) * 38, 0, 0), 'LegL': (-S(t) * 38, 0, 0),
        'ArmL': (-30, 0, -6), 'ForearmL': (-62, 0, -34), 'ArmR': (-S(t) * 38, 6, 0), 'ForearmR': (-34, 0, 0)})
    clip('Work', 20, lambda t: {'Spine': (12, 0, S(t) * 3), 'Head': (-6, 0, 0), 'ArmR': (-48 + S(t, 2) * 9, 0, 10), 'ForearmR': (-34 - S(t, 2) * 14, 0, 16), 'ArmL': (-46 - S(t, 2) * 7, 0, -10), 'ForearmL': (-36 + S(t, 2) * 10, 0, -16), 'Hips@': (0, 0, abs(S(t)) * .008)})
    clip('Phone', 60, lambda t: {'Spine': (6, 0, 0), 'Head': (6 + S(t) * 2, 0, 5), 'ArmR': (-38, -6, 14), 'ForearmR': (-84 + S(t, 3) * 2, 0, 24), 'ArmL': (-36, 6, -14), 'ForearmL': (-78 + S(t, 5) * 4, 0, -36), 'Hips@': (S(t) * .01, 0, 0), 'Hips': (0, S(t) * 2, 0)})
    clip('Chat', 48, lambda t: {'Spine': (0, S(t) * 4, S(t) * 8), 'Head': (-7 + S(t, 2) * 6, S(t) * 6, 0), 'ArmR': (-40 + S(t, 2) * 16, 16, 0), 'ForearmR': (-62 + S(t, 2, .2) * 22, 14, 0), 'ArmL': (-26 - S(t, 2) * 14, -16, 0), 'ForearmL': (-58 + S(t, 2, .5) * 22, -14, 0), 'Hips@': (0, 0, abs(S(t, 2)) * .01)})
    clip('Scroll', 72, lambda t: {'Spine': (5 + S(t), 0, 0), 'Head': (7 + S(t) * 2, 0, 0), 'ArmR': (-74 + S(t), 0, 22), 'ForearmR': (-62 + S(t, 2) * 2, 0, 26), 'ArmL': (-50, 0, -16), 'ForearmL': (-72 + max(0, S(t, 4)) * 7, 0, -40), 'Hips@': (S(t) * .008, 0, 0)})      # for Prop_Scroll
    clip('Sleep', 72, lambda t: {'Spine': (10 + S(t) * 3, 6, 0), 'Head': (6 + S(t) * 6, 17, 0), 'ArmR': (-6, 4, 0), 'ArmL': (-6, -4, 0), 'Hips': (0, S(t) * 2, 0), 'Hips@': (S(t) * .01, 0, -.012)})
    clip('Snack', 40, lambda t: {'Head': (-6 + max(0, S(t)) * 8, 0, 0), 'ArmR': (-34, 0, 12), 'ForearmR': (-72, 0, 26), 'ArmL': (-44 - max(0, S(t)) * 24, 0, -20), 'ForearmL': (-66 - max(0, S(t)) * 46, 0, -36), 'Hips@': (0, 0, abs(S(t, 2)) * .008)})
    clip('Dance', 24, lambda t: {'Hips@': (S(t) * .05, 0, -abs(S(t)) * .03 + .02), 'Hips': (0, S(t) * 9, S(t) * 14), 'Spine': (0, -S(t) * 12, 0), 'Head': (-7, S(t) * 12, 0), 'ArmR': (-70 - S(t, 2) * 30, 50 + S(t) * 35, 0), 'ForearmR': (-60, 20, 0), 'ArmL': (-70 + S(t, 2) * 30, -50 + S(t) * 35, 0), 'ForearmL': (-60, -20, 0), 'LegR': (0, 5 + S(t) * 7, 0), 'LegL': (0, -5 + S(t) * 7, 0)})
    clip('Confused', 60, lambda t: {'Head': (-10, 16 + S(t) * 5, S(t) * 8), 'ArmR': (-120, 28, 0), 'ForearmR': (-60 + S(t, 4) * 9, -58, 0), 'ArmL': (-14, -12, 0), 'ForearmL': (-52, -24, 0), 'Spine': (0, 3, 0)})
    clip('Sad', 40, lambda t: {'Spine': (18 + abs(S(t, 2)) * 3, 0, 0), 'Head': (4 + abs(S(t, 2)) * 5, 0, S(t) * 5), 'ArmR': (-72, 0, 26), 'ForearmR': (-84, 0, 32), 'ArmL': (-72, 0, -26), 'ForearmL': (-84, 0, -32), 'Hips@': (0, 0, -.015 + abs(S(t, 2)) * .006)})
    clip('Carry', 48, lambda t: {'ArmR': (-44, 10, 0), 'ForearmR': (-46 + S(t) * 1.5, 0, 0), 'ArmL': (0, -5, 0), 'ForearmL': (-10, 0, 0), 'Spine': (S(t), 0, 0), 'Head': (-7, 0, S(t) * 4)})
    clip('CarryWalk', 24, lambda t: {'Hips@': (0, 0, abs(S(t)) * .03), 'Hips': (0, S(t) * 2, S(t) * 4), 'LegR': (S(t) * 36, 0, 0), 'LegL': (-S(t) * 36, 0, 0), 'ArmR': (-44, 10, 0), 'ForearmR': (-46 + abs(S(t)) * 4, 0, 0), 'ArmL': (S(t) * 34, -6, 0), 'ForearmL': (-28, 0, 0), 'Head': (-9, 0, 0)})
    clip('Sit', 60, lambda t: {'Hips@': (0, 0, .04), 'LegR': (-78, 4, 0), 'LegL': (-78, -4, 0), 'Spine': (4 + S(t) * 1.5, 0, 0), 'Head': (-8, S(t) * 3, S(t) * 14), 'ArmR': (-42, 0, 8), 'ForearmR': (-30, 0, 18), 'ArmL': (-42, 0, -8), 'ForearmL': (-30, 0, -18)})
    clip('Eat', 28, lambda t: {'Hips@': (0, 0, .04), 'LegR': (-78, 4, 0), 'LegL': (-78, -4, 0), 'Spine': (10, 0, 0), 'Head': (-6 + max(0, S(t)) * 8, 0, 0), 'ArmR': (-52 - max(0, S(t)) * 14, 0, 14), 'ForearmR': (-62 - max(0, S(t)) * 40, 0, 26), 'ArmL': (-52 - max(0, S(t)) * 14, 0, -14), 'ForearmL': (-62 - max(0, S(t)) * 40, 0, -26)})
    clip('Angry', 24, lambda t: {'Spine': (8, 0, S(t) * 5), 'Head': (-8, S(t, 2) * 3, S(t) * 6), 'ArmR': (18, 34, 0), 'ForearmR': (-78 + S(t, 2) * 8, -60, 0), 'ArmL': (18, -34, 0), 'ForearmL': (-78, 60, 0), 'LegR': (-max(0, S(t, 2)) * 14, 0, 0)})
    clip('Point', 30, lambda t: {'Spine': (8, 0, 10), 'Head': (-7, 0, -6), 'ArmR': (-78 + S(t, 2) * 6, 0, 8), 'ForearmR': (-10 + S(t, 2) * 5, 0, 4), 'ArmL': (-32, 0, -6), 'ForearmL': (-62, 0, -34)})
    # goblins
    clip('ClubUp', 12, lambda t: {'Spine': (-10, 8, -16), 'Head': (4, -6, 10), 'ArmR': (-24, 112 + S(t, 2) * 3, 0), 'ForearmR': (-10, 34, 0), 'ArmL': (-34, -14, 0), 'ForearmL': (-40, 0, 0), 'LegR': (14, 0, 0), 'LegL': (-14, 0, 0), 'Hips@': (0, .01, -.012)})
    clip('ClubDown', 8, lambda t: (lambda k: {'Spine': (-14 + 46 * k, 0, -14 + 26 * k), 'Head': (4 - 30 * k, 0, 0), 'ArmR': (-24 - 36 * k, 112 - 106 * k, 0), 'ForearmR': (-10, 34 - 34 * k, 0), 'ArmL': (-34 + 50 * k, -14, 0), 'ForearmL': (-40, 0, 0), 'LegR': (14 + 14 * k, 0, 0), 'LegL': (-14 - 16 * k, 0, 0), 'Hips@': (0, -.03 * k, -.03 * k)})(min(1, t * 2.2)))
    clip('BothUp', 12, lambda t: {'Spine': (-16, 0, 0), 'Head': (0, 0, S(t, 2) * 3), 'ArmR': (-16, 116 + S(t, 2) * 3, 0), 'ForearmR': (-8, 30, 0), 'ArmL': (-16, -116 + S(t, 2) * 3, 0), 'ForearmL': (-8, -30, 0), 'LegR': (0, 9, 0), 'LegL': (0, -9, 0)})
    clip('BothDown', 8, lambda t: (lambda k: {'Spine': (-16 + 58 * k, 0, 0), 'Head': (-28 * k, 0, 0), 'ArmR': (-16 - 44 * k, 116 - 104 * k, 0), 'ForearmR': (-8, 30 - 30 * k, 0), 'ArmL': (-16 - 44 * k, -116 + 104 * k, 0), 'ForearmL': (-8, -30 + 30 * k, 0), 'LegR': (-20 * k, 9, 0), 'LegL': (-20 * k, -9, 0), 'Hips@': (0, .02 * k, -.05 * k)})(min(1, t * 2.4)))
    clip('Charge', 14, lambda t: {'Hips@': (0, 0, abs(S(t)) * .04 - .02), 'Hips': (0, S(t) * 4, S(t) * 8), 'Spine': (40, 0, 0), 'Head': (-24, 0, S(t) * 4), 'LegR': (S(t) * 54, 0, 0), 'LegL': (-S(t) * 54, 0, 0), 'ArmR': (46, 26, 0), 'ForearmR': (-12, 0, 0), 'ArmL': (46, -26, 0), 'ForearmL': (-12, 0, 0)})
    clip('Dizzy', 36, lambda t: {'Hips@': (S(t) * .03, 0, -.01), 'Hips': (0, S(t) * 5, 0), 'Spine': (6 + S(t, 1, .25) * 9, S(t) * 9, 0), 'Head': (2 + S(t, 1, .4) * 12, S(t, 1, .15) * 16, S(t) * 10), 'ArmR': (-12 + S(t) * 8, 12, 0), 'ForearmR': (-12, 0, 0), 'ArmL': (-12 - S(t) * 8, -12, 0), 'ForearmL': (-12, 0, 0), 'LegR': (0, 5, 0), 'LegL': (0, -5, 0)})
    clip('Topple', 14, lambda t: (lambda k: {'Hips@': (0, .16 * k, -.245 * k + math.sin(math.pi * min(1, t * 1.5)) * .22), 'Hips': (-86 * k, 0, 0), 'Head': (12 * k, 0, 0), 'ArmR': (-60 * k, 74 * k, 0), 'ArmL': (-60 * k, -74 * k, 0), 'LegR': (-26 * k, 12 * k, 0), 'LegL': (-26 * k, -12 * k, 0)})(min(1, t * 1.5)))
    clip('Cheer', 24, lambda t: {'Hips@': (0, 0, abs(S(t)) * .07), 'ArmR': (-150, 24 + S(t, 2) * 10, 0), 'ForearmR': (-20, 0, 0), 'ArmL': (-150, -24 - S(t, 2) * 10, 0), 'ForearmL': (-20, 0, 0), 'Head': (-8, 0, 0)})

def big_phone():
    """The phone people hold when something is glowing behind them: large, and right up at the nose. Modelled where it should be seen, then moved into the hand."""
    act = bpy.data.actions['Scroll']; RIG.animation_data.action = act
    if act.slots: RIG.animation_data.action_slot = act.slots[0]
    bpy.context.scene.frame_set(0); bpy.context.view_layer.update(); b = RIG.pose.bones['ForearmR']; hand = b.matrix @ b.bone.matrix_local.inverted(); palm = hand @ Vector((-.277, -.012, .425))
    top = join([box((.17, .026, .3), (0, 0, .13), 'Aqua', .022), box((.145, .008, .262), (0, .015, .13), 'Screen', .003), ball(.016, (.045, -.013, .235), 'Black', scale=(1, .5, 1)), ball(.016, (.005, -.013, .235), 'Black', scale=(1, .5, 1))], 'Prop_Scroll')
    top.data.transform(hand.inverted() @ Matrix.Translation(palm + Vector((.05, -.045, .0))) @ Matrix.Rotation(math.radians(20), 4, 'X') @ Matrix.Rotation(math.radians(8), 4, 'Z')); wear(top, 'ForearmR'); RIG.animation_data.action = None
    for pb in RIG.pose.bones: pb.rotation_quaternion = (1, 0, 0, 0); pb.location = (0, 0, 0)

if __name__ == '__main__':
    reset(); bpy.context.scene.render.fps = 24
    RIG = skeleton(); body(); head(); hair(); clothes(); fantasy(); props(); animations(); big_phone()
    export('Person', anim=True)
    print('PERSON', len(bpy.data.objects), 'objects', sum(len(o.data.polygons) for o in bpy.data.objects if o.type == 'MESH'), 'faces', len(bpy.data.actions), 'clips')
