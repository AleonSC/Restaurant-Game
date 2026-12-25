"""The manager after the walk-in: a Wood Elf with her own rig. Parts keep the same names as on Person, so the game dresses her with the same hair colour, skin and glasses."""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from kit import *

# ---------- skeleton (facing -Y, her right is -X) ----------
SH, EL, WR = (.158, .012, 1.342), (.262, .02, 1.115), (.322, -.012, .895)          # left shoulder, elbow, wrist
flip = lambda p: (-p[0], p[1], p[2])
BONES = {
    'Root': ((0, 0, 0), (0, 0, .2), None),
    'Hips': ((0, 0, .90), (0, 0, 1.0), 'Root'), 'Spine': ((0, 0, 1.0), (0, 0, 1.16), 'Hips'), 'Chest': ((0, 0, 1.16), (0, 0, 1.38), 'Spine'), 'Head': ((0, 0, 1.41), (0, 0, 1.76), 'Chest'),
    'ArmL': (SH, EL, 'Chest'), 'ForearmL': (EL, WR, 'ArmL'), 'ArmR': (flip(SH), flip(EL), 'Chest'), 'ForearmR': (flip(EL), flip(WR), 'ArmR'),
    'LegL': ((.082, 0, .88), (.088, -.008, .475), 'Hips'), 'ShinL': ((.088, -.008, .475), (.09, .012, .08), 'LegL'), 'LegR': ((-.082, 0, .88), (-.088, -.008, .475), 'Hips'), 'ShinR': ((-.088, -.008, .475), (-.09, .012, .08), 'LegR'),
    'Hair1': ((0, .13, 1.55), (0, .17, 1.28), 'Head'), 'Hair2': ((0, .17, 1.28), (0, .2, .98), 'Hair1'),
    'Cape1': ((0, .1, 1.35), (0, .17, .9), 'Chest'), 'Cape2': ((0, .17, .9), (0, .22, .36), 'Cape1'),
    'Bow': ((.335, -.03, .845), (.335, -.03, .945), 'ForearmL'), 'String': ((.335, .10, .845), (.335, .10, .945), 'Bow'), 'Palm': ((-.335, -.03, .845), (-.335, -.03, .945), 'ForearmR'),
}
HANDL, HANDR = Vector(BONES['Bow'][0]), Vector(BONES['Palm'][0])

def skeleton():
    arm = bpy.data.objects.new('Rig', bpy.data.armatures.new('Rig')); bpy.context.scene.collection.objects.link(arm)
    bpy.context.view_layer.objects.active = arm; bpy.ops.object.mode_set(mode='EDIT')
    for n, (h, t, p) in BONES.items():
        b = arm.data.edit_bones.new(n); b.head, b.tail = h, t
        if p: b.parent = arm.data.edit_bones[p]
    bpy.ops.object.mode_set(mode='OBJECT'); return arm

def wear(name, *parts):
    """Join (object, bone or weight function) pairs into one skinned mesh."""
    weights = []
    for ob, bone in parts: weights += [bone(v.co) if callable(bone) else {bone: 1} for v in ob.data.vertices]
    ob = join([o for o, _ in parts], name)
    for i, w in enumerate(weights):
        for b, k in w.items():
            if k > .001: (ob.vertex_groups.get(b) or ob.vertex_groups.new(name=b)).add([i], k, 'REPLACE')
    ob.parent = RIG; m = ob.modifiers.new('Rig', 'ARMATURE'); m.object = RIG; return ob

def blend(a, b, z0, z1):                      # bone a below z0, bone b above z1
    return lambda co: (lambda t: {a: 1 - t, b: t})(min(1, max(0, (co.z - z0) / (z1 - z0))))
def torso(co):
    if co.z < 1.06: return blend('Hips', 'Spine', .94, 1.04)(co)
    return blend('Spine', 'Chest', 1.1, 1.22)(co)
def bend(upper, lower, z, r=.05): return blend(lower, upper, z - r, z + r)

def loft(rows, material, n=32, open_=False):
    """Skin over ellipses: (z, half width, half depth, y offset)."""
    bm = bmesh.new(); R = [[bm.verts.new((rx * math.sin(a), cy - ry * math.cos(a), z)) for a in [math.tau * k / n for k in range(n)]] for z, rx, ry, cy in rows]
    for A, B in zip(R, R[1:]):
        for k in range(n): bm.faces.new((A[k], A[(k + 1) % n], B[(k + 1) % n], B[k]))
    if not open_: bm.faces.new(R[0][::-1]); bm.faces.new(R[-1])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces); return finish(bm, 'loft', material)

def flowing(pts, radii, material, n=12, sub=4):
    """A tube along a smooth curve through the points."""
    if not hasattr(radii, '__len__'): radii = [radii] * len(pts)
    P = [Vector(p) for p in pts]; P = [P[0] * 2 - P[1]] + P + [P[-1] * 2 - P[-2]]; R = [radii[0], *radii, radii[-1]]; op, r = [], []
    for i in range(1, len(P) - 2):
        for k in range(sub if i < len(P) - 3 else sub + 1):
            t = k / sub; a, b, c, d = P[i - 1:i + 3]; w, x, y, z = R[i - 1:i + 3]
            f = lambda a, b, c, d: .5 * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t ** 3)
            op.append(tuple(f(a[j], b[j], c[j], d[j]) for j in range(3))); r.append(max(.0015, f(w, x, y, z)))
    return tube(op, r, material, n=n)

