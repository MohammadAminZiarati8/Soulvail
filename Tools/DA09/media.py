"""Contact sheets and timed comparisons from fresh Unity renders only."""
from audit import *
from PIL import ImageDraw, ImageFont, ImageOps
art=root/'art/Dervish/Review'
review=out/'Review'
review.mkdir(exist_ok=True)
dark='#101922'
ink='#f2f4f4'
cyan='#75e6e9'
def label(im,x,y,s,size=19,color=ink,bold=True):
    font=ImageFont.truetype('C:/Windows/Fonts/'+('segoeuib.ttf' if bold else 'segoeui.ttf'),size)
    ImageDraw.Draw(im).text((x,y),s,font=font,fill=color)
def board(w,h,title,sub):
    im=Image.new('RGB',(w,h),dark)
    label(im,22,12,title,29)
    label(im,23,55,sub,17,'#b1c2d0',False)
    return im
def save(im,n,tracked=True):
    file=art/('DA09-'+n+'.png') if tracked else review/(n+'.png')
    with file.open('xb') as f:im.save(f,format='PNG')
    with Image.open(file) as check:check.load()
def pic(g,n,box=None):
    im=Image.fromarray(g.load(n))
    return im.crop(box) if box else im
def studio():
    for kind in ('armed','bare'):
        for silhouette in [False,True]:
            im=board(1340,1130,'Studio   /   '+('Armed' if kind=='armed' else 'Unarmed')+(' silhouettes' if silhouette else ''),
               'Unity orthographic     •     Shared floor and light     •     Run scales     •     Front, 40°, right, back and left')
            for j,(tag,hero,name) in enumerate([('DA09','Ranger','Ranger'),('DA09','Beastmaster','Beastmaster'),('D13','Dervish','D13'),('DA09','Dervish','DA09')]):
                y=94+258*j
                label(im,22,y,name,18,cyan)
                for i,angle in enumerate([0,40,90,180,270]):
                    p=out/('Studio'+tag)/f'{hero}-{kind}-{angle}.png'
                    with Image.open(p) as raw:
                        a=raw.getchannel('A')
                        x,t,r,b=a.getbbox()
                        assert min(x,t,960-r,960-b)>0
                        tile=Image.new('RGB',raw.size,'#e5e9ec' if silhouette else '#253442')
                        tile.paste('#0c1520' if silhouette else raw.convert('RGB'),(0,0,960,960),a)
                        im.paste(tile.resize((226,226),Image.Resampling.LANCZOS),(180+i*229,y))
            save(im,kind+('-silhouette' if silhouette else ''),kind=='armed' and not silhouette)
    im=board(1280,828,'Heroes   /   Preview B','1280 × 720    •    Locked English and owned Pseudo    •    D13 left, DA09 right')
    for j,key in enumerate(['locked-en-0','owned-pseudo-90']):
        for i,tag in enumerate(['D13','DA09']):
            with Image.open(out/('Menu'+tag)/('1280-'+key+'.png')) as raw:
                im.paste(raw.resize((632,356),Image.Resampling.LANCZOS),(6+i*636,94+j*362))
    save(im,'Heroes',False)
def lineup():
    a,b=load('D13',True),load('DA09',True)
    im=board(1052,900,'Run lineup   /   Same depth','Native 1080p crops    •    57° pitch, 16 m, 60° short FOV    •    Frog at +3.2 m    •    Jungle then Sunscar')
    for i,(tag,hero,name) in enumerate([(b,'ranger','Ranger'),(b,'beastmaster','Beastmaster'),(a,'dervish','Dervish   /   D13'),(b,'dervish','Dervish   /   DA09')]):
        x=24+i*252
        label(im,x,88,name,18,cyan)
        for j,(g,k) in enumerate([('jungle',0),('sunscar',6)]):
            im.paste(pic(tag,f'mode.{g}-{hero}-1920-yaw{k}.png',(178,64,422,435)),(x,124+378*j))
    save(im,'Lineup')
