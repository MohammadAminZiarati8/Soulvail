"""Visualize the fastest observed knee flexion at the first positive speed tick."""
from stage import out
import csv,numpy as np
from PIL import Image,ImageDraw,ImageFont
poses=np.memmap(out/'baked.bin','f','r',shape=(5227,13122,3))[:,-40:].astype('d')
rows=list(csv.DictReader((out/'samples.csv').open()))
im=Image.new('RGB',(1260,710),'#191a25')
d=ImageDraw.Draw(im)
def text(x,y,t,size=18,color='#f3eee6'):
    d.text((x,y),t,font=ImageFont.truetype('C:/Windows/Fonts/segoeuib.ttf',size),fill=color)
text(20,14,'First steps    /    Fast start at 120 Hz',30)
text(20,58,'TECHNICAL DIAGRAM    /    Unity joints in profile    /    Hip, knee, ankle and toe    /    Free leg in cyan    /    Run 0.87',18,'#f5aea3')
for index,(key,free) in enumerate([('FastAim-1',22),('FastTurn-1',30)]):
    data=[poses[i] for i,r in enumerate(rows) if r['study']==key]
    y=101+298*index
    text(18,y,key+'    /    '+('Left' if not index else 'Right')+' free leg',20)
    for i in range(10):
        x=65+124*i
        floor=y+205
        d.line((x-55,floor,x+56,floor),fill='#74768b',width=2)
        for k,c in [(52-free,'#77798e'),(free,'#72e5ce')]:
            pts=data[i][k:k+4]
            path=[(x+z*305,floor-h*305) for _,h,z in pts]
            d.line(path,fill=c,width=4)
            for u,v in path:d.ellipse((u-4,v-4,u+4,v+4),fill=c)
        u,v=np.diff(pts[:3],axis=0)
        flex=np.degrees(np.arccos(u@v/np.linalg.norm(u)/np.linalg.norm(v)))
        text(x-25,floor+9,f'{flex:.1f}°',16)
        text(x-25,floor+35,f'{1000*i/120:.1f} ms',15,'#f5aea3')
im.save(out/'Gallery/Start.png')

