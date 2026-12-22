"""Audit synchronized Unity captures, separate masked area from rim and held from moving."""
from frames import *
from results import table
from geometry import code,invoke
from collections import defaultdict
def readcsv(p):
    with p.open() as f:return list(csv.reader(f))
def index(p):
    rows=readcsv(p)
    t={r[0]:r[1:] for r in rows}
    assert len(t)==len(rows)
    return t
def load(tag,line=False):
    return Frames(('EffectsLine' if line else 'EffectsClean')+tag,
        ('EffectsLine' if line else 'EffectsClean' if tag=='D13' else 'Effects')+('D13' if tag=='D13' else 'Integrated'))
def validate(group,line=False):
    p=group.dest
    clock=index(p/'frames.csv')
    hashes=index(p/'hashes.csv')
    assert set(hashes)==set(clock) and len(clock)==(216 if line else 2070+18)
    for n,r in clock.items():
        assert float(r[13])==60
        if n in group.done:assert hashes[n]==[group.done[n][1]]
        else:assert sha(p/n)==hashes[n][0]
        if 'full' in n:
            width=next(w for w in [1280,1920,2340] if str(w)+'-full' in n)
            assert group.load(n).shape==(720 if width==1280 else 1080,width,3)
    print(p.name,len(clock),'clocked,',len(group.done),'delta references')
    return clock
def views():
    with zipfile.ZipFile(next(iter(inputs))) as z:
        for folder,ref in [('StudioD13','StudioD13'),('StudioDA09','StudioIntegrated'),('Approved','ApprovedIntegrated'),('Baseline','Baseline')]:
            diff=[]
            for p in (out/folder).iterdir():
                if p.read_bytes()!=z.read(ref+'/'+p.name):diff.append(p.name)
            print(folder,'hash differences',diff)
        for tag in ['D13','DA09']:
            p=out/('Menu'+tag)
            hashes=dict(readcsv(p/'hashes.csv')) if (p/'hashes.csv').exists() else {f.name:sha(f) for f in p.glob('*.png')}
            assert len(hashes)==48
            refs=json.loads(z.read('FrameMap.json'))
            diff=[n for n,h in hashes.items() if refs[('MenuD13/' if tag=='D13' else 'MenuIntegrated/')+n][2]!=h]
            print(tag,'menu differences',diff)
    for tag in ('Approved','Baseline'):
        rows=list(csv.DictReader((out/tag/'margins.csv').open()))
        assert len(rows)==len(set((r['frame'],r['part'],r['yaw']) for r in rows))==193*72*3
        v=min((float(r[k]),k,r['part'],r['frame'],r['yaw']) for r in rows for k in ('left','right','bottom','top'))
        print(tag,'min',v)
        if tag=='Approved':assert round(v[0],3)==21.505
    s=code('sheets.py')
    part=s[s.index('def metric()'):s.index('def warning(')].replace("'StudioStage','StudioD13','StudioDA07'","'StudioDA09','StudioD13'")
    invoke('metric.py','import math,csv,numpy as np\nfolder=out/"Results"\n'+part+'\nmetric()')
def masks(group,tag):
    folder=group.dest
    rows=index(folder/'exposure.csv')
    assert len(rows)==1322
    def patch(name):
        return group.load(name)[184:376,196:404].astype(np.int16)
    def change(a,b):return np.abs(a-b).max(axis=2)>12
    moving=[]
    held=[]
    raw=[]
    for ground in ['jungle','sunscar']:
        prefix='mode.'+ground+'-1920-'
        warning=patch(prefix+'danger.png')
        area=change(warning,patch(prefix+'ground.png'))
        rim=area&(warning[:,:,0]-warning[:,:,1]>125)
        for pose in ('Right_Slash','Left_Slash','Twin_Slash_A','Twin_Slash_B','Trance_Opening','Crosswind'):
            for i in range(24):
                n=prefix+pose+'-'+str(i)+'.png'
                delta=change(warning,patch(n))
                y,x=delta.nonzero()
                held.append([tag,ground,n,100*(delta&area).sum()/area.sum(),100*(delta&rim).sum()/rim.sum(),np.ptp(x)+1,np.ptp(y)+1,delta.sum()])
        for tick in (496,500):
            n='ground-'+prefix+'t'+str(tick)+'.png'
            if ground=='sunscar':
                a=group.load(n)[249:330,220:381]
                assert not np.ptp(a,axis=(0,1)).any()
    for name,row in rows.items():
        a,b,c,d,e,f,g,h,i,j=map(int,row)
        if 'model-'+name in group.done or (folder/('model-'+name)).is_file():
            ground,danger,model,full=[patch(k+name) for k in ['ground-','danger-','model-','']]
            area=change(danger,ground)
            rim=area&(danger[:,:,0]-danger[:,:,1]>125)
            counts=[]
            for mask in [area,rim]:
                counts.extend([mask.sum(),(mask&change(full,danger)).sum(),(mask&change(model,danger)).sum(),
                    (mask&change(full,model)).sum(),(mask&~change(model,danger)&change(full,danger)).sum()])
            assert counts==list(map(int,row)),name
            raw.append(name)
        if not a or not f:
            assert '-fall' in name and int(name.split('-fall')[1][:-4])>=208
            continue
        moving.append([tag,'sunscar' if 'sunscar' in name else 'jungle',name,*[100*x/a for x in (b,c,d,e)],*[100*x/f for x in (g,h,i,j)]])
    assert len(raw)==16 and len(moving)==1306
    print(tag,'four-pass independent checks',len(raw))
    parts=defaultdict(list)
    for name,k,count,idx,gap in readcsv(folder/'clearance.csv'):
        assert 0<=int(idx)<int(count)
        parts[k].append(float(gap))
    print(tag,'Barrier',[(k,len(v),min(v)) for k,v in parts.items()])
    return held,moving
