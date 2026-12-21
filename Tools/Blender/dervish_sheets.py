"""Lay out DA03 review boards from Blender renders and immutable reference crops."""
from pathlib import Path
from math import cos, sin, pi, radians, tan, sqrt
import json
import csv

from PIL import Image, ImageDraw, ImageFont, ImageChops

ROOT = Path(__file__).resolve().parents[2]
ART = ROOT/'art/Dervish'
OUT = ROOT/'Builds/DA03'
REVIEW = ART/'Review'
METRICS = json.loads((OUT/'metrics.json').read_text())
BG, INK, MILK, ACCENT = '#24222c','#2b2833','#edeaf1','#ffb9bc'
PAPER = '#dfdce7'


def load(name):
    if isinstance(name, Image.Image):
        return name
    return Image.open(name if isinstance(name,Path) else OUT/(name+'.png')).convert('RGBA')


def concept(name):
    return load(ART/'Concept'/('DA02-Dervish-'+name+'.png'))


def label(im,xy,text,size=22,color=MILK,bold=False):
    font = ImageFont.truetype('C:/Windows/Fonts/segoeui'+('b' if bold else '')+'.ttf',size)
    ImageDraw.Draw(im).text(xy,text,font=font,fill=color,anchor='lt')


def page(width,height,title,sub):
    im = Image.new('RGB',(width,height),BG)
    label(im,(30,22),title,37,bold=True)
    label(im,(30,77),sub,21)
    label(im,(width-268,30),'SOULVAIL    /    DA03',22,ACCENT,True)
    return im


