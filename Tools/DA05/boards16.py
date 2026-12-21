"""Show the expanded Unity sampling and compare the prior failed bearings."""
from stage import out,root,wide,src
from PIL import Image,ImageDraw,ImageFont
import csv,shutil,math
assert wide
gallery=out/'Gallery'
gallery.mkdir(exist_ok=True)
code=(src/'boards.py').read_text(encoding='utf-8')
exec(code[code.index("bg="):code.index("frames=[]")])
mint='#70e2cc'
def deliver(im,key):
    path=gallery/(key+'.png')
    im.save(path)
    shutil.copyfile(path,root/'art/Dervish/Review'/('DA05-16-'+path.name))
def rowtext(k):
    return f'{22.5*k:g}°'
def draw_motion():
    frames=[]
    for frame in range(0,72,4):
        im=board(1000,1110,'DA05    /    Sixteen bearings','UNITY BAKEMESH    /    Blender projections    /    3.10 m/s    /    New headings in cyan    /    Guard on new headings')
        for k in range(16):
            x,y=12+244*(k%4),74+257*(k//4)
            place(im,'Directions',f'run{k}-{frame}',x,y,231)
            label(im,(x+4,y+232),rowtext(k),16,mint if k%2 else ink)
        frames.append(im)
    movie('Sixteen',frames,1.71072/3.1,True)
    sheet=board(1190,1760,'New bearings    /    Guarded run','UNITY BAKEMESH    /    Blender projections    /    Phases 0, 1/6, 2/6, 3/6, 4/6, 5/6    /    3.10 m/s')
    for j,k in enumerate(range(1,16,2)):
        y=75+210*j
        label(sheet,(15,y),rowtext(k),17,mint)
        for i in range(6):
            place(sheet,'Directions',f'run{k}-{12*i}',15+i*194,y+24,182)
    deliver(sheet,'Phases')
def chart():
    rows=list(csv.DictReader((out/'comparison.csv').open()))
    im=board(1200,722,'Planted foot    /    Before and after','UNITY ANIMATOR    /    Maximum ankle displacement over support    /    Both feet at 3.10 and 3.41 m/s')
    d=ImageDraw.Draw(im)
    def peak(field):return max(float(r[field]) for r in rows if r[field])
    label(im,(30,96),f'8 directions    /    {peak("priorMM"):.3f} mm peak',23,accent)
    label(im,(544,96),f'16 directions    /    {peak("maxMM"):.3f} mm peak',23,mint)
    x=lambda a:72+3*a
    y=lambda v:570-30*v
    for v in range(0,15,2):
        color='#f7cd8b' if v==6 else '#555462'
        d.line((x(0),y(v),x(360),y(v)),fill=color,width=2)
        label(im,(32,y(v)-11),str(v),16,ink)
    label(im,(995,99),'Limit    /    6 mm',20,'#f7cd8b')
    for k in range(9):
        label(im,(x(k*45)-13,583),str(45*k)+'°',16)
    n=sum(bool(r['priorMM']) for r in rows)
    failures=sum(float(r['priorMM'])>=6 for r in rows if r['priorMM'])
    old=[max(float(r['priorMM']) for r in rows if float(r['bearing'])==i*360/(n//4)) for i in range(n//4)]
    d.line([(x(i*360/len(old)),y(val)) for i,val in enumerate(old+old[:1])],fill=accent,width=3)
    peaks=[max(float(r['maxMM']) for r in rows if float(r['bearing'])==i*360/128) for i in range(128)]
    d.line([(x(i*360/128),y(val)) for i,val in enumerate(peaks+peaks[:1])],fill=mint,width=4)
    label(im,(34,628),f'Rose line    /    {n//4} test headings, {failures} of {n} windows failed',19,accent)
    label(im,(34,664),'Cyan line    /    128 test headings, all 512 windows passed    /    Maximum at 258.75°, left foot',19,mint)
    deliver(im,'Support')
if __name__=='__main__':
    chart()
    draw_motion()

