"""Compare every saved action and every FBX key including DA05 against decoded originals."""
import bpy, hashlib, json
from pathlib import Path
out=Path(__file__).resolve().parents[2]/'Builds/DA07'
assert out.resolve()==out
base=out.parent/'DA06/A'
old=json.loads((base/'roundtrip.json').read_text())
allclips={k:v[0] for k,v in old.items()}
allclips.update(dict.fromkeys(['Right Slash','Left Slash','Twin Slash A','Twin Slash B','Trance Opening'],60))
allclips.update({'Grand Finale':60,'Flinch':15,'Death':108,**dict.fromkeys(['Wind Glide','Glide Left','Glide Right','Glide Back'],30)})

def inspect(directory,model):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    if model:
        bpy.context.scene.render.fps=60
        bpy.ops.import_scene.fbx(filepath=str(directory/'A_Dervish.fbx'),anim_offset=0)
    else:
        bpy.ops.wm.open_mainfile(filepath=str(next(directory.glob('*-Motion.blend'))))
    arm=bpy.data.objects['Rig_Medium']
    assert len(arm.pose.bones)==40 and bpy.context.scene.render.fps==60
    checks={}
    for act in bpy.data.actions:
        name=act.name.split('|')[-1]
        n=allclips[name]
        assert tuple(act.frame_range)==(0,n)
        paths=sorted((f.data_path,f.array_index) for f in act.fcurves)
        assert len(paths)==(409 if model else 280)
        digest=hashlib.sha256(str(paths).encode()).hexdigest()
        if model: assert digest==old['Combat Idle'][2]
        data=hashlib.sha256()
        for fc in sorted(act.fcurves,key=lambda v:(v.data_path,v.array_index)):
            keys=fc.keyframe_points
            assert keys[0].co.x==0 and keys[-1].co.x==n
            data.update(str([(tuple(k.co),k.interpolation) for k in keys]).encode())
            if name in old and (name.startswith('Run') or name.endswith('Idle')):assert abs(fc.evaluate(0)-fc.evaluate(n))<1e-5
            if 'scale' in fc.data_path:assert max(abs(k.co.y-1) for k in keys)<1e-5
            if not model and any(j in fc.data_path for j in ('handslot','ShinEnd','ThighEnd','root')):
                rest=1 if fc.array_index==0 and 'quaternion' in fc.data_path else 0
                assert max(abs(k.co.y-rest) for k in keys)<1e-5
        checks[name]=[n,len(paths),digest,data.hexdigest()]
    assert checks.keys()==(old if directory==base else allclips).keys()
    return checks
for model in (False,True):
    ref=inspect(base,model)
    for tag in ('A','B'):
        dest=out/tag
        report=inspect(dest,model)
        for k,v in ref.items():assert report[k]==v,(tag,k,v,report[k])
        (dest/('roundtrip.json' if model else 'source.json')).write_text(json.dumps(report,indent=2,sort_keys=True))
        if tag=='A':first=report
        else: assert first==report
assert (out/'A/A_Dervish.fbx').read_bytes()==(out/'B/A_Dervish.fbx').read_bytes()
print('30 takes, both sources, both FBX files and 23 DA06 action hashes passed')
