"""Independent same-frame telegraph checks and DA08 versus both controls."""
from pathlib import Path
import numpy as np
from PIL import Image
import csv,hashlib,sys,json,statistics,collections
from cameras import frames,match,warning,out

assert out.resolve()==out and __debug__
tags=('EffectsD13','EffectsDA07','EffectsStage2')


def digest(p):
    with p.open('rb') as f:
        return hashlib.file_digest(f,'sha256').hexdigest()


def table(p):
    with p.open() as f:
        return {r[0]:r[1:] for r in csv.reader(f)}


def measure(tag):
    assert tag.isalnum()
    folder=out/tag
    shots=frames(folder)
    hashes=table(folder/'hashes.csv')
    assert hashes.keys()==shots.keys()
    for n,h in hashes.items():
        assert digest(folder/n)==h[0]
    gallery=out/(tag.replace('Clean','')+'Gallery') if tag in ('EffectsCleanDA07','EffectsCleanD13') else out/(tag+'Gallery')
    with (gallery/'frames.csv').open() as fp:
        entries=list(csv.reader(fp))
    assert len(entries)==len(set((r[0],r[1]) for r in entries))
    for n,h,*rest in entries:
        with Image.open(gallery/(n+'-'+h+'.jpg')) as im:
            im.load()
            assert im.size==(int(h)*16//9,int(h))
    print(tag,len(entries),'gallery')
    with (folder/'static.csv').open('w',newline='') as fp:
        for ground in ('jungle','sunscar'):
            csv.writer(fp).writerows(warning(folder,ground))
    raw=table(folder/'exposure.csv')
    assert len(raw)==1322 and set(raw)<=shots.keys()
    checked=0
    for p in folder.glob('model-*.png'):
        name=p.name[6:]
        def read(prefix):
            with Image.open(folder/(prefix+name)) as im:
                return np.array(im.crop((196,184,404,376)),dtype=np.int16)
        model,ground,danger,full=map(read,['model-','ground-','danger-',''])
        def changed(a,b):
            return np.abs(a-b).max(axis=2)>12
        area=changed(danger,ground)
        rim=area&(danger[:,:,0]-danger[:,:,1]>125)
        numbers=[]
        for mask in [area,rim]:
            numbers.extend([mask.sum(),(mask&changed(full,danger)).sum(),(mask&changed(model,danger)).sum(),
                            (mask&changed(model,full)).sum(),(mask&~changed(model,danger)&changed(full,danger)).sum()])
        assert list(map(int,raw[name]))==numbers,(name,raw[name],numbers)
        checked+=1
    print(tag,'locked checks',checked)
    expected={f'mode.{g}-1920-t{k}.png' for g in ('jungle','sunscar') for k in (496,500)}
    expected.update(f'mode.{g}-{m}-1920-run{k}.png' for g in ('jungle','sunscar')
                    for m in ('ground','air') for k in (16,64,316))
    assert {p.name[6:] for p in folder.glob('model-*.png')}==expected
    print(tag,'all 2070 PNG files, four home returns, gallery and masks')
    assert len(list(folder.glob('*-Home.png')))==4
    with (folder/'impact.csv').open('w',newline='') as f:
        w=csv.writer(f)
        w.writerow(['frame','area','withoutFX','changedByFX','additional','rim','withoutFXrim','changedByFXrim','additionalRim'])
        for n,r in raw.items():
            a,*rest=map(int,r)
            if a and rest[4]:
                w.writerow([n]+[100*v/a for v in rest[:4]]+[100*v/rest[4] for v in rest[5:]])
            else:
                assert '-fall' in n and int(n.split('-fall')[1][:-4])>=208,n


def compare(versions):
    dirs=[out/t for t in versions]
    tables=[table(d/'frames.csv') for d in dirs]
    for i,t in enumerate(tables[1:],1):
        print('Timing',versions[0],versions[i])
        match(tables[0],t)
    impacts=[table(d/'impact.csv') for d in dirs]
    for t in impacts:
        del t['frame']
        assert t.keys()==impacts[0].keys()
    report={}
    with (out/('moving-'+versions[-1]+'.csv')).open('w',newline='') as f:
        w=csv.writer(f)
        w.writerow(['frame']+[v+'-'+key for v in versions for key in ('all','model','delta','added','rim','modelRim','deltaRim','addedRim')])
        for name in impacts[0]:
            w.writerow([name]+[value for t in impacts for value in t[name]])
    for g in ('jungle','sunscar'):
        names=[name for name in impacts[0] if g in name]
        assert len(names)==653
        for tag,t in zip(versions,impacts):
            rows=np.array([t[n] for n in names],float)
            report[g+'-'+tag]=dict(mean=rows.mean(0).tolist(),peak=rows.max(0).tolist(),frames=[names[i] for i in rows.argmax(0)])
            print(g,tag,'mean peak',np.round(rows.mean(0),3),np.round(rows.max(0),3))
        left,right=[np.array([t[n] for n in names],float) for t in impacts[-2:]]
        diff=right-left
        report[g+'-difference']=dict(maxAbs=np.abs(diff).max(0).tolist(),mean=diff.mean(0).tolist(),
                                    names=[names[i] for i in np.abs(diff).argmax(0)])
        print(g,'last pair max abs and average',np.abs(diff).max(0),diff.mean(0))
    (out/('pairs-'+versions[-1]+'.json')).write_text(json.dumps(report,indent=2))


if __name__=='__main__':
    args=sys.argv[1:]
    if args[0]=='compare':
        compare(args[1:] or tags)
    else:
        for tag in args:
            measure(tag)