def put(im,img,x,y,w,h,bg=PAPER,cut=False,black=False):
    img = load(img).convert('RGBA')
    if cut:
        img = img.crop(img.getbbox())
    fill = Image.new('RGB',(w,h),bg)
    s = min(w/img.width,h/img.height)
    img = img.resize((round(img.width*s),round(img.height*s)),Image.Resampling.LANCZOS)
    pos = ((w-img.width)//2,(h-img.height)//2)
    if black:
        fill.paste((12,12,16),(*pos,pos[0]+img.width,pos[1]+img.height),img.getchannel('A'))
    else:
        fill.paste(img,pos,img)
    im.paste(fill,(x,y))


def save(im,name):
    im.save(REVIEW/('DA03-'+name+'.png'))


def grid(name,title,sub,items,n,w,h):
    im = page(52+n*(w+8),132+((len(items)+n-1)//n)*(h+53),title,sub)
    for i,(tag,img) in enumerate(items):
        x,y = 30+(i%n)*(w+8),121+(i//n)*(h+53)
        put(im,img,x,y,w,h)
        label(im,(x+3,y+h+9),tag,19,ACCENT,True)
    save(im,name)


def boards():
    grid('Turnaround','Dervish    /    Unarmed','Blender 4.1   •   Orthographic rotation at fixed scale   /   Anatomical sides',
         [(t,'Open-'+str(a)) for a,t in [(0,'Front'),(90,'Left'),(270,'Right'),(180,'Back'),
          (30,'Front three-quarter'),(135,'Rear three-quarter')]],3,631,631)
    for state in ('Open','Peace'):
        grid('Rotation-'+state,'Full turn    /    '+('Empty hands' if state=='Open' else 'Peaceful carry'),
             'Blender   /   24 steps at 15°   •   Same geometry, floor and studio lights throughout',
             [(str(a)+'°',state+'-'+str(a)) for a in range(0,360,15)],6,343,343)
    grid('Face','Expression    /    Hair and veil','Blender   •   Brow angle, cheek profile, knot and two attached ribbon tails',
         [(t,'Face'+str(a)) for a,t in [(0,'Front'),(33,'Left cheek'),(90,'Left profile'),(180,'Knot'),(236,'Ribbon roots')]]
         + [('Eyes and dial','Detail')],3,608,556)
    grid('Costume','Costume    /    Wrap construction','Blender   •   Left shoulder to right waist   /   Left hip clasp and divided ends',
         [('Front','Costume0'),('Left hip','Costume45'),('Back panel','Costume177'),('Soles','Soles')],2,770,690)
    grid('Hands','Socket study    /    Both grips','Blender   •   Both arms isolated at peaceful carry',
         [(s+'   /   '+t,'Grip.'+s[0].lower()+str(i)) for i,t in enumerate(
          ['Front','Outer side','Top','Three-quarter','Reverse']) for s in ('Right','Left')],2,484,440)
    grid('WarFan','War Fan    /    One shared prop','Blender   •   Fixed radius 0.5375   /   Span 1.01057   /   Depth 0.080   /   Rig units',
         [('DA03   /   Face','Fan0'),('Reverse','Fan180'),('Edge','Fan90'),('Blade relief','Fan56'),
          ('D13   /   Imported FBX','OldFan'),('DA03   /   Slot and web','Grip.r0')],2,800,480)
    poses = [('Peaceful idle','Peace'),('Combat idle','Combat'),('Right guard','Guard'),
             ('Right slash preparation','Draw'),('Wind Glide','Glide'),('Twin opening','Spread')]
    grid('Armed','Dervish    /    War Fans','Blender   •   Unrigged reach studies   /   Static poses, no clips',
         poses,3,683,614)
    grid('Motion','Clearance    /    Oblique and overhead','Blender   •   Compare the same construction at 9° and 57° pitch',
         [(t+'   /   '+v,s+v) for t,s in poses[1:] for v in ('Side','Top')],2,532,440)
    im = page(1832,2028,'The lineup    /    Run roots','Blender   •   Production FBXs at left, DA03 at right   /   Standing reconstructions, no weapons')
    for i,(hero,scale,ratio) in enumerate([('Ranger','.6615215','47.5%'),('Beastmaster','.66','43.9%'),
                                          ('D13','.87','15.1%'),('DA03','.87','32.8%')]):
        x = 25+i*447
        label(im,(x,125),hero+'    /    '+scale,25,ACCENT,True)
        for j,ang in enumerate([0,39,0]):
            put(im,'Line'+hero+str(ang),x,175+590*j,440,583,black=j==2)
        label(im,(x,1965),'Head  /  height     '+ratio,24)
    save(im,'Lineup')
    im = page(1798,2015,'DA02    /    DA03','Left of each pair   •   approved DA02 artwork            Right   •   Blender geometry at comparable height')
    ranges = [(0,548),(585,957),(980,1467),(1476,1962)]
    pairs = [(t,concept('Turnaround').crop((l,0,r,801)),m) for (l,r),t,m in zip(ranges,
             ['Front','Profile','Back','Three-quarter'],['Open-0','Open-90','Open-180','Open-15'])]
    pairs += [('Guard',concept('Armed').crop((968,0,1964,801)),'Guard'),
              ('Overhead',concept('Gameplay').crop((0,0,797,477)),'SpreadTop')]
    for i,(title,a,b) in enumerate(pairs):
        x,y = 25+i%2*887,124+i//2*621
        for j,img in enumerate([a,b]):
            u = x+j*434
            label(im,(u+4,y),title+'    /    '+['DA02','Blender'][j],21,ACCENT,True)
            if j==0:
                put(im,img,u,y+36,427,565)
            else:
                put(im,img,u+8,y+62,411,513,cut=True)
    save(im,'Comparison')


def cards():
    im = page(1860,1230,'Heroes    /    Face and framing','First three portraits from Unity assets   •   DA02 crop   •   DA03 Blender simulation, 20° FOV with standing padding')
    for i,n in enumerate(['Ranger','Dervish','Beastmaster','DA02','DA03']):
        x = 30+361*i
        src = load(ROOT/f'Assets/_Project/Art/UI/Heroes/Portrait_{n}.png') if i<3 else (
            concept('Portrait').crop((199,0,1254,1055)) if i==3 else load('Portrait'))
        label(im,(x,133),'D13' if i==1 else n,22,ACCENT,True)
        put(im,src,x,178,348,348,'#827e87')
        for col,size in enumerate([96,44,44]):
            u = x+col*119
            card = src.resize((size,size),Image.Resampling.LANCZOS)
            if col==2:
                card = ImageChops.multiply(card,Image.new('RGBA',card.size,(71,77,87,89)))
            ImageDraw.Draw(im).rectangle((u,538,u+103,641),'#827e87')
            im.paste(card,(u+52-size//2,590-size//2),card)
            label(im,(u+15,654),['96 px','44 px','Locked'][col],18)
    label(im,(30,712),'Preview   /   0.66   •   Square CharacterStage projection   /   Check toe crops, blade tips and rear headroom',24,ACCENT,True)
    for i in range(4):
        put(im,'Heroes'+str(90*i),30+452*i,766,441,441,'#bdbbc6')
    save(im,'Heroes')


def technical():
    im = page(1890,1520,'Construction    /    Stock links','Blender rest study and source edges   •   Stock joints from Ranger FBX   /   No armature, weights or keyed motion')
    m = METRICS['Rest']
    for i in (0,1):
        layer = Image.new('RGB',(1400,1300),PAPER)
        draw = ImageDraw.Draw(layer)
        def project(p):
            return round(700+p[0]*1400/3.12),round(650+(1.2-p[2])*1400/3.12)
        if i:
            for a,b in json.loads((OUT/'wire.json').read_text()):
                draw.line([project(a),project(b)],INK,1)
        else:
            put(layer,'Rest',0,0,1400,1300)
            for a,b in m['links']:
                draw.line([project(a),project(b)],'#80fff7',6)
                for p in (a,b):
                    x,y = project(p)
                    draw.ellipse((x-10,y-10,x+10,y+10),'#80fff7',INK,2)
        put(im,layer,27+i*922,120,915,850)
    label(im,(31,1006),'Shoulders  0.424     /     Arm links  0.502     /     Leg links  0.3765     /     Rest sole gap  0.1602     /     Rig units',24,ACCENT,True)
    for i,tag in enumerate(['Index','Middle','Ring','Little']):
        label(im,(990,1108+i*52),tag,21)
    draw = ImageDraw.Draw(im)
    for j in range(-3,4):
        a = j*(pi/7-.011)
        def xy(r,s=0):
            return 494+640*(r*sin(a)+s*cos(a)),1450-640*(r*cos(a)-s*sin(a))
        tip = xy(.5375-.005*abs(j))
        draw.line([xy(0),tip],'#94929f',2)
        for s in (-.13,.13):
            draw.line([xy(.5375*.73,.5375*s),tip],ACCENT,4)
        label(im,(tip[0]-29,tip[1]-28),f'{.5375-.005*abs(j):.4f}',18)
    label(im,(236,1471),'Seven tips    /    Fourteen FanWind bevel paths',20)
    label(im,(990,1372),'Grip centre on the socket axis   /   Cap depth ±0.040',22,ACCENT,True)
    label(im,(990,1420),'Closed finger envelope 0.187 along the handle',21)
    label(im,(990,1463),'Midpoint offset 0.0005   /   Recheck after binding',21)
    for i in range(4):
        draw.rounded_rectangle((1150,1100+52*i,1580,1148+52*i),20,'#b96c51')
    draw.line((1370,1068,1370,1344),'#f4e3ce',9)
    draw.ellipse((1321,1153,1419,1251),'#c4c0ce','#fcf8ff',4)
    draw.line((1140,1202,1610,1202),INK,2)
    label(im,(1623,1195),'Socket axis',18)
    save(im,'Technical')


def runboards():
    rows = []
    for width,height in [(1280,720),(1920,1080),(2340,1080)]:
        size = f'{width} x {height}'
        sources = []
        for terrain in ('jungle','sunscar'):
            name = f'mode.{terrain}-Lineup-{height}.jpg'
            path = ROOT/'Logs/D13/after'/name
            copy = OUT/'inputs'/name
            if path.exists():
                copy.parent.mkdir(parents=True,exist_ok=True)
                copy.write_bytes(path.read_bytes())
            source = load(copy)
            assert source.size==(height*16//9,height)
            sources.append(source)
        tags = ['Jungle','The Sunscar']
        im = page(1334,1850,size+'    /    24 headings','1:1 Blender projections on D13 terrain   •   57° pitch, 16 m, 60° short FOV   /   0.87 Run   /   15° steps')
        native = page(1300,1230,size+'    /    Native pixels','D13 Unity crops at left   •   Blender at right   /   1 m test disc + 0.10 m rim in lower rows')
        for k,bg in enumerate(sources):
            terrain = ('jungle','sunscar')[k]
            y = 124+851*k
            label(im,(30,y),tags[k]+'    /    Front at 0°, rear at 180°',20,ACCENT,True)
            u = bg.width//2
            v = height//2-round(32*height/1080)
            for i,angle in enumerate(range(0,360,15)):
                crop = bg.crop((u-100,height//3-128,u+100,height//3+42))
                hero = load(f'Run-Spread-{width}-{angle}')
                assert hero.size==(288,288)
                assert 16<hero.getbbox()[1] and hero.getbbox()[3]<186
                crop.alpha_composite(hero,(-44,-16))
                x = 30+(i%6)*214
                z = y+36+(i//6)*200
                im.paste(crop,(x,z))
                label(im,(x+6,z+174),str(angle)+'°',15)
            y = 126+k*538
            label(native,(30,y),tags[k]+'    /    Unity D13 + frogs',21,ACCENT,True)
            label(native,(801,y),'DA03   /   Blender, front and rear',21,ACCENT,True)
            native.paste(bg.crop((u-368,v-83,u+368,v+83)),(30,y+39))
            for i,angle in enumerate((0,180)):
                crop = bg.crop((u-112,height//3-115,u+112,height//3+51))
                crop.alpha_composite(load(f'Run-Spread-{width}-{angle}'),(-32,-29))
                native.paste(crop,(801+228*i,y+39))
            for j,pose in enumerate(('Combat','Guard','Draw','Glide','Spread')):
                label(native,(30+j*249,y+229),pose,20,bold=True)
                for i,angle in enumerate([0,90,180]):
                    a = load(f'Run-{pose}-{width}-{angle}')
                    # Occupancy at half alpha, using a local ground-plane ellipse.
                    mask = a.getchannel('A').point(lambda x:255 if x>=128 else 0)
                    x0,y0,x1,y1 = mask.getbbox()
                    ppm = height/(32*tan(pi/6))
                    ring = Image.new('L',a.size,0)
                    for r,c in [(1,255),(.9,0)]:
                        rx,ry = r*ppm,r*ppm*sin(radians(57))
                        ImageDraw.Draw(ring).ellipse((144-rx,144-ry,144+rx,144+ry),c)
                        if r==1:
                            disc = ring.copy()
                    def blocked(region):
                        return round(100*ImageChops.multiply(region,mask).histogram()[255]/region.histogram()[255],2)
                    if k==0:
                        rows.append([width,pose,angle,x1-x0,y1-y0,mask.histogram()[255],blocked(disc),blocked(ring)])
                    if i<2:
                        ground = bg.crop((u-144,height//3-144,u+144,height//3+144))
                        ground.paste('#ea6e52',(0,0,288,288),ring)
                        ground.alpha_composite(a)
                        if i==0:
                            native.paste(ground.crop((26,8,262,205)),(30+j*249,y+268))
                        if i==1:
                            label(native,(30+j*249,y+479),f'Side   {x1-x0} x {y1-y0} px',17)
            # Preserve the captured 16:9 panel. Wide uses explicit side gutters.
            full = Image.new('RGB',(width,height),BG)
            full.paste(bg,((width-bg.width)//2,0))
            hero = load(f'Run-Spread-{width}-0')
            full.paste(hero,(width//2-144,height//3-144),hero)
            label(full,(width//2+100,height//3-65),'DA03  /  Blender',19,INK,True)
            label(full,(width//2+100,height//3-37),'Simulated projection',16,INK)
            if width==2340:
                label(full,(15,28),'16:9 source',18)
                label(full,(15,61),'Side gutters',18)
            full.save(OUT/f'Full-{width}-{terrain}.png')
        save(im,'Headings-'+str(width))
        save(native,'Native-'+str(width))
    # Report the full sweep separately, including edge-on cases.
    for width in (1280,1920,2340):
        for angle in range(0,360,15):
            if angle in (0,90,180):
                continue
            hero = load(f'Run-Spread-{width}-{angle}')
            mask = hero.getchannel('A').point(lambda x:255 if x>=128 else 0)
            x,y,r,b = mask.getbbox()
            rows.append([width,'Spread',angle,r-x,b-y,mask.histogram()[255],'',''])
    with (OUT/'pixels.csv').open('w',newline='') as f:
        csv.writer(f).writerows([['width','study','degrees','px_w','px_h','area','disc_pct','rim_pct'],*rows])
    grid('FullFrames','Run    /    Context','Blender above D13 Unity lineup   •   Native frames in Builds   /   Wide projection uses gutters outside the 16:9 captures',
         [(f'{name}   /   {w}',f'Full-{w}-{name}') for w in (1280,1920,2340) for name in ('jungle','sunscar')],2,910,512)


if __name__=='__main__':
    boards()
    cards()
    technical()
    runboards()
