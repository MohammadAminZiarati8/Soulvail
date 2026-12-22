"""Run with python -B from main. All writes are confined to DA06."""
from pathlib import Path
import hashlib, datetime, os, re, sys, shutil, subprocess, zipfile, json, difflib
root = Path(__file__).resolve().parents[2]
src = root/'Tools/DA06'
old = root/'Builds/DA04'
prior = root/'Builds/DA05/Sixteen'
out = root/'Builds/DA06'
lane = out/'Lane'
marker = lane/'DA06.marker'
art = Path('Assets/_Project')
save = Path.home()/'AppData/LocalLow/Soulvail/Soulvail'
shots = ['Right Slash','Left Slash','Twin Slash A','Twin Slash B','Trance Opening','Crosswind']
def sha(p):
    with open(p,'rb') as f:
        return hashlib.file_digest(f,'sha256').hexdigest()
def snapshot(base,extra=False):
    dirs=['Assets','Packages','ProjectSettings']
    if extra: dirs+=['Tools/DA04','Tools/DA05','Tools/Blender','art/Dervish','Builds/DA04','Builds/DA05']
    result={p.relative_to(base).as_posix():sha(p) for d in dirs for p in (base/d).rglob('*')
            if p.is_file() and 'Lane' not in p.parts[len(base.parts):] and not p.name.startswith('DA06-')}
    if extra: result.update({str(p):sha(p) for p in save.glob('*.json')})
    return result
def verify():
    for path,h in [(old/'DA04-Candidate.zip','2ac4d910c2735009c773d29cde97220b3879bb5641404cf0a3c9ba505c0c8f6e'),
                   (prior/'DA05-16-Review.zip','b33c01416edd8633355598430d24c8fa92d74073d4cc9acacee074fe1a15d3fd'),
                   (prior/'B-staging.zip','0d2802e2a9570bff20719295cc495b60de567267946b3d555055872ad3b2a7da'),
                   (prior/'A/A_Dervish.fbx','4a3da75df5dd6826502b3d66c6fd09f518653fce6950fe2af90f6be0a72884ca'),
                   (prior/'A/DA05-Motion.blend','609140c433474144acd7b80bdfb2f9745733e032d736bd3c111ae802df800653')]:
        assert sha(path)==h
    for p in (old,prior):
        with zipfile.ZipFile(next(p.glob('*Review.zip'))) as z:
            for line in (p/'SHA256SUMS.txt').read_text().splitlines():
                h,n=line.split('  ',1)
                with z.open(n) as f: assert hashlib.file_digest(f,'sha256').hexdigest()==h,n
                if (p/n).is_file():assert sha(p/n)==h,n
def audit():
    a=(root/'Tools/DA04/DA04Audit.cs').read_text().replace('DA04','DA06')
    a=a[:a.index('        if (audit._label')]+'    }\n\n'+a[a.index('    private static void Require'):]
    a=a.replace('Atlas, Paint, Prefab }','Atlas, Paint, Takes, Controller, Prefab }').replace('clips.Length == 22','clips.Length == (_label == "D13" ? 22 : _label == "Control" ? 17 : 23)')
    a=a.replace('Require(clip.events','''_details.Add($"Take {clip.name} {clip.length} {clip.isLooping} {clip.frameRate}");
            using var buf = new MemoryStream();
            using var writer = new BinaryWriter(buf);
            Require(clip.events''').replace('_details.Add($"Curve', '''var curve = AnimationUtility.GetEditorCurve(clip, b);
                writer.Write(b.path);
                writer.Write(b.propertyName);
                foreach (var k in curve.keys)
                {
                    writer.Write(k.time);
                    writer.Write(k.value);
                    writer.Write(k.inTangent);
                    writer.Write(k.outTangent);
                }
                for (int i = 0; i <= Mathf.RoundToInt(clip.length * 120); i++)
                    writer.Write(curve.Evaluate(i / 120f));
                _details.Add($"Curve''').replace('        }\n        foreach (var p in new[] { Prefab', '''            using var digest = System.Security.Cryptography.SHA256.Create();
            _details.Add($"Values {clip.name} {BitConverter.ToString(digest.ComputeHash(buf.ToArray()))}");
        }
        foreach (var p in new[] { Prefab''')
    (lane/art/'Editor/DA06Audit.cs').write_text(a,newline='\n')
