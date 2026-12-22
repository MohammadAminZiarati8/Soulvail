"""DA08 review, run from main using python -B. Never writes to the playable project."""
from pathlib import Path
import datetime, hashlib, json, os, re, shutil, subprocess, sys, zipfile
import xml.etree.ElementTree as ET

src = Path(__file__).resolve().parent
root = src.parents[1]
out = root/'Builds/DA08'
lane = out/'Lane'
old = root/'Builds/DA07'
assets = lane/'Assets/_Project'
save = Path.home()/'AppData/LocalLow/Soulvail/Soulvail'
marker = lane/'DA08.marker'
inputs = re.findall(r'- (Builds/\S+) +(\w{64})', (old/'DA08-Prompt.txt').read_text(encoding='utf8'))
assert not sys.flags.optimize and Path.cwd() == root and len(inputs) == 9
assert subprocess.check_output(['git','branch','--show-current']).strip() == b'main'
assert lane.resolve() == lane and not (lane/'Temp/UnityLockfile').exists()
assert not (save/'PlayModeShelter').exists()
folders = ('Assets','Packages','ProjectSettings','Tools','Docs','art/Dervish')


def space(gib):
    free = shutil.disk_usage(out).free / 2**30
    print('Free GiB', round(free, 3), flush=True)
    assert free > gib


def sha(path):
    with open(path,'rb') as f:
        return hashlib.file_digest(f,'sha256').hexdigest()


def snapshot(base):
    return {p.relative_to(base).as_posix():sha(p) for d in folders
            for p in (base/d).rglob('*') if p.is_file()}


def saves():
    return {p.name:sha(p) for p in save.glob('*.json')}


def prepare():
    space(4)
    verified = {}
    for p,h in inputs:
        assert sha(p) == h, p
        verified[p] = h
    for p in ['Builds/DA04/DA04-Review.zip'] + [p for p,h in inputs if 'Review' in p]:
        with zipfile.ZipFile(p) as z:
            rows = z.read('SHA256SUMS.txt').decode('utf-8-sig').splitlines()
            hashes = {n:h for h,n in (s.split('  ',1) for s in rows)}
            assert len(hashes) == len(rows) == len(z.namelist())-1
            assert set(hashes)|{'SHA256SUMS.txt'} == set(z.namelist())
            for n,h in hashes.items():
                with z.open(n) as f:
                    assert hashlib.file_digest(f,'sha256').hexdigest() == h,n
            verified[p+' entries'] = len(rows)
            print(p,len(rows),flush=True)
    (out/'verified.json').write_text(json.dumps(verified,indent=2))
    live = snapshot(root)
    (out/'before.json').write_text(json.dumps(live,indent=1))
    (out/'save-hashes.json').write_text(json.dumps(saves()))
    space(4)
    lane.mkdir()
    for d in folders:
        shutil.copytree(root/d,lane/d)
    assert snapshot(lane) == live
    marker.write_text(str(root))


def fixtures():
    # Reuse the audit and map generators, redirecting every write before invocation.
    sys.path.insert(0,str(root/'Tools/DA07'))
    import lane as prior
    prior.out = prior.stage.out = out
    prior.lane = prior.stage.lane = lane
    prior.stage.marker = marker
    prior.ready()
    prior.audit()
    from camera import instrument
    instrument('D13')
    for p in [assets/'Editor/DA06Audit.cs',assets/'Tests/PlayMode/DA07PlayTests.cs']:
        code = p.read_text().replace('DA06.marker','DA08.marker').replace('DA06_OUT','DA08_OUT').replace('DA06_LABEL','DA08_LABEL')
        p.write_text(code,newline='\n')
    for p in src.glob('*.cs'):
        shutil.copyfile(p,assets/'Editor'/p.name)
    test = Path('Assets/_Project/Tests/Game/Presentation/HeroesTabTests.cs')
    code = (root/test).read_text().rstrip()
    assert code.endswith('}')
    (lane/test).write_text(code[:-1]+'\n'+(src/'Menu.inc').read_text()+'\n}\n',newline='\n')


