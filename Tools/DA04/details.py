"""Projection and silhouette diagrams from staged meshes and the saved Blender source."""
from boards import *

def silhouette(path):
    img=Image.open(str(path)+'.png').convert('RGBA')
    out=Image.new('RGBA',img.size,(35,30,42,255))
    out.putalpha(img.getchannel('A'))
    return out

views=[0,90,180,270,45]
grid('Silhouettes','Silhouette and equipment','Blender    /    The empty DA03 hand opens. The bound fist stays closed when the prop is hidden.    /    Same lighting and framing',
     [('DA03 open    /    '+str(a)+'°',D/f'Open-{a}') for a in views]+
     [('DA04 closed    /    '+str(a)+'°',A/f'Body{a}') for a in views]+
     [('DA03 armed    /    '+str(a)+'°',silhouette(D/f'Peace-{a}')) for a in views]+
     [('DA04 armed    /    '+str(a)+'°',silhouette(A/f'Peace{a}')) for a in views],5,364,364)
im=page(1770,1160,'FanWind    /    7 tips, 14 edge paths','Technical projection of the imported mesh    /    Local −X up    /    Coral lines use the live FanWind formula    /    Front and reverse share one mesh')
p,t,n,u,_=mesh('fan')
atlas=Image.open(A/'T_Dervish_Albedo.png').convert('RGB')
for j in range(2):
    cx=450+j*868
    def xy(v):
        return cx+800*v[2]*(1-2*j),590+800*v[0]
    draw=ImageDraw.Draw(im)
    for tri in sorted(t,key=lambda tri:(1-2*j)*p[tri,1].mean()):
        c=u[tri[0]]
        color=atlas.getpixel((int(c[0]*128),int((1-c[1])*64)))
        draw.polygon([xy(p[a]) for a in tri],fill=color)
    for i in range(-3,4):
        a=i*(math.pi/7-.011)
        ray=np.array([-math.cos(a),0,math.sin(a)])
        side=np.array([ray[2],0,-ray[0]])
        tip=xy(.5375*(1-.0093*abs(i))*ray)
        for s in [-1,1]:
            point=xy(.5375*(.73*ray+.13*s*side))
            draw.line((tip,point),'#fa8065',3)
        x,y=tip
        draw.ellipse((x-6,y-6,x+6,y+6),fill=INK,outline=BG)
    text(im,cx-242,660,'0.5225     0.5275     0.5325     0.5375     0.5325     0.5275     0.5225',17)
for i,(tag,path) in enumerate([('DA03',D/'Grip.r0'),('DA04',B/'Prefab0r0'),('DA03',D/'Grip.l0'),('DA04',B/'Prefab0l0')]):
    put(im,path,27+430*i,705,420,389)
    text(im,30+430*i,1098,tag+'    /    '+('Right' if i<2 else 'Left'))
save(im,'FanWind')

# Keep failed controls visible. A deeply folded raw stride is separate from the fitted wrist.
grid('Controls','Raw keys and neutral slots','Unity BakeMesh rendered in Blender    /    Running_A at 158 ms    /    Front, oblique and back    /    First and third rows show the raw cap conflict',
     [(label+'   /   '+side,B/(key+'19'+s+str(i))) for s,side in [('l','Left'),('r','Right')]
      for label,key in [('Raw','Running_A'),('Neutral slots','NeutralSlots')] for i in (0,3,4)],3,423,388)

grid('Solutions','Crossing, back panel and lift',
     'Blender from Unity BakeMesh    /    Temporary probes at 120 Hz    /    Times in seconds    /    Sweep 9 is a failed control',
     [(label+'    /    '+v,B/(key+v)) for key,label in [
         ('Sweep924','Sweep 9    0.20'),('Sweep930','Sweep 9    0.25'),
         ('Sweep024','Sweep 0    0.20'),('Sweep030','Sweep 0    0.25'),('Sweep036','Sweep 0    0.30'),
         ('Running_A19','Raw    0.158'),('Panel3519','Panel +35°    0.158'),('FlexFit36','Lift    0.30')]
      for v in ['Front','Side','Run']],3,410,364)

