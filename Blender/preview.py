"""Renders the exported FBX files (exactly what Unity imports), so models can be checked without opening Unity.
   python Blender/preview.py people|faces|scene out.png"""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from kit import *

def bring(name):
    """Import an FBX, return its new objects by name."""
    before = set(bpy.data.objects); acts = set(bpy.data.actions)
    bpy.ops.import_scene.fbx(filepath=os.path.join(OUT, 'Models', name + '.fbx'))
    new = [o for o in bpy.data.objects if o not in before]
    return {o.name.split('.')[0]: o for o in new}, {a.name.split('|')[-1].split('.')[0]: a for a in bpy.data.actions if a not in acts and '|' in a.name}

CACHE = {}
def person(at, turn=0, clip='Idle', t=.25, parts=(), hair='Short', face=('Eyes_Open', 'Brows_Calm', 'Mouth_Smile'), **colour):
    """Pose the imported rig, then freeze a copy of the visible parts there."""
    if 'Person' not in CACHE: CACHE['Person'] = bring('Person')
    obs, acts = CACHE['Person']; rig = obs['Rig']; a = acts[clip]; rig.animation_data_create(); rig.animation_data.action = a
    if a.slots: rig.animation_data.action_slot = a.slots[0]
    f0, f1 = a.frame_range; bpy.context.scene.frame_set(int(f0 + (f1 - f0) * t)); dg = bpy.context.evaluated_depsgraph_get()
    place = Matrix.Translation(at) @ Matrix.Rotation(math.radians(turn), 4, 'Z')
    for n in ('Body', 'HeadMesh', 'Hair_' + hair, *face, *parts):
        o = obs[n]; me = bpy.data.meshes.new_from_object(o.evaluated_get(dg), depsgraph=dg); mats = []
        for s in o.material_slots:
            m = s.material; base = m.name.split('.')[0]
            if base in colour: m = m.copy(); next(k for k in m.node_tree.nodes if k.type == 'BSDF_PRINCIPLED').inputs['Base Color'].default_value = lin(colour[base])
            mats.append(m)
        
        for i, m in enumerate(mats): me.materials[i] = m
        p = bpy.data.objects.new('frozen', me); bpy.context.scene.collection.objects.link(p); p.matrix_world = place @ o.matrix_world
def hide_rig():
    for o in CACHE.get('Person', ({},))[0].values(): o.hide_render = True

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
    if what == 'scene': import compose; compose.build(person, bring)
    hide_rig(); shoot(out)
