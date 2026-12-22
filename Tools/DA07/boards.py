"""Label the captured material separately from renderings and diagrams."""
from media import *
import statistics
def warning():
    items=list(csv.DictReader((out/'pixels.csv').open()))
    with (out/'warning-summary.csv').open('w',newline='') as fp:
        w=csv.writer(fp)
        w.writerow('ground version set meanPct maxPct peakYaw maxRimPct'.split())
        for r in csv.reader((prior/'warning-summary.csv').open()):
            if r[1]=='DA05':w.writerow(r)
        for ground in ['jungle','sunscar']:
            im=board(1100,682,'Warning coverage    /    '+ground.title(),'DIRECT UNITY PLAYMODE    •    Twin A    /    1080p native pixels    /    Top to bottom    D13, DA06, DA07')
            for j,version in enumerate(['Before','DA06','After']):
                rows=[r for r in items if r['version']==version and r['ground']==ground]
                assert len(rows)==144
                for title in ['all',*stage.shots,'yaw 0','yaw 90','yaw 180','yaw 270']:
                    group=[r for r in rows if title in ('all',r['shot'],'yaw '+r['yaw'])]
                    best=max(group,key=lambda x:float(x['loss']))
                    line=[ground,['D13','DA06','DA07'][j],title,statistics.mean(float(x['loss']) for x in group),best['loss'],best['yaw'],max(float(x['rim']) for x in group)]
                    w.writerow(line)
                    if title=='all':print(line)
                for k,angle in enumerate([0,90,180,270]):
                    r=next(r for r in rows if r['shot']=='Twin Slash A' and int(r['yaw'])==angle)
                    p=(prior/'After' if version=='DA06' else out/version)/f'mode.{ground}-1920-Twin_Slash_A-{angle//15}.png'
                    x,y=12+270*k,78+198*j
                    im.paste(Image.open(p).crop((170,194,430,354)),(x,y))
                    label(im,x+2,y+161,f"{angle}°    Area {float(r['loss']):.2f}%    Rim {float(r['rim']):.2f}%",15)
            save(im,ground+'-warning')
def projection():
    p=out/'MotionBake'/'Preview'
    data=list(csv.DictReader((p/'index.csv').open()))
    assert len(data)==336
    shots=['Right 12%','Twin A 54%','Right 96%','Crosswind']
    for group,names,dt,offset,count in [('Diagonals',['45°','135°','225°','315°'],21,0,4),('Cuts',shots,21,84,4),('Turn',['Glide with recoil','Finale with Glide'],21,168,2),('Landing',['Standing death','Interrupted Glide'],63,210,2)]:
        frames=[]
        for i in range(dt):
            im=board(364*count+8,488,f'DA07    /    {group}    /    {round(i*1000/30)} ms','UNITY GEOMETRY PROJECTION    •    Nearest baked frame    /    Local space, no VFX')
            for j,name in enumerate(names):
                row=data[offset+j*dt+i]
                frame=Image.open(p/(row['image']+'-0.png')).convert('RGBA')
                x=8+364*j
                im.paste('#b6c8cf',(x,80,x+360,440))
                im.paste(frame,(x,80),frame)
                label(im,x+8,445,name+'    /    f'+str(round(float(row['authored']),1)))
            frames.append(im)
        movie(frames,group,1000/30)
def diagram():
    p=out/'MotionBake'
    refined=(out/'Fine/worst.csv').is_file()
    data=list(csv.DictReader((p/'extrema.csv').open()))
    d={r['pair']:r for r in data}
    if refined:
        for r in csv.DictReader((out/'Fine/extrema.csv').open()):
            if float(r['mm'])<float(d[r['pair']]['mm']):d[r['pair']]=r
    pairs=['Arm.l.Deltoid/Head.Veil','Arm.r.Deltoid/Head.Veil','Arm.l.Deltoid/Head.Headband','Arm.r.Deltoid/Head.Headband','Arm.l.Binding/Torso','Arm.r.Binding/Torso','Fan.l/Arm.l.Bracer','Fan.r/Arm.r.Bracer','Fan.l/Head.Headband','Fan.r/Head.Headband','Fan.l/Hair','Fan.r/Hair']
    im=board(1240,838,'DA07    /    Clearance at Run scale','TECHNICAL DIAGRAM    •    Minimum surface gap in mm across 7,523 poses    /    Existing equipment only')
    pen=ImageDraw.Draw(im)
    for i,k in enumerate(pairs):
        row=d[k]
        y=100+56*i
        v=float(row['mm'])
        label(im,18,y,k,17)
        if v>0:pen.rectangle((347,y+4,347+min(400,v*2),y+18),fill='#e8a68b' if v<10 else '#80d8ce')
        label(im,765,y,f'{v:.2f} mm',17)
        label(im,887,y,row['study']+'    /    '+str(round(float(row['time'])*1000,1))+' ms',17)
    label(im,18,786,'Bars cap at 200 mm. Recheck shoulder, cuff and headgear on the finished mesh before adding volume.',17,'#92d6da')
    save(im,'Clearance',True)
    if refined:p=out/'Fine'
    cases=list(csv.DictReader((p/'worst.csv').open()))
    for j in range(2):
        im=board(1310,7*294+96,'DA07    /    Closest approaches','UNITY GEOMETRY PROJECTION    •    Oblique, side and 57°    /    Baked player-local vertices at each minimum')
        for q,row in enumerate(cases[7*j:7*j+7]):
            i=int(row['index'])
            for k in range(3):
                wide=i in (10,11) and k!=2
                shot=Image.open(p/'Worst'/(f'{i}-{k}'+('-wide' if wide else '')+'.png')).convert('RGBA')
                if wide:shot=shot.crop((720,720,1200,1200))
                shot=shot.resize((288,288),Image.Resampling.LANCZOS)
                x,y=10+294*k,80+294*q
                im.paste('#bccbd4',(x,y,x+288,y+288))
                im.paste(shot,(x,y),shot)
            for l,text in enumerate([row['pair'],f"{float(row['mm']):.3f} mm",row['study'],f"{float(row['time'])*1000:.2f} ms"]):
                label(im,915,y+52+l*41,text,19)
        save(im,('Fine' if refined else 'Worst')+str(j))
if __name__=='__main__':
    for op in sys.argv[1:]:globals()[op]()
