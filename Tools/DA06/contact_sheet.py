"""Use the same orthographic projection and floor line on all five bakes."""
from gallery import *

folder=out/'Contacts'
data=list(csv.reader((folder/'index.csv').open()))
im=board(1336,1726,'DA06    /    Floor contact and matched controls',
         'UNITY BAKEMESH    •    Front and side details, whole pose    /    Cyan line at floor level    /    Distances from unrounded vertices')
draw=ImageDraw.Draw(im)
notes=['Fixed clock    /    −720°/s','Fixed clock    /    +720°/s',
       'View clock    /    start 2/32','View clock    /    start 3/32','PlayMode    /    reversal']
for i,(job,study,t,h) in enumerate(data):
    y=89+322*i
    for j in range(3):
        x=10+j*310
        tileImage=Image.open(folder/f'{i}-{j}.png').convert('RGBA').resize((304,304),Image.Resampling.LANCZOS)
        im.paste('#dbe0e6',(x,y,x+304,y+304))
        im.paste(tileImage,(x,y),tileImage)
        if j<2:
            ground=y+round(304*(.5+.32/1.35))
            draw.line((x,ground,x+303,ground),fill='#00899d',width=2)
    label(im,954,y+43,notes[i],20)
    label(im,954,y+96,study,21)
    label(im,954,y+145,f'{float(t)*1000:.3f} ms',19)
    label(im,954,y+191,f'{float(h):+.3f} mm',27,'#ffa18c' if float(h)<0 else '#8de5e0')
save(im,'Contacts')
