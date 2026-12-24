"""Menu items, plate and order ticket. Each one sits at the origin so the game can put it anywhere."""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from kit import *
import random

def plate(): return [lathe([(.05, 0), (.11, .004), (.17, .022), (.172, .03), (.11, .014), (.02, .012)], (0, 0, 0), 'White'), ring(.168, .005, (0, 0, .027), 'Red')]
def blob(r, z, m, n=30, amp=.012, h=.014):       # ruffled lettuce or melted cheese
    bm = bmesh.new(); c0, c1 = bm.verts.new((0, 0, z + h)), bm.verts.new((0, 0, z)); A, B = [], []
    for k in range(n):
        a = math.tau * k / n; rr = r + amp * math.sin(k * 2.7); dz = amp * .6 * math.cos(k * 3.1)
        A.append(bm.verts.new((rr * math.cos(a), rr * math.sin(a), z + h * .7 + dz))); B.append(bm.verts.new((rr * math.cos(a), rr * math.sin(a), z + dz)))
    for k in range(n): j = (k + 1) % n; bm.faces.new((c0, A[k], A[j])); bm.faces.new((c1, B[j], B[k])); bm.faces.new((A[k], B[k], B[j], A[j]))
    return finish(bm, 'blob', m)

def food():
    rnd = random.Random(2)
    seeds = [ball(.009, (math.cos(a) * r, math.sin(a) * r, .185 + math.sqrt(max(0, 1 - (r / .122) ** 2)) * .068), 'BunLight', scale=(1, .7, .6), n=8) for a, r in ((0, .02), (1.2, .06), (2.4, .055), (3.6, .06), (4.8, .058), (.6, .095), (1.9, .092), (3.1, .095), (4.3, .092), (5.5, .096))]
    join(plate() + [lathe([(.09, .016), (.115, .03), (.115, .06), (.02, .066)], (0, 0, 0), 'Bun'), blob(.125, .062, 'Lettuce'), cyl(.115, .035, (0, 0, .096), 'Meat', bevel=.014), blob(.12, .11, 'Cheese', n=16, amp=.016, h=.01), cyl(.1, .018, (0, 0, .134), 'Tomato', bevel=.006), blob(.118, .142, 'Lettuce', h=.012),
        lathe([(.02, .158), (.118, .16), (.124, .185), (.108, .225), (.07, .252), (.02, .262)], (0, 0, 0), 'Bun')] + seeds, 'Burger')
    fries = [box((.02, .02, rnd.uniform(.12, .17)), (x + rnd.uniform(-.006, .006), y, .16 + rnd.uniform(-.01, .02)), 'Fry', .004, rot=(rnd.uniform(-12, 12), x * 120, 0), seg=1) for x in (-.055, -.033, -.011, .011, .033, .055) for y in (-.026, 0, .026)]
    join(plate() + [cyl(.075, .13, (0, 0, .085), 'Red', r2=.1, bevel=.006, n=4, rot=(0, 0, 45), scale=(1.05, .62, 1)), box((.05, .008, .05), (0, -.052, .09), 'Mustard', .004, rot=(-10, 0, 0))] + fries, 'Fries')
    zig = [(-.13 + .026 * k, .018 * (-1) ** k, .118) for k in range(11)]
    join(plate() + [tube([(-.12, -.042, .05), (.12, -.042, .05)], .045, 'Bun'), tube([(-.12, .042, .05), (.12, .042, .05)], .045, 'Bun'), tube([(-.155, 0, .085), (0, 0, .08), (.155, 0, .085)], .036, 'Sausage'), tube(zig, .008, 'Mustard', n=8)], 'Hotdog')
    leaves = [ball(.06, (math.cos(a) * r, math.sin(a) * r, z), m, scale=(1, .8, .28), rot=(rnd.uniform(-40, 40), rnd.uniform(-40, 40), rnd.uniform(0, 180)), n=12) for a, r, z, m in [(k * .9, .03 + .012 * (k % 6), .1 + .008 * (k % 5), ('Lettuce', 'LeafLight', 'Lettuce')[k % 3]) for k in range(16)]]
    join([lathe([(.05, 0), (.07, .004), (.13, .06), (.158, .105), (.148, .106), (.115, .06), (.02, .03)], (0, 0, 0), 'Aqua')] + leaves + [ball(.03, p, 'Tomato', n=12) for p in ((.07, -.05, .14), (-.06, -.06, .14), (.01, .07, .145), (-.09, .03, .13))] + [cyl(.026, .012, p, 'White', bevel=.003, n=14, rot=r) for p, r in (((.0, -.02, .155), (20, 10, 0)), ((.085, .04, .14), (-15, 20, 0)))], 'Salad')
    join(plate() + [lathe([(.05, .015), (.055, .02), (.02, .04), (.02, .06), (.06, .08), (.085, .22), (.088, .23), (.02, .23)], (0, 0, 0), 'Pink'), ring(.087, .007, (0, 0, .23), 'White'), ball(.075, (0, 0, .25), 'White', scale=(1, 1, .7)), ball(.05, (0, 0, .3), 'White', scale=(1, 1, .8)), ball(.026, (0, 0, .35), 'Red', n=12), tube([(.035, .01, .2), (.075, .02, .4)], .009, 'Red', n=8)], 'Shake')
    join([box((.2, .012, .3), (0, 0, .15), 'White', .004)] + [box((w, .004, .014), (-.08 + w / 2, -.008, z), 'DarkSteel', 0) for w, z in ((.12, .25), (.16, .21), (.1, .17), (.15, .13))] + [box((.09, .005, .03), (.035, -.008, .06), 'Red', .002)], 'Ticket')
    join([ball(.09, (0, 0, .09), 'Steel', scale=(1, 1, .85)), cyl(.12, .02, (0, 0, .01), 'DarkSteel'), ball(.02, (0, 0, .175), 'Mustard')], 'Bell')
    ring(.46, .028, (0, 0, .03), 'Lamp', n=48).name = 'Ring'

if __name__ == '__main__':
    reset(); food()
    export('Food'); print('FOOD ok')
