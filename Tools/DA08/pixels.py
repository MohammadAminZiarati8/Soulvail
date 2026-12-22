"""Pack or read back pixel-exact DA08 frames using the immutable DA07 archive as a dictionary."""
from pathlib import Path
import numpy as np
from PIL import Image
import zipfile,io,hashlib,sys,json,shutil

root=Path(__file__).resolve().parents[2]
out=root/'Builds/DA08'
base=root/'Builds/DA07/DA07-Review.zip'
archive=out/'Frames.zip'
assert __debug__ and out.resolve()==out and archive.resolve()==archive and root==Path.cwd()
if not archive.exists() and (out/'DA08-Review.zip').is_file():
    archive=out/'DA08-Review.zip'
assert archive.resolve()==archive
with base.open('rb') as f:
    assert hashlib.file_digest(f,'sha256').hexdigest()=='fff3299cb9271c62100524196a5f8b4559391922ac1f405bd70e71576001fe34'


def digest(b):
    return hashlib.sha256(b).hexdigest()


def pixels(data):
    with Image.open(io.BytesIO(data)) as im:
        assert im.mode=='RGB'
        return np.asarray(im)


def encode():
    assert shutil.disk_usage(out).free>250*2**20
    rows={}
    manifest={}
    with zipfile.ZipFile(base) as old,zipfile.ZipFile(archive,'x',zipfile.ZIP_DEFLATED,compresslevel=3) as z:
        def add(n,b):
            assert n not in manifest and shutil.disk_usage(out).free>120*2**20
            z.writestr(n,b)
            manifest[n]=digest(b)
        for tag in ('Before','After','MenuD13','MenuB','MenuApproved'):
            first={}
            for p in sorted((out/tag).glob('*.png')):
                n=tag+'/'+p.name
                b=p.read_bytes()
                h=digest(b)
                image=pixels(b)
                shape=image.shape
                key=(shape,'locked' in n,'pseudo' in n)
                if n in old.NameToInfo:
                    source='DA07/'+n
                    prev=old.read(n)
                elif tag.startswith('Menu') and key in first:
                    source,prev=first[key]
                else:
                    source=''
                    prev=b
                    first[key]=(n,b)
                    add(n,b)
                equal=h==digest(prev)
                if not equal:
                    add(n+'.delta',(image-pixels(prev)).tobytes())
                rows[n]=[source,shape,h,digest(image.tobytes()),equal]
            print(tag,len(rows),z.fp.tell(),flush=True)
        add('frames.json',json.dumps(rows,indent=1).encode())
        z.writestr('SHA256SUMS.txt',''.join(f'{h}  {n}\n' for n,h in manifest.items()))


def verify():
    with zipfile.ZipFile(base) as old,zipfile.ZipFile(archive) as z:
        members={n:h for h,n in (s.split('  ',1) for s in z.read('SHA256SUMS.txt').decode().splitlines())}
        assert len(z.namelist())==len(members)+1 or 'DA08-SHA256SUMS.txt' in z.NameToInfo
        for n,h in members.items():
            assert digest(z.read(n))==h,n
        rows=json.loads(z.read('frames.json'))
        for n,(source,shape,h,expected,equal) in rows.items():
            if source.startswith('DA07/'):
                b=old.read(source[5:])
            else:
                b=z.read(source or n)
            im=pixels(b)
            if equal:
                assert digest(b)==h
            else:
                im=im+np.frombuffer(z.read(n+'.delta'),np.uint8).reshape(shape)
            assert list(im.shape)==shape and digest(im.tobytes())==expected,n
        assert len(rows)==4268
        print(len(rows),'images decoded and verified',len(members),'entries plus manifest',flush=True)


if __name__=='__main__':
    if 'encode' in sys.argv:
        encode()
    verify()
