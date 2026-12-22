"""Run from main with python -B. Each batch job owns its log and output name."""
from pathlib import Path
import ctypes,datetime,hashlib,os,json,re,shutil,subprocess,sys,zipfile
import xml.etree.ElementTree as ET

root=Path.cwd()
src=root/'Tools/DA09'
old=root/'Builds/DA08'
out=root/'Builds/DA09'
lane=out/'Project'
assets=lane/'Assets/_Project'
save=Path.home()/'AppData/LocalLow/Soulvail/Soulvail'
head='0b228f62870f5a52aea4c74131bdc0d981858ff3'
unity=Path('C:/Program Files/Unity/Hub/Editor/6000.3.23f1/Editor/Unity.exe')
inputs={old/'DA08-Complete.zip':'63a63cff83573b38f852241729e21c20960eb74ed9fc7e6af46d1ab5315b6968',
        old/'D13-backup.zip':'f6607eef2d76a6cdbef2666e257b32ac5a5e119e1d538c52f6d5502367b38e51',
        old/'DA08-final-staged.zip':'f71d92b32bb421238f78c140b159d864dcb25e43262cfdfa9f7cdb4667f7f326',
        root/'Docs/plan/Dervish-Baseline.csv':'856c28ce5f72ada7d657db870a9c9f5f3dd24223ecd5877cba522a54646f4ae4'}
def git(*args):
    return subprocess.check_output(['git',*args])
assert __debug__ and src==Path(__file__).resolve().parent and lane.resolve()==lane
assert git('branch','--show-current').strip()==b'main' and git('rev-parse','HEAD').decode().strip()==head
def sha(p):
    with p.open('rb') as f:
        return hashlib.file_digest(f,'sha256').hexdigest()
def digest(b):
    return hashlib.sha256(b).hexdigest()
def utc():
    return datetime.datetime.now(datetime.UTC)
def space(label,minimum):
    info=(ctypes.c_ulonglong*16)()
    assert ctypes.windll.kernel32.GetDiskSpaceInformationW(root.anchor,ctypes.byref(info))==0
    free=min(shutil.disk_usage(root).free,info[4]*(info[11]>>32)*(info[11]&0xffffffff))
    print(label,free>>20,'MiB available',flush=True)
    if out.exists():
        with (out/'space.csv').open('a') as f:
            print(utc().isoformat(),label,free,*list(info)[:12],sep=',',file=f)
    assert free>minimum*2**20
def write(name,data):
    with (out/name).open('x') as f:
        json.dump(data,f,indent=1)
def read(name):
    return json.loads((out/name).read_text())
def snapshot(base,dirs):
    return {p.relative_to(base).as_posix():sha(p) for d in dirs for p in (base/d).rglob('*') if p.is_file()}
def saves():
    assert not (save/'PlayModeShelter').exists()
    return {p.name:sha(p) for p in save.glob('*.json')}
def verify():
    assert not lane.exists()
    space('preflight',1700)
    out.mkdir()
    space('start',1700)
    assert all(sha(k)==v for k,v in inputs.items())
    write('inputs.json',{str(k):v for k,v in inputs.items()})
    write('saves.json',saves())
    write('before.json',snapshot(root,['Assets','Packages','ProjectSettings','art','Docs','Tools']))
    with zipfile.ZipFile(next(iter(inputs))) as z:
        lines=z.read('SHA256SUMS.txt').decode().splitlines()
        records={n:h for h,n in (s.split('  ',1) for s in lines)}
        assert len(records)==len(lines)==len(z.namelist())-1
        assert set(records)|{'SHA256SUMS.txt'}==set(z.namelist())
        for n in ('integration.json','rollback-final.json','IntegratedHarness.zip'):
            assert sha(old/n)==records[n]
        ledger=json.loads(z.read('integration.json'))
        assert ledger['files']==json.loads(z.read('rollback-final.json'))['files']
        frames=json.loads(z.read('FrameMap.json'))
        assert all(k+'.rgb' in records and r[0] in records for k,r in frames.items())
        write('archive.json',dict(entries=len(records),frames=len(frames),results=z.read('Results/results.csv').decode()))
    rows={}
    for i,(tag,rev) in enumerate([('before','faf6c4f9'),('after',head)]):
        with zipfile.ZipFile(list(inputs)[i+1]) as z:
            assert len(z.namelist())==32 and set(z.namelist())==set(ledger['files'])
            for n in z.namelist():
                assert n.startswith('Assets/_Project/') and (lane/n).resolve().is_relative_to(assets)
                b=z.read(n)
                assert digest(b)==ledger['files'][n][tag]
                g=git('cat-file','blob',rev+':'+n)
                kind='raw'
                if g.startswith(b'version https://git-lfs'):
                    kind='LFS'
                    assert ('oid sha256:'+digest(b)+'\nsize '+str(len(b))).encode() in g
                elif b!=g:
                    assert b.replace(b'\r\n',b'\n')==g.replace(b'\r\n',b'\n'),n
                    kind='EOL'
                if i:
                    assert (root/n).read_bytes()==b,n
                rows.setdefault(n,{})[tag]=[digest(b),kind,digest(g),b.count(b'\r\n')]
    changed={n for n,r in rows.items() if r['before'][0]!=r['after'][0]}
    assert len(changed)==16 and changed==set(git('diff','--name-only','faf6c4f9',head,'--','Assets','Packages','ProjectSettings').decode().splitlines())
    write('payload.json',rows)
