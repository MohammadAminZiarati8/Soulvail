"""Run from main with python -B. Route the DA06 harness to a new disposable lane."""
from pathlib import Path
import sys, os, zipfile, shutil, json, hashlib, subprocess, re
src=Path(__file__).resolve().parent
root=src.parents[1]
prior=root/'Builds/DA06'
out=root/'Builds/DA07'
lane=out/'Lane'
assert Path.cwd()==root and lane.resolve()==lane and not sys.flags.optimize
assert subprocess.check_output(['git','branch','--show-current']).strip()==b'main'
sys.path.insert(0,str(src.parent/'DA06'))
import stage
stage.out,stage.lane,stage.marker=out,lane,lane/'DA06.marker'
import overlay
sha=stage.sha
def space():
    print('Free GiB',shutil.disk_usage(root).free/2**30,flush=True)
def verify():
    hashes=re.findall(r'- (Builds/\S+) +(\w{64})',(prior/'DA07-Prompt.txt').read_text(encoding='utf8'))
    assert len(hashes)==7
    for p,h in hashes:assert sha(p)==h,p
    for d in [stage.old,stage.prior,prior]:
        with zipfile.ZipFile(next(d.glob('*Review.zip'))) as z:
            entries=z.read('SHA256SUMS.txt').decode('utf-8-sig').splitlines()
            assert len(entries)==len(z.namelist())-1
            for line in entries:
                h,n=line.split('  ',1)
                with z.open(n) as f:assert hashlib.file_digest(f,'sha256').hexdigest()==h,n
                if (d/n).is_file():assert sha(d/n)==h,n
            print(d,len(entries),flush=True)
def snapshot():
    data=stage.snapshot(root)
    for d in ['Tools/Blender','Tools/DA04','Tools/DA05','Tools/DA06','art/Dervish','Builds/DA04','Builds/DA05','Builds/DA06']:
        data.update({p.relative_to(root).as_posix():sha(p) for p in (root/d).rglob('*')
            if p.is_file() and 'Lane' not in p.parts and not p.name.startswith('DA07-')})
    data.update({'save/'+p.name:sha(p) for p in stage.save.glob('*.json')})
    return data
def audit():
    stage_audit()
    p=lane/stage.art/'Editor/DA06Audit.cs'
    s=p.read_text().replace('17 : 23','23 : 30')
    assert '23 : 30' in s
    s=s.replace('writer.Write(b.path);','''if (b.propertyName.StartsWith("m_LocalScale"))
                {
                    float error = 0;
                    foreach (var key in curve.keys)
                        error = UnityEngine.Mathf.Max(error, UnityEngine.Mathf.Abs(1 - key.value));
                    Require(error < 0.00001f, "Unit scale on " + b.path);
                }
                writer.Write(b.path);''')
    p.write_text(s,newline='\n')
stage_audit=stage.audit
stage.audit=audit
def ready():
    assert stage.marker.read_text()==str(root) and not (lane/'Temp/UnityLockfile').exists()
    assert not (stage.save/'PlayModeShelter').exists()
def main(step,*args):
    space()
    if step=='prepare':
        assert not lane.exists()
        verify()
        (out/'live.json').write_text(json.dumps(snapshot(),indent=1))
        lane.mkdir()
        for d in ('Assets','Packages','ProjectSettings','Tools','Docs','art/Dervish'):
            shutil.copytree(root/d,lane/d)
        assert stage.snapshot(root)==stage.snapshot(lane)
        stage.marker.write_text(str(root))
        step,args='audit',['D13']
    ready()
    if step=='install':
        tag,=args
        if tag=='Control':
            overlay.install('Control')
            for p,b in overlay.members(prior/'B-staging.zip').items():(lane/p).write_bytes(b)
        elif tag in ('A','B'):
            from candidate import install
            install(tag)
        else:assert tag=='D13'
        from camera import instrument
        instrument(tag)
        return
    if step=='check':
        from candidate import check
        return check()
    assert step in ('EditMode','PlayMode','audit')
    if args[0]=='FinalMotion':
        destination=out/'Visual'
        destination.mkdir(exist_ok=True)
        os.environ['SOULVAIL_CAPTURE']=str(destination)
    stage.main(step,*args)
if __name__=='__main__':
    sys.modules['lane']=sys.modules[__name__]
    main(*sys.argv[1:])