def overlay():
    assert (out/'D13.ids').is_file()
    assert ET.parse(out/'Before.xml').getroot().get('passed') == '6'
    before = json.loads((out/'before.json').read_text())
    payload = {}
    for p,h in inputs:
        if not p.endswith(('Candidate.zip','B-staging.zip')):
            continue
        assert sha(p) == h
        with zipfile.ZipFile(p) as z:
            for n in z.namelist():
                assert n.startswith('Assets/_Project/') and n in before
                assert (lane/n).resolve().is_relative_to(assets)
                if n not in payload:
                    assert sha(lane/n) == before[n], n
                payload[n] = z.read(n)
    assert len(payload) == 17
    for n,b in payload.items():
        (lane/n).write_bytes(b)
    (out/'overlay.json').write_text(json.dumps({n:[before[n],sha(lane/n)] for n in payload},indent=2))


def run(mode,label,*filters,capture=False):
    assert re.fullmatch('[a-zA-Z0-9]+',label)
    assert not (out/(label+'.log')).exists() and not (out/label).exists()
    assert saves() == json.loads((out/'save-hashes.json').read_text())
    ordinary = re.fullmatch('(Visual|Focus|Full|Campaign|Persistence|Isolated|Retry)(Final|Integrated|Control)',label)
    # These four suites use a warm library and no image output. Largest previous
    # XML was 7 MiB and the largest log 18 MiB. Keep a separate reserve for Unity.
    space(3 if not (lane/'Library').exists() else 1.15 if 'DA07PlayTests' in filters else
          .20 if ordinary else .22 if label.startswith('Effects') else .43)
    env = {k:v for k,v in os.environ.items() if not k.startswith(('DA0','SOULVAIL_CAPTURE'))}
    if not ordinary:
        env.update(DA08_OUT=str(out),DA08_LABEL=label)
    if capture:
        dest=out/(label+'Gallery')
        assert dest.resolve()==dest and not dest.exists() and mode=='PlayMode'
        env.update(SOULVAIL_CAPTURE=str(dest))
    flags = ['-executeMethod',mode,'-quit']
    xml = out/(label+'.xml')
    if mode in ('PlayMode','EditMode'):
        flags = ['-runTests','-testPlatform',mode,'-testResults',xml]
        if filters:
            flags += ['-testFilter',';'.join(filters)]
    start = datetime.datetime.now(datetime.UTC)
    (out/(label+'.utc')).write_text(start.isoformat())
    unity = 'C:/Program Files/Unity/Hub/Editor/6000.3.23f1/Editor/Unity.exe'
    if ordinary:
        parked=out/(label+'.marker')
        assert not parked.exists() and marker.read_text()==str(root) and not capture
        assert all(not (lane/('DA0'+str(n)+'.marker')).exists() for n in range(4,8))
        marker.rename(parked)
    try:
        rc = subprocess.call([unity,'-batchmode','-forgetProjectPath','-projectPath',lane,
                              '-logFile',out/(label+'.log'),*flags],env=env,creationflags=subprocess.CREATE_NO_WINDOW)
    finally:
        if ordinary:
            assert parked.read_text()==str(root) and not marker.exists()
            parked.rename(marker)
    assert not (save/'PlayModeShelter').exists() and saves() == json.loads((out/'save-hashes.json').read_text())
    if xml.exists():
        r = ET.parse(xml).getroot()
        assert datetime.datetime.fromisoformat(r.get('start-time')).replace(tzinfo=datetime.UTC) > start
        print(label,r.attrib)
        for t in r.iter('test-case'):
            if t.get('result') in ('Failed','Inconclusive'):
                print(t.get('fullname'),t.get('result'))
    sys.exit(rc)


if __name__ == '__main__':
    cmd,*args = sys.argv[1:]
    if cmd == 'prepare':
        prepare()
    assert marker.read_text() == str(root)
    if cmd == 'overlay':
        overlay()
    elif cmd in ('prepare','fixtures'):
        fixtures()
        if cmd == 'prepare':
            run('DA06Audit.Run','D13')
    else:
        run(cmd,*args)
