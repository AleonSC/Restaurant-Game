"""Lays out a busy shift with the exported models, at the game's own camera angle."""
from kit import *
X = lambda u: u / 70 - 8
RES = (1120, 630)
Y = lambda v: 6 - v / 70
def build(person, bring):
    bring('Restaurant'); food, _ = bring('Food')
    def put(n, x, y, z, s=1.35, turn=0):
        o = food[n].copy(); bpy.context.scene.collection.objects.link(o); o.matrix_world = Matrix.Translation((x, y, z)) @ Matrix.Rotation(math.radians(turn), 4, 'Z') @ Matrix.Scale(s, 4)
    P = lambda u, v, *a, **k: person((X(u), Y(v), 0), *a, **k)
    cook, front = dict(Top='#fffaf0', Pants='#3a3d4a'), dict(Top='#fff1d6')
    P(250, 455, 60, 'ClipboardWalk', .2, ('Manager_Outfit', 'Headset', 'Prop_Clipboard'), 'Bun', Top='#ffc22e')
    P(430, 490, 0, 'Chat', .2, ('Apron_Red', 'Hat_Visor'), 'Spiky', Hair='#c9822f', **front); P(600, 490, 0, 'Work', .2, ('Apron_Red', 'Hat_Visor'), 'Bob', Hair='#b03a48', **front)
    P(310, 172, 0, 'Phone', .2, ('Apron_Dark', 'Hat_Chef', 'Prop_Phone', 'Beard'), 'Bald', Skin='#c98f66', **cook); P(500, 172, 0, 'Work', .4, ('Apron_Dark', 'Hat_Chef', 'Prop_Spatula', 'Glasses'), 'Curly', Skin='#a56c46', Hair='#2b2024', **cook)
    P(745, 172, 0, 'Sleep', .2, ('Apron_Dark', 'Hat_Chef'), 'Ponytail', ('Eyes_Closed', 'Brows_Calm', 'Mouth_Flat'), Skin='#8f5a3c', Hair='#221a24', **cook); P(865, 600, 70, 'CarryWalk', .2, ('Apron_Red', 'Hat_Visor', 'Prop_Tray'), 'Short', **front)
    P(430, 618, 180, 'Angry', .2, (), 'Karen', ('Eyes_Open', 'Brows_Angry', 'Mouth_Open'), Hair='#e3c27a', Top='#d96c8a'); P(430, 668, 180, 'Idle', .2, (), 'Long', Hair='#221a24', Top='#2f8f83'); P(600, 618, 180, 'Idle', .5, (), 'Short', Top='#3a6ea5', Skin='#a56c46'); P(600, 668, 180, 'Angry', .5, (), 'Curly', Top='#e07b39')
    P(88, 580, 90, 'Eat', .2, (), 'Buzz', Top='#7a4fa0', Skin='#6d4330'); P(212, 580, -90, 'Sit', .2, (), 'Bun', Top='#d96c8a'); P(923, 730, 90, 'Sit', .4, (), 'Ponytail', ('Eyes_Open', 'Brows_Angry', 'Mouth_Sad'), Top='#2f8f83', Hair='#8a5a2b'); P(1047, 580, -90, 'Eat', .7, (), 'Bob', Top='#f2f0ea', Hair='#e3c27a')
    P(510, 860, 180, 'Walk', .2, (), 'Bald', Top='#a8324a', Hair='#9a9aa6')
    put('Burger', X(150) - .2, Y(580), .765); put('Salad', X(985) + .2, Y(580), .765); put('Shake', X(745) - .7, Y(378), .93); put('Fries', X(745), Y(378), .93); put('Hotdog', X(745) + .7, Y(378), .93)
    for k in range(3): put('Ticket', X(310) + k * .32, Y(104) - .1, 1.32, 1)
    sign = text("Lucky's", .62, (0, Y(104) + .06, 3.2), 'Cream', font='Shrikhand.ttf')
    for o in food.values(): o.hide_render = True
    studio((0, -18.6, 18.6), (0, .1, 0), RES, lens=46, samples=6, sky='#cfe6f2')

def forest(elf, gob, bring):
    f, _ = bring('Forest'); food, _ = bring('Food')
    def put(n, at, s=1, turn=0, src=f, rot=None):
        o = src[n].copy(); bpy.context.scene.collection.objects.link(o); o.matrix_world = Matrix.Translation(at) @ Matrix.Rotation(math.radians(turn), 4, 'Z') @ (rot or Matrix()) @ (Matrix.Diagonal((*s, 1)) if hasattr(s, '__len__') else Matrix.Scale(s, 4)); return o
    F = lambda u, v, z=0: (X(u), Y(v), z)
    put('Swirl', F(560, 120, 1.28)); put('Fire', F(846, 606, .15), 1.25)
    elf(F(520, 455), 62, 'Draw', 1); put('AimRing', F(520, 455, .02), .42)
    gob(F(700, 515), -112, 'ClubUp', .5, 'Prop_Club'); put('WarnRing', F(700, 515, .02), 1.17)
    gob(F(905, 480), -95, 'Walk', .3, 'Prop_Club', hair='Spiky', skin='#6b9c46'); gob(F(690, 250), -40, 'Dizzy', .3, 'Glasses', size=.85, skin='#9bbf5a')
    for a in range(3): put('Star', (X(690) + .3 * math.cos(a * 2.1), Y(250) + .3 * math.sin(a * 2.1), 1.65))
    gob(F(300, 480), 88, 'Charge', .2, hair='Karen', Hair='#e3c27a', skin='#8fb85a', size=1.05); put('WarnLane', F(300, 480, .02), (1.1, 3.1, 1), 85)
    for k in range(3): put('WarnArrow', (X(300) + .7 + k * .9, Y(480) + .06, .02), 1, 85)
    gob(F(560, 735), 165, 'BothUp', .5, 'Crown', 'Tie', size=1.7, skin='#5f8f45'); put('WarnRing', F(560, 735, .02), 2.07); put('WarnRing', F(560, 735, .02), 1.3)
    put('Arrow', F(612, 474, 1.05), 1, 72); put('Tomato', F(585, 370, .8)); put('Shake', F(440, 640), 1.3, src=food)
    for o in [*food.values(), *(f[n] for n in ('Swirl', 'HandReach', 'HandClipboard', 'Arrow', 'Tomato', 'Spark', 'Puff', 'Star', 'WarnRing', 'WarnLane', 'WarnArrow', 'AimRing', 'Shield', 'Fire'))]: o.hide_render = True
    studio((0, -14.6, 14.6), (0, -.1, .25), RES, lens=47, samples=6, sky='#a9d6c4', ambient=.75)
