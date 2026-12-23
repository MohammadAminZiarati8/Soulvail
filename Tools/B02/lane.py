"""Private, compressed Unity project. Run from repository root with python -B."""
from pathlib import Path
import ctypes,datetime,hashlib,os,json,shutil,subprocess,sys,zipfile
import xml.etree.ElementTree as ET

root=Path.cwd()
src=root/'Tools/B02'
out=root/'Builds/B02'
lane=out/'Project'
assets=lane/'Assets/_Project'
prior=root/'Builds/DA09'
save=Path.home()/'AppData/LocalLow/Soulvail/Soulvail'
unity=Path('C:/Program Files/Unity/Hub/Editor/6000.3.23f1/Editor/Unity.exe')
assert __debug__ and src==Path(__file__).resolve().parent and lane.resolve()==lane
assert subprocess.check_output(['git','branch','--show-current']).strip()==b'main'

def sha(p):
    with p.open('rb') as f:
        return hashlib.file_digest(f,'sha256').hexdigest()

def utc():
    return datetime.datetime.now(datetime.UTC)

def space(label,minimum):
    info=(ctypes.c_ulonglong*16)()
    assert ctypes.windll.kernel32.GetDiskSpaceInformationW(root.anchor,ctypes.byref(info))==0
    free=min(shutil.disk_usage(root).free,info[4]*(info[11]>>32)*(info[11]&0xffffffff))
    print(label,free>>20,'MiB available',flush=True)
    with (out/'space.csv').open('a') as f:
        print(utc().isoformat(),label,free,*list(info)[:12],sep=',',file=f)
    assert free>minimum*2**20

def write(name,data):
    with (out/name).open('x') as f:
        json.dump(data,f,indent=1)

def read(name):
    return json.loads((out/name).read_text())

def saves():
    assert not (save/'PlayModeShelter').exists()
    return {p.name:sha(p) for p in save.glob('*.json')}

def ready():
    assert (lane/'B02.owner').read_text()==str(root) and saves()==read('saves.json')
    assert not (lane/'Temp/UnityLockfile').exists() and not (root/'Temp/UnityLockfile').exists()

def init():
    out.mkdir(exist_ok=True)
    subprocess.run(["compact.exe","/U",out],check=True)
    space('init',1050)
    assert not lane.exists()
    write('saves.json',saves())
    lane.mkdir()
    subprocess.run(['compact.exe','/U',lane],check=True)
    for d in ['Assets','Packages','ProjectSettings','Docs']:
        shutil.copytree(root/d,lane/d)
    sources()
    cache()

def sources():
    # The art regression suite checks pinned generator and GLB hashes.
    shutil.copytree(root/'Tools/Blender',lane/'Tools/Blender',
        copy_function=lambda a,b:os.link(a,b) if a.endswith('.glb') else shutil.copy2(a,b),
        ignore=shutil.ignore_patterns('__pycache__'))

def cache():
    space('assets',530)
    def package(a,b):
        p=Path(a)
        if p.stat().st_size>=8192 and p.suffix.lower() not in ('.json','.meta','.cs','.asmdef'):
            return os.link(a,b)
        return shutil.copy2(a,b)
    shutil.copytree(root/'Library/PackageCache',lane/'Library/PackageCache',copy_function=package)
    (lane/'B02.owner').write_text(str(root))
    space('cache',600)

def sync():
    ready()
    for p in (root/'Assets/_Project').rglob('*'):
        if p.is_file():
            q=lane/p.relative_to(root)
            if not q.exists() or sha(q)!=sha(p):
                assert not q.exists() or q.stat().st_nlink==1
                shutil.copyfile(p,q)

def run(label,mode,*filters,envextra=None,minimum=230):
    ready()
    space(label,minimum)
    assert label.isalnum() and not any(out.glob(label+'.*'))
    xml=out/(label+'.xml')
    env={k:v for k,v in os.environ.items() if not k.startswith(('DA0','SOULVAIL_CAPTURE'))}
    tmp=out/'Scratch'/label
    tmp.mkdir(parents=True)
    env.update(TEMP=str(tmp),TMP=str(tmp),B02_LABEL=label,B02_OUT=str(out))
    env.update(envextra or {})
    args=[str(unity),'-batchmode','-forgetProjectPath','-projectPath',str(lane),'-logFile',str(out/(label+'.log'))]
    if label in ('Draws11','Control11'):
        args+=['-force-d3d11']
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
    if cmd=='init':init()
    elif cmd=='cache':cache()
    elif cmd=='sync':sync()
    else:run(cmd,*args)
