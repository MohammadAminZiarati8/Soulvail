"""Write a verified DA08 review archive. Frame pixels use the pinned DA07 dictionary."""
from review import root,src,out,lane,sha,space,saves,marker
import hashlib,io,zipfile,json,sys

assert marker.read_text()==str(root)
assert saves()==json.loads((out/'save-hashes.json').read_text())
dest=out/'Frames.zip'
assert dest.resolve()==dest and dest.exists() and not (out/'DA08-Review.zip').exists()
members={}
inventory={}
with zipfile.ZipFile(out/'Frames.zip') as frames:
    encoded=json.loads(frames.read('frames.json'))
    assert len(encoded)==4268
    for n,r in encoded.items():
        assert sha(out/n)==r[2],n
for d in out.iterdir():
    if d==lane or d==dest or d.name in ('SHA256SUMS.txt','pixels.txt'):
        continue
    for p in (d.rglob('*') if d.is_dir() else [d]):
        if not p.is_file():
            continue
        n=p.relative_to(out).as_posix()
        assert p.resolve()==p
        inventory[n]=sha(p)
        if n in encoded:
            continue
        if d.name in ('Compare','LiveStage') and p.suffix=='.png':
            continue
        if d.name=='Geometry' and p.suffix=='.csv' and p.name!='matched.csv':
            # Computed and verified byte-exact against DA07, indexed in Geometry/matched.csv.
            continue
        if d.name=='A' and p.name=='A_Dervish.fbx':
            assert sha(p)==sha(out/'B'/p.name)
            continue
        members[n]=p
for p in src.iterdir():
    if p.is_file():
        members['Tools/DA08/'+p.name]=p
for tag in ('Editor/DA06Audit','Editor/DA08Stage','Tests/PlayMode/DA07PlayTests',
            'Tests/PlayMode/DA08Trace','Tests/Game/Views/DA08Replay'):
    members['Harness/'+tag+'.cs']=lane/'Assets/_Project'/(tag+'.cs')
for n in ('Dervish','Ranger','Beastmaster'):
    p=root/'Assets/_Project/Art/UI/Heroes'/('Portrait_'+n+'.png')
    members['Reference/'+p.name]=p
members['Docs/plan/Dervish-Implementation.md']=root/'Docs/plan/Dervish-Implementation.md'
members['README.md']=src/'README.md'
members['Inputs/DA08-Prompt.txt']=root/'Builds/DA07/DA08-Prompt.txt'
for name in ('1280-owned-en-0','1280-locked-pseudo-0'):
    members['Examples/'+name+'.png']=out/'MenuApproved'/(name+'.png')
for name in ('mode.sunscar-1920-t496.png','mode.sunscar-1920-Twin_Slash_A-12.png'):
    for tag in ('Before','After'):
        members['Examples/'+tag+'/'+name]=out/tag/name

def build():
    # Keep every original local ZIP record. Plan the full append in RAM first.
    original=dest.read_bytes()
    buffer=io.BytesIO(original)
    with zipfile.ZipFile(buffer,'a',zipfile.ZIP_DEFLATED,compresslevel=6) as z:
        start=z.start_dir
        assert 'DA08-SHA256SUMS.txt' not in z.NameToInfo
        manifest={n:hashlib.sha256(z.read(n)).hexdigest() for n in z.namelist()}
        assert not manifest.keys() & members.keys()
        def add(n,b):
            manifest[n]=hashlib.sha256(b).hexdigest()
            z.writestr(n,b)
        add('Originals.json',json.dumps(inventory,indent=1,sort_keys=True).encode())
        for n,p in sorted(members.items()):
            assert p.resolve()==p and p.is_file(),n
            data=p.read_bytes()
            if p.suffix in ('.png','.webp','.zip'):
                z.writestr(n,data,compress_type=zipfile.ZIP_STORED)
                manifest[n]=hashlib.sha256(data).hexdigest()
            else:
                add(n,data)
        sums=''.join(f'{h}  {n}\n' for n,h in sorted(manifest.items())).encode()
        z.writestr('DA08-SHA256SUMS.txt',sums)
    print(len(manifest),'entries',buffer.tell(),'bytes',flush=True)
    assert original[:start]==buffer.getbuffer()[:start]
    space((buffer.tell()-len(original))/2**30+.065)
    if 'write' not in sys.argv:
        return
    assert (out/'pixels.txt').read_text().find('4268 images decoded and verified')>=0
    with zipfile.ZipFile(buffer) as z:
        assert z.testzip() is None
    assert dest.read_bytes()==original
    with dest.open('r+b') as f:
        f.seek(start)
        f.write(buffer.getbuffer()[start:])
    with zipfile.ZipFile(dest) as z:
        assert len(z.namelist())==len(manifest)+1 and z.read('DA08-SHA256SUMS.txt')==sums
        for n,h in manifest.items():
            with z.open(n) as stream:
                assert hashlib.file_digest(stream,'sha256').hexdigest()==h,n
    (out/'SHA256SUMS.txt').write_bytes(sums)
    digest=sha(dest)
    (out/'DA08-Review.sha256').write_text(f'{digest}  DA08-Review.zip\n')
    print(len(manifest),'entries plus manifest verified',digest,dest.stat().st_size)


build()
