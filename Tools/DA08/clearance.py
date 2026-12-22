"""Recompute every DA07 triangle pair from hash-identical DA08 BakeMesh samples."""
from pathlib import Path
import numpy as np
import csv, subprocess, shutil, gzip, hashlib, json

root=Path(__file__).resolve().parents[2]
old=root/'Builds/DA07'
out=root/'Builds/DA08'
target=out/'Geometry'
assert out.resolve()==out and target.resolve()==target and Path.cwd()==root
assert __debug__
target.mkdir(exist_ok=True)
replay=json.loads((out/'verified-replay.json').read_text())
pinned={n:h for h,n in (s.split('  ',1) for s in (old/'SHA256SUMS.txt').read_text().splitlines())}


def sha(p):
    with p.open('rb') as f:
        return hashlib.file_digest(f,'sha256').hexdigest()


def ref(n):
    assert sha(old/n)==pinned[n],n
    return old/n


for run in ('Fine','MotionBake','Ground','Live','Stops','Unity'):
    info=replay[run]
    assert info['raw']==info['reference'] and info['samples']==info['referenceCSV']
    done=target/'matched.csv'
    if done.exists() and run in {row[0] for row in csv.reader(done.open())}:
        assert sha(target/(run+'.csv'))==sha(ref(run+'/Unity/clearance.csv'))
        continue
    assert shutil.disk_usage(out).free>240*2**20
    base=run+'/Unity/'
    code=ref(base+'Clearance.cs').read_text()
    assert code.count('File.Write')==1 and ('Builds/DA07/'+base.rstrip('/')) in code
    src=target/(run+'.cs')
    # The kernel reads only pinned reference topology, labels and sample indices.
    for n in ('surfaces.txt','B.body','B.fan','samples.csv'):
        p=ref(base+n)
        if n.startswith('B.'):
            assert sha(p)==sha(out/n.replace('B.','First.'))
    dest=target/(run+'.csv')
    assert not src.exists() and not dest.exists()
    code=code.replace('Path.Combine(dir, "clearance.csv")','"'+dest.relative_to(root).as_posix()+'"')
    assert '"clearance.csv"' not in code
    src.write_text(code,newline='\n')
    proc=subprocess.Popen(['dotnet','run','-c','Release','--file',src],stdin=subprocess.PIPE)
    digest=hashlib.sha256()
    rows=list(csv.DictReader(ref(base+'floor.csv').open()))
    assert len(rows)==info['count']
    with gzip.open(ref(run+'/baked.gz'),'rb') as f:
        for i,r in enumerate(rows):
            b=f.read(13122*12)
            digest.update(b)
            proc.stdin.write(b)
            v=np.frombuffer(b,'f').reshape(-1,3)
            assert np.isfinite(v).all()
        assert not f.read(1)
    proc.stdin.close()
    assert proc.wait()==0 and digest.hexdigest()==info['raw']
    assert sha(dest)==sha(ref(base+'clearance.csv')),run
    with (target/'matched.csv').open('a') as f:
        print(run,len(rows),sha(dest),sep=',',file=f)
    print(run,len(rows),'matched all triangle pairs',flush=True)
