"""Unretouched Unity frame sheets and explicit silhouette masks. Use from the repository root."""
from media import root,out,board,paste,label,ink,muted,accent,bg
from PIL import Image,ImageDraw
import numpy as np
import csv,math,sys,hashlib,shutil

folder=out/'VisualReview'
assert folder.resolve()==folder and shutil.disk_usage(out).free>300*1024**2
folder.mkdir(exist_ok=True)
views=['Ranger','Beastmaster','D13','DA07','DA08']
angles=(0,40,90,180,270)


def shot(view,armed,angle):
    tag='Studio'+({'D13':'D13','DA07':'DA07'}.get(view,'Stage'))
    name=view if view in ('Ranger','Beastmaster') else 'Dervish'
    return out/tag/f'{name}-{armed}-{angle}.png'


def packet(view,armed,angle,black=False):
    with Image.open(shot(view,armed,angle)) as im:
        im.load()
        a=im.getchannel('A')
        x,y,r,b=a.getbbox()
        assert min(x,y,960-r,960-b)>0
        if black:
            return Image.composite(Image.new('RGB',im.size,'#0b1019'),Image.new('RGB',im.size,'#edeae1'),a)
        return Image.composite(im.convert('RGB'),Image.new('RGB',im.size,'#283343'),a)


def studio():
    for armed in ('armed','bare'):
        for black in (False,True):
            im=board(1576,1562,'Studio    /    '+('Equipment' if armed=='armed' else 'Without weapons')+('    /    Silhouettes' if black else ''),
                'Unity orthographic    •    Run scales    •    Shared floor and lighting    •    0°, 40°, 90°, 180°, 270° from left')
            for j,view in enumerate(views):
                y=94+292*j
                for i,angle in enumerate(angles):
                    pic=packet(view,armed,angle,black).crop((45,90,915,890))
                    x=18+308*i
                    im.paste(pic.resize((302,278),Image.Resampling.LANCZOS),(x,y))
                label(im,(26,y+4),view,18,'#263141' if black else accent,True)
            im.save(folder/(armed+('-silhouette' if black else '')+'.png'))
    for tag in ('StudioDA07','StudioD13'):
        for p in (out/tag).glob('*.png'):
            if p.name.startswith('Dervish') and tag=='StudioD13':
                continue
            assert p.read_bytes()==(out/'StudioStage'/p.name).read_bytes(),p
    metric()


def metric():
    # World points after one prefab scale. Front camera is on +Z looking back.
    with (folder/'projection.csv').open('w',newline='') as fp:
        w=csv.writer(fp)
        w.writerow(('version','hero','surface','worldX','worldY','worldZ','width720','height720','width1080','height1080'))
        for tag in ('StudioStage','StudioD13','StudioDA07'):
            for hero in ('Ranger','Beastmaster','Dervish'):
                rows=np.array(list(csv.reader((out/tag/(hero+'-verts.csv')).open())))
                p=rows[:,2:].astype(float)
                names=np.char.lower(rows[:,1])
                parts={'skin':p,'head-bone':p[names=='head'],'foot-bones':p[np.char.startswith(names,'foot')]}
                if hero=='Dervish' and tag!='StudioD13':
                    names=np.asarray((root/'Builds/DA04/surfaces.txt').read_text().splitlines())
                    assert len(names)==len(p)
                    for n in ('Cheeks','Brow','Eye','Headband','Veil','Crown'):
                        parts[n]=p[names==('Head / '+n)]
                    parts['boots']=p[np.char.startswith(names,'Boot.')]
                for part,v in parts.items():
                    if not len(v):
                        continue
                    a=math.radians(57)
                    x,y,z=v.T
                    depth=16-z*math.cos(a)-y*math.sin(a)
                    size=540/math.tan(math.pi/6)
                    px=np.ptp(size*x/depth)
                    py=np.ptp(size*(y*math.cos(a)-z*math.sin(a))/depth)
                    w.writerow([tag,hero,part,*np.ptp(v,axis=0),px*2/3,py*2/3,px,py])


def warning(tag):
    name='mode.sunscar-1920-t496.png'
    group=out/tag
    sheet=board(1320,453,'The Sunscar    /    Warning at 4.97 s','PlayMode    •    1920 × 1080    •    Same paused simulation tick    •    Native pixels    •    Wind and waves isolated together')
    for i,(key,title) in enumerate([('ground-','Bare terrain'),('danger-','Telegraph'),('model-','Model and telegraph'),('','Full effects')]):
        x=24+i*322
        label(sheet,(x,100),title,19,accent,True)
        paste(sheet,group/(key+name),(x,145),box=(143,149,457,429))
    sheet.save(folder/(tag+'-warning.png'))


def compare(tags):
    im=board(1368,1222,'Combat    /    Three matched builds','PlayMode    •    1920 × 1080 native crops    •    Jungle above    •    The Sunscar below')
    for j,(tag,name) in enumerate(zip(tags,['D13','DA07','DA08'])):
        x=20+j*446
        label(im,(x,96),name,22,accent,True)
        for k,(g,n,time) in enumerate([('jungle','-air-1920-run16','Glide    /    170 ms'),('jungle','-air-1920-run316','Crosswind    /    3.17 s'),
                                       ('sunscar','-1920-t496','Moving wave    /    4.97 s'),('sunscar','-air-1920-fall144','Dust    /    1.44 s')]):
            y=135+k*270
            paste(im,out/tag/('mode.'+g+n+'.png'),(x,y+26),box=(80,169,520,408))
            label(im,(x,y),time,16,muted)
    im.save(folder/'Combat.png')


def bosses(tag):
    d=out/(tag+'Gallery')
    board1=board(1326,886,'Boss encounters    /    '+tag,'Actual event captures    •    1920 × 1080 originals    •    Seed 17    •    Jungle 25 and The Sunscar 25 and 30')
    for j,key in enumerate(('mode.jungle-25-boss40','mode.sunscar-25-FeatherRain','mode.sunscar-30-LungeTravel','mode.sunscar-30-SpinActive')):
        x=18+652*(j%2)
        y=86+396*(j//2)
        label(board1,(x,y),key,18,accent,True)
        paste(board1,d/(key+'-1080.jpg'),(x,y+28),(640,360))
    board1.save(folder/(tag+'-boss.png'))


def dance(tag):
    d=out/(tag+'Gallery')
    im=board(1344,903,'Crescent Dance    /    '+tag,'PlayMode    •    Jungle    •    Native crops    •    Clock relative to the first Core release')
    for k,(key,title) in enumerate([('Launch','Release'),('Launch060','60 ms'),('Launch200','200 ms'),('Launch350','350 ms'),
                                    ('Twin','Twin'),('Trance','Trance'),('Finale','Finale'),('Fragments','Fragments')]):
        x=16+(k%4)*330
        y=88+(k//4)*396
        label(im,(x,y),title,19,accent,True)
        paste(im,d/('mode.jungle-'+key+'-1080.jpg'),(x,y+32),box=(798,285,1122,643))
    im.save(folder/(tag+'-dance.png'))


if __name__=='__main__':
    globals()[sys.argv[1]](*([sys.argv[2:]] if sys.argv[1]=='compare' else sys.argv[2:]))
