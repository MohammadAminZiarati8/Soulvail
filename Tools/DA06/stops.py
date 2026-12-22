"""Compare matched Animator turn samples and an unmodified phase-clock control."""
from gallery import *
import numpy as np
def table(p):
    with p.open() as f:return list(csv.DictReader(f))
job=sys.argv[1]
assert job in ('InitialSweeps','Unity')
folder=out/job
poses=table(folder/'samples.csv')
floor=table(folder/'Unity/floor.csv')
turns={}
for i,(r,f) in enumerate(zip(poses,floor)):
    if r['study'] in ('Crosswind-3','Crosswind-4'):
        turns[r['study'][-1],int(r['frame'])]=r,f,i
im=board(1270,764,'DA06    /    Rapid stop    •    Crosswind recovery',
         'ANIMATOR BAKE    /    Seek at fixed travelling phase    /    Heel height enlarged in the profile below')
draw=ImageDraw.Draw(im)
def xy(t,y):return 55+(t-450)*34,322-y*14
for mm in range(-2,17,2):
    x,y=xy(450,mm)
    draw.line((x,y,x+1020,y),fill=('#edf7ff' if not mm else '#35415a'))
    label(im,16,y-10,str(mm),14)
for ms in range(450,481,5):
    x,y=xy(ms,0)
    label(im,x-10,383,str(ms),15)
for side,c in [('4','#8de5e0'),('3','#ff9983')]:
    path=[]
    for j in range(73,84):
        r,f,i=turns[side,j]
        a=turns['3',j][0]
        assert all(r[k]==a[k] for k in ('phase','speed','time','authored','weight'))
        x,y=xy(float(r['time'])*1000,float(f['minY'])*870)
        path.append((x,y))
        draw.ellipse((x-4,y-4,x+4,y+4),fill=c)
    draw.line(path,fill=c,width=3)
label(im,1110,92,'Sole, mm',16)
label(im,1110,134,'+720°/s',18,'#8de5e0')
label(im,1110,164,'−720°/s',18,'#ff9983')
label(im,1110,383,'Time, ms',16)
r,f,i=turns['3',75]
if job=='InitialSweeps':
    p=np.fromfile(folder/f'stop{i}.bin','f').reshape(-1,3)
else:
    import gzip
    with gzip.open(folder/'baked.gz','rb') as stream:
        stream.seek(i*13122*12)
        p=np.frombuffer(stream.read(13122*12),'f').reshape(-1,3)
    np.save(folder/'stop.npy',p)
n=int(np.fromfile(out/'B.body','i',1)[0])
p=p[:n]
assert abs(p[:,1].min()-float(f['minY']))<1e-6
draw.line((28,650,615,650),fill='white')
label(im,28,417,'Left boot    /    side projection    /    mm',18)
for x,y,z in p*870:
    if x<0 and y<24:
        u,v=310+z*1.6,650-y*8
        draw.ellipse((u-3,v-3,u+3,v+3),fill='#ff9983' if y<0 else '#8de5e0')
for k,s in enumerate(['466.667 ms    /    frame 29.333    /    phase 0.930213',
                      '−336°    /    0.355208 m/s    /    cast weight 0.019676',
                      f"Left heel    {float(f['leftHeel'])*870:.3f} mm",
                      f"Left toe     {float(f['leftToe'])*870:.3f} mm",
                      f"Mirrored turn    {float(turns['4',75][1]['minY'])*870:.3f} mm",
                      'Zero floor tolerance retained. No gait edits.']):
    label(im,660,450+43*k,s,19,'#ff9983' if k in (2,3) else '#e4ebf7')
label(im,28,718,'Horizontal and vertical scales differ. The profile shows vertices below 24 mm on the left.',15)
save(im,'Stop-'+job,job=='Unity')
if job=='Unity':
    data=table(out/'stop.csv')
    with (out/'phase-minima.csv').open('w',newline='') as stream:
        w=csv.writer(stream)
        w.writerow([*data[0],'maxMaskDeltaMM'])
        for j in range(-1,32):
            part=[r for r in data if (r['clock']=='seek' if j<0 else r['clock']=='view' and int(r['start'])==j)]
            a,b=([r for r in part if r['enabled']==v] for v in ['False','True'])
            assert len(a)==len(b) and all(x['t']==y['t'] for x,y in zip(a,b))
            delta=max(abs(float(x['soleMM'])-float(y['soleMM'])) for x,y in zip(a,b))
            w.writerow([*min(b,key=lambda r:float(r['soleMM'])).values(),delta])
