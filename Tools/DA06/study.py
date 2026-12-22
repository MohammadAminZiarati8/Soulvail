"""Report the exact sampled minimum for each named pair. Report controls separately."""
from gallery import *
import numpy as np
from PIL import ImageDraw
def read(path):
    with path.open() as f:return list(csv.DictReader(f))
def seam(k):
    return any(s in k for s in ('.Curl ','.Shin/Boot.','Linen cuff/Leg.l.Trouser','Linen cuff/Leg.r.Trouser','Deltoid/Arm','Bracer/Hand','Deltoid/Torso'))
def reports(job):
    folder=out/job
    rows=read(folder/'palette.csv')
    pos=np.fromfile(folder/'palette.bin','f').reshape(len(rows),42,3,4)
    floor=read(folder/'Blender/floor.csv')
    gaps=read(folder/'Blender/clearance.csv')
    assert len(rows)==len(gaps)==len(floor)
    fields=list(gaps[0])[6:]
    count=0
    controls=[]
    for i,(r,f,d) in enumerate(zip(rows,floor,gaps)):
        assert r['study']==f['study']==d['study']
        if r['study'].startswith('Negative'):
            controls.append((f,d))
            continue
        count+=1
        assert int(f['outside'])==0 and min(float(f[k]) for k in ('minY','fanL','fanR'))>=0
        assert all(float(f[k])<.00001 for k in ('pivotL','pivotR','driftL','driftR'))
        assert all(float(d[k])<1e-6 for k in fields if '.Curl ' in k)
        for k in fields:
            if not seam(k) and float(d[k])<1e-6:print('CONTACT',r,k)
    if controls:
        assert float(controls[0][1]['Fan.l/Fan.r'])==0
        assert float(controls[1][0]['driftL'])>.01
        assert float(controls[2][0]['fanR'])<0
    print(job,count,len(fields),'controls',len(controls))
    for k in ('minY','fanL','fanR','pivotL','pivotR','driftL','driftR'):
        print(k,(max if k.startswith(('pivot','drift')) else min)(float(f[k])*870 for f in floor[:count]))
    with (folder/'extrema.csv').open('w',newline='') as stream:
        writer=csv.writer(stream)
        writer.writerow(['pair','mm',*rows[0]])
        for k in fields:
            i=min(range(count),key=lambda j:float(gaps[j][k]))
            writer.writerow([k,float(gaps[i][k])*870,*rows[i].values()])
    return rows,pos,gaps
rows,pos,gaps=reports('Study')
img=board(1320,832,'DA06    /    Wrist timing and clearance','TECHNICAL DIAGRAM    •    Blender action measurements at Run scale    /    No specialization mesh')
draw=ImageDraw.Draw(img)
for j,key in enumerate(shots):
    x=26+430*(j%3)
    y=88+208*(j//3)
    label(img,x,y,key,19)
    draw.rectangle((x,y+34,x+394,y+164),fill='#242e3e')
    draw.line((x,y+99,x+394,y+99),fill='#596477')
    for s,color in enumerate(['#71dcdc','#ffad9e']):
        data=[(float(r['frame']),p[-2+s,0,3]) for p,r in zip(pos,rows) if key==r['study']]
        draw.line([(x+394*f/data[-1][0],y+99-70*u) for f,u in data],fill=color,width=3)
    cross=j==5
    for f in ([11.66,22] if cross else [15]):
        u=x+394*f/data[-1][0]
        draw.line((u,y+34,u,y+164),fill='#faf6d5',width=2)
        label(img,u-36,y+166,'198.75 ms' if f==11.66 else '375 ms' if cross else '178.57 ms',14)
label(img,28,508,'Left pivot X',16,'#71dcdc')
label(img,150,508,'Right pivot X',16,'#ffad9e')
label(img,290,508,'White markers show ideal Core deadlines. X is player-local. Horizontal axis is authored phase.',16)
tile(img,'DA06','5-11.66-0',28,548,263)
tile(img,'DA06','5-11.66-1',296,548,263)
label(img,584,555,'Bladedancer envelope    /    reserve only',22)
for i,(k,title) in enumerate([('Arm.l.Deltoid/Head.Veil','Left cap to veil'),('Fan.r/Arm.l.Deltoid','Right fan to left shoulder'),
                                ('Fan.l/Head.Headband','Left fan to band'),('Fan.r/Head.Headband','Right fan to band'),('Arm.l.Binding/Torso','Left forearm binding to torso')]):
    val=min(float(d[k]) for d in gaps)*870
    label(img,584,601+35*i,title,16)
    label(img,878,601+35*i,f'{val:.2f} mm',16,'#92d6da')
    draw.rectangle((990,610+35*i,990+val*.62,615+35*i),fill='#92d6da')
label(img,584,786,'Existing surface gaps only. Recheck the cap, temple vanes and cuff on future geometry.',15)
save(img,'Timing',True)
extra,matrices,refined=reports('Transitions')
with (out/'release.csv').open('w',newline='') as f:
    writer=csv.writer(f)
    writer.writerow(['action','frame','ideal_ms','lx','ly','lz','rx','ry','rz','fan_gap_mm','hand_gap_mm'])
    for key in shots:
        for frame in ([11.66,22] if key=='Crosswind' else [15]):
            i=next(i for i,r in enumerate(rows) if r['study']==key and float(r['frame'])==int(frame))
            xyz=pos[i,-2:,:,3]*.87
            gap=gaps[i]
            if frame==11.66:
                j=next(j for j,r in enumerate(extra) if r['study']=='Crosswind refine 11.66' and r['frame']=='0')
                xyz=matrices[j,-2:,:,3]*.87
                gap=refined[j]
                assert xyz[0,0]>xyz[1,0] and abs(float(extra[j]['strokeFrame'])-11.66)<1e-6
            writer.writerow([key,frame,frame/22*375 if key=='Crosswind' else 250/1.4,*xyz.flatten(),
                             *(870*float(gap[k]) for k in ('Fan.l/Fan.r','Hand.l/Hand.r'))])
