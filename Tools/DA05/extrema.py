"""Summarize actual Unity measurements and select the critical poses for inspection."""
from stage import out,wide
import csv,collections
dest=out/'Unity'
def read(name):
    with (dest/name).open() as f:return list(csv.DictReader(f))
def key(r):
    return (r['study'],r['frame'],r['time'])
rows=read('floor.csv')
mins=read('minima.csv')
assert len(rows)==(7563 if wide else 5227),len(rows)
def worst(name):
    if name in rows[0]:
        v=(max if name.startswith(('pivot','drift','outside')) else min)(rows,key=lambda r:float(r[name]))
        return [*key(v),name,float(v[name])*(1 if name=='outside' else 870)]
    v=min((r for r in mins if r['pair']==name),key=lambda r:float(r['minRig']))
    return [*key(v),name,float(v['minRig'])*870]
for k in list(rows[0])[3:]+sorted(set(r['pair'] for r in mins)):
    print(*worst(k))
with (dest/'extrema.csv').open('w',newline='') as f:
    w=csv.writer(f)
    w.writerow('study frame time measure runMM'.split())
    for name in ['leftToe','rightToe','Boot.l/Boot.r','Leg.l.Linen cuff/Leg.r.Linen cuff','Boot.r/Wrap.Back panel',
                 'Fan.r/Hair.Lower ribbon','Fan.r/Head','Cap.l/Hand.l','Cap.r/Hand.r','gapX','leftHeel','rightHeel']:
        w.writerow(worst(name))
with (dest/'ground.csv').open('w',newline='') as f:
    w=csv.writer(f)
    w.writerow('study foot measure minMM frame time firstNegative lastNegative countNegative'.split())
    for label in dict.fromkeys(r['study'] for r in rows):
        group=[r for r in rows if r['study']==label]
        for name in ['leftToe','rightToe','leftHeel','rightHeel','gapX']:
            a=min(group,key=lambda r:float(r[name]))
            neg=[int(r['frame']) for r in group if float(r[name])<0]
            w.writerow([label,'both' if name=='gapX' else name[0],name,870*float(a[name]),a['frame'],a['time'],min(neg,default=''),max(neg,default=''),len(neg)])
            if neg:print('NEGATIVE',label,name,neg)
with (out/'samples.csv').open() as f: samples=list(csv.DictReader(f))
print('Actual bounds violations',sum(int(r['outside']) for r in samples))
print('Forward ankle spacing',[(r['study'],r['frame'],.87*(float(r['ankleR'])-float(r['ankleL']))) for r in samples if r['study'] in ('Base0','Fast0') and int(r['frame'])%36==0])
print('Maximum phase error',max(abs(float(r['phase'])-int(r['frame'])/72) for r in samples if r['study'].startswith(('Base','Fast')) and r['study'][4:].isnumeric()))
print('Backwards steps',sum(float(r['phase'])<float(p['phase']) for p,r in zip(samples,samples[1:]) if r['study']==p['study']))
assert all(int(r['outside'])==0 and float(r['minY'])>=0 and float(r['gapX'])>0 for r in rows)
assert all(int(r['outside'])==0 for r in samples)
counts=collections.Counter(r['study'] for r in rows)
for r in mins:
    k=r['pair']
    contact=any(s in k for s in ['Handle','Shin/Boot.l' if k.startswith('Leg.l.') else 'Shin/Boot.r',
        'Linen cuff/Leg.l.Trouser','Linen cuff/Leg.r.Trouser','Deltoid/Arm','Bracer/Hand','Deltoid/Torso'])
    assert int(r['contacts'])==(counts[r['study']] if contact else 0),r
import numpy as np
b=np.memmap(out/'baked.bin','f','r',shape=(len(rows),13122,3))[:,-40:].astype('d')
same=np.array([p['study']==q['study'] for p,q in zip(rows,rows[1:])])
for first,side in [(22,'left'),(30,'right')]:
    u,v=np.diff(b[:,first:first+3],axis=1).transpose(1,0,2)
    length=lambda a:np.linalg.norm(a,axis=1)
    for limb in (u,v):assert np.ptp(length(limb))<.00001
    angles=np.degrees(np.arccos(np.clip((u*v).sum(1)/length(u)/length(v),-1,1)))
    jump=abs(np.diff(angles))*same
    i=jump.argmax()+1
    print(side,'knee range and largest frame change in degrees',angles.min(),angles.max(),jump.max(),key(rows[i]))
for label in counts:
    group=[r for r in samples if r['study']==label]
    if label.startswith(('Base','Fast')) and label[4:].isnumeric():
        assert len(group)==73
        assert max(abs(float(r['phase'])-int(r['frame'])/72) for r in group)<1e-5
        assert max(abs(float(r['length'])*(3.1 if label.startswith('Base') else 3.41)-1.71072) for r in group)<1e-5
    if label=='Idle2' or 'Turn' in label or 'Aim' in label:
        weights=[float(r['guard']) for r in group]
        assert weights[0]==weights[-1]==0 and max(weights)==1

