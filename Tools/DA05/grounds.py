"""Native PlayMode crops, moving ring estimates and synchronized lossless contact sheets."""
from stage import out, root, wide
from PIL import Image,ImageDraw,ImageFont
import csv, numpy as np, shutil
from collections import defaultdict
gallery=out/'Gallery'
gallery.mkdir(exist_ok=True)
bg='#191a25'
rose='#f4a8a2'
def label(im,x,y,s,size=18,c='#fcf1e5'):
    ImageDraw.Draw(im).text((x,y),s,font=ImageFont.truetype('C:/Windows/Fonts/segoeuib.ttf',size),fill=c)
def board(w,h,title,sub):
    im=Image.new('RGB',(w,h),bg)
    label(im,18,8,title+('    /    16 directions' if wide else ''),27)
    label(im,19,45,sub,17,rose)
    return im
def save(im,key,select=False):
    im.save(gallery/(key+'.png'))
    if select:shutil.copyfile(gallery/(key+'.png'),root/'art/Dervish/Review'/(('DA05-16-' if wide else 'DA05-')+key+'.png'))
def movie(frames,key,ms):
    for mult in [1,4]:
        f=gallery/(key+('Slow' if mult>1 else '')+'.webp')
        durations=[round((i+1)*ms*mult)-round(i*ms*mult) for i in range(len(frames))]
        frames[0].save(f,save_all=True,append_images=frames[1:],duration=durations,loop=0,quality=95,method=3)
        with Image.open(f) as check:
            dt=0
            for i in range(check.n_frames):
                check.seek(i)
                check.load()
                dt+=check.info['duration']
            assert dt==sum(durations)
def crop(im):
    x,y=im.width//2,im.height//2
    return im.crop((x-104,y-126,x+104,y+66))
def diff(a,b):
    return abs(a-b).max(2)>12
def record(key,im,ground,danger):
    d=np.asarray(crop(danger),dtype=int)
    m=diff(np.asarray(crop(im),dtype=int),d)
    warning=diff(d,np.asarray(crop(ground),dtype=int))
    rim=warning&(d[:,:,0]-d[:,:,1]>125)
    y,x=m.nonzero()
    assert len(x)>100 and rim.any(),key
    def pct(a):return round(100*(m&a).sum()/a.sum(),3)
    records.append([*key,np.ptp(x)+1,np.ptp(y)+1,len(x),warning.sum(),pct(warning),rim.sum(),pct(rim)])
def load(version,ground,key):
    base=out.parent if wide and version=='Before' else out
    with Image.open(base/version/f'{ground}-{key}.png') as f:return f.convert('RGB')
records=[]
places=['jungle','sunscar']
versions=['Before','After']
controls={}
for w,h in [(1280,720),(1920,1080),(2340,1080)]:
    lineup=board(1700,712,f'Unity PlayMode    /    {w} × {h}', 'D13 left    /    DA05 right    /    Native pixels    /    Frog, Ranger, Dervish, Beastmaster, frog    /    1 m warning')
    for j,g in enumerate(places):
        grid=board(1300,1844,f'Unity PlayMode    /    {g.title()}    /    {w} × {h}','D13 above DA05    /    One stride, every 15° from front    /    Guard rises and lowers    /    1:1 pixels')
        for k,v in enumerate(versions):
            ground,danger=[load(v,g,f'{w}-{x}') for x in ('ground','danger')]
            assert ground.size==danger.size==(w,h)
            controls[v,g,w]=ground,danger
            label(grid,20,76+883*k,['D13','DA05'][k],20,rose)
            for i in range(24):
                a=i*15
                im=load(v,g,f'{w}-{a}')
                assert im.size==(w,h)
                record([v,g,w,'angle',a],im,ground,danger)
                x,y=16+(i%6)*212,108+k*883+i//6*216
                grid.paste(crop(im),(x,y))
                label(grid,x,y+191,str(a)+'°',15)
                if i==0:
                    x,y=18+840*k,86+310*j
                    label(lineup,x,y,['Jungle','The Sunscar'][j]+'    /    '+['D13','DA05'][k])
                    lineup.paste(im.crop((w//2-410,h//2-161,w//2+410,h//2+111)),(x,y+28))
        save(grid,f'Unity-{g}-{w}')
    save(lineup,'Unity-Lineup-'+str(w),True)
for j,g in enumerate(places):
    shots=[]
    for i in range(0,360,4):
        im=board(856,664,'Unity PlayMode    /    '+['Jungle','The Sunscar'][j],'D13 above DA05    /    1920 × 1080 native crop    /    Starts, guard, reversals, Featherstep, stop')
        for k,v in enumerate(versions):
            frame=load(v,g,'motion-'+str(i))
            assert frame.size==(820,280)
            record([v,g,1920,'motion',i],frame,*controls[v,g,1920])
            im.paste(frame,(18,79+286*k))
        shots.append(im)
    movie(shots,'Unity-'+g,1000/30)
    save(shots[32],'Unity-'+g+'-sample')
with (out/'pixels.csv').open('w',newline='') as stream:
    writer=csv.writer(stream)
    writer.writerow('version ground width set index pxWidth pxHeight area warning coveredPct rim rimCoveredPct'.split())
    writer.writerows(records)
for key in sorted(set(tuple(r[:4]) for r in records)):
    rows=[r for r in records if tuple(r[:4])==key]
    print(*key,'n',len(rows),'mean/peak area / rim',*[round(float(x),2) for idx in (9,11) for x in [np.mean([r[idx] for r in rows]),max(r[idx] for r in rows)]])
    if key[-1]=='motion':print('worst',max(rows,key=lambda a:a[9]))
