"""Create the self-contained evidence ZIP. Verify every archived byte from disk."""
from review import root,out,lane,src,marker,space,saves,sha
from pathlib import Path
import hashlib,sys,zipfile,io,json,re
from PIL import Image
import decode
assert marker.read_text()==str(root) and saves()==json.loads((out/'save-hashes.json').read_text())
dest=out/'DA08-Complete.zip'
assert dest.resolve()==dest
media=('.png','.jpg','.webp','.zip','.fbx','.blend')
def files():
    for d in sorted(out.iterdir()):
        if d==lane or d.name in ('Delivery','Recovery','DA08-Review.zip','DA08-Complete.zip','DA08-Complete.sha256',
                               'DA08-Complete-manifest.txt','SHA256SUMS.txt'):
            continue
        for p in (sorted(d.rglob('*')) if d.is_dir() else [d]):
            if not p.is_file():
                continue
            assert p.resolve()==p and p.is_relative_to(out)
            if p.suffix.lower() in ('.png','.jpg') and d.name in ('LiveStage','Compare','EffectsD13','EffectsDA07',
                    'EffectsStage2','EffectsFinal','EffectsFinalGallery'):
                if d.name not in ('EffectsStage2','EffectsFinal') or not p.name.endswith('-t496.png'):
                    continue
            yield p.relative_to(out).as_posix(),p
    for p in sorted(src.iterdir()):
        if p.is_file():
            yield 'Tools/DA08/'+p.name,p
    for name in ['Dervish-Implementation.md','Dervish-D13-Verification.md']:
        yield 'Docs/plan/'+name,root/'Docs/plan'/name
    for hero in ('Ranger','Beastmaster'):
        file='Portrait_'+hero+'.png'
        yield 'Reference/'+file,root/'Assets/_Project/Art/UI/Heroes'/file
    for name in ('DA04-Grip-l','DA04-Grip-r','DA04-Controls','DA04-Capsule','DA04-Native-1080','DA04-Native-1920','DA04-Native-1280'):
        p=root/('art/Dervish/Review/'+name+'.png')
        if p.exists():
            yield 'Reference/'+p.name,p
    for p in sorted((root/'art/Dervish/Review').glob('DA08-*')):
        yield 'art/Dervish/Review/'+p.name,p
    yield 'Inputs/DA08-Prompt.txt',root/'Builds/DA07/DA08-Prompt.txt'
    yield 'README.md',src/'README.md'


def verify():
    with zipfile.ZipFile(dest) as z:
        lines=z.read('SHA256SUMS.txt').decode().splitlines()
        records={n:h for h,n in (s.split('  ',1) for s in lines)}
        assert len(records)==len(lines)==len(z.namelist())-1
        assert set(records)|{'SHA256SUMS.txt'}==set(z.namelist())
        timing={}
        count=0
        for n,h in records.items():
            assert '..' not in Path(n).parts and not Path(n).is_absolute()
            with z.open(n) as f:
                assert hashlib.file_digest(f,'sha256').hexdigest()==h,n
            if n.lower().endswith(('.png','.jpg','.webp')):
                with Image.open(io.BytesIO(z.read(n))) as im:
                    count+=1
                    if n.endswith('.webp'):
                        total=0
                        for i in range(im.n_frames):
                            im.seek(i)
                            im.load()
                            total+=im.info['duration']
                        stem=Path(n).stem
                        ms=dict(Run=17280,Turn=3200,Waves=1280,Jungle=6440,Sunscar=6440,Defeat=8800)
                        assert total==ms[stem.split('-')[0]]*(4 if stem.endswith('-quarter') else 1),(n,total)
                        timing[n]=[im.n_frames,total]
                    else:
                        im.load()
        decode.verify(z)
        print('Read back',len(records),'members and manifest.',count,'media.',timing,flush=True)
        assert len(timing)==12
        if not (out/'DA08-Complete-manifest.txt').exists():
            (out/'DA08-Complete-manifest.txt').write_bytes(z.read('SHA256SUMS.txt'))
        assert (out/'DA08-Complete-manifest.txt').read_bytes()==z.read('SHA256SUMS.txt')
    line=sha(dest)+'  '+dest.name+'\n'
    if not dest.with_suffix('.sha256').exists():
        dest.with_suffix('.sha256').write_text(line)
    assert dest.with_suffix('.sha256').read_text()==line
    print(line,flush=True)


if __name__=='__main__':
    items=list(files())
    assert len(items)==len(dict(items)) and len(items)>9000
    def reference(n,p):
        if 'originals' in sys.argv:
            return None
        if p.suffix!='.png' or '/' not in n:
            return None
        top,sub=n.split('/',1)
        if top in ('Before','After','EffectsCleanD13','EffectsCleanDA07','EffectsIntegrated'):
            key='EffectsFixed/'+sub
        elif top in ('EffectsLineDA07','EffectsLineD13','EffectsLineIntegrated','EffectsLineFinal'):
            key='EffectsLineFixed/'+sub
        elif top in ('MenuD13','MenuB','MenuIntegrated'):
            key='MenuFinal/'+sub
        else:
            return None
        return key if (out/key).is_file() else None
    size=sum(p.stat().st_size if reference(n,p) is None else 0 for n,p in items)
    print(len(items),size,flush=True)
    if 'write' in sys.argv:
        space(size/2**30+.25)
        checks=[]
        frames={}
        with zipfile.ZipFile(dest,'x',allowZip64=True) as z:
            for n,p in items:
                ref=reference(n,p)
                if ref:
                    delta,index=decode.encode(p.read_bytes(),(out/ref).read_bytes())
                    frames[n]=[ref,*index]
                    checks.append(decode.digest(delta)+'  '+n+'.rgb\n')
                    z.writestr(n+'.rgb',delta,compress_type=zipfile.ZIP_DEFLATED,compresslevel=3)
                    continue
                checks.append(sha(p)+'  '+n+'\n')
                z.write(p,n,compress_type=zipfile.ZIP_STORED if p.suffix.lower() in media else zipfile.ZIP_DEFLATED,compresslevel=2)
            index=json.dumps(frames,indent=1).encode()
            checks.append(decode.digest(index)+'  FrameMap.json\n')
            z.writestr('FrameMap.json',index,compress_type=zipfile.ZIP_DEFLATED)
            z.writestr('SHA256SUMS.txt',''.join(checks).encode(),compress_type=zipfile.ZIP_DEFLATED)
        print(dest.stat().st_size,'bytes',flush=True)
    if 'write' in sys.argv or 'verify' in sys.argv:
        verify()