def leaf(length, width, material, loc, rot, fold=.25, thick=.007, droop=0):
    """A pointed leaf hanging down from loc, with a raised middle."""
    bm = bmesh.new(); n = 9; rows = []
    for i in range(n):
        t = i / (n - 1); w = width * math.sin(math.pi * min(1, t * .92 + .08)) ** .8 * (1 - t * .25) if t < 1 else .001; y = -droop * t * t
        rows.append([bm.verts.new((-w, y, -length * t)), bm.verts.new((0, y - w * fold, -length * t)), bm.verts.new((w, y, -length * t))])
    for A, B in zip(rows, rows[1:]):
        for k in range(2): bm.faces.new((A[k], A[k + 1], B[k + 1], B[k]))
    bmesh.ops.solidify(bm, geom=bm.faces[:], thickness=thick); bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return finish(bm, 'leaf', material, loc=loc, rot=rot)

# ---------- head ----------
HC, HR = Vector((0, -.012, 1.592)), .158
def jaw(z): return 1 - .3 * max(0, min(1, (HC.z - .02 - z) / (HR * .95))) ** 1.5         # narrower towards the chin
def on_face(x, z, out=0):
    rx = HR * .95 * jaw(z); k = 1 - (x / rx) ** 2 - ((z - HC.z) / (HR * 1.03)) ** 2
    return (x, HC.y - (HR * .96 * jaw(z) * math.sqrt(max(k, 0)) + out), z)

def head():
    skull = ball(HR, HC, 'Skin', scale=(.95, .96, 1.03), n=36)
    for v in skull.data.vertices: k = jaw(v.co.z); v.co.x *= k; v.co.y = HC.y + (v.co.y - HC.y) * (.35 + .65 * k)
    p = [(skull, 'Head'), (ball(.0165, on_face(0, 1.553, .002), 'Skin', scale=(.85, .85, .8)), 'Head'), (loft([(1.36, .052, .05, .012), (1.42, .046, .046, .008), (1.48, .05, .05, .004)], 'Skin'), blend('Chest', 'Head', 1.38, 1.44))]
    for s in (-1, 1):
        ear = flowing([(s * .14, .006, 1.572), (s * .185, .02, 1.6), (s * .25, .045, 1.655), (s * .318, .075, 1.72)], [.03, .034, .022, .003], 'Skin', n=12)
        inner = tube([(s * .158, -.018, 1.585), (s * .2, -.004, 1.612), (s * .25, .022, 1.655)], [.012, .013, .004], 'Blush', n=8)
        p += [(ear, 'Head'), (inner, 'Head'), (ball(.0085, (s * .158, -.018, 1.545), 'Gold', n=10), 'Head'), (ball(.0085, (s * .158, -.018, 1.526), 'Gem', scale=(.8, .8, 1.5), n=10), 'Head')]
    wear('HeadMesh', *p)
    wear('Blush', *[(ball(.021, on_face(s * .088, 1.543, -.007), 'Blush', scale=(1.1, .35, .62), rot=(0, 0, s * 34)), 'Head') for s in (-1, 1)])
    line = lambda pts, t, m='Ink', o=.002: tube([on_face(x, z, o) for x, z in pts], t, m, n=8)
    eyes = []
    for s in (-1, 1):
        x = s * .056; turn = (0, s * -5, s * 20)
        eyes += [ball(.0305, on_face(x, 1.6, -.007), 'White', scale=(.98, .36, 1.12), rot=turn), ball(.0255, on_face(x - s * .002, 1.599, -.0008), 'Iris', scale=(.88, .34, 1.14), rot=turn),
                 ball(.0152, on_face(x - s * .002, 1.6, .0052), 'Ink', scale=(.9, .34, 1.15), rot=turn), ball(.0066, on_face(x + .008, 1.613, .0092), 'White', scale=(1, .5, 1), n=10), ball(.0034, on_face(x - .008, 1.589, .0095), 'White', scale=(1, .5, 1), n=8),
                 line([(x - s * .031, 1.604), (x - s * .016, 1.63), (x + s * .008, 1.636), (x + s * .03, 1.624), (x + s * .051, 1.637)], [.0025, .0056, .0066, .006, .0012], 'Ink', .007),
                 line([(x - s * .018, 1.643), (x + s * .006, 1.65), (x + s * .036, 1.64)], [.002, .0055, .002], 'Shade', .001)]
    wear('Eyes_Open', *[(e, 'Head') for e in eyes])
    wear('Eyes_Closed', *[(line([(s * .032, 1.602), (s * .046, 1.59), (s * .064, 1.588), (s * .082, 1.597), (s * .1, 1.608)], [.003, .005, .0055, .005, .0015]), 'Head') for s in (-1, 1)])
    brow = lambda i, o: [(line([(s * .026, 1.662 + i), (s * .06, 1.677 + (i + o) / 2), (s * .1, 1.66 + o)], [.0042, .0055, .0018], 'Hair', .003), 'Head') for s in (-1, 1)]
    wear('Brows_Calm', *brow(.0, .002)); wear('Brows_Angry', *brow(-.016, .012)); wear('Brows_Sad', *brow(.013, -.01))
    lips = lambda pts, t: line(pts, t, 'Lip', .001)
    wear('Mouth_Smile', (lips([(-.035, 1.514), (-.019, 1.504), (0, 1.5005), (.019, 1.504), (.035, 1.514)], [.0018, .0072, .0094, .0072, .0018]), 'Head'))
    wear('Mouth_Flat', (lips([(-.026, 1.505), (0, 1.505), (.026, 1.505)], [.003, .0075, .003]), 'Head'))
    wear('Mouth_Sad', (lips([(-.026, 1.498), (0, 1.507), (.026, 1.498)], [.002, .0075, .002]), 'Head'))
    wear('Mouth_Open', (ball(.02, on_face(0, 1.502, -.004), 'Lip', scale=(1.05, .45, 1)), 'Head'), (ball(.014, on_face(0, 1.502, .002), 'Ink', scale=(1, .4, .9)), 'Head'))
    wear('Glasses', *[(ring(.036, .0042, (s * .06, HC.y - .158, 1.602), 'Black', rot=(90, 0, s * 16)), 'Head') for s in (-1, 1)], (tube([(-.024, HC.y - .168, 1.606), (.024, HC.y - .168, 1.606)], .0036, 'Black', n=8), 'Head'),
         *[(tube([(s * .094, HC.y - .146, 1.604), (s * .152, HC.y - .02, 1.6)], .0036, 'Black', n=8), 'Head') for s in (-1, 1)])

