"""Standalone lossless RGB archive reader. Only writing needs the DA08 frame dictionary."""
import csv,hashlib,io,json,sys,zipfile
from pathlib import Path
from functools import lru_cache
import numpy as np
from PIL import Image

def checksum(b):
    return hashlib.sha256(b).hexdigest()

def create():
    from audit import load,out,space
    space('independentRGB',620)
    target=out/'FrameData.zip'
    bases={}
    index={}
    manifest=[]
    with zipfile.ZipFile(target,'x',zipfile.ZIP_DEFLATED,compresslevel=5) as z:
        def put(name,b):
            manifest.append(checksum(b)+'  '+name+'\n')
            z.writestr(name,b)
        for line in (True,False):
            control=load('D13',line)
            candidate=load('DA09',line)
            assert control.done.keys()==candidate.done.keys()
            for n in sorted(control.done):
                for group in (control,candidate):
                    key=group.dest.name+'/'+n
                    pixels=group.load(n)
                    part=('jungle' in n,pixels.shape,'-air-' in n,'-ground-' in n,line)
                    if group is control:
                        ref,base=bases.setdefault(part,(key,pixels))
                        if ref==key:ref,base='',0
                        old=key,pixels
                    else:
                        ref,base=old
                    digest=checksum(pixels.tobytes())
                    assert digest==group.done[n][-1]
                    index[key]=[ref,pixels.shape,digest]
                    put(key+'.rgb',(pixels-base).tobytes())
                if len(index)%500==0:
                    space('rgb'+str(len(index)),270)
                    print(len(index),target.stat().st_size,flush=True)
        assert len(index)==5376
        put('Frames.json',json.dumps(index).encode())
        z.writestr('SHA256SUMS.txt',''.join(manifest))
    return target

def readback(target,key=None):
    with zipfile.ZipFile(target) as z:
        manifest=z.read('SHA256SUMS.txt').decode().splitlines()
        hashes={n:h for h,n in (s.split('  ',1) for s in manifest)}
        assert len(hashes)==len(manifest)==len(z.namelist())-1
        assert set(hashes)|{'SHA256SUMS.txt'}==set(z.namelist())
        def get(name):
            data=z.read(name)
            assert checksum(data)==hashes[name]
            return data
        index=json.loads(get('Frames.json'))
        assert len(index)==5376 and {n+'.rgb' for n in index}|{'Frames.json'}==set(hashes)
        @lru_cache(maxsize=10)
        def restore(n):
            ref,shape,digest=index[n]
            a=np.frombuffer(get(n+'.rgb'),dtype=np.uint8).reshape(shape)
            if ref:a=a+restore(ref)
            assert checksum(a.tobytes())==digest,n
            return a
        if key:
            with Path(Path(key).name).open('xb') as f:
                Image.fromarray(restore(key)).save(f,format='PNG')
        else:
            for n in index:restore(n)
            print('Decoded and verified',len(index),'RGB frames',flush=True)

if __name__=='__main__':
    assert __debug__
    if sys.argv[1:]==['write']:
        p=create()
        readback(p)
        with p.open('rb') as f:
            h=hashlib.file_digest(f,'sha256').hexdigest()
        with p.with_suffix('.sha256').open('x') as f:f.write(h+'  '+p.name+'\n')
        print(h)
    else:
        readback(*sys.argv[1:])
