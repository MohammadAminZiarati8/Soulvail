"""Read back every included member. Caches, scratch and live save files are never evidence."""
from lane import *
from PIL import Image
import csv,io
from rgb import readback
target=out/'DA09-Review.zip'
expected='43b67325a06f1b17c1254286ec35592254134be4084c8e84bdd320a87c6a92bd'
def members():
    for folder in sorted(out.iterdir()):
        if folder in (lane,out/'Scratch'):continue
        for p in sorted(folder.rglob('*')) if folder.is_dir() else [folder]:
            if not p.is_file():continue
            rel=p.relative_to(out)
            if rel.name in ('FrameData.zip','DA09-Review.zip','DA09-Review.sha256','SHA256SUMS.txt','readback.json') and len(rel.parts)==1:continue
            assert p.resolve()==p and p.is_relative_to(out)
            yield rel.as_posix(),p
    for p in sorted((lane/'Builds/Android').rglob('*')):
        if not p.is_file():continue
        assert p.resolve()==p and p.is_relative_to(lane)
        yield 'InterruptedAndroid/'+p.relative_to(lane/'Builds/Android').as_posix(),p
    for p in [root/'Builds/DA04/D04.ids',root/'Builds/DA07/Ground/Unity/floor.csv']:
        yield 'References/'+p.name,p
    for p in [*sorted(src.iterdir()),*sorted((root/'art/Dervish/Review').glob('DA09-*')),
              *(root/('Docs/plan/Dervish-'+n) for n in ('Implementation.md','DA09-Verification.md','Baseline.csv')),
              *[root/n for n in git('diff','--name-only','--','Assets').decode().splitlines()]]:
        if p.is_file():yield p.relative_to(root).as_posix(),p
def verify():
    with zipfile.ZipFile(target) as z:
        companion=out/'FrameData.zip'
        assert z.read('FrameData.sha256')==(out/'FrameData.sha256').read_bytes()
        assert z.read('FrameData.sha256').decode().split()==[expected,companion.name] and sha(companion)==expected
        assert z.read('SHA256SUMS.txt')==(out/'SHA256SUMS.txt').read_bytes()
        records=z.read('SHA256SUMS.txt').decode().splitlines()
        index={n:h for h,n in (s.split('  ',1) for s in records)}
        assert len(records)==len(index)==len(z.namelist())-1 and set(index)|{'SHA256SUMS.txt'}==set(z.namelist())
        timing={}
        decoded={}
        playback={}
        for n,h in index.items():
            assert not Path(n).is_absolute() and '..' not in Path(n).parts
            with z.open(n) as f:
                assert hashlib.file_digest(f,'sha256').hexdigest()==h,n
            if n.lower().endswith(('.png','.jpg','.jpeg','.webp')):
                ext=Path(n).suffix.lower()
                decoded[ext]=decoded.get(ext,0)+1
                if ext=='.png':
                    with Image.open(io.BytesIO(z.read(n))) as im:im.verify()
                with Image.open(io.BytesIO(z.read(n))) as im:
                    im.load()
                    if n.endswith('.webp'):
                        total=0
                        pixels=hashlib.sha256()
                        for i in range(im.n_frames):
                            im.seek(i)
                            im.load()
                            assert im.info['duration']==(160 if '-quarter' in n else 40)
                            pixels.update(im.convert('RGB').tobytes())
                            total+=im.info['duration']
                        assert im.n_frames==dict(Dance=161,Warnings=32,Defeat=55)[Path(n).stem.split('-')[0]]
                        assert total==im.n_frames*(160 if '-quarter' in n else 40)
                        timing[n]=[im.n_frames,total]
                        playback[n]=pixels.hexdigest()
        assert len(timing)==6
        for clip in ('Dance','Warnings','Defeat'):
            assert playback[f'Review/{clip}.webp']==playback[f'Review/{clip}-quarter.webp']
        with zipfile.ZipFile(companion) as raw:
            frames=json.loads(raw.read('Frames.json'))
            checks={n.split('/')[0]+'/'+r[0]:r[-1] for n in index if n.endswith('/pixels.csv')
                    for r in csv.reader(io.StringIO(z.read(n).decode()))}
            assert checks=={n:r[-1] for n,r in frames.items()}
            count=len(raw.namelist())
        readback(companion)
        print(len(index),'read back',timing)
        return dict(members=len(index)+1,hashedPayloads=len(index),decoded=decoded,timing=timing,
                    playbackRGB=playback,sha256=sha(target),manifest=sha(out/'SHA256SUMS.txt'),
                    companion=dict(members=count,decodedRGB=len(frames),sha256=expected))
if __name__=='__main__':
    ready()
    if sys.argv[1:]==['write']:
        assert not any(p.exists() for p in [target,target.with_suffix('.sha256'),out/'readback.json',out/'SHA256SUMS.txt'])
        space('package',180)
        items=list(members())
        assert len(dict(items))==len(items)
        size=sum(p.stat().st_size for _,p in items)
        print('Raw',size,'available',shutil.disk_usage(out).free,flush=True)
        assert shutil.disk_usage(out).free>size+256*2**20
        checks=[]
        with zipfile.ZipFile(target,'x',zipfile.ZIP_DEFLATED,compresslevel=5) as z:
            for n,p in items:
                assert shutil.disk_usage(out).free>100*2**20+p.stat().st_size
                checks.append(sha(p)+'  '+n+'\n')
                z.write(p,n)
            manifest=''.join(checks).encode()
            z.writestr('SHA256SUMS.txt',manifest)
            (out/'SHA256SUMS.txt').write_bytes(manifest)
        result=verify()
        write('readback.json',result)
        with target.with_suffix('.sha256').open('x') as f:print(result['sha256']+'  '+target.name,file=f)
        print(result['sha256'])
    else:
        assert verify()==read('readback.json')
        assert target.with_suffix('.sha256').read_text().split()==[sha(target),target.name]
