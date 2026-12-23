"""Matched Unity capture sheets. Never read a concept image or substitute another model."""
from capture import *
from PIL import ImageDraw, ImageFont, ImageOps

art=root/'art/Dervish/Review'
review=out/'Review'
review.mkdir(exist_ok=True)
baseline=root/'Tools/DA09/media.py'
code=baseline.read_text()
exec(code[code.index('dark='):code.index('def save')])
exec(code[code.index('def pic'):code.index('def studio')])
studio=out/'StudioFinal'
heroes=[(studio,'Ranger','Ranger'),(prior/'StudioDA09','Beastmaster','Beastmaster'),
        (prior/'StudioD13','Dervish','D13'),(prior/'StudioDA09','Dervish','DA10'),(studio,'Dervish','Bladedancer')]
paper='#d5d6de'
def save(im,n,tracked=True):
    p=art/('B02-'+n+'.png') if tracked else review/(n+'.png')
    if p.exists():
        # Keep the pilot sheet and its hash on the first revision.
        if Image.open(p).convert('RGB').tobytes()==im.convert('RGB').tobytes():return
        dst=review/('Pilot-'+p.name)
        assert not dst.exists()
        p.rename(dst)
    with p.open('xb') as f:im.save(f,format='PNG')
    with Image.open(p) as check:check.load()

def plate(im,path,xy,size,box=None,black=False):
    with Image.open(path) as raw:
        layer=raw.convert('RGBA')
        if box:layer=layer.crop(box)
        if black:layer=Image.composite(Image.new('RGBA',layer.size,'#171722'),Image.new('RGBA',layer.size),layer.getchannel('A'))
        layer=layer.resize(size,Image.Resampling.LANCZOS)
        frame=Image.new('RGB',size,paper)
        frame.paste(layer,mask=layer.getchannel('A'))
        im.paste(frame,xy)

def studios():
    for path,hero,title in heroes[:2]:
        for shot in (prior/'StudioDA09').glob(hero+'-armed-*.png'):
            assert sha(shot)==sha(studio/shot.name),shot
    for kind in ('armed','bare'):
        for silhouette in [False,True]:
            im=board(1440,1462,('Armed' if kind=='armed' else 'Unarmed')+(' silhouettes' if silhouette else ' studio'),
              'Unity    /    Same lighting and camera at Run scales    /    Front, 40°, right, back and left')
            for j,(folder,hero,title) in enumerate(heroes):
                y=94+272*j
                label(im,18,y+96,title,18,cyan)
                for i,angle in enumerate([0,40,90,180,270]):
                    plate(im,folder/f'{hero}-{kind}-{angle}.png',(152+i*254,y),(250,265),(140,140,820,861),silhouette)
            save(im,kind+('-silhouette' if silhouette else ''),not silhouette)
    im=board(1440,857,'Dervish    /    Bladedancer','Unity    /    Peaceful Idle, frame zero    /    0.87 Run scale    /    Shared camera and floor')
    for i,(folder,hero,title) in enumerate(heroes[-2:]):
        x=16+i*708
        label(im,x,91,title,21,cyan)
        plate(im,folder/'Dervish-armed-0.png',(x,131),(700,708),(130,145,830,853))
    save(im,'Pair')
    im=board(1320,781,'The five studio controls','Unity    /    Same Run scales and standing floor    /    Historical D13 in the centre')
    for i,(folder,hero,title) in enumerate(heroes):
        x=14+i*260
        label(im,x,100,title,19,cyan)
        for j,kind in enumerate(('bare','armed')):
            plate(im,folder/f'{hero}-{kind}-0.png',(x,144+311*j),(252,300),(130,40,830,873))
    save(im,'Lineup')
    im=board(1440,852,'Costume    /    Bladedancer','Unity detail cameras    /    Swept diadem, cuff, anatomical left shoulder, wrist chevrons, stepped sash and lower wraps')
    for i,key in enumerate(['crown','wrap']):
        plate(im,studio/f'Dervish-{key}.png',(18+706*i,110),(698,698))
    save(im,'Costume')
    im=board(1440,1150,'War Fans    /    Seven blades','Unity    /    Shared prop from both faces    /    Anatomical left grip and right grip, each viewed from both sides')
    for i,key in enumerate(['fan1','reverse']):
        label(im,18+i*705,96,('Face A','Face B')[i],18,cyan)
        plate(im,studio/f'Dervish-{key}.png',(18+705*i,132),(697,525),(0,72,960,795))
    for i,(side,sign) in enumerate([('l',1),('l',-1),('r',1),('r',-1)]):
        x=18+352*i
        label(im,x,686,('Left' if side=='l' else 'Right')+('    /    A' if sign==1 else '    /    B'),18,cyan)
        plate(im,studio/f'Dervish-WarFan.{side}-grip{sign}.png',(x,728),(344,344))
    save(im,'Fans')

