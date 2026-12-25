"""Renders the little 3D icons used in speech bubbles and on the HUD."""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from kit import *
import build_food

UP = (90, 0, 0)                       # shapes are drawn upright, facing the camera at -Y
def star():
    bm = bmesh.new(); v = [bm.verts.new(((1 if k % 2 == 0 else .48) * math.sin(math.tau * k / 10), -.14, (1 if k % 2 == 0 else .48) * math.cos(math.tau * k / 10))) for k in range(10)]
    f = bm.faces.new(v); r = bmesh.ops.extrude_face_region(bm, geom=[f]); bmesh.ops.translate(bm, vec=(0, .28, 0), verts=[g for g in r['geom'] if isinstance(g, bmesh.types.BMVert)])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces); return finish(bm, 'star', 'Mustard', .09, 4)
def heart(x, m): return [tube([(x + s * (.02 + .42 * math.sin(a) ** 3 * 1.6), 0, .1 + .62 * (.81 * math.cos(a) - .31 * math.cos(2 * a) - .12 * math.cos(3 * a) - .06 * math.cos(4 * a))) for a in [math.pi * k / 14 for k in range(15)]], .17, m) for s in (-1, 1)] + [ball(.5, (x, 0, .12), m, scale=(1.05, .34, .85))]
def eye(x): return [ball(.44, (x, 0, 0), 'White', scale=(1, .5, 1.05)), ball(.24, (x + .06, -.17, -.03), 'Teal', scale=(1, .5, 1)), ball(.13, (x + .07, -.27, -.03), 'Ink', scale=(1, .4, 1)), ball(.05, (x + .13, -.32, .05), 'White', scale=(1, .4, 1))]
def bubble(m): return [box((1.75, .3, 1.15), (0, 0, .15), m, .14, seg=5), cyl(.22, .55, (-.42, 0, -.55), m, r2=0, bevel=0, rot=(180, 22, 0), n=14)]
F = 'Shrikhand.ttf'
ICONS = {
    'phone': lambda: [box((.95, .16, 1.7), (0, 0, 0), 'Ink', .1, rot=(0, 14, 0), seg=4), box((.78, .03, 1.36), (0, -.085, .03), 'Blue', .05, rot=(0, 14, 0)), ball(.2, (.03, -.11, .12), 'Pink', scale=(1, .3, 1)), box((.4, .02, .09), (-.07, -.105, -.35), 'White', .02, rot=(0, 14, 0))],
    'chat': lambda: bubble('Teal') + [ball(.14, (x, -.17, .15), 'White', scale=(1, .5, 1)) for x in (-.45, 0, .45)],
    'sleep': lambda: [text('Z', s, (x, 0, z), 'Purple', font=F, depth=.09) for s, x, z in ((1.5, -.35, -.3), (1.0, .42, .35), (.65, .85, .82))],
    'music': lambda: [ball(.27, (-.5, 0, -.6), 'Red', scale=(1.2, .6, .85), rot=(0, -20, 0)), ball(.27, (.45, 0, -.45), 'Red', scale=(1.2, .6, .85), rot=(0, -20, 0)), tube([(-.24, 0, -.55), (-.24, 0, .65)], .075, 'Red'), tube([(.71, 0, -.4), (.71, 0, .82)], .075, 'Red'), tube([(-.24, 0, .62), (.71, 0, .8)], .14, 'Red')],
    'confused': lambda: [text('?', 2.3, (0, 0, 0), 'Blue', font=F, depth=.14)],
    'sad': lambda: heart(0, 'Pink') + [tube([(.06, -.24, .62), (-.14, -.26, .32), (.12, -.26, .08), (-.08, -.24, -.2), (.05, -.2, -.45)], .055, 'DarkRed')],
    'complaint': lambda: bubble('Red') + [text('!', 1.15, (0, -.16, .15), 'White', font=F, depth=.05)],
    'look': lambda: eye(-.5) + eye(.5) + [tube([(-.98, -.12, .78), (-.12, -.2, .42)], .1, 'Ink'), tube([(.98, -.12, .78), (.12, -.2, .42)], .1, 'Ink')],
    'star': lambda: [star()],
    'cashier': lambda: [box((1.5, .8, .42), (0, 0, -.55), 'DarkSteel', .08), box((1.2, .2, .8), (0, .1, .15), 'Ink', .08, rot=(-10, 0, 0)), box((1.0, .04, .6), (0, -.01, .16), 'Aqua', .03, rot=(-10, 0, 0)), box((1.1, .06, .16), (0, -.4, -.55), 'Mustard', .03)],
    'cook': lambda: [cyl(.62, .3, (-.2, 0, -.2), 'Ink', r2=.72, bevel=.06), tube([(.45, 0, -.1), (1.05, 0, .06)], .09, 'Wood'), cyl(.4, .16, (-.2, 0, 0), 'Meat', bevel=.06)] + [ball(.2, (x, .1, z), 'Fire', scale=(.8, .6, 1.5)) for x, z in ((-.5, .5), (-.18, .72), (.15, .5))],
    'prep': lambda: [box((1.6, .16, 1.1), (0, .1, -.1), 'Wood', .08, rot=(0, -8, 0)), box((.28, .08, 1.05), (.15, -.1, .25), 'Steel', .05, rot=(0, 24, 0)), tube([(-.12, -.1, -.35), (-.32, -.1, -.8)], .11, 'Ink'), ball(.26, (-.45, -.12, .15), 'Tomato', scale=(1, .6, 1)), ball(.26, (.6, -.12, -.3), 'Lettuce', scale=(1, .6, .8))],
    'server': lambda: [cyl(.95, .09, (0, 0, -.3), 'Steel', bevel=.03), lathe([(.66, -.22), (.68, -.18), (.55, .2), (.3, .42), (.02, .48)], (0, 0, 0), 'Steel'), ball(.12, (0, 0, .54), 'Mustard'), box((.7, .5, .16), (0, 0, -.52), 'White', .05)],
    # the forest
    'bow': lambda: [tube([(.05, 0, 1.0), (-.12, 0, .88), (.2, 0, .55), (.52, 0, 0), (.2, 0, -.55), (-.12, 0, -.88), (.05, 0, -1.0)], [.05, .07, .09, .11, .09, .07, .05], 'Wood'), tube([(-.1, 0, .88), (-.55, -.02, 0), (-.1, 0, -.88)], .025, 'White', n=6),
                    cyl(.045, 1.35, (.2, -.05, 0), 'DarkWood', bevel=0, rot=(0, 90, 0), n=10), cyl(.14, .3, (.98, -.05, 0), 'Steel', r2=.005, bevel=0, rot=(0, 90, 0), n=12), box((.34, .05, .26), (-.42, -.05, 0), 'Mustard', .02)],
    'blink': lambda: [tube([(x0, 0, z), (x0 + w, 0, z + .04)], [.01, .075], 'Aqua', n=8) for x0, w, z in ((-1.0, .8, .5), (-1.05, .7, .05), (-.9, .75, -.42))] + [box((.5, .3, .8), (.32, 0, -.1), 'Leather', .1, rot=(0, 16, 0)), box((.9, .32, .34), (.56, 0, -.52), 'Leather', .13, rot=(0, 6, 0)), box((.98, .34, .1), (.55, 0, -.7), 'LeatherDark', .04, rot=(0, 6, 0)), box((.6, .36, .2), (.27, 0, .35), 'Gold', .06, rot=(0, 16, 0))],
    'clipboard': lambda: [box((1.35, .14, 1.75), (0, 0, -.08), 'Wood', .08, rot=(0, -6, 0)), box((1.12, .06, 1.42), (0, -.09, -.16), 'White', .02, rot=(0, -6, 0)), box((.6, .16, .24), (.08, -.1, .78), 'Steel', .06, rot=(0, -6, 0))] + [box((w, .03, .08), (-.02 + z * -.1, -.13, z), 'DarkSteel', 0, rot=(0, -6, 0)) for z, w in ((.32, .8), (.06, .86), (-.2, .7), (-.46, .84))],
    'heart': lambda: heart(0, 'Red'),
    'goblin': lambda: [ball(.62, (0, 0, 0), 'LeafLight', scale=(1, .8, .95))] + [o for s in (-1, 1) for o in (tube([(s * .5, 0, .02), (s * .8, 0, .16), (s * 1.14, 0, .34)], [.2, .19, .01], 'LeafLight'), ball(.1, (s * .22, -.46, .12), 'Ink', scale=(.85, .5, 1.2)), tube([(s * .08, -.52, .22), (s * .4, -.45, .4)], .045, 'Ink', n=8), cyl(.05, .17, (s * .12, -.46, -.3), 'White', r2=.01, bevel=0, n=8))]
                      + [tube([(0, -.46, .04), (0, -.68, -.1)], [.1, .13], 'Leaf'), tube([(-.24, -.46, -.26), (0, -.5, -.2), (.24, -.46, -.26)], .035, 'Ink', n=8)],
}

def build(name):
    reset()
    if name in ('Burger', 'Fries', 'Hotdog', 'Salad', 'Shake', 'snack'):
        build_food.food(); want = 'Fries' if name == 'snack' else name
        for o in list(bpy.data.objects):
            if o.name != want: bpy.data.objects.remove(o)
        h = {'Shake': .42, 'Fries': .27, 'Burger': .26}.get(want, .16); studio((0, -2, 1.15), (0, 0, h / 2), (192, 192), ortho=max(.42, h + .13), transparent=True, samples=12)
    else:
        for o in ICONS[name](): pass
        studio((.0, -8, 1.6), (0, 0, 0), (192, 192), ortho=2.35, transparent=True, samples=12)
    os.makedirs(os.path.join(OUT, 'Icons'), exist_ok=True); shoot(os.path.join(OUT, 'Icons', name + '.png'))

if __name__ == '__main__':
    for n in sys.argv[1:] or [*ICONS, 'Burger', 'Fries', 'Hotdog', 'Salad', 'Shake', 'snack']: build(n)
