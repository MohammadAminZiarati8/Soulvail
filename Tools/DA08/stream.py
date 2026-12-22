"""Bounded memory WebP assembly. Each pair uses the same encoded frames."""
from media import gallery,Image
from io import BytesIO
import shutil
class Pair:
    def __init__(self):
        self.items=[]
        self.size=None

    def append(self,im):
        if not self.size:
            self.size=im.size
        assert im.size==self.size
        b=BytesIO()
        im.save(b,format='WEBP',quality=92,method=3)
        data=b.getvalue()
        assert data[12:16]==b'VP8 '
        self.items.append(data[12:])

def movie(name,frames,ms):
    assert __debug__ and name.replace('-','').isalnum() and frames.items
    p=gallery/(name+'.webp')
    assert p.resolve()==p and not p.exists()
    assert shutil.disk_usage(gallery).free>sum(map(len,frames.items))+60*2**20
    def u(n,size=3):
        return n.to_bytes(size,'little')
    def chunk(key,b):
        return key+u(len(b),4)+b+bytes(len(b)%2)
    w,h=frames.size
    dimensions=u(w-1)+u(h-1)
    with p.open('xb') as f:
        f.write(b'RIFF'+bytes(4)+b'WEBP')
        f.write(chunk(b'VP8X',u(2,4)+dimensions))
        f.write(chunk(b'ANIM',bytes(6)))
        for frame in frames.items:
            f.write(chunk(b'ANMF',bytes(6)+dimensions+u(ms)+bytes([2])+frame))
        n=f.tell()-8
        f.seek(4)
        f.write(u(n,4))
    with Image.open(p) as im:
        assert im.n_frames==len(frames.items)
        for i in range(im.n_frames):
            im.seek(i)
            im.load()
            assert im.info['duration']==ms
        print(name,im.n_frames,im.n_frames*ms,p.stat().st_size,flush=True)
