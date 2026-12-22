from media import *
from collections import Counter
import math
def exact():
    for index in range(2):
        im=board(1478,7*209+84,'DA07    /    Exact motion cues','BLENDER    •    D13 left, DA07 right    /    60 fps source    /    Cut at 1.4 per second    /    Effects not rendered')
        for q,r in enumerate(list(csv.DictReader((out/'cue-frames.csv').open()))[7*index:7*index+7]):
            y=84+q*209
            for j,text in enumerate([r['clip'],r['cue'],f"f{r['frame']}",f"{float(r['ms']):.3f} ms"]):label(im,16,y+18+j*40,text,18)
            for k,tag in enumerate(['D13','DA07']):
                for v in range(3):tile(im,tag,f"cue{r['index']}-{v}",204+210*(3*k+v)+k*10,y,205)
        save(im,'Exact'+str(index))
    p=out/'MotionBake'
    a=list(csv.DictReader((p/'surfaces.csv').open()))
    b=list(csv.DictReader((p/'Unity/floor.csv').open()))
    with (out/'contacts.csv').open('w',newline='') as fp:
        w=csv.writer(fp)
        w.writerow(['variant','time','f','skinMM','nearest',*list(a[0])[21:]])
        for i,r in enumerate(a):
            if r['study'].endswith('Death'):
                t=float(r['time'])
                if t>=.15:assert float(b[i]['minY'])*870<5
                if t>=1:assert max(float(r[x+' full']) for x in 'LR')<10
                w.writerow([r['study'],t,r['authored'],float(b[i]['minY'])*870,r['nearest'],*list(r.values())[21:]])
    print('Skin through hold')
    for t in (0,.15,.34,.9833333,1,1.42,1.525,1.8,2.05,2.2):
        i=min((i for i,r in enumerate(a) if r['study']=='28-Death'),key=lambda i:abs(float(a[i]['time'])-t))
        print(t,a[i]['nearest'],round(float(b[i]['minY'])*870,4),[round(float(a[i][x]),3) for x in ('L tip','L ridge','R tip','R ridge','head pivot','Hair')])
    for key in ('Boot.l','Boot.r','Head','Head / Veil','Hair','Hair / High tail','Hair / Upper ribbon','Hair / Lower ribbon','Arm.l / Deltoid','Arm.r / Deltoid','L tip','L ridge','R tip','R ridge'):
        print(key,min(float(r[key]) for r in a))
def trace():
    header='test event time deadline id source stroke dx dz x z halfWidth damage limit speed range flow charges contacts strike cast castTime stride protected glideProgress glide flinch death deathAge turn shadow'.split()
    with (out/'FinalMotion-timeline.csv').open() as fp:records=list(csv.reader(fp))
    assert all(len(r)==len(header) for r in records)
    with (out/'release.csv').open('w',newline='') as fp:
        w=csv.writer(fp)
        w.writerow(header)
        w.writerows(r for r in records if r[1]!='pose')
    sets=sorted({r[0] for r in records})
    with (out/'traces.csv').open('w',newline='') as fp:
        w=csv.writer(fp)
        w.writerow(['test','waves','contacts','simultaneous','peakTurn','minTurn','peakGlide','peakFlinch','peakDeathAge','peakStrike','peakCast'])
        for key in sets:
            group=[r for r in records if r[0]==key]
            waves=[r for r in group if r[1]=='release']
            assert [int(r[4]) for r in waves]==list(range(1,1+len(waves)))
            common={r[2] for r in waves}&{r[2] for r in group if r[1]=='start'}
            w.writerow([key,len(waves),max(int(r[18]) for r in group),len(common),max(float(r[29]) for r in group),min(float(r[29]) for r in group),*[max(float(r[j]) for r in group) for j in (25,26,28,19,20)]])
    print(len(sets),Counter(r[1] for r in records if not r[1].startswith('hit')))
if __name__=='__main__':
    for op in sys.argv[1:]:globals()[op]()
