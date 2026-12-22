"""Use the same clock through arrival. Restore the verified candidate even after a failed run."""
from jobs import *

def paired():
    check()
    assert not control() and not (lane/'DA09.marker').exists()
    space('paired',400)
    paths=read('candidate.json')
    assert all(sha(root/n)==sha(lane/n)==h for n,h in paths.items())
    assert sha(old/'D13-backup.zip')==inputs[old/'D13-backup.zip']
    with zipfile.ZipFile(old/'D13-backup.zip') as archive:
        before={n:archive.read(n) if n in archive.namelist() else git('cat-file','blob','faf6c4f9:'+n) for n in paths}
    payload=read('payload.json')
    backup=read('before.json')
    for n,b in before.items():
        assert digest(b)==(payload[n]['before'][0] if n in payload else backup[n])
        assert (lane/n).resolve().is_relative_to(assets) and (lane/n).stat().st_nlink==1
    before={n:b for n,b in before.items() if digest(b)!=paths[n]}
    p=assets/'Tests/PlayMode/DenseDA09.cs'
    parked=p.read_bytes()
    assert parked.startswith(b'#if DA09_PRIVATE')
    code=(out/'D13DenseSingle.cs.txt').read_text()
    assert code.count('yield return Start("mode.sunscar");')==1
    code=code.replace('yield return Start("mode.sunscar");','''float previous = Time.captureDeltaTime;
        try
        {
            Time.captureDeltaTime = 1f / 30;
            yield return Start("mode.sunscar");
        }
        finally
        {
            Time.captureDeltaTime = previous;
        }
        TestContext.WriteLine($"ARRIVAL {count} {State.Time:R} {_player.Position} {_game.Enemies.Registry.AliveCount}");''')
    with (out/'Paired.cs.txt').open('xb') as f:f.write(code.encode())
    def restore():
        ready()
        for n,b in before.items():
            assert sha(lane/n) in (digest(b),paths[n]) and sha(root/n)==paths[n]
            if sha(lane/n)!=paths[n]:shutil.copyfile(root/n,lane/n)
        check()
    try:
        p.write_bytes(code.encode())
        for tag in ['D13','DA09']:
            if tag=='D13':
                for n,b in before.items():(lane/n).write_bytes(b)
                assert all(sha(lane/n)==digest(before[n]) if n in before else sha(lane/n)==h for n,h in paths.items())
            else:restore()
            label=tag+'ProfileTimed'
            run(label,'PlayMode','DenseDA09',platform='StandaloneWindows64')
            assert ET.parse(out/(label+'.xml')).getroot().get('passed')=='3'
            run(tag+'CrowdTimed','PlayMode','DenseDA09',envextra={'SOULVAIL_CAPTURE':str(out/(tag+'CrowdTimed'))})
    finally:
        ready()
        assert p.read_bytes()==code.encode()
        p.write_bytes(parked)
        restore()
if __name__=='__main__':paired()
