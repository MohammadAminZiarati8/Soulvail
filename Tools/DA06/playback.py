from gallery import *
import numpy as np
from statistics import mean
before,after=sys.argv[1:3]
def record(folder):
    with (out/folder/'frames.csv').open() as fp:return {r[0]:r[1:] for r in csv.reader(fp)}
a,b=record(before),record(after)
assert a.keys()==b.keys()
def read(version,n):
    with Image.open(out/version/n) as im:return im.convert('RGB')
def detect(p,q):
    return abs(p-q).max(axis=2)>12
def warning(version,ground):
    def crop(n):
        im=read(version,f'mode.{ground}-1920-{n}.png')
        return np.array(im.crop((196,184,404,376)),dtype=int)
    bare=crop('ground')
    danger=crop('danger')
    ring=detect(bare,danger)
    rim=ring&(danger[:,:,0]-danger[:,:,1]>125)
    assert ring.any() and rim.any()
    series=[]
    for name in shots:
        points=[]
        for i in range(24):
            p=crop(name.replace(' ','_')+'-'+str(i))
            mask=detect(p,danger)
            y,x=mask.nonzero()
            assert len(x)>100
            row=[version,ground,name,15*i,np.ptp(x)+1,np.ptp(y)+1,len(x),ring.sum(),
                 100*(mask&ring).sum()/ring.sum(),100*(mask&rim).sum()/rim.sum()]
            points.append(row[-2])
            series.append(row)
        print(version,ground,name,round(mean(points),3),round(max(points),3))
    print('All releases',version,ground,mean(r[-2] for r in series),max(r[-2] for r in series))
    return series
def match(ground):
    times=sorted(int(n.split('-t')[1][:-4]) for n in a if n.startswith('mode.'+ground+'-1920-t'))
    frames=[]
    for t in times:
        n=f'mode.{ground}-1920-t{t}.png'
        left,right=a[n],b[n]
        assert left[7:11]==right[7:11],(t,left,right)
        im=board(872,556,'DA06    /    '+('Jungle' if ground=='jungle' else 'The Sunscar')+'     •     '+f'{t/100:.2f} s',
                 'UNITY PLAYMODE    •    Native 1920 × 1080 crops    /    D13 left    /    DA06 right')
        for x,v in enumerate([before,after]):
            clip=read(v,n).crop((86,90,514,520))
            im.paste(clip,(6+x*432,82))
        label(im,16,521,f'Waves   {right[7]}      Contacts   {right[8]}      Flow   {right[9]}      Trance   {right[10]}',17)
        frames.append(im)
    selected=[im for im,t in zip(frames,times) if t%4==0]
    movie(selected,'Unity-'+ground,40)
    grid=board(1304,976,'DA06    /    '+ground.title(),'DIRECT UNITY PLAYMODE    •    Native crops    /    Sampled combat timeline')
    for i,t in enumerate([20,96,164,234,252,304,432,500,580]):
        frame=frames[times.index(t)].crop((438,82,866,512))
        grid.paste(frame.crop((0,72,428,360)),(6+i%3*432,80+i//3*297))
    save(grid,'Run-'+ground,True)
    for width in [1280,1920,2340]:
        keys=sorted(n for n in a if n.startswith(f'mode.{ground}-{width}-full'))
        board1=board(1272,120+((len(keys)+3)//4)*200,'DA06    /    '+ground.title()+'    /    '+str(width),'DIRECT UNITY PLAYMODE    •    Full frame index')
        for i,n in enumerate(keys):
            im=read(after,n)
            assert im.size==(width,720 if width==1280 else 1080)
            im.thumbnail((310,175))
            x,y=8+316*(i%4),80+200*(i//4)
            board1.paste(im,(x,y))
            label(board1,x,y+175,n.split('-')[-1],13)
        save(board1,ground+'-'+str(width))
with (out/'pixels.csv').open('w',newline='') as fp:
    writer=csv.writer(fp)
    writer.writerow('version ground action yaw width height changed warning areaPct rimPct'.split())
    for ground in ['jungle','sunscar']:
        for version in [before,after]:
            writer.writerows(warning(version,ground))
        match(ground)
