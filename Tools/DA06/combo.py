"""Matched Blender sequence preview. Uses keys on each native rig independently."""
from pathlib import Path
src=Path(__file__).resolve().parent
code=(src/'studio.py').read_text()
exec(code[:code.index('acts6=')])
import csv
bones=list(arm.pose.bones)
sc=s
code=(src/'transitions.py').read_text()
exec(code[code.index('upper='):code.index('def emit')].replace('bpy.data.actions[key]','acts[key]'))
exec(code[code.index('def smooth'):code.index('with (dest')])
sequence=['Right Slash','Left Slash','Twin Slash A','Trance Opening','Twin Slash B','Twin Slash A','Right Slash']
order=[r for r in csv.DictReader((out/'Transitions/palette.csv').open()) if r['heading']=='180']
assert len(order)==660
for i,r in enumerate(order[::4]):
    t=float(r['time'])
    elapsed=t-1.86
    clock=t-min(.375,max(0,elapsed))
    beat=min(6,int(clock*1.4))
    key=sequence[beat]
    f=float(r['strokeFrame'])
    assert key+'-180'==r['study']
    base=pose(RUN,float(r['phase'])*36)
    guard=mix(base,pose('Combat Idle',(t*60)%144),1,upper)
    shot=pose(key,f)
    if beat:shot=mix(pose(sequence[beat-1],60),shot,f/6.3)
    values=mix(guard,shot,min(smooth(clock/.075),1-smooth((clock-5)/.26)))
    if r['castFrame']:
        values=mix(values,pose('Crosswind',float(r['castFrame'])),min(smooth(elapsed/.09),1-smooth((elapsed-.375)/.1)))
    arm.animation_data.action=None
    for bone,(loc,rot) in zip(bones,values):
        bone.location=loc
        bone.rotation_quaternion=rot
    bpy.context.view_layer.update()
    if tag=='D13':
        for fan,side in zip(fans,'lr'):
            fan.matrix_world=arm.matrix_world@arm.pose.bones['handslot.'+side].matrix@mounts[side]
    turn=100*(smooth((t-2.4)/.3)-smooth((t-3.2)/.35))-78*(smooth((t-3.6)/.3)-smooth((t-4.44)/.26))
    for v,(az,pitch) in enumerate([(18,9),(0,57)]):
        a,b=map(math.radians,(az+turn,pitch))
        direction=Vector((math.sin(a)*math.cos(b),-math.cos(a)*math.cos(b),math.sin(b)))
        cam.location=Vector((0,0,1.14))+direction*8
        cam.rotation_euler=(-direction).to_track_quat('-Z','Y').to_euler()
        cam.data.ortho_scale=3.45
        s.render.resolution_x=s.render.resolution_y=320
        s.render.filepath=str(dest/f'sequence{i}-{v}.png')
        bpy.ops.render.render(write_still=True)
    if 'quick' in sys.argv:break
