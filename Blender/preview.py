"""Renders the exported FBX files (exactly what Unity imports), so models can be checked without opening Unity.
   python Blender/preview.py people|scene|elf|elfface|goblins|forest out.png"""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from kit import *

def bring(name):
    """Import an FBX, return its new objects by name."""
    before = set(bpy.data.objects); acts = set(bpy.data.actions)
    bpy.ops.import_scene.fbx(filepath=os.path.join(OUT, 'Models', name + '.fbx'))
    new = [o for o in bpy.data.objects if o not in before]
    return {o.name.split('.')[0]: o for o in new}, {a.name.split('|')[-1].split('.')[0]: a for a in bpy.data.actions if a not in acts and '|' in a.name}

CACHE = {}
FACE = ('Eyes_Open', 'Brows_Calm', 'Mouth_Smile')
def person(at, turn=0, clip='Idle', t=.25, parts=(), hair='Short', face=FACE, **colour):
    freeze('Person', ('Body', 'HeadMesh', 'Hair_' + hair, *face, *parts), at, turn, clip, t, 1, colour)
def elf(at, turn=0, clip='Idle', t=.25, face=FACE, parts=('Clipboard_Belt',), size=1, **colour):
    draws = clip in ('Draw', 'DrawWalk')
    freeze('Elf', ('Body', 'HeadMesh', 'Hair_Elf', 'Circlet', 'Cape', 'Quiver', 'Bow', 'BowString', *(('Nocked',) if draws else ()), *face, *parts), at, turn, clip, t, size, {'Hair': '#4a2a1e', **colour})
def goblin(at, turn, clip, t, parts, hair, size, skin, **c):
    freeze('Person', ('Body', 'HeadMesh', 'Hair_' + hair, 'Ears_Goblin', 'Nose_Goblin', 'Tusks', 'Outfit_Goblin', 'Eyes_Open', 'Brows_Angry', 'Mouth_Open', *parts), at, turn, clip, t, size, {'Skin': skin, 'Blush': '#5f8f45', 'Top': skin, 'Pants': '#5c4a3a', **c})
def freeze(model, names, at, turn, clip, t, size, colour):
    """Pose the imported rig, then freeze a copy of the visible parts there."""
    if model not in CACHE: CACHE[model] = bring(model)
    obs, acts = CACHE[model]; rig = obs['Rig']; a = acts[clip]; rig.animation_data_create(); rig.animation_data.action = a
    if a.slots: rig.animation_data.action_slot = a.slots[0]
    f0, f1 = a.frame_range; bpy.context.scene.frame_set(int(f0 + (f1 - f0) * t)); dg = bpy.context.evaluated_depsgraph_get()
    place = Matrix.Translation(at) @ Matrix.Rotation(math.radians(turn), 4, 'Z') @ Matrix.Scale(size, 4)
    for n in names:
        o = obs[n]; me = bpy.data.meshes.new_from_object(o.evaluated_get(dg), depsgraph=dg); mats = []
        for s in o.material_slots:
            m = s.material; base = m.name.split('.')[0]
            if base in colour: m = m.copy(); next(k for k in m.node_tree.nodes if k.type == 'BSDF_PRINCIPLED').inputs['Base Color'].default_value = lin(colour[base])
            mats.append(m)
        
        for i, m in enumerate(mats): me.materials[i] = m
        p = bpy.data.objects.new('frozen', me); bpy.context.scene.collection.objects.link(p); p.matrix_world = place @ o.matrix_world
def hide_rig():
    for obs, _ in CACHE.values():
        for o in obs.values(): o.hide_render = True