def warning():
    a,b=load('D13'),load('DA09')
    stats=list(csv.DictReader((out/'Results/warnings.csv').open()))
    im=board(1288,805,'Sunscar   /   Warning overlap','Native 1080p crops    •    Same clock in each row    •    Percent of warning pixels changed relative to the warning alone')
    for j,metric in enumerate(['area','rim']):
        r=next(t for t in stats if t['protocol']=='moving' and t['build']=='DA09' and t['map']=='sunscar' and t['measurement']==metric)
        name=r['worst']
        y=92+352*j
        label(im,22,y,metric.title()+' peak   '+format(float(r['peak']),'.2f')+'%     /     '+name.split('1920-')[-1][:-4],19,cyan)
        for k,(g,prefix,desc) in enumerate([(a,'','D13'),(b,'danger-','Warning alone'),(b,'model-','DA09 without effects'),(b,'','DA09 with effects')]):
            x=22+312*k
            label(im,x,y+34,desc,17)
            im.paste(pic(g,prefix+name,(147,146,453,422)),(x,y+65))
    save(im,'Warning')
    for tag,g in [('D13',a),('DA09',b)]:
        for tick in ['fullrun16','full496','full500','full568']:
            for ground in ('sunscar','jungle'):
                key=f'mode.{ground}-1920-'
                if 'run' in tick:key=key.replace('-1920','-ground-1920')
                save(pic(g,key+tick+'.png'),tag+'-'+ground+'-'+tick,False)
def scenes():
    for title,keys,folder in [('Crowd',['Dense18','Dense28','Dense40'],'{}Crowd'),('Bosses',['mode.jungle-25-boss10','mode.sunscar-25-FeatherRain','mode.sunscar-30-LungeTell','mode.sunscar-30-SpinActive','mode.sunscar-30-Returning'],'EffectsRanks{}Gallery')]:
        im=board(1312,127+len(keys)*372,title+'   /   Sunscar' if title=='Crowd' else title+'   /   Campaign','D13 left    •    DA09 right    •    '+('Seeded stress scene with two warnings' if title=='Crowd' else 'Event-matched samples, independent particle clocks'))
        for i,tag in enumerate(['D13','DA09']):
            label(im,18+i*642,87,tag,20,cyan)
            for j,name in enumerate(keys):
                with Image.open(out/(folder.format(tag)+('Single' if title=='Crowd' and tag=='D13' else ''))/(name+'-1080.jpg')) as raw:
                    im.paste(raw.resize((636,358),Image.Resampling.LANCZOS),(18+i*642,124+j*372))
        save(im,title)
def movies():
    a,b=load('D13'),load('DA09')
    s=code('stream.py').replace('from media import gallery,Image','').replace('60*2**20','60*2**20')
    env=dict(Image=Image,gallery=review)
    exec(compile(s,'stream.py','exec'),env)
    for name in ['Dance','Warnings','Defeat']:
        frames=env['Pair']()
        sequence=[('run',t) for t in range(0,641,4)] if name=='Dance' else [('t',t) for t in range(428,553,4)] if name=='Warnings' else [('fall',t) for t in range(4,221,4)]
        for kind,t in sequence:
            im=Image.new('RGB',(744,662),dark)
            label(im,14,7,'D13',21,cyan)
            label(im,380,7,'DA09',21,cyan)
            label(im,552,10,f'{name}   /   tick {t:03d}',16)
            for i,g in enumerate([a,b]):
                for j,ground in enumerate(['jungle','sunscar']):
                    key='mode.'+ground+('-air' if kind!='t' else '')+'-1920-'+kind+str(t)+'.png'
                    im.paste(pic(g,key,(120,135,480,435)),(8+i*368,46+j*306))
            frames.append(im)
        for suffix,ms in [('',40),('-quarter',160)]:
            env['movie'](name+suffix,frames,ms)
if __name__=='__main__':
    space('media',150)
    for op in sys.argv[1:]:
        assert op in ('studio','lineup','warning','scenes','movies')
        globals()[op]()
