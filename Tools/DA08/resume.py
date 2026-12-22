"""DA08 second review. All mutation happens under the unlocked batch lane."""
from review import root, old, src, out, lane, marker, assets, save, saves, space, sha, inputs
import sys, os, zipfile, json, hashlib, subprocess
import xml.etree.ElementTree as ET

manifest=json.loads((out/'rollback.json').read_text())
assert marker.read_text()==str(root) and not manifest['promoted']
assert saves()==json.loads((out/'save-hashes.json').read_text())
assert sha(out/'DA08-Review.zip')=='577c7ff6127c7991c153598c1e40397266bff9b088172ac73698f9f5e3c1d042'
assert len(manifest['files'])==32
def payload(tag):
    assert tag in ('D13','DA07','Stage','Final')
    if tag=='Final':
        m=json.loads((out/'rollback-final.json').read_text())
        f=out/'DA08-final-staged.zip'
        assert sha(f)==m['staged'] and m['files'].keys()==manifest['files'].keys()
        with zipfile.ZipFile(f) as z:
            assert sorted(z.namelist())==sorted(m['files'])
            result={n:z.read(n) for n in z.namelist()}
        for n,b in result.items():
            assert hashlib.sha256(b).hexdigest()==m['files'][n]['after']
        return result
    result={}
    for key,file,field in [('backup','D13-backup.zip','before'),('staged','DA08-staged.zip','after')]:
        assert sha(out/file)==manifest[key]
        with zipfile.ZipFile(out/file) as z:
            assert set(z.namelist())==set(manifest['files'])
            for n,r in manifest['files'].items():
                assert (lane/n).resolve().is_relative_to(assets)
                b=z.read(n)
                assert hashlib.sha256(b).hexdigest()==r[field]
                if key=='backup' or tag=='Stage':
                    result[n]=b
    if tag=='DA07':
        for n,h in inputs:
            if not n.endswith(('Candidate.zip','B-staging.zip')):
                continue
            assert sha(root/n)==h
            with zipfile.ZipFile(root/n) as z:
                for p in z.namelist():
                    assert p in result
                    result[p]=z.read(p)
        for p,(a,b) in json.loads((out/'overlay.json').read_text()).items():
            assert hashlib.sha256(result[p]).hexdigest()==b
        # The historical PlayMode trace depends on an external file. Use the original D13
        # test fixture for this control and the same independent camera driver in all runs.
        for p in result:
            if p.endswith('DervishMotionTests.cs'):
                result[p]=(root/p).read_bytes()
    return result


def select(tag):
    space(.45)  # Existing lane only. No library copy or cache rebuild.
    target=payload(tag)
    candidates=[payload(t) for t in ('D13','DA07','Stage')]
    if (out/'rollback-final.json').exists():
        candidates.append(payload('Final'))
    for n,r in manifest['files'].items():
        assert sha(root/n)==r['before'],n
        assert (lane/n).read_bytes() in [c[n] for c in candidates],n
    for n,b in target.items():
        if (lane/n).read_bytes()!=b:
            (lane/n).write_bytes(b)
    assert all((lane/n).read_bytes()==b for n,b in target.items())


def drivers():
    space(1.6)
    base=assets/'Tests/PlayMode'
    with zipfile.ZipFile(out/'DA08-Review.zip') as z:
        original=z.read('Harness/Tests/PlayMode/DA07PlayTests.cs')
        assert (base/'DA07PlayTests.cs').read_bytes()==original
    s=original.decode().replace('DA07PlayTests','MatchedDA08')
    s=s.replace('        _animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;', '''        _animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        _animator.Rebind();
        _animator.Play("Base Layer.Locomotion", 0, 0f);
        _animator.Update(0f);''')
    s=s.replace('                using var digest = System.Security.Cryptography.SHA256.Create();','''                byte[] png = texture.EncodeToPNG();
                System.IO.File.WriteAllBytes(System.IO.Path.Combine(output, name), png);
                using var digest = System.Security.Cryptography.SHA256.Create();''').replace('ComputeHash(texture.EncodeToPNG())','ComputeHash(png)')
    assert s.count('byte[] png =')==2
    s=s.replace('        var all = texture.GetPixels32();','''        var all = texture.GetPixels32();
        void Keep(string label)
        {
            if (name.EndsWith("-t496.png") || name.EndsWith("-t500.png") || name.EndsWith("-run16.png") ||
                name.EndsWith("-run90.png") || name.EndsWith("-run316.png") || name.EndsWith("-run64.png"))
                System.IO.File.WriteAllBytes(System.IO.Path.Combine(output, label + "-" + name), texture.EncodeToPNG());
        }''')
    for key in ('model','danger','ground'):
        s=s.replace('var '+key+' = Read();','var '+key+' = Read();\n            Keep("'+key+'");')
    dest=base/'MatchedDA08.cs'
    assert not dest.exists()
    dest.write_text(s,newline='\n')
    s=(root/'Assets/_Project/Tests/PlayMode/DervishVisualTests.cs').read_text().replace('DervishVisualTests','GalleryDA08')
    s=s.replace('State, true);','State, false);')
    s=s.replace('            Frames(12);\n            var shot = _shots[i];','''            if (i == 0)
            {
                yield return Capture("Launch");
                Frames(6);
                yield return Capture("Launch060");
                Frames(6);
            }
            else
                Frames(12);
            var shot = _shots[i];''')
    s=s.replace('        _animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;', '''        _animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        _animator.Rebind();
        _animator.Play("Base Layer.Locomotion", 0, 0f);
        _animator.Update(0f);''')
    assert 'Launch060' in s
    dest=base/'GalleryDA08.cs'
    assert not dest.exists()
    dest.write_text(s,newline='\n')


def batch(tag,label,*filters):
    assert label.isalnum() and label.startswith('Effects') and filters
    space(1.1 if 'CleanDA08' in filters or 'MatchedDA08' in filters else .65)
    select(tag)
    dest=out/(label+'Gallery')
    assert dest.resolve()==dest and not dest.exists()
    from review import run
    run('PlayMode',label,*filters,capture=True)


if __name__=='__main__':
    {'drivers':drivers,'select':select,'batch':batch}[sys.argv[1]](*sys.argv[2:])
