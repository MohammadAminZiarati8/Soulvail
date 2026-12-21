"""Blender FBX import check only. Run in factory startup."""
import bpy,sys,hashlib,json
from pathlib import Path
out=Path(__file__).resolve().parents[2]/'Builds/DA05'
wide='sixteen' in sys.argv
if wide:out=out/'Sixteen'
s=bpy.context.scene
s.render.fps=60
for tag in ['A','B']:
    bpy.ops.wm.read_factory_settings(use_empty=True)
    s=bpy.context.scene
    s.render.fps=60
    bpy.ops.import_scene.fbx(filepath=str(out/tag/'A_Dervish.fbx'),anim_offset=0)
    a=bpy.data.objects['Rig_Medium']
    assert len(bpy.data.actions)==(17 if wide else 9) and len(a.pose.bones)==40 and len(s.objects)==1
    bpy.context.view_layer.objects.active=a
    bpy.ops.object.mode_set(mode='EDIT')
    a.data.edit_bones['hips'].use_connect=False
    bpy.ops.object.mode_set(mode='OBJECT')
    checks={}
    for act in bpy.data.actions:
        name=act.name.split('|')[-1]
        a.animation_data.action=act
        n={'Peaceful Idle':192,'Combat Idle':144}.get(name,36)
        assert tuple(act.frame_range)==(0,n)
        paths=sorted((f.data_path,f.array_index) for f in act.fcurves)
        assert all(f.keyframe_points[0].co.x==0 and f.keyframe_points[-1].co.x==n for f in act.fcurves)
        drift=scale=turn=endpoint=0
        for i in range(n+1):
            s.frame_set(i)
            if i==0: first=[b.matrix.copy() for b in a.pose.bones]
            for j,b in enumerate(a.pose.bones):
                if b.name!='hips':
                    drift=max(drift,b.location.length)
                scale=max(scale,*[abs(v-1) for v in b.scale])
                if b.name.startswith(('handslot','ShinEnd','ThighEnd','root')):
                    turn=max(turn,b.matrix_basis.to_quaternion().angle)
                if i==n:
                    endpoint=max(endpoint,max(abs(x-y) for r,u in zip(first[j],b.matrix) for x,y in zip(r,u)))
        checks[name]=[n,len(paths),hashlib.sha256(str(paths).encode()).hexdigest(),drift,scale,turn,endpoint]
        print(tag,name,checks[name])
        assert max(drift,scale,turn,endpoint)<.00001
    (out/tag/'roundtrip.json').write_text(json.dumps(checks,indent=2))
assert (out/'A/roundtrip.json').read_bytes()==(out/'B/roundtrip.json').read_bytes()