def check_archive():
    with zipfile.ZipFile(next(iter(inputs))) as z:
        for line in z.read('SHA256SUMS.txt').decode().splitlines():
            h,n=line.split('  ',1)
            with z.open(n) as f:
                assert hashlib.file_digest(f,'sha256').hexdigest()==h,n
    write('verified.json',read('archive.json'))
def prepare():
    assert not lane.exists()
    space('copy',1650)
    rows=read('payload.json')
    lane.mkdir()
    subprocess.run(['compact.exe','/C',lane],check=True)
    (lane/'Library').mkdir()
    subprocess.run(['compact.exe','/U',lane/'Library'],check=True)
    for d in ['Assets','Packages','ProjectSettings','Docs','Tools']:
        def copy(a,b):
            if str(a).endswith('.glb') and d=='Tools':
                return os.link(a,b)
            return shutil.copy2(a,b)
        shutil.copytree(root/d,lane/d,copy_function=copy,ignore=shutil.ignore_patterns('DA09','__pycache__'))
    subprocess.run(['compact.exe','/U',lane],check=True)
    with zipfile.ZipFile(old/'D13-backup.zip') as z:
        for n,r in rows.items():
            assert sha(lane/n)==r['after'][0]
            (lane/n).write_bytes(z.read(n))
            assert sha(lane/n)==r['before'][0]
    # Share immutable UPM dependency payloads only. Independent manifests, imports, settings and source.
    cache='Library/PackageCache'
    hashes=snapshot(root,[cache])
    write('cache.json',hashes)
    for n,h in hashes.items():
        p=root/n
        q=lane/n
        q.parent.mkdir(exist_ok=True,parents=True)
        if p.stat().st_size>=65536 and p.suffix.lower() not in ('.json','.meta','.cs','.asmdef'):
            os.link(p,q)
        else:
            shutil.copy2(p,q)
    assert snapshot(lane,[cache])==hashes
    assert not any(p.read_bytes().startswith(b'version https://git-lfs') for p in (lane/'Assets').rglob('*') if p.is_file() and p.stat().st_size<256)
    (lane/'DA09.owner').write_text(str(root))
    space('copied',950)
def ready():
    assert (lane/'DA09.owner').read_text()==str(root) and saves()==read('saves.json')
    assert not (lane/'Temp/UnityLockfile').exists()
def run(label,mode,*filters,envextra=None,minimum=300,platform=None):
    ready()
    space(label,minimum)
    assert label.isalnum() and not any(out.glob(label+'.*'))
    xml=out/(label+'.xml')
    env={k:v for k,v in os.environ.items() if not k.startswith(('DA0','SOULVAIL_CAPTURE'))}
    tmp=out/'Scratch'/label
    tmp.mkdir(parents=True)
    env.update(TEMP=str(tmp),TMP=str(tmp))
    env.update(envextra or {})
    args=[str(unity),'-batchmode','-forgetProjectPath','-projectPath',str(lane),'-logFile',str(out/(label+'.log'))]
    if platform:
        args+=['-buildTarget',platform]
    if mode in ('EditMode','PlayMode'):
        args+=['-runTests','-testPlatform',mode,'-testResults',str(xml)]
        if filters:
            args+=['-testFilter',';'.join(filters)]
    else:
        args+=['-executeMethod',mode,'-quit']
    start=utc()
    write(label+'.json',dict(start=start.isoformat(),args=args,env=envextra))
    rc=subprocess.call(args,env=env,creationflags=subprocess.CREATE_NO_WINDOW)
    ready()
    space(label+'End',100)
    if mode in ('EditMode','PlayMode'):
        r=ET.parse(xml).getroot()
        assert datetime.datetime.fromisoformat(r.get('start-time')).replace(tzinfo=datetime.UTC)>start and int(r.get('total'))
        print(label,r.attrib,flush=True)
        assert rc in (0,2)
    else:
        assert rc==0
if __name__=='__main__':
    cmd,*args=sys.argv[1:]
    if cmd=='init':
        verify()
    elif cmd=='cache':
        prepare()
    elif cmd=='verify':
        check_archive()
    else:
        run(cmd,*args)
