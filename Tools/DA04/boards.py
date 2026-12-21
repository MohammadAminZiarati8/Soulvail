"""DA04 review layouts. Draw diagrams only from measured geometry and camera output."""
import math
import sys
from PIL import Image,ImageFont,ImageDraw,ImageChops
from measure import *
ROOT=OUT.parents[1]
A=OUT/'A'
D=OUT.parent/'DA03'
B=OUT/'Baked'
U=OUT/'ReviewStudio'
C=OUT/'BaselineStudio'
ART=ROOT/'art/Dervish/Review'
PAPER='#dedde6'
BG='#211f2a'
INK='#fff2dd'
ACC='#ffc1ab'

def text(im,x,y,s,size=21,fill=INK,bold=False):
    font=ImageFont.truetype('C:/Windows/Fonts/segoeui'+('b' if bold else '')+'.ttf',size)
    ImageDraw.Draw(im).text((x,y),s,font=font,fill=fill)

def page(w,h,title,sub):
    im=Image.new('RGB',(w,h),BG)
    text(im,28,15,'DA04    /    '+title,36,INK,True)
    text(im,30,69,sub,20,ACC)
    return im

def put(dst,src,x,y,w,h,paper=PAPER):
    if not isinstance(src,Image.Image):src=Image.open(str(src)+'.png')
    src=src.convert('RGBA')
    s=min(w/src.width,h/src.height)
    src=src.resize((round(s*src.width),round(s*src.height)),Image.Resampling.LANCZOS)
    buf=Image.new('RGB',(w,h),paper)
    buf.paste(src,((w-src.width)//2,(h-src.height)//2),src)
    dst.paste(buf,(x,y))

def save(im,key):
    im.save(ART/('DA04-'+key+'.png'))

def grid(key,title,sub,items,n,w,h):
    im=page(48+n*(w+8),124+math.ceil(len(items)/n)*(h+51),title,sub)
    for i,(name,src) in enumerate(items):
        x,y=28+i%n*(w+8),115+i//n*(h+51)
        put(im,src,x,y,w,h)
        text(im,x+4,y+h+5,name,19)
    save(im,key)

def studio():
    angles=[0,90,180,270,45]
    grid('Binding','The approved surface and the skin','Blender 4.1    /    Same peaceful carry, orthographic span 2.70    /    Hand and head silhouettes use the same floor',
        [('DA03    /    '+str(a)+'°',D/f'Peace-{a}') for a in angles]+[('DA04    /    '+str(a)+'°',A/f'Peace{a}') for a in angles],5,400,400)
    items=[]
    for angle in [0,40,90,180,270]:
        for tag,path,hero in [('Ranger',C,'Ranger'),('Beastmaster',C,'Beastmaster'),('D13',C,'Dervish'),('DA04',U,'Dervish')]:
            items.append((tag+'   /   '+str(angle)+'°',path/(hero+str(angle))))
    grid('Studio','Same floor, four silhouettes','Unity    /    Production wrappers, Run scales    /    D13 idle at frame zero and DA04 static prefab    /    Orthographic, baked skins',items,4,386,386)
    im=page(1828,1510,'Heroes and portrait feasibility','Unity CharacterStage   /   960 × 960 at 0.66   /   Static candidate   /   Review-only portrait, production art unchanged')
    for j,path in enumerate([C,U]):
        for i in range(4):
            put(im,path/('Preview'+str(i)),28+445*i,115+487*j,436,436)
            text(im,30+445*i,555+487*j,('D13' if j==0 else 'DA04')+'   /   '+str(90*i)+'°')
    for i,(tag,path) in enumerate([('D13',C),('DA04',U)]):
        src=Image.open(path/'Portrait.png').convert('RGBA')
        x=28+890*i
        put(im,src,x,1100,385,385,'#94929d')
        text(im,x+410,1120,tag+'    /    20°',26,ACC,True)
        for col,size in enumerate([96,44,44]):
            a=x+410+col*136
            card=src.resize((size,size),Image.Resampling.LANCZOS)
            if col==2:card=ImageChops.multiply(card,Image.new('RGBA',card.size,(71,77,87,89)))
            ImageDraw.Draw(im).rectangle((a,1200,a+123,1323),'#94929d')
            im.paste(card,(a+62-size//2,1262-size//2),card)
            text(im,a,1340,['96 px','44 px','Locked'][col])
    save(im,'Heroes')
    im=page(1600,956,'Player capsule','Unity front captures with measured technical overlay    /    Height 1.80 m    /    Radius 0.45 m    /    Render scale unchanged')
    for i,(tag,path) in enumerate([('D13',C),('DA04',U)]):
        src=Image.open(path/'Dervish0.png').convert('RGB')
        dr=ImageDraw.Draw(src)
        ppm=960/2.96
        base=480+ppm*1.12
        dr.rounded_rectangle((480-.45*ppm,base-1.8*ppm,480+.45*ppm,base),radius=.45*ppm,outline=INK,width=4)
        dr.line((0,base,960,base),INK,3)
        put(im,src,28+i*776,116,768,768)
        text(im,31+i*776,892,tag+'   /   0.87')
    save(im,'Capsule')

def technical():
    src=json.loads((A/'Dervish_Body.json').read_text())
    bones=json.loads((A/'bones.json').read_text())
    names=list(bones)
    im=page(2064,1860,'Rig_Medium    /    40 transforms','Blender rest pose    /    Stock links in teal, secondary chains in pink, segment ends in amber    /    Vertex colour shows primary bone, blended by weight')
    def xy(p):
        return 490+int(p[0]*960/3.25),490+int((1.2-p[2])*960/3.25)
    layer=Image.new('RGB',(980,980),PAPER)
    put(layer,A/'Rest0',10,10,960,960)
    dr=ImageDraw.Draw(layer)
    for name,row in bones.items():
        a,b=xy(row['head']),xy(row['tip'])
        c='#168596' if name[0].islower() else '#e79d35' if 'End' in name else '#ea5d88'
        dr.line((a,b),'#231f2f',9)
        dr.line((a,b),c,5)
        dr.ellipse((a[0]-6,a[1]-6,a[0]+6,a[1]+6),fill=c,outline=INK,width=2)
    im.paste(layer,(28,110))
    pos=np.array(src['vertices'])[:,[0,2,1]]*[1,-1,1]
    wire=Image.new('RGB',layer.size,PAPER)
    dr=ImageDraw.Draw(wire)
    for tri in src['faces']:
        dr.polygon([xy(pos[k]) for k in tri],outline='#514b61')
    im.paste(wire,(1025,110))
    import colorsys
    cmap={n:np.array(colorsys.hsv_to_rgb((i*.618)%1,.64,.85))*255 for i,n in enumerate(names)}
    colors=[sum(cmap[n]*t for n,t in weights) for weights in src['weights']]
    for j in [0,1]:
        weights=Image.new('RGB',(608,718),PAPER)
        dr=ImageDraw.Draw(weights)
        def proj(a):
            x,y,z=pos[a]
            return 304+int((x if not j else y)*245),660-int(z*250)
        for tri in sorted(src['faces'],key=lambda t:sum(pos[k,1] if not j else -pos[k,0] for k in t),reverse=True):
            dr.polygon([proj(k) for k in tri],fill=tuple(np.mean([colors[k] for k in tri],axis=0).astype(int)))
        im.paste(weights,(28+j*618,1108))
    for i,n in enumerate(names):
        x,y=1280+i//20*378,1118+(i%20)*35
        ImageDraw.Draw(im).rectangle((x,y+5,x+16,y+21),fill=tuple(cmap[n].astype(int)))
        text(im,x+24,y,str(i+1).zfill(2)+'   '+n+'   /   '+(bones[n]['parent'] or '—'),16)
    save(im,'Rig')

def motion():
    views=['Front','Side','Run']
    cases=['Prefab0','Combat0','Guard0','Draw0','Spread0','Glide0','Recoil36','Fall36']
    grid('Poses','Bound poses','Unity BakeMesh rendered in Blender    /    Temporary probes only    /    Front, oblique and 57° orthographic inspection',
         [(k+'   /   '+v,B/(k+v)) for k in cases for v in views],3,414,367)
    grid('Running','Raw KayKit Running_A','Unity Animator   /   120 Hz   /   Raw slot keys retained as a failure control   /   Blender renders of the sampled mesh',
         [(f'{i/120:.2f} s   /   '+v,B/f'Running_A{i}{v}') for v in views for i in range(0,96,12)],4,390,346)
    grid('Joints','Deformation loops and overlaps','Unity BakeMesh rendered in Blender    /    Flex is a destructive stress pose    /    Hair tie and panel twist use Recoil',
         [(tag+'   /   '+part,B/(tag+part)) for tag in ['Rest0','Flex36','Recoil36'] for part in ['Shoulder','Elbow','Wrist','Hip','Knee','Ankle','Knot','Tail']],4,378,378)
    grid('Limits','Motion limits','Unity BakeMesh rendered in Blender   /   Temporary extremes and contact controls   /   No animation take exported',
         [(k+'   /   '+v,B/(k+v)) for k in ['Track18','Cross23','Cross36','CrossFit36','Flex36','FlexFit36','Running_A19','NeutralSlots19'] for v in views],3,402,360)
    for s in ['l','r']:
        items=[]
        for tag,folder,stem in [('DA03',D,'Grip.'),('Bound',A,'PeaceWarFan.'),('Unity bake',B,'Prefab0'),('Guard',B,'Guard0'),('Flex',B,'Flex36')]:
            for i,angle in enumerate(['Front','Side','Top','Oblique','Reverse']):
                items.append((tag+'   /   '+angle,folder/(stem+s+str(i))))
        grid('Grip-'+s,'Left hand' if s=='l' else 'Right hand','Blender renders    /    Rows 3–5 use Unity BakeMesh    /    0.187 finger span    /    0.0005 axial offset    /    Both cap faces checked',items,5,367,338)

if __name__=='__main__':
    for name in sys.argv[1:]:
        globals()[name]()