def menu():
    preview=Frames('MenuLook','MenuIntegrated')
    def frame(folder,name):
        return Image.open(folder/name) if folder.parent==prior else Image.fromarray(preview.load(name))
    im=board(1320,874,'Heroes    /    Framing B','Unity    /    Top row DA10, bottom row Bladedancer    /    Preview clone at 0.66    /    Four 90° drag samples')
    for j,(folder,title) in enumerate([(prior/'MenuDA09','DA10'),(out/'MenuLook','Bladedancer')]):
        label(im,18,92+384*j,title,18,cyan)
        for i,k in enumerate([0,90,180,270]):
            with frame(folder,f'1280-owned-en-{k}.png') as raw:
                im.paste(raw.crop((109,252,427,582)),(18+322*i,130+384*j))
    save(im,'Heroes')
    im=board(1300,841,'Heroes    /    Card and pedestal','Unity    /    Locked English and owned Pseudo    /    DA10 left and private Bladedancer clone right')
    for j,key in enumerate(['locked-en-0','owned-pseudo-90']):
        for i,folder in enumerate([prior/'MenuDA09',out/'MenuLook']):
            with frame(folder,'1280-'+key+'.png') as raw:
                im.paste(raw.resize((632,356),Image.Resampling.LANCZOS),(14+i*640,94+j*362))
    save(im,'Menu',False)

def load(tag,line=False):
    g=group(tag,line)
    if tag!='B02':
        g.dest=prior/g.dest.name
        g.index=g.dest/'pixels.csv'
        with g.index.open() as f:g.done={r[0]:r[1:] for r in csv.reader(f)}
    return g

def lineup():
    a,b,c=[load(tag,True) for tag in ('D13','DA09','B02')]
    im=board(1300,900,'Run    /    Jungle and Sunscar','Native 1080p crops    /    57° pitch, 16 m, 60° short FOV    /    Same depth and a frog 3.2 m ahead')
    for i,(tag,hero,name) in enumerate([(c,'ranger','Ranger'),(c,'beastmaster','Beastmaster'),(a,'dervish','D13'),(b,'dervish','DA10'),(c,'dervish','Bladedancer')]):
        x=24+i*252
        label(im,x,88,name,18,cyan)
        for j,(g,k) in enumerate([('jungle',0),('sunscar',6)]):
            im.paste(pic(tag,f'mode.{g}-{hero}-1920-yaw{k}.png',(178,64,422,435)),(x,124+378*j))
    save(im,'Run')

def warning():
    a,b=load('DA09'),load('B02')
    im=board(1288,805,'Sunscar    /    Warning overlap','Native 1080p crops    /    Same sample in each column    /    Moving area and rim peaks from DA09')
    for j,name in enumerate(['mode.sunscar-ground-1920-run16.png','mode.sunscar-1920-t500.png']):
        y=92+352*j
        label(im,22,y,('Glide opening    /    run16','Crescent passing over the near rim    /    t500')[j],19,cyan)
        for k,(g,prefix,desc) in enumerate([(b,'danger-','Warning alone'),(b,'model-','Bladedancer without effects'),(a,'','DA10'),(b,'','Bladedancer')]):
            x=22+312*k
            label(im,x,y+34,desc,17)
            im.paste(pic(g,prefix+name,(147,146,453,422)),(x,y+65))
    save(im,'Warning')
    for n in ('mode.jungle-ground-1280-fullrun16.png','mode.sunscar-1920-full496.png','mode.sunscar-2340-full500.png'):
        save(pic(b,n),n[:-4],False)

