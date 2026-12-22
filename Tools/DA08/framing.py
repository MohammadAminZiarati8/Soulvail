"""Report signed pixel margins. A proposal is an offscreen projection study only."""
from pathlib import Path
import math
import csv
import json
import numpy as np

out = Path(__file__).resolve().parents[2]/'Builds/DA08'
assert out.resolve() == out
keys = ('left','right','bottom','top')


def read(tag):
    with (out/tag/'margins.csv').open() as f:
        rows = list(csv.DictReader(f))
    assert len(rows)==193*72*3
    assert len({(r['frame'],r['yaw'],r['part']) for r in rows})==len(rows)
    return rows


def summary(tag, rows, ratio=1, shift=0):
    values = {}
    for part in ('Dervish_Body','WarFan.l','WarFan.r'):
        group = [r for r in rows if r['part']==part]
        points = np.array([[float(r[key]) for key in keys] for r in group])
        margins = 512 + ratio*(points-512)
        margins[:,2] += shift
        margins[:,3] -= shift
        values[part] = {}
        for j,k in enumerate(keys):
            idx = np.argmin(margins[:,j])
            r = group[idx]
            values[part][k]=[float(margins[idx,j]),int(r['frame']),int(r['yaw']),int(sum(margins[:,j]<0))]
        print(tag,part,[(k,round(v[0],3),*v[1:]) for k,v in values[part].items()])
    return values


def main():
    before = read('Baseline')
    candidate = read('ControlStage')
    for row in before:
        if row['part']=='Dervish_Body' and row['frame']=='0' and int(row['yaw'])%90==0:
            control = list(csv.reader((out.parent/'DA04/BaselineStudio/margin.csv').open()))[int(row['yaw'])//90]
            assert abs(float(row['bottom'])-1024*float(control[3]))<.1
    results = {'D13':summary('D13',before),'DA07':summary('DA07',candidate)}
    worst = min(v[0] for group in results['DA07'].values() for v in group.values())
    assert worst<0
    # Round up to a half degree with at least two percent clearance per edge.
    ratio = (.5-.02)*1024/(512-worst)
    proposed = math.ceil(4*math.degrees(math.atan(math.tan(math.radians(14))/ratio)))/2
    ratio = math.tan(math.radians(14))/math.tan(math.radians(proposed/2))
    print('Offscreen FOV',proposed,'relative size',ratio)
    results['proposal']=summary('proposal',candidate,ratio)
    preferred = math.tan(math.radians(14))/math.tan(math.radians(29.5/2))
    results['recentred']=summary('recentred',candidate,preferred,34)
    results['recentredRatio']=preferred
    results.update(fov=proposed,ratio=ratio)
    pairs={(v[1],v[2]) for g in results['DA07'].values() for v in g.values() if v[0]<50}
    pairs.update((0,y) for y in range(0,360,90))
    pairs.update((i,i*360//192) for i in range(0,192,8))
    with (out/'proposal.csv').open('w',newline='') as f:
        w=csv.writer(f)
        w.writerow(('frame','yaw','offscreenFov'))
        for i,y in sorted(pairs):
            w.writerow((i,y,proposed))
    (out/'framing.json').write_text(json.dumps(results,indent=2))


if __name__=='__main__':
    main()
