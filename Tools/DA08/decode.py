"""Verify or recover lossless same-clock RGB frames in DA08-Complete.zip."""
from pathlib import Path
import numpy as np
from PIL import Image
import zipfile,io,hashlib,sys,json,shutil


def digest(b):
    return hashlib.sha256(b).hexdigest()


def pixels(b):
    with Image.open(io.BytesIO(b)) as im:
        assert im.mode=='RGB'
        return np.asarray(im)


def encode(original,reference):
    a=pixels(original)
    b=pixels(reference)
    assert a.shape==b.shape
    return (a-b).tobytes(),[list(a.shape),digest(original),digest(a.tobytes())]


def verify(z,directory=None):
    rows=json.loads(z.read('FrameMap.json'))
    total=0
    for name,(source,shape,h,expected) in rows.items():
        delta=z.read(name+'.rgb')
        a=pixels(z.read(source))
        assert list(a.shape)==shape
        rgb=a+np.frombuffer(delta,np.uint8).reshape(shape)
        assert digest(rgb.tobytes())==expected,name
        if directory:
            dest=directory/name
            assert dest.resolve()==dest and dest.is_relative_to(directory) and not dest.exists()
            dest.parent.mkdir(parents=True,exist_ok=True)
            Image.fromarray(rgb).save(dest)
            assert digest(pixels(dest.read_bytes()).tobytes())==expected
        total+=1
    print('Verified lossless RGB frames',total,flush=True)


if __name__=='__main__':
    root=Path(__file__).resolve().parents[2]
    base=root/'Builds/DA08'
    assert __debug__ and base.resolve()==base
    recover=None
    if sys.argv[1:]==['recover']:
        recover=base/'Recovered'
        assert not recover.exists() and shutil.disk_usage(base).free>4*2**30
    with zipfile.ZipFile(base/'DA08-Complete.zip') as archive:
        verify(archive,recover)