def review():
    held,moving=[],[]
    for line in (True,False):
        clocks=[]
        for tag in ('D13','DA09'):
            g=load(tag,line)
            clocks.append(validate(g,line))
            if not line:
                h,m=masks(g,tag)
                held.extend(h)
                moving.extend(m)
        a,b=clocks
        assert a.keys()==b.keys()
        diff=np.abs(np.array([[float(a[k][i])-float(b[k][i]) for i in range(1,14)] for k in a]))
        print('clock delta',line,diff.max(axis=0))
        assert np.delete(diff,5,axis=1).max()<.00001
    summary=[]
    for name,rows,keys in [('held',held,['area','rim','width','height','pixels']),('moving',moving,['area','model','effect','added','rim','modelRim','effectRim','addedRim'])]:
        table(name,['build','map','frame',*keys],rows)
        for tag in ('D13','DA09'):
            for ground in ('jungle','sunscar'):
                subset=[r for r in rows if r[:2]==[tag,ground]]
                assert len(subset)==(144 if name=='held' else 653)
                for col,key in enumerate(keys,3):
                    r=max(subset,key=lambda t:t[col])
                    summary.append([name,tag,ground,key,np.mean([t[col] for t in subset]),r[col],r[2]])
    table('warnings',['protocol','build','map','measurement','mean','peak','worst'],summary)
    for prefix,count in [('EffectsRanks',224),('EffectsClean',140)]:
        keys=[]
        for tag in ('D13','DA09'):
            p=out/(prefix+tag+'Gallery')
            frames=readcsv(p/'frames.csv')
            keys.append(set((r[0],r[1]) for r in frames))
            assert len(frames)==len(keys[-1])==count
            for n,h in keys[-1]:
                with Image.open(p/(n+'-'+h+'.jpg')) as im:
                    im.load()
                    assert im.size==(int(h)*16//9,int(h))
        assert keys[0]==keys[1]
    with zipfile.ZipFile(next(iter(inputs))) as z:
        for tag,ref,folder in [('D13','D13','CleanD13'),('DA09','Integrated','Integrated'),('DA09','DA07','CleanDA07')]:
            name='EffectsRanks'+tag+'-ranks.csv'
            print(tag,ref,'rank trace matches archive',sha(out/name)==digest(z.read('EffectsRanks'+ref+'-ranks.csv')))
            data=index(out/('EffectsClean'+tag)/'exposure.csv')
            olddata={r[0]:r[1:] for r in csv.reader(z.read('Effects'+folder+'/exposure.csv').decode().splitlines())}
            assert data.keys()==olddata.keys()
            d=np.array([[int(v)-int(w) for v,w in zip(data[n],olddata[n])] for n in data])
            table(tag+'-minus-'+ref,['frame','area','full','model','effects','added','rim','fullRim','modelRim','effectsRim','addedRim'],
                  [[n,*row] for n,row in zip(data,d) if np.any(row)])
            print(tag,ref,'different counts',np.any(d,axis=1).sum(),'max',np.abs(d).max(axis=0))
    sys.argv=['rankreview.py','EffectsRanksD13','EffectsRanksDA09']
    invoke('rankreview.py',code('rankreview.py'))
if __name__=='__main__':
    for op in list(sys.argv[1:]):
        assert op in ('views','review')
        globals()[op]()
