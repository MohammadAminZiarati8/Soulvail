"""Motion loops and contact sheets. Input is Blender Workbench PNG output only."""
from pathlib import Path
from PIL import Image,ImageDraw,ImageFont
import math
out=Path(__file__).resolve().parents[2]/'Builds/DA05'
gallery=out/'Gallery'
gallery.mkdir(exist_ok=True)
bg='#181923'
ink='#f6eee7'
accent='#e29e9f'
panel='#dad9de'
dirs=['Forward','Forward right','Right','Back right','Retreat','Back left','Left','Forward left']
def label(im,xy,text,size=18,color=ink):
    font=ImageFont.truetype('C:/Windows/Fonts/segoeuib.ttf',size)
    ImageDraw.Draw(im).text(xy,text,font=font,fill=color)
def board(w,h,title,caption):
    im=Image.new('RGB',(w,h),bg)
    label(im,(18,8),title,25)
    label(im,(19,43),caption,15,accent)
    return im
def place(im,tag,key,x,y,size,ground=None):
    f=Image.open(out/tag/(key+'.png')).convert('RGBA')
    if f.width!=size:f=f.resize((size,size),Image.Resampling.LANCZOS)
    card=Image.new('RGB',f.size,panel)
    if ground is not None:
        d=ImageDraw.Draw(card)
        d.rectangle((0,ground,size,size),'#babbc5')
    card.paste(f,mask=f.getchannel('A'))
    im.paste(card,(x,y))
def movie(key,frames,seconds,slow=False):
    for mult in ([1,4] if slow else [1]):
        name=key+('Slow' if mult>1 else '')
        dur=[round((i+1)*seconds*1000*mult/len(frames))-round(i*seconds*1000*mult/len(frames)) for i in range(len(frames))]
        p=gallery/(name+'.webp')
        frames[0].save(p,save_all=True,append_images=frames[1:],duration=dur,loop=0,quality=90,method=4)
        with Image.open(p) as f:
            assert f.n_frames==len(frames)
            for i in range(len(frames)):
                f.seek(i)
                f.load()
        print(p.name,p.stat().st_size,flush=True)
    frames[0].save(gallery/(key+'.png'))
frames=[]
for i in range(0,36,2):
    im=board(1000,628,'Eight bearings    /    DA05','BLENDER     •     Same phase, 3.10 m/s     /     0.552 s per cycle     /     Retreat plays forward in reverse')
    for j,key in enumerate(dirs):
        x,y=12+j%4*245,76+j//4*274
        place(im,'DA05',f'run{j}-{i}',x,y,240)
        label(im,(x,y+241),key,16)
    frames.append(im)
movie('Bearings',frames,.552,True)
frames=[]
for i in range(0,36,2):
    im=board(1000,638,'Matched stride    /    Forward to retreat','BLENDER     /     D13 above DA05     /     Forward, forward right, right, retreat     /     3.10 m/s')
    for j,key in enumerate([0,1,2,4]):
        for row,tag in enumerate(['D13','DA05']):
            place(im,tag,f'run{key}-{i}',12+245*j,76+245*row,240)
        label(im,(12+245*j,573),dirs[key],17)
    frames.append(im)
movie('Match',frames,.552,True)
frames=[]
for i in range(0,240,4):
    im=board(948,428,'Acquire, lose and recover    /    2 seconds','BLENDER    •    Local rotation study    /    0.18 s up, 0.26 s down    /    720° per second')
    for j,(key,title) in enumerate([('Acquire','Stationary'),('Move','Start and stop    /    3.10 m/s'),('FastTurn','Featherstep    /    3.41 m/s')]):
        place(im,'Dynamics',key+str(i),12+310*j,73,304)
        label(im,(12+j*310,386),title,16)
    frames.append(im)
movie('Transitions',frames,2,True)
for j,seconds in enumerate([3.2,2.4]):
    frames=[]
    for i in range(0,[192,144][j],4):
        im=board(1036,414,['Peaceful idle','Combat guard'][j],'BLENDER     /     D13 control                                          DA05 front                                            DA05 rear')
        for k,tag in enumerate(['D13','DA05','DA05']):
            place(im,tag,('back' if k==2 else 'idle')+f'{j}-{i}',10+340*k,74,334)
        frames.append(im)
    movie(['Peace','Guard'][j],frames,seconds)
frames=[]
for i in range(0,144,4):
    im=board(632,382,'Guard    /    Palm contact','BLENDER     /     Left                                                            Right')
    for j,key in enumerate('lr'):
        place(im,'DA05',key+str(i),12+308*j,72,300)
    frames.append(im)
movie('Grips',frames,2.4)
frames=[]
for i in range(36):
    im=board(762,456,'Forward    /    Support','BLENDER     /     D13 control                                                       DA05     /     floor and moving 10 cm grid')
    for j,tag in enumerate(['D13','DA05']):
        x=12+374*j
        place(im,tag,f'foot{i}',x,76,364,298)
        d=ImageDraw.Draw(im)
        for t in range(-10,30):
            # Camera on anatomical left. Forward is screen left.
            px=182+(t*.1+1.71072*i/36)*364/(1.04*.87)
            if 0<px<364:d.line((x+px,374,x+px,438),fill='#717584',width=2)
    frames.append(im)
movie('Support',frames,.552,True)
for block in range(2):
    sheet=board(1288,1548,'Matched phase    /    '+('01' if not block else '02'),'BLENDER     /     D13 above DA05     /     Left support at 0, right at 18     /     Frames 0, 6, 12, 18, 24, 30')
    for j in range(4):
        n=block*4+j
        y=78+j*367
        label(sheet,(15,y),dirs[n],18,accent)
        for k,i in enumerate(range(0,36,6)):
            for a,tag in enumerate(['D13','DA05']):
                place(sheet,tag,f'run{n}-{i}',15+211*k,y+30+166*a,164)
    sheet.save(gallery/f'Phase{block+1}.png')