def hair():
    bm = bmesh.new(); bmesh.ops.create_uvsphere(bm, u_segments=44, v_segments=28, radius=HR * 1.13)
    bmesh.ops.translate(bm, vec=HC + Vector((0, .016, .014)), verts=bm.verts)
    hairline = lambda x: 1.722 - (abs(x) / .15) ** 1.7 * .105                                                 # a centre parting that sweeps to the sides
    def cut(co): f = min(1, max(0, (HC.y + .012 - co.y) / .09)); return hairline(co.x) * f + 1.44 * (1 - f)
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if v.co.z < cut(v.co) - .02], context='VERTS')
    for v in bm.verts:
        c = cut(v.co)
        if v.co.z < c: v.co.z = c
    r = bmesh.ops.extrude_edge_only(bm, edges=[e for e in bm.edges if e.is_boundary])
    for v in [g for g in r['geom'] if isinstance(g, bmesh.types.BMVert)]: v.co -= (v.co - HC).normalized() * .028
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    def flow(co):                                                                                          # long hair swings on two bones
        t = min(1, max(0, (1.52 - co.z) / .16)); u = min(1, max(0, (1.3 - co.z) / .16)); return {'Head': 1 - t, 'Hair1': t * (1 - u), 'Hair2': t * u}
    p = [(finish(bm, 'cap', 'Hair'), 'Head')]
    p.append((loft([(.9, .02, .014, .215), (.97, .085, .036, .208), (1.06, .135, .052, .195), (1.15, .158, .058, .18), (1.25, .16, .062, .165), (1.35, .172, .074, .14), (1.45, .176, .096, .1), (1.55, .172, .118, .058), (1.65, .14, .11, .045)], 'Hair', n=28), flow))
    for x, low, y, w in ((-.13, .93, .185, .04), (-.085, .86, .21, .042), (-.03, .82, .222, .042), (.03, .84, .222, .042), (.085, .87, .21, .042), (.135, .95, .182, .038)):    # big loose waves
        k = 1 if x > 0 else -1; p.append((flowing([(x * .9, .14, 1.52), (x + k * .035, .175, 1.38), (x - k * .01, .215, 1.25), (x + k * .038, .212, 1.12), (x - k * .004, .228, .99), (x + k * .03, y, low + .04), (x - k * .012, y - .02, low)], [.05, .056, .052, .05, w, .024, .003], 'Hair', n=12), flow))
    p.append((flowing([(.02, -.09, 1.752), (-.045, -.135, 1.738), (-.105, -.128, 1.69), (-.148, -.082, 1.62)], [.016, .03, .034, .026], 'Hair', n=12), 'Head'))                       # swept across the brow
    for s in (-1, 1):                                                                                       # waves falling over the shoulders
        p.append((flowing([(s * .03, -.105, 1.748), (s * .105, -.115, 1.705), (s * .158, -.07, 1.625), (s * .172, -.05, 1.53), (s * .142, -.072, 1.43), (s * .166, -.105, 1.34), (s * .126, -.135, 1.25), (s * .146, -.132, 1.17), (s * .118, -.122, 1.12)], [.014, .028, .036, .04, .037, .036, .031, .02, .003], 'Hair', n=14), blend('Chest', 'Head', 1.3, 1.5)))
        p.append((flowing([(s * .14, -.03, 1.66), (s * .185, .005, 1.55), (s * .165, .0, 1.44), (s * .2, -.03, 1.34), (s * .168, -.05, 1.25), (s * .188, -.045, 1.19)], [.03, .042, .04, .034, .024, .003], 'Hair', n=12), blend('Chest', 'Head', 1.3, 1.5)))
        braid = [(s * (.158 - .012 * k * k * .1), -.03 + k * .034, 1.668 - k * .006) for k in range(6)]
        p += [(ball(.021, b, 'Hair', scale=(.75, 1.1, 1), rot=(35 if k % 2 else -35, 0, 0), n=12), 'Head') for k, b in enumerate(braid)]
    wear('Hair_Elf', *p)
    crown = [(tube([on_face(x, 1.706 - (abs(x) / .15) ** 2 * .05, .012) for x in [-.14 + .028 * k for k in range(11)]], .0048, 'Gold', n=8), 'Head'), (ball(.0125, on_face(0, 1.697, .016), 'Gem', scale=(.85, .6, 1.35), n=14), 'Head')]
    for s in (-1, 1):
        for k in (1, 2): x = s * .026 * k; crown.append((leaf(.036 - .004 * k, .009, 'Gold', on_face(x, 1.712 - (x / .15) ** 2 * .05, .016), (180, s * 32, s * 14 * k), thick=.004), 'Head'))
    wear('Circlet', *crown)

