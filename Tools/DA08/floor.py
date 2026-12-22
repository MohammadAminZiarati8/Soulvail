"""Repeat each sole measurement in the same rig space and compare all strict exceptions."""
from pathlib import Path
import csv, hashlib, gzip, json, collections
import numpy as np

root=Path(__file__).resolve().parents[2]
old=root/'Builds/DA07'
out=root/'Builds/DA08'
assert __debug__ and out.resolve()==out and Path.cwd()==root
info=json.loads((out/'verified-replay.json').read_text())
pinned={n:h for h,n in (s.split('  ',1) for s in (old/'SHA256SUMS.txt').read_text().splitlines())}


def ref(n):
    p=old/n
    with p.open('rb') as f:
        assert hashlib.file_digest(f,'sha256').hexdigest()==pinned[n]
    return p


def table(p):
    with p.open() as f:
        return list(csv.DictReader(f))


names=np.array(ref('Ground/Unity/surfaces.txt').read_text().splitlines())
feet=[np.flatnonzero(np.char.startswith(names,'Boot.'+side)) for side in 'lr']
negative={}
for run in ('Unity','Stops','Live','Ground','Fine','MotionBake'):
    data=info[run]
    assert data['samples']==data['referenceCSV'] and data['raw']==data['reference']
    digest=hashlib.sha256()
    rows=table(ref(run+'/Unity/floor.csv'))
    worst=1000
    with gzip.open(ref(run+'/baked.gz'),'rb') as f:
        for i,row in enumerate(rows):
            b=f.read(13122*12)
            digest.update(b)
            v=np.frombuffer(b,'f').reshape(-1,3)
            for j,side in enumerate(('left','right')):
                foot=v[feet[j]]
                heel=foot[:,2]<v[-40+24+j*8,2]
                for part,select in [('Heel',heel),('Toe',~heel)]:
                    k=side+part
                    measured=foot[select,1].min(initial=99)
                    assert np.float32(row[k])==measured,(run,i,k)
                    mm=float(row[k])*870
                    worst=min(worst,mm)
                    if mm<0 and k==min(('leftHeel','leftToe','rightHeel','rightToe'),key=lambda col:float(row[col])):
                        key=(run,k,row['study'],row['frame'],row['time'])
                        assert key not in negative
                        negative[key]=mm
        assert not f.read(1) and digest.hexdigest()==data['raw']
    print(run,len(rows),'minimum sole (mm)',worst)
inherited=table(ref('inherited.csv'))
assert len(negative)==len(inherited)==69
with (out/'negative.csv').open('w',newline='') as fp:
    w=csv.writer(fp)
    w.writerow([*inherited[0],'DA08'])
    for row in inherited:
        value=negative[tuple(row[k] for k in ('job','surface','study','frame','time'))]
        assert abs(value-float(row['DA07']))<1e-8 and row['DA07']==row['baseline']
        w.writerow([*row.values(),value])
support=table(out/'Replay/Probe-support.csv')
assert len(set((r['speed'],r['bearing'],r['side']) for r in support))==512
print('Support worst (mm)',max(float(r['drift']) for r in support)*1000)
stops=table(out/'Replay/stop-detail.csv')
for enabled in ('True','False'):
    poses=[r for r in stops if r['clock']=='view' and r['enabled']==enabled]
    assert len(set(r['start'] for r in poses if float(r['soleMM'])<0))==9
    print(min(poses,key=lambda r:float(r['soleMM'])))
