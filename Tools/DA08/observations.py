"""Independent checks for synchronized samples, same-clock masks, barrier and reference views."""
from cameras import out
from pathlib import Path
import csv,hashlib,sys,json,collections,itertools
from PIL import Image
import numpy as np
assert __debug__ and out.resolve()==out


def sha(p):
    with p.open('rb') as f:
        return hashlib.file_digest(f,'sha256').hexdigest()


def rows(p):
    with p.open() as f:
        return list(csv.reader(f))


def study(tags):
    counts={}
    def table(p):
        return {r[0]:r[1:] for r in rows(p)}
    controls=[table(out/tag/'frames.csv') for tag in tags]
    for tag in tags:
        base=out/tag
        clear=rows(base/'clearance.csv')
        parts=collections.defaultdict(list)
        for key,surface,n,index,delta in clear:
            assert 0<=int(index)<int(n) and np.isfinite(float(delta))
            parts[surface].append([float(delta),key,int(index)])
        assert sorted(parts)==['WarFan.l','WarFan.r','skin']
        assert len({len(v) for v in parts.values()})==1
        frames=table(base/'frames.csv')
        active={k for k,r in frames.items() if len(r)>21 and float(r[21])>0 and '-full' not in k}
        assert active=={r[0] for r in clear}
        for k,r in frames.items():
            if len(r)>21 and 'fall' in k:
                assert r[17:19]==['False','False'] and float(r[21])==0
        data=table(base/'exposure.csv')
        assert len(data)==1322
        for n,r in data.items():
            area,total,model,fx,extra,rim,edge,body,changed,added=map(int,r)
            # The threshold is not transitive. A 12->13 difference against terrain
            # crosses the threshold without crossing it against the model itself.
            for mask,full,baseCount,change,new in ((area,total,model,fx,extra),(rim,edge,body,changed,added)):
                assert 0<=change<=mask and 0<=baseCount<=mask and 0<=full<=mask,n
                assert max(0,full-baseCount)<=new<=min(full,mask-baseCount),n
            assert not area or area>6000,(n,area)
        for tick in (496,500):
            n='mode.sunscar-1920-t'+str(tick)+'.png'
            patch=np.asarray(Image.open(base/('ground-'+n)).crop((220,249,381,330)))
            assert np.unique(patch.reshape(-1,3),axis=0).shape[0]==1
            if tag!='EffectsCleanD13':
                bad=np.asarray(Image.open(out/'EffectsStage2'/('ground-'+n)).crop((220,249,381,330)))
                assert np.any(bad!=patch)
        assert len(list(base.glob('studio-*.png')))>=322
        counts[tag]={'frames':len(frames),'barrierSamples':len(active),'minima':{n:min(v) for n,v in parts.items()},
                     'studio':len(list(base.glob('studio-*.png')))}
        print(tag,counts[tag])
    for i,tag in enumerate(tags[1:],1):
        a,b=controls[i-1],controls[i]
        assert a.keys()==b.keys()
        errors=[(k,abs(float(a[k][6])-float(b[k][6]))) for k in a if '-danger' not in k and '-ground.png' not in k]
        worst=max(errors,key=lambda r:r[1])
        print('Locomotion phase',tags[i-1],tag,worst)
        counts[tag]['maxPhase']=worst
        if tags[i-1]=='EffectsCleanD13':
            # D13 has the original eight bearings. Preserve the observed phase difference.
            assert abs(worst[1]-.059631)<1e-6
            assert all(a[k][6]==b[k][6] for k in a if any(w in k for w in ('Slash','Opening','Crosswind')))
        else:
            assert worst[1]<.00001
    a,b=tags[-2:]
    def deltas(filename):
        x,y=[table(out/t/filename) for t in (a,b)]
        assert x.keys()==y.keys()
        return [n for n in x if x[n]!=y[n]]
    changed=deltas('hashes.csv')
    exposure=deltas('exposure.csv')
    for n in ('area','rim'):
        ix=0 if n=='area' else 5
        diffs=[]
        for key,left in table(out/a/'exposure.csv').items():
            diffs.append((key,left[ix:ix+5]))
        right=table(out/b/'exposure.csv')
        err=np.array([np.array(row,int)-np.array(right[key][ix:ix+5],int) for key,row in diffs])
        counts[n]={'worstAbsolutePixels':np.abs(err).max(0).tolist(),'meanSigned':(-err.mean(0)).tolist()}
        print(n,counts[n])
    counts['pngDifferences']=len(changed)
    counts['exposureDifferences']=len(exposure)
    print('Changed images and counts',len(changed),len(exposure))
    (out/('observations-'+tags[-1]+'.json')).write_text(json.dumps(counts,indent=2))


def views(name):
    for group in ('Studio','Approved'):
        original=out/('StudioStage' if group=='Studio' else 'Approved')
        current=out/(group+name)
        assert sorted(p.name for p in original.iterdir())==sorted(p.name for p in current.iterdir())
        for p in original.iterdir():
            assert sha(p)==sha(current/p.name),p
    expected=dict(rows(out/'MenuApproved/hashes.csv'))
    for key,h in expected.items():
        assert sha(out/('Menu'+name)/key)==h,key
    assert len(expected)==48
    print(name,'all studio, approved projection margins and 48 Menu samples match')


def gallery(tags):
    sets=[]
    for tag in tags:
        group=out/(tag+'Gallery')
        data=rows(group/'frames.csv')
        index={(r[0],r[1]):r[2:] for r in data}
        assert len(index)==len(data)
        for n,h in index:
            with Image.open(group/(n+'-'+h+'.jpg')) as im:
                im.load()
                assert im.size==(int(h)*16//9,int(h))
        sets.append(index)
    for i,t in enumerate(sets[1:]):
        print(tags[i+1],len(t),'event key differences',sorted(sets[0].keys()^t.keys())[:5])
        assert t.keys()==sets[0].keys()


if __name__=='__main__':
    args=sys.argv[2:]
    assert all(s.isalnum() for s in args)
    globals()[sys.argv[1]](args[0] if sys.argv[1]=='views' else args)