# ---------- body and clothes ----------
def body():
    p = []
    for s, S in ((1, 'L'), (-1, 'R')):
        m = (lambda q: q) if s > 0 else flip
        p.append((loft([(.89, .088, .092, .004), (.80, .084, .088, 0), (.66, .07, .073, -.006), (.52, .056, .058, -.008), (.46, .053, .054, -.006), (.36, .055, .058, .008), (.2, .042, .044, .012), (.1, .036, .038, .01)][::-1], 'ElfDark', n=20), bend('Leg' + S, 'Shin' + S, .475)))
        p[-1][0].data.transform(Matrix.Translation((s * .087, 0, 0)))
        boot = loft([(.45, .073, .076, -.002), (.435, .078, .081, -.002), (.4, .07, .073, .002), (.3, .061, .064, .008), (.16, .049, .053, .012), (.06, .05, .062, .004), (.03, .05, .07, -.004)][::-1], 'Leather', n=20); boot.data.transform(Matrix.Translation((s * .088, 0, 0)))
        cuff = loft([(.402, .07, .073, .001), (.41, .083, .086, 0), (.452, .086, .089, -.002), (.462, .078, .081, -.002)], 'LeatherDark', n=20); cuff.data.transform(Matrix.Translation((s * .088, 0, 0)))
        foot = ball(.055, (s * .092, -.055, .042), 'Leather', scale=(.86, 1.9, .72)); sole = ball(.055, (s * .092, -.05, .016), 'LeatherDark', scale=(.92, 1.95, .28))
        toe = tube([(s * .092, -.13, .045), (s * .092, -.165, .055), (s * .092, -.182, .078)], [.026, .017, .004], 'Leather', n=10)
        p += [(o, 'Shin' + S) for o in (boot, cuff, foot, sole, toe)] + [(ring(.063, .006, (s * .088, .008, z), 'Gold', scale=(1, 1.04, 1), n=20), 'Shin' + S) for z in (.31,)]
        p += [(tube([SHs(s, -.012, 0, .008), m((.2, .015, 1.27)), m(EL)], [.05, .05, .041], 'ElfGreen'), 'Arm' + S), (tube([m(EL), m((.292, .006, 1.0)), m(WR)], [.039, .038, .029], 'ElfGreen'), 'Forearm' + S),
              (tube([m((.273, .016, 1.075)), m((.298, .002, .985)), m((.316, -.009, .92))], [.045, .043, .036], 'Leather'), 'Forearm' + S), (ball(.034, m((.332, -.024, .858)), 'Skin', scale=(.8, .95, 1.18)), 'Forearm' + S),
              (tube([m((.322, -.05, .875)), m((.318, -.066, .85))], [.012, .011], 'Skin', n=10), 'Forearm' + S)]
        d = (Vector(m(WR)) - Vector(m(EL))).normalized().to_track_quat('Z', 'Y').to_euler()
        p += [(ring(.044 - .008 * k, .0055, (Vector(m((.276, .013, 1.065))) if k == 0 else Vector(m((.315, -.008, .925)))), 'Gold', rot=[math.degrees(a) for a in d], n=18), 'Forearm' + S) for k in (0, 1)]
        for k, (dx, z, L) in enumerate(((.0, 1.402, .115), (.022, 1.382, .125), (.04, 1.358, .13))): p.append((leaf(L, .05, ('Leather', 'ElfGreen', 'Leather')[k], (s * (.118 + dx), .012, z), (0, -s * (52 - k * 14), 0), fold=.0, thick=.01), 'Arm' + S if k else 'Chest'))
    tunic = [(.845, .15, .125, .004), (.90, .154, .128, .004), (.97, .137, .108, .002), (1.04, .118, .092, .0), (1.1, .117, .092, -.002), (1.17, .13, .104, -.008), (1.24, .144, .116, -.014), (1.3, .148, .104, -.004), (1.345, .138, .082, .006), (1.38, .09, .066, .01), (1.405, .06, .056, .01)]
    p.append((loft(tunic, 'ElfGreen'), torso))
    p.append((loft([(1.385, .062, .058, .01), (1.395, .066, .062, .01), (1.43, .063, .06, .01), (1.435, .056, .054, .01)], 'Leather', n=24), 'Chest'))
    bodice = [(.985, .1385, .1095, .002), (1.0, .137, .108, .002), (1.05, .1235, .098, .0), (1.1, .1225, .098, -.002), (1.165, .1345, .109, -.008), (1.185, .1385, .1125, -.01)]
    p.append((loft(bodice, 'Leather', open_=True), torso))
    for z, rx, ry, cy in (bodice[0], bodice[-1]): p.append((ring(1, .036, (0, cy, z), 'Gold', scale=(rx + .001, ry + .001, .14), n=36), torso))
    for k in range(4):                                                                                       # lacing
        z = 1.035 + k * .036
        for s in (-1, 1): p.append((tube([(s * .02, -.1005 - k * .004, z), (-s * .02, -.1045 - k * .004, z + .03)], .0035, 'Rope', n=6), torso))
    p += [(ring(1, .06, (0, .003, .955), 'LeatherDark', scale=(.146, .1185, .26), n=36), 'Hips'), (ball(.024, (0, -.117, .955), 'Gold', scale=(1.1, .4, 1.1)), 'Hips'), (ball(.0115, (0, -.127, .955), 'Gem', scale=(1, .5, 1), n=12), 'Hips')]
    skirt = lambda co: (lambda t, S: {'Hips': 1 - t, 'Leg' + S: t})(min(.55, max(0, (.88 - co.z) / .3)), 'R' if co.x < 0 else 'L')
    for ring_, (n, L, w, m, r, off) in enumerate(((11, .27, .056, 'ElfDark', .97, .5), (11, .215, .05, 'ElfGreen', 1.03, 0))):           # a skirt of leaves over the leggings
        for k in range(n):
            a = math.tau * (k + off) / n; x, y = .15 * r * math.sin(a), -.125 * r * math.cos(a); p.append((leaf(L, w, m, (x, y, .93), (-9, 0, math.degrees(a)), fold=.3, droop=.02), skirt))
    p += [(leaf(.062, .021, 'Gold', (0, -.077, 1.418), (-26, 0, 0), thick=.008), 'Chest'), (ball(.0115, (0, -.091, 1.4), 'Gem', scale=(1, .6, 1.3), n=12), 'Chest')]
    p.append((flowing([(-.1, -.07, 1.36), (-.05, -.125, 1.27), (.04, -.128, 1.17), (.11, -.075, 1.075)], .0095, 'LeatherDark', n=8), torso))
    wear('Body', *p)

