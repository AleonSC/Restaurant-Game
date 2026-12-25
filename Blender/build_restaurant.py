"""The whole restaurant. Uses the same floor plan as Assets/Scripts/Sim/Floor.cs (70 floor units = 1 metre)."""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from kit import *
import random
rnd = random.Random(7)
X = lambda u: u / 70 - 8
Y = lambda v: 6 - v / 70
R = lambda x, y, w, h: ((X(x) + X(x + w)) / 2, (Y(y) + Y(y + h)) / 2, w / 70, h / 70)     # floor rect -> centre x, y, width, depth
TABLES = [(150, 580), (150, 730), (770, 690), (985, 580), (985, 730)]
NORTH, WALL_T, WALL_B, SOUTH = Y(104), Y(360), Y(396), Y(834)

def shell():
    k = tiles(-8, 8, WALL_B, NORTH, 40, 11, lambda i, j: rnd.choice(['Brick', 'Brick', 'BrickDark']), 'Grout')
    f = tiles(-8, 8, SOUTH, WALL_B, 28, 11, lambda i, j: 'White' if (i + j) % 2 else 'Aqua', 'TileLine', gap=.006)
    parts = [k, f, box((16.6, .3, 2.5), (0, NORTH + .15, 1.25), 'Teal', .03), box((16.7, .4, .12), (0, NORTH + .15, 2.55), 'Cream', .03)]
    parts.append(tiles(-8, 8, 0, 1.75, 40, 9, lambda i, j: 'Tile', 'TileLine', gap=.014, upright=NORTH - .004))
    parts.append(box((16, .06, .07), (0, NORTH - .03, 1.78), 'Red', .015))
    for s in (-1, 1):      # side walls, cut low so you can see in
        parts += [box((.3, NORTH - SOUTH + .3, .9), (s * 8.15, (NORTH + SOUTH) / 2, .45), 'Teal', .03), box((.38, NORTH - SOUTH + .4, .09), (s * 8.15, (NORTH + SOUTH) / 2, .93), 'Red', .03)]
    # half wall between kitchen and front, two doorways
    for x, w in ((0, 70), (170, 780), (1050, 70)):
        cx, cy, ww, d = R(x, 360, w, 36)
        parts += [box((ww, d - .12, .84), (cx, cy, .42), 'Teal', .02), box((ww + .04, d, .07), (cx, cy, .87), 'Cream', .025)]
        n = max(1, round(ww / .55))
        parts += [box((ww / n - .1, .02, .56), (cx - ww / 2 + ww / n * (i + .5), WALL_B + .06 - .005, .42), 'DeepTeal', .008) for i in range(n)]
    for x in (70, 170, 950, 1050):      # door posts
        parts.append(box((.12, .56, 1.12), (X(x), (WALL_T + WALL_B) / 2, .56), 'Red', .03)); parts.append(ball(.085, (X(x), (WALL_T + WALL_B) / 2, 1.17), 'Mustard'))
    for x in (120, 1000): parts.append(box((1.24, .5, .02), (X(x), (WALL_T + WALL_B) / 2, .012), 'Black', .006))
    # street side
    for x0, x1 in ((0, 455), (565, 1120)):
        w = (x1 - x0) / 70; cx = (X(x0) + X(x1)) / 2
        parts += [box((w, .28, .4), (cx, SOUTH - .1, .2), 'Teal', .03), box((w + .05, .36, .08), (cx, SOUTH - .1, .43), 'Red', .03)]
    for x in (455, 565): parts += [box((.2, .34, .75), (X(x), SOUTH - .1, .375), 'Red', .04), ball(.13, (X(x), SOUTH - .1, .84), 'Lamp')]
    parts.append(box((1.45, .85, .025), (X(510), Y(806), .016), 'DarkRed', .01)); parts.append(box((1.25, .65, .01), (X(510), Y(806), .031), 'Red', .003))
    join(parts, 'Shell')

def lower(parts):       # counters sit low so faces show over them
    for o in parts: o.data.transform(Matrix.Scale(.8, 4, (0, 0, 1)))

