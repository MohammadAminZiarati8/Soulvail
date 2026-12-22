"""Blender and direct PlayMode films. Captured game crops are never rescaled."""
from lane import *
from gallery import board,label,movie,tile,Image,ImageDraw,g,csv
def save(im,key,select=False):
    p=g/(key+'.png')
    im.save(p)
    if select:shutil.copyfile(p,root/'art/Dervish/Review'/('DA07-'+p.name))
labels=['Wind Glide','Glide Left','Glide Right','Glide Back','Grand Finale','Flinch','Death']
def studio():
    still=board(1272,8*208+86,'DA07    /    Motion cues','BLENDER    •    D13 left, DA07 right    /    Front, profile, 57°    /    Both characters use their own motion source')
    grips=board(1480,828,'DA07    /    Grips','BLENDER    •    Left above, right below    /    Wind Glide, Finale, bow and settle')
    for u,(j,i) in enumerate([(0,15),(4,15),(6,59),(6,108)]):
        for v,side in enumerate('lr'):
            tile(grips,'DA07',f'grip{j}-{i}-{side}',10+368*u,90+365*v,358)
    save(grips,'Grips',True)
    complete=[]
    for j,key in enumerate(labels):
        frames=[]
        for i in range([15,15,15,15,22,8,55][j]):
            im=board(888,668,f'{key}    /    {round(i*1000/30)} ms','BLENDER    •    D13 above    /    DA07 below    /    Front, profile, 57°    /    Isolated take')
            for k,tag in enumerate(['D13','DA07']):
                for v in range(3):
                    name=f'{j}-{i}-{v}'
                    tile(im,tag,name,8+292*v,78+292*k,288)
                    if i==[7,7,7,7,5,2,30][j] or j==6 and i==53:
                        row=7 if i==53 else j
                        tile(still,tag,name,8+208*(3*k+v)+8*k,84+208*row,204)
                        if not v:label(still,14+632*k,84+208*row,key+'   '+str(i),14,'#253342')
            frames.append(im)
        if j==6:frames+=frames[-1:]*6
        movie(frames,'Take'+str(j),1000/30)
        complete+=frames
    movie(complete,'Studio',1000/30)
    save(still,'Cues',True)

def cameras():
    import numpy as np
    from statistics import mean
    def rows(folder):
        with (folder/'frames.csv').open() as fp:return {r[0]:r[1:] for r in csv.reader(fp)}
    before,after=out/'Before',out/'After'
    a,b,c=rows(before),rows(after),rows(prior/'After')
    assert set(a)==set(b)
    with (out/'capture-match.csv').open('w',newline='') as fp:
        w=csv.writer(fp)
        w.writerow(['file','timeDelta','xDelta','zDelta','angleDelta','speedDelta','strideDelta','waves','contacts','flow','charges','strikeDelta','castDelta','FOVdelta'])
        for n,r in b.items():
            ref=a[n]
            assert ref[7:11]==r[7:11],n
            delta=[float(r[k])-float(ref[k]) for k in (1,2,3,4,5,6,11,12,13)]
            if n in c:assert c[n][7:11]==r[7:11],n
            if len(r)>14:assert r[17]==r[18],n
            w.writerow([n,*delta[:6],*r[7:11],*delta[6:]])
    def read(version,n):
        if version=='Before' and (out/'Panel'/n).is_file():
            return Image.open(out/'Panel'/n).convert('RGB')
        return Image.open((out/version if version!='DA06' else prior/'After')/n).convert('RGB')
    # Execute both functions with a shared module namespace.
    code=(src.parent/'DA06/playback.py').read_text()
    scope=dict(np=np,mean=mean,read=read,shots=stage.shots)
    exec(code[code.index('def detect'):code.index('def match')],scope)
    with (out/'pixels.csv').open('w',newline='') as fp:
        w=csv.writer(fp)
        w.writerow('version ground shot yaw width height occupied area loss rim'.split())
        for ground in ['jungle','sunscar']:
            for version in ['Before','DA06','After']:
                w.writerows(scope['warning'](version,ground))
    for ground in ['jungle','sunscar']:
        sheet=board(1280,1032,'DA07    /    '+ground.title(),'DIRECT UNITY PLAYMODE    •    1080p native crops    /    Glide, tail, hit, cast, Finale, landing, bow, fall, hold')
        for action in ['air','ground','control']:
            frames=[]
            prefix=f'mode.{ground}-'+('' if action=='control' else action+'-')+'1920-'
            keys=[(kind,i,prefix+kind+str(i)+'.png') for kind in (['t'] if action=='control' else ['run','fall'])
                for i in range(0,904,4) if prefix+kind+str(i)+'.png' in b]
            for kind,i,n in keys:
                r=b[n]
                ctrl=action=='control'
                title='DA06 attacks' if ctrl else 'Finale on   /   aerial death' if action=='air' else 'Finale off   /   ground death'
                im=board(1288 if ctrl else 868,554,ground.title()+'    /    '+title+f'    /    {kind}  {((i+1) if kind=="run" else i)/100:.2f} s',
                    'DIRECT UNITY PLAYMODE    •    1080p native crops    /    D13    /    '+('DA06    /    ' if ctrl else '')+'DA07')
                for k,version in enumerate(['Before','DA06','After'] if ctrl else ['Before','After']):
                    clip=read(version,n).crop((90,100,510,520))
                    im.paste(clip,(8+425*k,78))
                label(im,14,511,f'Waves {r[7]}   Contacts {r[8]}   Flow {r[9]}   Trance {r[10]}'+('' if ctrl else f'    Guard {r[17]}   Barrier {r[21]}   Hit {r[15]}'),18)
                frames.append(im)
                if action=='air' and (kind,i) in (cues:=[('run',16),('run',44),('run',160),('run',300),('run',568),('fall',16),('fall',100),('fall',144),('fall',180)]):
                    idx=cues.index((kind,i))
                    sheet.paste(clip.crop((0,48,420,360)),(6+424*(idx%3),80+318*(idx//3)))
            movie(frames,ground+'-'+action,40)
        save(sheet,ground,True)
if __name__=='__main__':globals()[sys.argv[1]]()
