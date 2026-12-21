"""Run from the root with python -B. Only the marked DA05 lane is writable."""
from pathlib import Path
import hashlib, datetime, os, re, sys, shutil, subprocess, zipfile, json
root = Path(__file__).resolve().parents[2]
src = root/'Tools/DA05'
old = root/'Builds/DA04'
out = root/'Builds/DA05'
lane = out/'Lane'
wide = '--sixteen' in sys.argv
if wide:
    out = out/'Sixteen'
marker = lane/'DA05.marker'
art = Path('Assets/_Project')
save = Path.home()/'AppData/LocalLow/Soulvail/Soulvail'
def sha(p):
    with open(p,'rb') as f:
        return hashlib.file_digest(f,'sha256').hexdigest()
def snapshot(base, extra=False):
    files = [p for d in ['Assets','Packages','ProjectSettings'] for p in (base/d).rglob('*') if p.is_file()]
    if extra:
        files += list(save.glob('*.json')) + [p for d in ['Tools/DA04','Tools/Blender','art/Dervish','Builds/DA04','Builds/DA03','Builds/DA02'] for p in (base/d).rglob('*') if p.is_file() and not p.name.startswith('DA05-')]
    return {str(p.relative_to(base) if base in p.parents else p):sha(p) for p in files}
def verify():
    with zipfile.ZipFile(old/'DA04-Review.zip') as archive:
        for line in (old/'SHA256SUMS.txt').read_text().splitlines():
            h,n = line.split('  ',1)
            assert h == (sha(old/n) if (old/n).is_file() else hashlib.sha256(archive.read(n)).hexdigest()), n
    assert sha(old/'DA04-Candidate.zip')=='2ac4d910c2735009c773d29cde97220b3879bb5641404cf0a3c9ba505c0c8f6e'
    for p in (old/'Gallery').glob('*.png'):
        assert sha(p)==sha(root/'art/Dervish/Review'/p.name)
def main(step,label='D13',*filters):
    assert not sys.flags.optimize and Path.cwd()==root and subprocess.check_output(['git','branch','--show-current']).strip()==b'main'
    assert lane.resolve()==lane and not (lane/'Temp/UnityLockfile').exists()
    if step=='prepare':
        verify()
        lane.mkdir()
        (out/'live.json').write_text(json.dumps(snapshot(root,True),indent=1))
        for d in ('Assets','Packages','ProjectSettings','Tools','Docs','art/Dervish'):
            shutil.copytree(root/d,lane/d)
        assert snapshot(root)==snapshot(lane)
        marker.write_text(str(root))
        return
    assert marker.read_text()==str(root) and re.fullmatch(r'\w+',label)
    if step=='check':
        verify()
        a=json.loads((out/'live.json').read_text())
        b=snapshot(root,True)
        changed = [p for p in a.keys()|b.keys() if a.get(p)!=b.get(p)]
        print('Original differences', changed)
        assert set(changed) <= {str(Path('Tools/Blender/dervish_actions.py'))}
        c,d=snapshot(root),snapshot(lane)
        (out/'staged-diff.txt').write_text('\n'.join(sorted(p for p in c.keys()|d.keys() if c.get(p)!=d.get(p))))
        return
    if step=='install':
        from overlay import install
        install(label)
        return
    if step=='restore':
        for key in ('Art/Characters/Dervish/Dervish.fbx','Art/Characters/Dervish/WarFan.fbx',
                    'Art/Characters/Textures/T_Dervish_Albedo.png','Materials/Characters/M_Dervish.mat',
                    'Prefabs/Characters/Dervish.prefab','Animation/Clips/A_Dervish.fbx',
                    'Animation/Clips/A_Dervish.fbx.meta','Animation/Controllers/AC_Dervish.controller',
                    'Tests/Game/Art/DervishBodyTests.cs','Tests/Game/Views/DervishAnimatorTests.cs'):
            shutil.copyfile(root/art/key,lane/art/key)
        return
    audit=(root/'Tools/DA04/DA04Audit.cs').read_text().replace('DA04','DA05')
    audit=audit[:audit.index('        if (audit._label')]+'    }\n\n'+audit[audit.index('    private static void Require'):]
    audit=audit.replace('Atlas, Paint, Prefab }','Atlas, Paint, Takes, Controller, Prefab }').replace('clips.Length == 22','clips.Length == (_label == "D13" ? 22 : 9)')
    if wide:
        audit=audit.replace('22 : 9)', '22 : 17)')
    audit=audit.replace('Require(clip.events', '_details.Add($"Take {clip.name} {clip.length} {clip.isLooping} {clip.frameRate}");\n            Require(clip.events')
    (lane/art/'Editor/DA05Audit.cs').write_text(audit,newline='\n')
    for p in src.glob('DA05*.cs'):
        shutil.copyfile(p,lane/art/('Tests/PlayMode' if 'Play' in p.name else 'Tests/Game/Views')/p.name)
    if step=='compile':
        csc='C:/Program Files/Unity/Hub/Editor/6000.3.23f1/Editor/Data/DotNetSdkRoslyn/csc.dll'
        for name,extra in [('Editor','Editor/DA05Audit.cs'),('Tests.Game','Tests/Game/Views/DA05MotionTests.cs'),
                           ('Tests.PlayMode','Tests/PlayMode/DA05PlayTests.cs')]:
            assembly='Soulvail.'+name
            rsp=next((root/'Library/Bee/artifacts').glob('*/'+assembly+'.rsp')).read_text(encoding='utf-8-sig')
            rsp=re.sub(r'^-(ref)?out:.*$', '', rsp,flags=re.M)
            rsp=rsp.replace('"Assets/_Project/Tests/','"Builds/DA05/Lane/Assets/_Project/Tests/')
            rsp+='\n"'+str(lane/art/extra)+'"\n-out:"'+str(out/(assembly+'.dll'))+'"\n'
            target=out/(assembly+'.rsp')
            target.write_text(rsp)
            subprocess.run(['dotnet',csc,'@'+str(target)],check=True)
        return
    assert step in ('audit','EditMode','PlayMode')
    if step=='PlayMode':
        (out/label).mkdir(exist_ok=True)
        for log in ('frames.csv','motion.csv'):
            (out/label/log).write_text('')
    os.environ.update(DA05_OUT=str(out),DA05_LABEL=label,DA05_DIRECTIONS='16' if wide else '8')
    flags=['-executeMethod','DA05Audit.Run','-quit'] if step=='audit' else ['-runTests','-testPlatform',step,'-testResults',out/(label+'.xml')]
    if filters:
        flags+=['-testFilter',';'.join(filters)]
    (out/(label+'.utc')).write_text(datetime.datetime.now(datetime.UTC).isoformat())
    unity='C:/Program Files/Unity/Hub/Editor/6000.3.23f1/Editor/Unity.exe'
    sys.exit(subprocess.call([unity,'-batchmode','-forgetProjectPath','-projectPath',lane,'-logFile',out/(label+'.log'),*flags],creationflags=subprocess.CREATE_NO_WINDOW))
if __name__=='__main__':
    sys.modules['stage']=sys.modules[__name__]
    main(*[arg for arg in sys.argv[1:] if arg!='--sixteen'])