def walk_in():
    """The fridge: a hollow cabinet, and a door that is its own object with its origin on the hinge, so the game can open it."""
    x, y, w, d = R(960, 104, 136, 40); face = y - d / 2
    shell, hole = box((w, d, 2.2), (x, y, 1.1), 'Steel', .03), box((w - .36, d, 1.89), (x, y - .08, 1.05), 'DarkSteel', 0)
    m = shell.modifiers.new('Hollow', 'BOOLEAN'); m.object = hole; m.operation = 'DIFFERENCE'; bpy.context.view_layer.update()
    me = bpy.data.meshes.new_from_object(shell.evaluated_get(bpy.context.evaluated_depsgraph_get())); shell.modifiers.clear(); shell.data = me; bpy.data.objects.remove(hole)
    inside = box((w - .37, .01, 1.88), (x, y + d / 2 - .1, 1.05), 'Void', 0)
    door = join([box((w - .3, .06, 1.95), (x, face - .01, 1.05), 'Tile', .03), box((.06, .1, .5), (x - .62, face - .07, 1.1), 'DarkSteel', .02), box((.5, .03, .34), (x + .1, face - .045, 1.6), 'Glass', .02), text('WALK-IN', .19, (x, face - .045, 1.25), 'Red', font='Shrikhand.ttf')], 'WalkInDoor')
    hinge = Vector((x + (w - .3) / 2, face, 0)); door.data.transform(Matrix.Translation(-hinge)); door.location = hinge
    return [shell, inside]

