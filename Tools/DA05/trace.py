"""Plot measured Blender support and a mathematical sensitivity study with unchanged travel."""
from pathlib import Path
import csv
from PIL import Image,ImageDraw,ImageFont
out=Path(__file__).resolve().parents[2]/'Builds/DA05'
def table(key):
    return list(csv.DictReader((out/key).open()))
rows=table('support-blender.csv')
compare=table('alternative.csv')
with (out/'support-worst.csv').open('w',newline='') as stream:
    writer=csv.writer(stream)
    writer.writerow(['bearing','side','speed','maxMM','phase','elapsed','firstFailSample','lastFailSample'])
    for j in range(16):
        for side in 'lr':
            for speed in [3.1,3.41]:
                group=[v for v in rows if float(v['bearing'])==22.5*j and v['side']==side and float(v['speed'])==speed]
                worst=max(group,key=lambda v:float(v['driftMM']))
                hits=[i for i,v in enumerate(group) if float(v['driftMM'])>=6]
                writer.writerow([22.5*j,side,speed,worst['driftMM'],worst['phase'],worst['elapsed'],min(hits,default=''),max(hits,default='')])
im=Image.new('RGB',(1260,768),'#191a25')
d=ImageDraw.Draw(im)
peach='#faa49c'
mint='#75e6cd'
white='#f3f0e9'
def text(x,y,title,size=20,color=white):
    d.text((x,y),title,font=ImageFont.truetype('C:/Windows/Fonts/segoeuib.ttf',size),fill=color)
text(34,21,'Support drift    /    The halfway headings exceed 6 mm',34)
text(36,75,'TECHNICAL DIAGRAM      •      Unity Animator at 3.10 m/s on the left      /      Matched Blender leg model on the right',19,peach)
unity=table('Probe-support.csv')
for j in range(2):
    x=84+j*610
    text(x-25,138,['Left and right ankle traces','Spacing sensitivity'][j],24)
    text(x-25,178,['Eight nodes vs eight 50% blends','128 headings, worst foot at each'][j],18)
    for h in range(0,15,2):
        y=565-h*23
        d.line((x,y,x+500,y),fill='#575668' if h!=6 else '#f7d8a2',width=2)
        text(x-38,y-12,str(h),16)
    text(x-33,197,'mm',14)
    for k in range(5):
        text(x+125*k-6,575,([str(k*25)+'%',str(k*90)+'°'][j]),16)
    text(x,605,['Support window elapsed','Local bearing'][j],16)
    for k,color in enumerate([peach,mint]):
        if not j:
            for a in range(k==0,16,2):
                for side in 'lr':
                    data=[1000*float(r['drift']) for r in unity if 'lr'[int(r['side'])]==side and r['speed']=='3.1' and float(r['bearing'])==a*22.5]
                    assert len(data)==21
                    d.line([(x+t*25,565-v*23) for t,v in enumerate(data)],fill=color,width=3)
        else:
            data=[max(float(r['maxMM']) for r in compare if int(r['nodes'])==[8,16][k] and float(r['yaw'])==a*360/128) for a in range(128)]
            d.line([(x+t*500/128,565-v*23) for t,v in enumerate(data+data[:1])],fill=color,width=3)
        text(x,646+k*32,[['Halfway blends','Authored and reversed bearings'],['45° spacing   /   13.014 mm','22.5° diagnostic only   /   3.403 mm']][j][k],18,color)
text(34,728,'Travel per window 171.072 mm    /    55.18 ms at 3.10 m/s    /    50.17 ms at 3.41 m/s    /    No controller changes applied',17)
im.save(out/'Gallery/Support-traces.png')