if __name__ == '__main__':
    what, out = sys.argv[1], os.path.abspath(sys.argv[2]); reset()
    if what == 'people':
        cooks = dict(Top='#fffaf0', Pants='#3a3d4a'); front = dict(Top='#fff1d6'); cast = [
            ('Clipboard', ('Manager_Outfit', 'Headset', 'Prop_Clipboard'), 'Bun', dict(Top='#ffc22e')), ('ClipboardWalk', ('Manager_Outfit', 'Headset', 'Prop_Clipboard'), 'Long', dict(Hair='#8a5a2b', Top='#ffc22e')),
            ('Point', ('Manager_Outfit', 'Headset', 'Prop_Clipboard'), 'Ponytail', dict(Hair='#221a24', Skin='#8f5a3c', Top='#ff9fb6')), ('Work', ('Apron_Dark', 'Hat_Chef', 'Prop_Spatula', 'Beard'), 'Bald', cooks),
            ('Phone', ('Apron_Red', 'Hat_Visor', 'Prop_Phone'), 'Spiky', front), ('Chat', ('Apron_Dark', 'Hat_Chef', 'Glasses'), 'Curly', cooks), ('Sleep', ('Apron_Red', 'Hat_Visor'), 'Bob', dict(Top='#fff1d6', Hair='#b03a48')),
            ('Snack', ('Apron_Dark', 'Prop_Snack'), 'Ponytail', cooks), ('Dance', ('Apron_Red', 'Hat_Visor'), 'Short', front), ('Confused', ('Apron_Red',), 'Spiky', dict(Top='#fff1d6', Hair='#c9822f')),
            ('Sad', ('Apron_Dark', 'Hat_Chef', 'Tears'), 'Short', cooks), ('CarryWalk', ('Apron_Red', 'Prop_Tray'), 'Buzz', front), ('Sit', (), 'Long', dict(Hair='#221a24')), ('Eat', (), 'Bun', dict(Top='#7a4fa0')),
            ('Angry', (), 'Karen', dict(Hair='#e3c27a', Top='#d96c8a')), ('Cheer', ('Manager_Outfit',), 'Curly', dict(Skin='#a56c46'))]
        for i, (c, parts, h, col) in enumerate(cast):
            face = {'Sleep': ('Eyes_Closed', 'Brows_Calm', 'Mouth_Flat'), 'Sad': ('Eyes_Closed', 'Brows_Sad', 'Mouth_Sad'), 'Angry': ('Eyes_Open', 'Brows_Angry', 'Mouth_Open'), 'Confused': ('Eyes_Open', 'Brows_Sad', 'Mouth_Flat')}.get(c, ('Eyes_Open', 'Brows_Calm', 'Mouth_Smile'))
            person(((i % 8 - 3.5) * 1.05, -(i // 8) * 1.75, 0), 25 if c in ('Point', 'ClipboardWalk', 'CarryWalk', 'Sit') else 0, c, .25, parts, h, face, **{'Hair': '#4a2a1e', **col})
        box((12, 8, .1), (0, 0, -.05), 'Aqua', 0); studio((0, -9.5, 5.2), (0, -.75, .62), (1300, 650), lens=40)
    if what == 'elf':
        for i, (c, t, turn) in enumerate((('Idle', .2, 0), ('Idle', .2, 180), ('Run', .2, 40), ('Draw', 1, 50), ('DrawWalk', .3, -40), ('Loose', .6, 50), ('Guard', .2, 0), ('Look', .2, 0), ('Blink', .5, 60), ('Hurt', .5, 20), ('Faint', 1, 60), ('Win', .3, 0), ('Rise', .3, 0))):
            parts = ('Clipboard_Hand',) if c == 'Guard' else ('Clipboard_Belt',); face = {'Look': ('Eyes_Open', 'Brows_Angry', 'Mouth_Flat'), 'Hurt': ('Eyes_Closed', 'Brows_Sad', 'Mouth_Open'), 'Faint': ('Eyes_Closed', 'Brows_Sad', 'Mouth_Flat')}.get(c, FACE)
            elf(((i % 7 - 3) * 1.3, -(i // 7) * 2.6, 0), turn, c, t, face, parts)
        box((14, 10, .1), (0, 0, -.05), 'Moss', 0); studio((0, -11.5, 5.4), (0, -1.1, .75), (1500, 800), lens=40)
    if what == 'elfface':
        elf((-.75, 0, 0), 0); elf((0, 0, 0), 38, 'Idle', .4, Skin='#8f5a3c', Hair='#b03a48', parts=('Clipboard_Belt', 'Glasses')); elf((.8, 0, 0), 0, 'Look', .2, ('Eyes_Open', 'Brows_Angry', 'Mouth_Flat'), Hair='#e3c27a')
        box((14, 10, .1), (0, 0, -.05), 'Moss', 0); studio((0, -4.2, 1.6), (0, 0, 1.22), (1400, 700), lens=62)
    gob = lambda at, turn, clip, t, *parts, hair='Bald', size=.95, skin='#7fb04f', **c: goblin(at, turn, clip, t, parts, hair, size, skin, **c)
    if what == 'goblins':
        cast = [('ClubUp', .5, ('Prop_Club',), {}), ('ClubDown', .6, ('Prop_Club',), dict(hair='Spiky', skin='#6b9c46')), ('ClubUp', .5, ('Prop_Tomato', 'Glasses'), dict(size=.85, skin='#9bbf5a')), ('Angry', .2, (), dict(hair='Karen', Hair='#e3c27a', skin='#8fb85a', size=1.05)),
                ('Charge', .2, (), dict(hair='Karen', Hair='#e3c27a', skin='#8fb85a', size=1.05)), ('Dizzy', .3, ('Prop_Club',), {}), ('Topple', 1, (), {}), ('BothUp', .5, ('Crown', 'Tie'), dict(size=1.7, skin='#5f8f45'))]
        for i, (c, t, parts, k) in enumerate(cast): gob(((i - 3.6) * 1.35, 0, 0), 20 if c != 'Charge' else 60, c, t, *parts, **k)
        person((5.4, -1.2, 0), 0, 'Clipboard', .2, ('Manager_Outfit', 'Headset', 'Prop_Clipboard', 'Ears_Elf'), 'Bun', Top='#ffc22e'); elf((-5.6, -1.2, 0), 20)
        box((16, 10, .1), (0, 0, -.05), 'Moss', 0); studio((0, -13, 5), (0, -.2, .85), (1500, 640), lens=42)
    if what == 'forest': import compose; compose.forest(elf, gob, bring)
    if what == 'scene': import compose; compose.build(person, bring)
    hide_rig(); shoot(out)
