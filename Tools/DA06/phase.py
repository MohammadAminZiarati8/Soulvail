"""Compare all time-matched view samples before considering any gait change."""
from gallery import *

with (out/'stop.csv').open() as fp:
    rows=list(csv.DictReader(fp))
off,on=([r for r in rows if r['enabled']==v] for v in ['False','True'])
assert len(off)==len(on)==33*61
assert all({k:v for k,v in a.items() if k!='enabled'}=={k:v for k,v in b.items() if k!='enabled'}
           for a,b in zip(off,on))
def sole(r):
    return float(r['soleMM'])
phases=[[r for r in on if r['clock']=='view' and int(r['start'])==j] for j in range(32)]
assert all(len(p)==61 for p in phases)
mins=[min(p,key=sole) for p in phases]
low=min(mins,key=sole)
comparison=min((r for r in mins if sole(r)>0),key=lambda r:abs(int(r['start'])-int(low['start'])))
worst,other=int(low['start']),int(comparison['start'])
paired=next(r for r in phases[other] if r['t']==low['t'])
print('Worst and matched control',low,paired)
with (out/'stop-failures.csv').open('w',newline='') as stream:
    w=csv.writer(stream)
    w.writerow([*on[0],'offMM'])
    for r,a in zip(on,off):
        if sole(r)<0:w.writerow([*r.values(),a['soleMM']])
im=board(1300,892,'DA06    /    Rapid stop through the view clock',
         'ANIMATOR BAKE    •    32 initial stride phases    /    600 Hz stop interval    /    Cast enabled and disabled give identical heights')
draw=ImageDraw.Draw(im)
cool,warm='#8de5e0','#ffa18c'
def graph(y):
    return 274-y*58
for m in range(-2,4):
    draw.line((65,graph(m),1248,graph(m)),fill='#eef2ed' if not m else '#36425b')
    label(im,29,graph(m)-10,str(m),15)
for j,r in enumerate(mins):
    x=74+37*j
    y=graph(sole(r))
    c=warm if sole(r)<0 else cool
    draw.rectangle((x,min(274,y),x+22,max(274,y)),fill=c)
    label(im,x,414,str(j),15,c)
label(im,64,69,'Minimum sole height, mm',16)
label(im,877,69,'Initial phase = index / 32    •    9 below zero',16)
label(im,64,463,'Same input and speed    /    −720°/s    /    3.41 m/s before deceleration',21)
def pos(r):
    return 76+(float(r['t'])*1000-450)*22,703-sole(r)*13
for m in (-2,0,2,4,6,8,10,12):
    y=703-m*13
    draw.line((76,y,810,y),fill='#eef2ed' if m==0 else '#36425b')
    label(im,32,y-9,str(m),15)
for t in range(450,484,5):
    label(im,60+(t-450)*22,781,str(t),15)
for j,c in [(other,cool),(worst,warm)]:
    points=[pos(r) for r in phases[j] if float(r['t'])>.4499]
    draw.line(points,fill=c,width=3)
    for x,y in points:draw.ellipse((x-3,y-3,x+3,y+3),fill=c)
x,y=pos(low)
draw.line((x,530,x,777),fill='#e8f1ee')
for k,(s,c) in enumerate([('463.333 ms    /    frame 29.067','#f9f1e7'),
                        ('Phase 3/32     −2.059 mm',warm),('Phase 2/32     +2.732 mm',cool),
                        ('Speed    0.497291 m/s','#d4deed'),('Yaw    −333.6°','#d4deed'),
                        ('Cast weight    0.037657','#d4deed')]):
    label(im,868,535+41*k,s,19,c)
label(im,64,838,'Time since cast start, ms    /    No offset, retiming or change to the floor test.',16)
save(im,'Phase',True)