def SHs(s, dx, dy, dz): return (s * (SH[0] + dx), SH[1] + dy, SH[2] + dz)

def gear():
    bm = bmesh.new(); rows = []; nz, na = 14, 18                                                            # cape
    for i in range(nz + 1):
        t = i / nz; z = 1.4 - t * 1.08; half = math.radians(74 - 6 * t); r = .125 + .1 * t ** .8; row = []
        for k in range(na + 1):
            u = 2 * k / na - 1; a = half * u; fold = .013 * t * math.sin(k * 1.55); hem = .05 * t ** 4 * (1 - abs(math.sin(k * math.pi / 3)))
            row.append(bm.verts.new(((r + .035 * t + fold) * math.sin(a) * 1.12, .02 + (r * .82 + .06 * t + fold) * math.cos(a), z + hem - .035 * abs(u) ** 3 * (1 - t))))
        rows.append(row)
    for A, B in zip(rows, rows[1:]):
        for k in range(na): bm.faces.new((A[k], A[k + 1], B[k + 1], B[k]))
    bmesh.ops.solidify(bm, geom=bm.faces[:], thickness=.011); bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    def drape(co): t = min(1, max(0, (1.34 - co.z) / .2)); u = min(1, max(0, (.98 - co.z) / .22)); return {'Chest': 1 - t, 'Cape1': t * (1 - u), 'Cape2': t * u}
    wear('Cape', (finish(bm, 'cape', 'ElfCape'), drape), (tube([(-.13, -.02, 1.385), (-.06, -.062, 1.4), (0, -.074, 1.4), (.06, -.062, 1.4), (.13, -.02, 1.385)], .0075, 'Gold', n=8), 'Chest'))
    q = [cyl(.043, .36, (0, 0, 0), 'Leather', r2=.052, bevel=.006, n=18), ring(.052, .007, (0, 0, .175), 'Gold', n=18), ring(.046, .006, (0, 0, -.12), 'Gold', n=18)]
    for a, dz in ((0, .0), (1.3, .03), (2.6, .01), (3.9, .035), (5.1, .015)):
        x, y = .023 * math.cos(a), .023 * math.sin(a); q += [cyl(.0045, .16, (x, y, .22 + dz), 'Wood', bevel=0, n=8)] + [box((.03, .003, .06), (x, y, .275 + dz), 'Mustard', 0, rot=(0, 0, t)) for t in (0, 90)]
    quiver = join(q, 'q'); quiver.data.transform(Matrix.Translation((-.06, .225, 1.2)) @ Euler((math.radians(4), math.radians(-24), 0)).to_matrix().to_4x4()); wear('Quiver', (quiver, 'Chest'))
    # bow: a recurve around the left hand, string towards her, with a leaf at each tip
    H = HANDL; curve = [(.13, .62), (.155, .585), (.115, .53), (.05, .4), (.012, .24), (0, .1), (0, 0)]        # (towards the string, up)
    limb = [H + Vector((0, y - .03, z)) for y, z in curve] + [H + Vector((0, y - .03, -z)) for y, z in curve[-2::-1]]
    wear('Bow', (flowing(limb, [.007, .01, .0125, .0155, .017, .0165, .018, .0165, .017, .0155, .0125, .01, .007], 'Wood', n=12), 'Bow'), (cyl(.0215, .13, H + Vector((0, -.03, 0)), 'Leather', bevel=.006, n=14), 'Bow'),
         *[(ring(.0205, .004, H + Vector((0, -.03, z)), 'Gold', n=16), 'Bow') for z in (-.068, .068)], *[(leaf(.12, .026, 'LeafLight', H + Vector((0, .0, s * .28)), (12 if s < 0 else 168, 0, 90), thick=.005), 'Bow') for s in (-1, 1)])
    tip = .1 ; string = tube([H + Vector((0, tip, z)) for z in (.6, .3, .02, 0, -.02, -.3, -.6)], .0032, 'White', n=6)
    wear('BowString', (string, lambda co: (lambda t: {'Bow': 1 - t, 'String': t})(max(0, 1 - abs(co.z - H.z) / .6))))
    a0 = H + Vector((0, .1, 0)); shaft = [cyl(.0055, .62, a0 + Vector((0, -.31, 0)), 'Wood', bevel=0, rot=(90, 0, 0), n=8), cyl(.013, .05, a0 + Vector((0, -.645, 0)), 'Steel', r2=.001, bevel=0, rot=(90, 0, 0), n=8)] + [box((.034, .08, .003), a0 + Vector((0, -.05, 0)), 'Mustard', 0, rot=(0, t, 0)) for t in (0, 90)]
    wear('Nocked', (join(shaft, 'arrow'), 'String'))
    board = lambda c, rot: join([box((.17, .018, .23), (0, 0, 0), 'Wood', .01), box((.145, .008, .19), (0, -.012, -.01), 'White', .003), box((.07, .02, .03), (0, -.014, .105), 'Steel', .006)] + [box((.1, .004, .01), (0, -.018, z), 'DarkSteel', 0) for z in (.05, .02, -.01, -.04, -.07)], 'cb')
    a = board(0, 0); a.data.transform(Matrix.Translation((-.178, .03, .86)) @ Euler((0, math.radians(6), math.radians(-78))).to_matrix().to_4x4() @ Matrix.Scale(.82, 4)); wear('Clipboard_Belt', (a, 'Hips'))
    b = board(0, 0); b.data.transform(Matrix.Translation(HANDR + Vector((0, -.035, .06))) @ Matrix.Rotation(0, 4, 'Z') @ Matrix.Scale(1.25, 4)); wear('Clipboard_Hand', (b, 'Palm'))

