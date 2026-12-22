"""Instrument the DA07 PlayMode camera driver in the disposable DA08 copy."""
from review import root, old, src, out, assets, marker, sha
import sys,csv,statistics
from cameras import match

assert marker.read_text()==str(root)


def install():
    p=assets/'Tests/PlayMode/DA07PlayTests.cs'
    s=p.read_text()
    assert 'CompareExposure' not in s and s.count('texture.EncodeToPNG()')==2
    (out/'ControlDriver.cs.txt').write_text(s)
    s=s.replace('System.IO.File.WriteAllBytes(System.IO.Path.Combine(output, name), texture.EncodeToPNG());','''using var digest = System.Security.Cryptography.SHA256.Create();
                var hash = System.BitConverter.ToString(digest.ComputeHash(texture.EncodeToPNG())).Replace("-", "").ToLowerInvariant();
                System.IO.File.AppendAllText(System.IO.Path.Combine(output, "hashes.csv"), name + "," + hash + "\\n");
                if (!full && (key.StartsWith("t") || key.StartsWith("run") || key.StartsWith("fall")))
                    CompareExposure(cam, rect, texture, output, name);''')
    s=s.replace('    private void Aim()', (src/'Effects.inc').read_text().replace('Math.Abs','System.Math.Abs')+'\n    private void Aim()')
    s=s.replace('        _timeScale = Time.timeScale;', '''        Assert.That(System.Environment.GetEnvironmentVariable("DA08_LABEL"), Does.StartWith("Effects"));
        _timeScale = Time.timeScale;''')
    p.write_text(s,newline='\n')
    # Repeat the approved menu through the actual presenter. Keep full hashes of all frames.
    a=assets/'Tests/Game/Presentation/HeroesTabTests.cs'
    assert a.read_bytes()==(root/a.relative_to(assets.parents[1])).read_bytes()
    menu=(src/'Menu.inc').read_text()
    menu=menu.replace('System.IO.File.WriteAllBytes(System.IO.Path.Combine(output, $"{key}-{angle}.png"), texture.EncodeToPNG());','''var encoded = texture.EncodeToPNG();
                using var digest = System.Security.Cryptography.SHA256.Create();
                string hash = BitConverter.ToString(digest.ComputeHash(encoded)).Replace("-", "").ToLowerInvariant();
                System.IO.File.AppendAllText(System.IO.Path.Combine(output, "hashes.csv"), $"{key}-{angle}.png,{hash}\\n");
                if (angle == 0)
                    System.IO.File.WriteAllBytes(System.IO.Path.Combine(output, $"{key}-{angle}.png"), encoded);''')
    a.write_text(a.read_text().rstrip()[:-1]+menu+'}\n',newline='\n')


def check(tag):
    assert tag.isalnum()
    base=out/tag
    def rows(d):
        return {r[0]:r[1:] for r in csv.reader((d/'frames.csv').open())}
    match(rows(out/'After'),rows(base))
    with (base/'recheck.csv').open('w',newline='') as f:
        w=csv.writer(f)
        bad=[]
        for n,h in csv.reader((base/'hashes.csv').open()):
            h0=sha(out/'After'/n)
            w.writerow([n,h,h0,int(h==h0)])
            if h!=h0:
                bad.append(n)
        print('New PNG hashes',len(bad),bad[:5])
    with (base/'impact.csv').open('w',newline='') as f:
        w=csv.writer(f)
        w.writerow(['frame','area','withoutFX','changedByFX','additional','rim','withoutFX','changedByFX','additional'])
        raw=list(csv.reader((base/'exposure.csv').open()))
        for g in ('jungle','sunscar'):
            results=[]
            for n,*values in raw:
                if g not in n:
                    continue
                a,*rest=map(int,values)
                if not a or not rest[4]:
                    continue
                r=[n]+[100*v/a for v in rest[:4]]+[100*v/rest[4] for v in rest[5:]]
                w.writerow(r)
                results.append(r)
            print(g,len(results),'of',sum(g in r[0] for r in raw))
            for i in [3,4,7,8]:
                print(i,statistics.mean(r[i] for r in results),max((r[i],r[0]) for r in results))


if __name__=='__main__':
    if len(sys.argv)==1:
        install()
    else:
        check(sys.argv[1])
