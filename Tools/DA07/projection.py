"""Blender projection of actual Unity vertices in the isolated Animator sweeps."""
from pathlib import Path
src=Path(__file__).resolve().parent
s=(src.parent/'DA06/worst.py').read_text()
s=s[:s.index('live=')]+"""
out=tools.parent/'Builds/DA07/MotionBake'
dest=out/'Preview'
assert dest.resolve()==dest
dest.mkdir(exist_ok=True)
rows=list(csv.DictReader((out/'samples.csv').open()))
indices=[]
live=True
with (dest/'index.csv').open('w',newline='') as fp:
    log=csv.writer(fp)
    log.writerow(['image','target',*rows[0]])
    for n in (1,3,5,7,8,18,12,21,23,25,26,28):
        pool=[j for j,r in enumerate(rows) if int(r['study'].split('-')[0])==n]
        for frame in range(63 if n>=26 else 21):
            t=frame/30
            j=min(pool,key=lambda k:abs(float(rows[k]['time'])-t))
            log.writerow([len(indices),t,*rows[j].values()])
            indices.append(j)
wanted=['pose']*len(indices)
""" +s[s.index("if 'Redraw'"):]
s=s.replace("out/'selected.npz'","dest/'selected.npz'").replace("center,zoom=Vector((0,0,1.10)),3.60","center,zoom=Vector((.45 if i>=210 else 0,0,1.18)),4.36 if i>=210 else 3.95").replace("yaw,tilt=24,14","yaw,tilt=20,16").replace('resolution_y=480','resolution_y=360').replace('else 480','else 360')
exec(s)