# ---------- animation ----------
def world(bone, M):
    pb = RIG.pose.bones[bone]; pb.matrix = M; bpy.context.view_layer.update()
def turn(bone, r, loc=None):
    pb = RIG.pose.bones[bone]; rest = pb.bone.matrix_local.to_3x3(); pb.rotation_mode = 'QUATERNION'
    pb.rotation_quaternion = (rest.inverted() @ Euler([math.radians(a) for a in r]).to_matrix() @ rest).to_quaternion(); pb.location = rest.inverted() @ Vector(loc) if loc else (0, 0, 0)
def reach(S, target, pole):
    """Two-bone reach: put the hand at target, elbow towards pole."""
    hand = {'L': HANDL, 'R': HANDR}[S]; A, F = RIG.pose.bones['Arm' + S], RIG.pose.bones['Forearm' + S]
    for pb in (A, F): pb.rotation_mode = 'QUATERNION'; pb.rotation_quaternion = (1, 0, 0, 0); pb.location = (0, 0, 0)
    bpy.context.view_layer.update(); s = A.head.copy(); T = Vector(target)
    a = (A.bone.tail_local - A.bone.head_local).length; b = (hand - F.bone.head_local).length
    d = T - s; L = max(.05, min(d.length, (a + b) * .998)); d.normalize(); x = (a * a - b * b + L * L) / (2 * L); h = math.sqrt(max(0, a * a - x * x))
    p = Vector(pole); p = (p - d * p.dot(d)).normalized(); elbow = s + d * x + p * h
    def aim(pb, frm, now, want): q = now.normalized().rotation_difference(want.normalized()); M = Matrix.Translation(frm) @ q.to_matrix().to_4x4() @ Matrix.Translation(-pb.head) @ pb.matrix; pb.matrix = M; bpy.context.view_layer.update()
    aim(A, s, A.tail - A.head, elbow - s)
    local = F.bone.matrix_local.inverted() @ hand; aim(F, elbow, (F.matrix @ local) - F.head, T - elbow)

