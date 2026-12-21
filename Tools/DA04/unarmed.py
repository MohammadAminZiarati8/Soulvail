"""Inspect the actual saved source and render its body separately in the DA03 light."""
import bpy
import sys
from pathlib import Path
sys.dont_write_bytecode=True
sys.path.insert(0,str(Path(__file__).parents[1]/'Blender'))
import dervish as d

d.OUT=d.ROOT/'Builds/DA04/A'
bpy.ops.wm.open_mainfile(filepath=str(d.OUT/'DA04-Rig.blend'))
sc=bpy.context.scene
arm=sc.objects['Rig_Medium']
body=sc.objects['Dervish_Body']
assert len(arm.data.bones)==40 and body.modifiers[0].object==arm
assert sc.objects['WarFan.l'].data==sc.objects['WarFan.r'].data
assert len([o for o in sc.objects if o.type=='MESH'])==3
assert len(bpy.data.actions)==0
for s in ('.l','.r'):
    fan=sc.objects['WarFan'+s]
    assert fan.parent_bone=='handslot'+s
    assert (fan.matrix_world.translation-arm.matrix_world@arm.pose.bones[fan.parent_bone].head).length<1e-5
    fan.hide_render=True
if 'gpu' in sys.argv:
    prefs=bpy.context.preferences.addons['cycles'].preferences
    prefs.compute_device_type='OPTIX'
    prefs.get_devices()
    for device in prefs.devices:
        device.use=device.type=='OPTIX'
    sc.cycles.device='GPU'
    sc.cycles.denoiser='OPTIX'
for angle in (0,90,180,270,45):
    d.render(sc,'Body'+str(angle),1100,1100,2.7,(0,0,1.2),angle,1)