def kitchen():
    p = []; cx, cy, w, d = R(210, 205, 690, 65); front = cy - d / 2
    p += [box((w, d - .1, .76), (cx, cy + .02, .46), 'Steel', .02), box((w - .1, d - .2, .1), (cx, cy + .02, .05), 'Black', 0), box((w + .08, d + .04, .06), (cx, cy, .86), 'Steel', .02)]
    n = 11
    for i in range(n):
        x = cx - w / 2 + w / n * (i + .5); p += [box((w / n - .08, .03, .6), (x, front + .035, .44), 'Tile', .012), box((.26, .03, .03), (x, front + .01, .66), 'DarkSteel', .012)]
    for u in (310, 500):      # flat-top grills
        x = X(u); p += [box((1.75, .74, .1), (x, cy, .92), 'DarkSteel', .025), box((1.6, .58, .02), (x, cy + .02, .975), 'Black', .006), box((1.75, .06, .16), (x, cy + .34, 1.02), 'Steel', .015)]
        p += [cyl(.045, .05, (x + k * .28, front - .02, .92), 'Red', rot=(90, 0, 0), bevel=.01, n=16) for k in (-2, -1, 0, 1, 2)]
        for k, (dx, dy) in enumerate(((-.55, .1), (-.22, .12), (.12, .08), (-.4, -.14), (.3, -.13))): p.append(cyl(.1, .035, (x + dx, cy + dy, 1.0), 'Meat', bevel=.012, n=18))
        p += [box((.15, .15, .012), (x + .12, cy + .08, 1.022), 'Cheese', .004, rot=(0, 0, 20)), tube([(x + .5, cy + .14, 1.0), (x + .72, cy + .14, 1.0)], .035, 'Sausage'), tube([(x + .5, cy + .02, 1.0), (x + .72, cy + .02, 1.0)], .035, 'Sausage')]
    x = X(745); p += [box((.95, .55, .045), (x - .35, cy - .02, .91), 'Wood', .015), box((.05, .3, .012), (x - .05, cy, .94), 'Steel', .004, rot=(0, 0, 24))]      # prep board
    for k, m in enumerate(('Lettuce', 'Tomato', 'Cheese', 'Pink')):
        bx = x + .38 + (k % 2) * .42; by = cy + .17 - (k // 2) * .36
        p += [box((.38, .32, .1), (bx, by, .92), 'DarkSteel', .015)] + [ball(.055, (bx + rnd.uniform(-.12, .12), by + rnd.uniform(-.09, .09), .975), m, scale=(1, 1, .7), n=10) for _ in range(9)]
    p += [cyl(.13, .02, (x - .95, cy, .9 + k * .022), 'White', bevel=.005) for k in range(6)]
    lower(p)
    # back wall: hood, ticket rail, shelves, sink, walk-in, signs
    hx = X(405); p += [box((4.5, .95, .34), (hx, NORTH - .5, 2.32), 'Steel', .03), box((3.6, .6, .5), (hx, NORTH - .32, 2.65), 'DarkSteel', .03), box((4.52, .05, .05), (hx, NORTH - .98, 2.18), 'Red', .01)]
    p += [box((7.6, .05, .06), (X(500), NORTH - .06, 1.62), 'DarkSteel', .01)]
    sx = X(745)
    for z in (1.98, 2.36): p.append(box((2.5, .34, .04), (sx, NORTH - .18, z), 'Wood', .01))
    for z, items in ((2.0, 9), (2.38, 9)):
        for i in range(items):
            m = rnd.choice(['Red', 'Mustard', 'Aqua', 'Cream', 'Tomato', 'Blue']); px = sx - 1.1 + i * .275; h = rnd.uniform(.17, .25)
            p += [cyl(.085, h, (px, NORTH - .18, z + h / 2), m, bevel=.012, n=18), cyl(.087, h * .4, (px, NORTH - .18, z + h * .5), 'White', bevel=0, n=18)]
    cx2, cy2, w2, d2 = R(24, 104, 160, 48)
    p += [box((w2, d2, .78), (cx2, cy2, .42), 'Steel', .025), box((w2 - .9, d2 - .2, .02), (cx2 - .3, cy2, .82), 'DarkSteel', .006), tube([(cx2 - .3, NORTH - .06, .85), (cx2 - .3, NORTH - .08, 1.25), (cx2 - .3, NORTH - .3, 1.25), (cx2 - .3, NORTH - .32, 1.12)], .025, 'DarkSteel', n=10)]
    p += [cyl(.14, .018, (cx2 + .75, cy2, .84 + k * .022), 'White' if k % 3 else 'Aqua', bevel=.005, rot=(rnd.uniform(-2, 2), 0, 0)) for k in range(13)] + [ball(.07, (cx2 - .5 + rnd.uniform(-.25, .4), cy2 + rnd.uniform(-.15, .1), .85), 'White', n=10) for _ in range(10)]
    p += walk_in()
    p += [box((2.05, .04, .62), (X(104), NORTH - .03, 2.1), 'Mustard', .02), text('IF YOU CAN LEAN', .17, (X(104), NORTH - .055, 2.22), 'Ink', font='Shrikhand.ttf'), text('YOU CAN CLEAN', .17, (X(104), NORTH - .055, 1.99), 'Ink', font='Shrikhand.ttf')]
    p += [box((1.1, .04, .8), (X(905), NORTH - .03, 2.05), 'White', .02), text('DAYS WITHOUT', .105, (X(905), NORTH - .055, 2.33), 'Ink', font='Shrikhand.ttf'), text('INCIDENT', .105, (X(905), NORTH - .055, 2.2), 'Ink', font='Shrikhand.ttf'), text('0', .4, (X(905), NORTH - .06, 1.89), 'Red', font='Shrikhand.ttf')]
    p += [box((w - .4, .75, .02), (cx, Y(172), .012), 'Black', .006), box((w - .6, .6, .02), (cx, Y(305), .012), 'Black', .006)]
    join(p, 'Kitchen')

def front():
    p = []; cx, cy, w, d = R(330, 520, 470, 55); south = cy - d / 2
    p += [box((w, d - .08, .84), (cx, cy + .02, .42), 'Red', .03), box((w + .12, d + .1, .08), (cx, cy, .89), 'Cream', .03), box((w + .13, d + .11, .025), (cx, cy, .85), 'Steel', .008), box((w - .05, .04, .1), (cx, south + .02, .06), 'Steel', .01)]
    p += [box((.09, .03, .62), (cx - w / 2 + .2 + i * .28, south + .055, .47), 'White', .012) for i in range(int((w - .2) / .28))]
    for u in (430, 600):      # registers face the cashier
        x = X(u); p += [box((.5, .4, .1), (x, cy + .05, .98), 'Black', .02), box((.46, .05, .32), (x, cy + .0, 1.2), 'Black', .02, rot=(-14, 0, 0)), box((.4, .012, .26), (x, cy + .035, 1.205), 'Screen', .004, rot=(-14, 0, 0)), box((.24, .03, .1), (x, cy - .1, 1.09), 'Aqua', .01), box((.14, .2, .05), (x + .42, cy - .12, .95), 'DarkSteel', .012)]
    jar = X(515); p += [cyl(.09, .2, (jar, cy - .08, 1.03), 'Glass', bevel=.02), text('TIPS', .07, (jar, cy - .18, 1.03), 'Red', font='Shrikhand.ttf')] + [ball(.025, (jar + rnd.uniform(-.04, .04), cy - .08 + rnd.uniform(-.04, .04), 1.13), 'Mustard', n=8) for _ in range(5)]
    dx = X(735); p += [box((1.1, .5, .03), (dx, cy, .945), 'Steel', .008), box((1.1, .5, .03), (dx, cy, 1.28), 'Steel', .008)] + [box((.03, .03, .32), (dx + a * .53, cy + b * .23, 1.11), 'Steel', .004) for a in (-1, 1) for b in (-1, 1)]
    p += [ring(.07, .035, (dx - .38 + (i % 5) * .19, cy - .11 + (i // 5) * .21, .985), rnd.choice(['Pink', 'Meat', 'Fry', 'Pink', 'White']), n=18) for i in range(10)]
    lower(p)
    # pass: where finished plates wait
    px, py = X(745), (WALL_T + WALL_B) / 2; p += [box((2.7, .6, .03), (px, py, .915), 'Steel', .01)]
    for s in (-1, 1): p += [cyl(.022, .62, (px + s * 1.25, py + .2, 1.22), 'DarkSteel', n=12)]
    p += [box((2.6, .05, .05), (px, py + .2, 1.52), 'DarkSteel', .012)]
    for k in (-.8, 0, .8): p += [lathe([(.12, 0), (.13, .01), (.05, .12), (.02, .16)], (px + k, py + .12, 1.34), 'Red'), ball(.055, (px + k, py + .12, 1.345), 'Lamp', n=14)]
    # framed menu specials on the half wall
    for u, m, word in ((262, 'Mustard', 'Burgers'), (515, 'Pink', 'Shakes'), (690, 'Aqua', 'Salads')): p += [text(word, .26, (X(u), WALL_B + .005, .45), 'Red', font='Shrikhand.ttf')] + [box((1.1, .03, .5), (X(u), WALL_B + .035, .45), 'Cream', .015), box((.98, .03, .38), (X(u), WALL_B + .028, .45), m, .01)]
    for t in TABLES:
        x, y = X(t[0]), Y(t[1])
        p += [cyl(.5, .05, (x, y, .74), 'Red', bevel=.018, n=36), ring(.5, .022, (x, y, .735), 'Steel', n=36), cyl(.055, .7, (x, y, .37), 'Steel', n=16), lathe([(.3, 0), (.3, .02), (.08, .06), (.02, .08)], (x, y, 0), 'Steel')]
        p += [cyl(.035, .14, (x - .05, y + .27, .83), 'Tomato', bevel=.01, n=14), cyl(.012, .05, (x - .05, y + .27, .92), 'Tomato', r2=.005, bevel=0, n=10), cyl(.035, .14, (x + .05, y + .29, .83), 'Mustard', bevel=.01, n=14), cyl(.012, .05, (x + .05, y + .29, .92), 'Mustard', r2=.005, bevel=0, n=10), box((.1, .07, .1), (x + .17, y + .24, .815), 'Steel', .01)]
        for s in (-1, 1): sx = x + s * 62 / 70; p += [cyl(.2, .08, (sx, y, .44), 'Mustard', bevel=.03), ring(.2, .013, (sx, y, .41), 'Steel'), cyl(.035, .42, (sx, y, .2), 'Steel', n=12), cyl(.17, .025, (sx, y, .014), 'Steel', bevel=.008)]
    # jukebox and corner plants
    jx, jy = X(1084), Y(470); p += [box((.72, .5, .95), (jx, jy, .48), 'DarkWood', .06), cyl(.36, .5, (jx, jy, .95), 'DarkWood', rot=(90, 0, 0), bevel=.05, n=32), ring(.29, .035, (jx, jy - .25, .95), 'Lamp', rot=(90, 0, 0), arc=180), box((.5, .03, .34), (jx, jy - .25, .74), 'Screen', .01), box((.5, .03, .34), (jx, jy - .25, .32), 'Mustard', .01)] + [box((.03, .03, .32), (jx - .18 + k * .09, jy - .265, .32), 'DarkRed', .006) for k in range(5)]
    for u, v in ((44, 806), (1076, 806), (44, 440)):
        x, y = X(u), Y(v); p += [lathe([(.17, 0), (.2, .02), (.25, .36), (.27, .4), (.22, .4), (.02, .36)], (x, y, 0), 'Cream')]
        p += [ball(.2, (x + math.cos(a) * r, y + math.sin(a) * r, z), rnd.choice(['Leaf', 'LeafLight']), scale=(.45, 1.15, .22), rot=(-38, 0, math.degrees(a) - 90), n=12) for a, r, z in [(k * 1.05, .17, .62 + .05 * (k % 3)) for k in range(6)] + [(k * 1.6 + .4, .09, .84) for k in range(4)]]
    join(p, 'Front')

def tree(x, y, s): return [cyl(.13 * s, 1.0 * s, (x, y, .5 * s), 'DarkWood', r2=.09 * s, n=12), ball(.75 * s, (x, y, 1.55 * s), 'Leaf', n=16), ball(.55 * s, (x - .35 * s, y - .2 * s, 1.95 * s), 'LeafLight', n=14), ball(.5 * s, (x + .42 * s, y - .15 * s, 1.75 * s), 'LeafLight', n=14)]
def car(x, y, m, turn=90):
    q = [box((2.3, 1.15, .42), (0, 0, .42), m, .13, seg=4), box((1.25, 1.0, .42), (-.1, 0, .8), 'Glass', .15, seg=4), box((1.05, .96, .06), (-.1, 0, 1.0), m, .03)]
    q += [cyl(.23, .18, (a * .72, b * .52, .23), 'Black', rot=(90, 0, 0), bevel=.04, n=20) for a in (-1, 1) for b in (-1, 1)] + [cyl(.1, .2, (a * .72, b * .52, .23), 'Steel', rot=(90, 0, 0), n=14) for a in (-1, 1) for b in (-1, 1)] + [ball(.09, (1.13, b * .36, .45), 'Lamp', scale=(.4, 1, .8), n=10) for b in (-1, 1)]
    o = join(q, 'car'); o.data.transform(Matrix.Translation((x, y, 0)) @ Matrix.Rotation(math.radians(turn), 4, 'Z')); return o

def outside():
    p = [box((60, 40, .1), (0, 6, -.13), 'Grass', 0), box((60, 12, .1), (0, -13.6, -.12), 'Asphalt', 0), box((60, 1.7, .12), (0, SOUTH - 1.05, -.06), 'Walk', .02)]
    p += [box((.02, 1.66, .01), (-29 + i * 1.2, SOUTH - 1.05, .003), 'WalkLine', 0) for i in range(49)] + [box((1.3, .14, .02), (-28 + i * 2.6, -13.4, -.065), 'Paint', 0) for i in range(22)]
    for s in (-1, 1): p += [box((6.2, 11, .1), (s * 11.6, .3, -.1), 'Asphalt', .02)] + [box((3.4, .09, .02), (s * 12.7, 4.6 - k * 2.0, -.045), 'Paint', 0) for k in range(6)]
    p += [car(-12.4, 3.6, 'Blue', 0), car(-12.3, -.4, 'Mustard', 0), car(12.4, 1.6, 'Red', 180), car(12.3, -2.4, 'Aqua', 180), car(5.2, -9.7, 'Purple', 0), car(-7.5, -10.4, 'Cream', 180)]
    for x, y, s in ((-9.3, 6.6, 1.1), (-5.6, 7.4, 1.4), (-1.5, 7.0, 1.2), (3.2, 7.5, 1.5), (7.1, 6.8, 1.15), (10.2, 7.3, 1.35), (-13.5, 7.4, 1.4), (14, 7.2, 1.3), (-16.4, 2, 1.3), (16.4, 0, 1.4), (-16.2, -3.6, 1.2), (16.4, 4.6, 1.2)): p += tree(x, y, s)
    for x0, x1 in ((-7.6, -2.2), (.6, 7.6)):
        n = int((x1 - x0) / .42); p += [box((x1 - x0, .36, .26), ((x0 + x1) / 2, SOUTH - .48, .1), 'DarkWood', .02)]
        p += [ball(.22, (x0 + .2 + i * .42, SOUTH - .48, .32), rnd.choice(['Leaf', 'LeafLight']), n=12) for i in range(n)] + [ball(.05, (x0 + .2 + rnd.uniform(0, x1 - x0 - .4), SOUTH - .62, .42 + rnd.uniform(-.04, .08)), rnd.choice(['Pink', 'Mustard', 'White']), n=8) for i in range(n)]
    # rooftop sign: the game writes the restaurant's name on it
    sy = NORTH + .2; p += [box((5.6, .22, 1.0), (0, sy, 3.2), 'Mustard', .12, seg=4), box((5.3, .26, .74), (0, sy, 3.2), 'Red', .09, seg=4)] + [box((.1, .1, .4), (x, sy, 2.7), 'DarkSteel', .01) for x in (-2, 0, 2)]
    p += [ball(.05, (-2.62 + i * .328, sy - .11, z), 'Lamp', n=8) for i in range(17) for z in (2.765, 3.635)]
    join(p, 'Outside')

if __name__ == '__main__':
    reset(); shell(); kitchen(); front(); outside(); export('Restaurant')
    print('RESTAURANT', {o.name: len(o.data.polygons) for o in bpy.data.objects})