def clip(name, length, fn):
    """fn(t) gives turns by bone, 'Hips@' to move, 'HandL'/'HandR' = (place, elbow way), 'Bow'/'Palm' = turn in the room, 'Pull' = where the string is held."""
    act = bpy.data.actions.new(name); RIG.animation_data_create(); RIG.animation_data.action = act; act.use_fake_user = True; last = {}
    for f in range(0, length + 1, 2):
        p = fn(f / length)
        for b in BONES:
            if b not in ('Root', 'ArmL', 'ArmR', 'ForearmL', 'ForearmR', 'Bow', 'String', 'Palm'): turn(b, p.get(b, (0, 0, 0)), p.get('Hips@') if b == 'Hips' else None)
        bpy.context.view_layer.update()
        for S in 'LR': reach(S, *p['Hand' + S])
        for b, S in (('Bow', 'L'), ('Palm', 'R')):
            pb = RIG.pose.bones[b]; pb.rotation_mode = 'QUATERNION'; pb.location = (0, 0, 0); pb.rotation_quaternion = (1, 0, 0, 0); bpy.context.view_layer.update()
            if b in p: world(b, Matrix.Translation(pb.head) @ Euler([math.radians(a) for a in p[b]]).to_matrix().to_4x4() @ pb.bone.matrix_local.to_3x3().to_4x4())
        st = RIG.pose.bones['String']; st.rotation_mode = 'QUATERNION'; st.location = (0, 0, 0); st.rotation_quaternion = (1, 0, 0, 0); bpy.context.view_layer.update()
        if p.get('Pull'): M = st.matrix.copy(); M.translation = Vector(p['Pull']); st.matrix = M
        for b in BONES:
            if b == 'Root': continue
            pb = RIG.pose.bones[b]; q = pb.rotation_quaternion.copy()
            if b in last and last[b].dot(q) < 0: q.negate(); pb.rotation_quaternion = q
            last[b] = q; pb.keyframe_insert('rotation_quaternion', frame=f)
            if b in ('Hips', 'String'): pb.keyframe_insert('location', frame=f)
    RIG.animation_data.action = None
    for pb in RIG.pose.bones: pb.rotation_quaternion = (1, 0, 0, 0); pb.location = (0, 0, 0)

S = lambda t, k=1, o=0: math.sin(math.tau * (t * k + o))
mix = lambda a, b, t: tuple(x + (y - x) * t for x, y in zip(a, b))
ease = lambda t: t * t * (3 - 2 * t)
def sway(t, k=1, lift=0): return {'Hair1': (lift * .7 + S(t, k) * 3, 0, 0), 'Hair2': (lift + S(t, k, -.15) * 5, S(t, k, .1) * 3, 0), 'Cape1': (lift * .5 + S(t, k, -.05) * 2, 0, 0), 'Cape2': (lift * .8 + S(t, k, -.2) * 5, S(t, k, .2) * 2, 0)}
HIP_R = ((-.185, -.03, .985), (-1, .35, .1))                                                                   # right hand on her hip
def archer(t, pull):
    """Side-on, bow arm out, string hand back to the cheek."""
    grip = (.015, -.575, 1.41); hold = mix((.0, -.40, 1.40), (-.055, -.115, 1.455), pull)
    return {'Hips': (0, 0, -34), 'Spine': (0, 0, -14), 'Chest': (3, 0, -16), 'Head': (0, 0, 58), 'LegL': (-13, 7, 6), 'ShinL': (8, 0, 0), 'LegR': (14, -9, -10), 'ShinR': (8, 0, 0), 'Hips@': (0, .02, -.022),
            'HandL': (grip, (.5, 0, -.8)), 'HandR': (hold, (-1, .35, .28)), 'Bow': (0, 7, 0), 'Pull': (hold[0] + .012, hold[1] - .012, hold[2] - .002), **sway(t)}

