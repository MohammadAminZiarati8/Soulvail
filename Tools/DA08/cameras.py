"""Audit camera CSVs and decode source frames. Save matched warning measurements."""
from pathlib import Path
import csv
import numpy as np
from PIL import Image
from statistics import mean

out = Path(__file__).resolve().parents[2]/'Builds/DA08'
assert out.resolve()==out


def frames(path):
    with (path/'frames.csv').open() as f:
        rows=list(csv.reader(f))
    data={r[0]:r[1:] for r in rows}
    assert len(data)==len(rows)==2070
    assert all(float(r[14])==60 for r in rows)
    assert all(r[18]==r[19] for r in rows if len(r)>19)
    for n in data:
        if 'full' in n:
            width=next(w for w in [1280,1920,2340] if str(w)+'-full' in n)
            expected=width,720 if width==1280 else 1080
        else:
            expected=600,620
        with Image.open(path/n) as im:
            im.load()
            assert im.size==expected,n
    return data


def match(a,b):
    assert a.keys()==b.keys()
    delta=np.abs(np.array([[float(a[k][i])-float(b[k][i]) for i in range(1,14)] for k in a]))
    print('Max delta time, x, z, yaw, speed, phase, waves, contacts, Flow, charges, strike, cast, FOV',delta.max(axis=0))
    assert np.delete(delta,5,axis=1).max()<.00001
    for ground in ('sunscar','jungle'):
        for entry in ('ground','air'):
            for tick in (1,15,16,34,36,142,144,180,204,205,206,208,220):
                n=f'mode.{ground}-{entry}-1920-fall{tick}.png'
                assert a[n][17:]==b[n][17:],n


def warning(d,ground):
    def region(key):
        with Image.open(d/f'mode.{ground}-1920-{key}.png') as im:
            return np.array(im.convert('RGB').crop((196,184,404,376)),dtype=np.int16)
    danger=region('danger')
    def changed(im):
        return np.abs(im-danger).max(axis=2)>12
    area=changed(region('ground'))
    rim=area&(danger[:,:,0]-danger[:,:,1]>125)
    rows=[]
    for name in ('Right_Slash','Left_Slash','Twin_Slash_A','Twin_Slash_B','Trance_Opening','Crosswind'):
        for i in range(24):
            diff=changed(region(name+'-'+str(i)))
            y,x=diff.nonzero()
            rows.append([d.name,ground,name,15*i,np.ptp(x)+1,np.ptp(y)+1,int(diff.sum()),
                         100*(diff&area).sum()/area.sum(),100*(diff&rim).sum()/rim.sum()])
    worst=max(rows,key=lambda x:x[-2])
    print(d.name,ground,mean(r[-2] for r in rows),worst,max(r[-1] for r in rows))
    return rows


if __name__=='__main__':
    a,b=[frames(out/t) for t in ('Before','After')]
    match(a,b)
    with (out/'warning.csv').open('w',newline='') as f:
        w=csv.writer(f)
        w.writerow(('version','map','pose','degrees','width','height','pixels','areaPct','rimPct'))
        for ground in ('jungle','sunscar'):
            for tag in ('Before','After'):
                w.writerows(warning(out/tag,ground))