def main(step,label='D13',*filters):
    assert not sys.flags.optimize and Path.cwd()==root and subprocess.check_output(['git','branch','--show-current']).strip()==b'main'
    assert lane.resolve()==lane and not (lane/'Temp/UnityLockfile').exists()
    assert re.fullmatch(r'\w+',label) and not (save/'PlayModeShelter').exists()
    if step=='prepare':
        print('Free space before staging (GiB)',shutil.disk_usage(root).free/1024**3,flush=True)
        lane.mkdir()
        verify()
        (out/'live.json').write_text(json.dumps(snapshot(root,True),indent=1))
        for d in ('Assets','Packages','ProjectSettings','Tools','Docs','art/Dervish'):
            shutil.copytree(root/d,lane/d)
        assert snapshot(root)==snapshot(lane)
        marker.write_text(str(root))
        step='audit'
    assert marker.read_text()==str(root)
    if step=='check':
        a=json.loads((out/'live.json').read_text())
        assert a==snapshot(root,True)
        for key in ('ProjectSettings/TimeManager.asset','Assets/_Project/Prefabs/Player/Bodies/Ranger.prefab'):
            baseline=root/key
            staged=lane/key
            assert staged.resolve()==staged and sha(baseline)==a[key]
            if sha(staged)==a[key]:continue
            diff=list(difflib.unified_diff(baseline.read_text().splitlines(True),staged.read_text().splitlines(True)))
            if key.endswith('Ranger.prefab'):
                assert all('m_AABB.' in l or 'm_DirtyAABB' in l for l in diff if l.startswith('+') and 'propertyPath:' in l)
                assert not any(l.startswith('- ') for l in diff)
            else:
                assert [l.strip() for l in diff if l.startswith('- ')]==['-  Fixed Timestep: 0.02']
                assert 'm_Numerator: 141120000' in ''.join(diff)
            (out/(staged.name+'.diff')).write_text(''.join(diff))
            shutil.copyfile(baseline,staged)
        c,d=snapshot(root),snapshot(lane)
        changed=sorted(p for p in c.keys()|d.keys() if c.get(p)!=d.get(p))
        (out/'staged-diff.txt').write_text('\n'.join(changed))
        from overlay import members,make
        expected=members(old/'DA04-Candidate.zip')|members(prior/'B-staging.zip')|make('B')
        for p,v in expected.items():assert (lane/p).read_bytes()==v,p
        allowed={p.as_posix() for p in expected}
        for p in ('Editor/DA06Audit.cs','Tests/Game/Views/DA06MotionTests.cs','Tests/PlayMode/DA06PlayTests.cs'):
            allowed.update((art/(p+ext)).as_posix() for ext in ('','.meta'))
        assert not set(changed)-allowed
        print(len(a),'protected hashes match,',len(changed),'lane changes')
        return
    if step=='install':
        from overlay import install
        return install(label)
    assert step in ('audit','EditMode','PlayMode')
    if step=='audit':audit()
    assert not (out/(label+'.log')).exists()
    os.environ.update(DA06_OUT=str(out),DA06_LABEL=label,DA05_DIRECTIONS='16',DA05_LABEL=label,DA05_OUT=str(out))
    flags=['-executeMethod','DA06Audit.Run','-quit'] if step=='audit' else ['-runTests','-testPlatform',step,'-testResults',out/(label+'.xml')]
    if filters:flags+=['-testFilter',';'.join(filters)]
    (out/(label+'.utc')).write_text(datetime.datetime.now(datetime.UTC).isoformat())
    unity='C:/Program Files/Unity/Hub/Editor/6000.3.23f1/Editor/Unity.exe'
    sys.exit(subprocess.call([unity,'-batchmode','-forgetProjectPath','-projectPath',lane,'-logFile',out/(label+'.log'),*flags],creationflags=subprocess.CREATE_NO_WINDOW))
if __name__=='__main__':
    sys.modules['stage']=sys.modules[__name__]
    main(*sys.argv[1:])
