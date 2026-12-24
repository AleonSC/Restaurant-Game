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