def scenes():
    for title,keys,folders in [
        ('Crowd',['Dense18','Dense28','Dense40'],[prior/'DA09Crowd',out/'Crowd']),
        ('Bosses',['mode.jungle-25-boss10','mode.sunscar-25-FeatherRain','mode.sunscar-30-LungeTell','mode.sunscar-30-SpinActive','mode.sunscar-30-Returning'],[prior/'EffectsRanksDA09Gallery',out/'EffectsRanksB02Gallery'])]:
        im=board(1312,127+len(keys)*372,title+'    /    Campaign','Unity    /    Two warnings and 18, 28, 40 enemies' if title=='Crowd' else 'Unity    /    Event-matched samples with independent particle clocks')
        for i,folder in enumerate(folders):
            label(im,18+i*642,87,['DA10','Bladedancer'][i],20,cyan)
            for j,name in enumerate(keys):
                with Image.open(folder/(name+'-1080.jpg')) as raw:
                    im.paste(raw.resize((636,358),Image.Resampling.LANCZOS),(18+i*642,124+j*372))
        save(im,title)
    for ground in ['jungle','sunscar']:
        im=board(1300,1428,ground.title()+'    /    Combat','Native 1080p crops    /    DA10 above Bladedancer at every event')
        for k,key in enumerate(['Right','Left','Twin','Trance','Crosswind3','Finale','Turn','Barrier','Lethal','Wisps','Dust','Hold']):
            x,y=16+(k%4)*318,94+(k//4)*444
            label(im,x,y,key,16,cyan)
            for i,folder in enumerate([prior/'EffectsCleanDA09Gallery',out/'EffectsCleanB02Gallery']):
                with Image.open(folder/f'mode.{ground}-{key}-1080.jpg') as raw:
                    im.paste(raw.crop((804,400,1116,598)),(x,y+32+i*201))
        save(im,'Events-'+ground,False)

def poses():
    folder=out/('StudioWider' if (out/'StudioWider').exists() else 'StudioPoses')
    keys=sorted(p.stem for p in (out/'Geometry').glob('*.pose'))
    assert len(keys)==11
    for i in [0,6]:
        block=keys[i:i+6]
        im=board(1538,96+389*len(block),'Surface checks    /    Baked Unity samples','Unity preview stage    /    Front and sides at Run scale    /    Right column uses a 57 degree perspective check')
        for j,k in enumerate(block):
            y=94+389*j
            label(im,18,y+100,k.split('-')[0],20,cyan)
            label(im,18,y+134,k.split('-',1)[1],15)
            for x,angle in enumerate([0,90,270]):
                plate(im,folder/f'Dervish-{k}-{angle}.png',(174+368*x,y),(365,379),(62,36,898,904))
            plate(im,folder/f'Dervish-{k}-pitch.png',(1280,y+66),(247,247),(357,319,604,566))
        save(im,'Contact'+str(1+i//6),False)

def movies():
    a,b=load('DA09'),load('B02')
    stream=(root/'Tools/DA08/stream.py').read_text().replace('from media import gallery,Image','')
    env=dict(Image=Image,gallery=review)
    exec(compile(stream,'stream.py','exec'),env)
    for name,kind,begin,end in [('Dance','run',0,640),('Warnings','t',428,552),('Defeat','fall',4,220),('Combat','t',0,836)]:
        frames=env['Pair']()
        for tick in range(begin,end+1,4):
            im=Image.new('RGB',(744,662),dark)
            label(im,14,7,'DA10',21,cyan)
            label(im,380,7,'Bladedancer',21,cyan)
            label(im,552,10,f'{name}   /   tick {tick:03d}',16)
            for i,g in enumerate([a,b]):
                for j,ground in enumerate(['jungle','sunscar']):
                    key='mode.'+ground+('-air' if kind!='t' else '')+'-1920-'+kind+str(tick)+'.png'
                    im.paste(pic(g,key,(120,135,480,435)),(8+i*368,46+j*306))
            frames.append(im)
        for suffix,ms in [('',40),('-quarter',160)]:
            dest=review/(name+suffix+'.webp')
            if not dest.exists():
                env['movie'](name+suffix,frames,ms)
            with Image.open(dest) as im:
                assert im.n_frames==len(frames.items)
                for i in range(im.n_frames):
                    im.seek(i)
                    im.load()
                    assert im.info['duration']==ms
                print(dest.name,im.n_frames,ms,sha(dest))

if __name__=='__main__':
    for op in sys.argv[1:]:
        assert op in ('studios','menu','lineup','warning','scenes','movies','poses')
        globals()[op]()
