"""Lossless RGB delta capture. Preserve the hash of each Unity encoding before packing it."""
from lane import *
from PIL import Image
import numpy as np
import io,csv,time,zlib

def pixels(b):
    with Image.open(io.BytesIO(b)) as im:
        assert im.mode=='RGB'
        return np.asarray(im)

class Frames:
    def __init__(self,label,reference):
        self.dest=out/label
        self.ref=reference
        self.z=zipfile.ZipFile(next(iter(inputs)))
        self.lookup=json.loads(self.z.read('FrameMap.json'))
        self.index=self.dest/'pixels.csv'
        self.done={}
        if self.index.exists():
            with self.index.open() as f:
                self.done={r[0]:r[1:] for r in csv.reader(f)}
    def base(self,n):
        path=self.ref+'/'+n
        src,shape,h,rgb=self.lookup[path]
        a=pixels(self.z.read(src))
        assert list(a.shape)==shape
        raw=a+np.frombuffer(self.z.read(path+'.rgb'),np.uint8).reshape(shape)
        assert digest(raw.tobytes())==rgb
        return raw
    def load(self,n):
        if n not in self.done:
            return pixels((self.dest/n).read_bytes())
        ref,png,rgb=self.done[n]
        assert ref==self.ref
        data=self.base(n)
        d=self.dest/(n+'.z')
        if d.exists():
            data=data+np.frombuffer(zlib.decompress(d.read_bytes()),np.uint8).reshape(data.shape)
        assert digest(data.tobytes())==rgb
        return data
    def pack(self,stop):
        while True:
            final=stop.is_set()
            pending=[p for p in self.dest.glob('*.png') if p.name not in self.done and self.ref+'/'+p.name in self.lookup]
            for p in pending:
                if not final and time.time()-p.stat().st_mtime<1:continue
                n=p.name
                b=p.read_bytes()
                a=pixels(b)
                png=digest(b)
                rgb=digest(a.tobytes())
                if rgb!=self.lookup[self.ref+'/'+n][-1]:
                    d=p.with_suffix('.png.z')
                    with d.open('xb') as f:
                        f.write(zlib.compress((a-self.base(n)).tobytes(),2))
                self.done[n]=[self.ref,png,rgb]
                assert np.array_equal(self.load(n),a)
                with self.index.open('a',newline='') as f:
                    csv.writer(f).writerow([n,*self.done[n]])
                assert p.resolve()==p and p.parent==self.dest and p.stat().st_nlink==1 and sha(p)==png
                p.unlink()  # only this verified DA09 staging PNG
            if final:break
            stop.wait(.4)
        print(self.dest,len(self.done),'verified RGB frames',flush=True)

if __name__=='__main__':
    folder,name=sys.argv[1:]
    assert folder.isalnum() and Path(name).name==name and name.endswith('.png')
    with (out/folder/'pixels.csv').open() as f:
        ref=next(csv.reader(f))[1]
    a=Frames(folder,ref).load(name)
    space('recover',20)
    p=out/(folder+'-'+name)
    with p.open('xb') as f:Image.fromarray(a).save(f,format='PNG')
    assert np.array_equal(pixels(p.read_bytes()),a)