def animations():
    clip('Idle', 60, lambda t: {'Hips@': (-.018, 0, S(t) * .003), 'Hips': (0, 4.5, -5), 'Spine': (0, -4, 4), 'Chest': (S(t) * 1.2, -2.5, 3), 'Head': (0, 3, S(t) * 5), 'LegL': (-5, -8, 6), 'ShinL': (9, 0, 0), 'LegR': (0, -4, 0),
        'HandR': HIP_R, 'HandL': ((.31, -.07, .88 + S(t) * .003), (.6, .8, 0)), 'Bow': (-24, 8, 0), **sway(t)})
    clip('Run', 18, lambda t: {'Hips@': (0, 0, -.02 + abs(S(t)) * .045), 'Hips': (9, 0, S(t) * 9), 'Spine': (3, 0, -S(t) * 8), 'Chest': (2, 0, -S(t) * 9), 'Head': (-9, 0, S(t) * 7),
        'LegL': (-S(t) * 44 - 8, 0, 0), 'ShinL': (18 + max(0, S(t, 1, .62)) * 78, 0, 0), 'LegR': (S(t) * 44 - 8, 0, 0), 'ShinR': (18 + max(0, S(t, 1, .12)) * 78, 0, 0),
        'HandR': ((-.24, -.12 - S(t) * .2, 1.0 + abs(S(t)) * .06), (-.4, 1, .1)), 'HandL': ((.3, -.1 + S(t) * .13, .96), (.4, 1, 0)), 'Bow': (-62, 10, 0), **sway(t, 2, 26)})
    clip('Draw', 12, lambda t: archer(t, ease(t)))
    clip('DrawWalk', 24, lambda t: {**archer(t, 1), 'Hips@': (0, .02, -.03 + abs(S(t)) * .02), 'LegL': (-10 - S(t) * 24, 5, 6), 'ShinL': (12 + max(0, S(t, 1, .62)) * 34, 0, 0), 'LegR': (6 + S(t) * 24, -5, -8), 'ShinR': (12 + max(0, S(t, 1, .12)) * 34, 0, 0), **sway(t, 1, 8)})
    clip('Loose', 10, lambda t: {**archer(t, 0), 'HandR': (mix((-.09, -.09, 1.47), (-.3, .1, 1.45), min(1, t * 3)), (-1, .5, .1)), 'Pull': None, 'Bow': (-S(min(t, .5)) * 10, 7, 0)})
    clip('Guard', 24, lambda t: {'Hips@': (0, .03, -.06), 'Hips': (6, 0, 16), 'Spine': (3, 0, 6), 'Chest': (3, 0, 6), 'Head': (-6, 0, -26), 'LegL': (12, 6, 0), 'ShinL': (22, 0, 0), 'LegR': (-30, -5, 0), 'ShinR': (30, 0, 0),
        'HandR': ((-.02, -.46, 1.24 + S(t) * .004), (-.9, .1, -.5)), 'Palm': (0, 0, 0), 'HandL': ((.36, .16, 1.0), (.5, .9, .2)), 'Bow': (-40, 12, 0), **sway(t, 1, 10)})
    clip('Look', 30, lambda t: {'Hips@': (.012, 0, 0), 'Hips': (0, -5, 6), 'Spine': (5, 4, -3), 'Chest': (6, 3, -3), 'Head': (4 + S(t) * 1.5, -9, S(t) * 9), 'LegR': (-7, 9, -6), 'ShinR': (10, 0, 0), 'LegL': (0, 4, 0), 'HandR': HIP_R, 'HandL': ((.3, -.08, .9), (.6, .8, 0)), 'Bow': (-24, 8, 0), **sway(t, 1, 14)})
    clip('Blink', 8, lambda t: {'Hips@': (0, 0, -.05), 'Hips': (30, 0, 0), 'Spine': (6, 0, 0), 'Chest': (4, 0, 0), 'Head': (-28, 0, 0), 'LegL': (-52, 0, 0), 'ShinL': (74, 0, 0), 'LegR': (34, 0, 0), 'ShinR': (24, 0, 0),
        'HandR': ((-.28, .24, .98), (-.5, .5, .6)), 'HandL': ((.3, .24, .98), (.5, .5, .6)), 'Bow': (-70, 0, 0), **sway(t, 1, 58)})
    clip('Hurt', 10, lambda t: {'Hips@': (0, .05, -.03), 'Hips': (-10, 0, 8), 'Spine': (-7, 0, 5), 'Chest': (-6, 4, 5), 'Head': (12, 6, -8), 'LegL': (-22, 0, 0), 'ShinL': (26, 0, 0), 'LegR': (10, 0, 0), 'ShinR': (16, 0, 0), 'HandR': ((-.2, -.24, 1.24), (-1, 0, -.2)), 'HandL': ((.36, -.12, 1.1), (1, .2, 0)), 'Bow': (-40, 20, 0), **sway(t, 1, -16)})
    def faint(t):
        k = ease(min(1, t * 1.5)); return {'Hips@': (0, .1 * k, -.775 * k), 'Hips': (-84 * k, 0, 0), 'Spine': (0, 0, 0), 'Chest': (3 * k, 0, 0), 'Head': (8 * k, 0, 30 * k), 'LegL': (-20 * k, 8 * k, 0), 'ShinL': (44 * k, 0, 0), 'LegR': (3 * k, -5 * k, 0), 'ShinR': (4 * k, 0, 0),
            'HandR': (mix(HIP_R[0], (-.3, .72, .1), k), (-1, 0, .3)), 'HandL': (mix((.31, -.07, .88), (.5, .5, .08), k), (1, 0, .3)), 'Bow': (-24 - 60 * k, 8, 0), 'Hair1': (-4 * k, 0, 0), 'Cape1': (-6 * k, 0, 0), 'Cape2': (-4 * k, 0, 0)}
    clip('Faint', 24, faint)
    clip('Win', 48, lambda t: {'Hips@': (-.018, 0, S(t) * .004), 'Hips': (0, 5, 8), 'Spine': (-3, -4, -3), 'Chest': (-5 + S(t), -3, -4), 'Head': (-7, 3, 2 + S(t) * 4), 'LegL': (-9, -9, 6), 'ShinL': (12, 0, 0), 'LegR': (0, -4, 0), 'HandR': HIP_R, 'HandL': ((.2, -.09, 1.84 + S(t) * .006), (1, .2, .1)), 'Bow': (0, -14, 0), **sway(t, 1, 12)})
    clip('Rise', 48, lambda t: {'Hips@': (0, 0, .02 + S(t) * .012), 'Hips': (-5, 0, 0), 'Spine': (-5, 0, 0), 'Chest': (-7, 0, 0), 'Head': (-13, 0, S(t) * 3), 'LegL': (-20, 2, 0), 'ShinL': (42, 0, 0), 'LegR': (3, -2, 0), 'ShinR': (13, 0, 0),
        'HandR': ((-.46, -.1, 1.14 + S(t) * .015), (-.3, .9, -.2)), 'HandL': ((.46, -.1, 1.14 + S(t) * .015), (.3, .9, -.2)), 'Bow': (0, 0, 0), **sway(t, 1, 42)})

if __name__ == '__main__':
    reset(); bpy.context.scene.render.fps = 24
    RIG = skeleton(); head(); hair(); body(); gear(); animations()
    export('Elf', anim=True)
    print('ELF', len(bpy.data.objects), 'objects', sum(len(o.data.polygons) for o in bpy.data.objects if o.type == 'MESH'), 'faces', len(bpy.data.actions), 'clips')
