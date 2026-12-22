"""Preserve original bytes for every failed preliminary sample, plus the full run digest."""
from lane import *
import csv,gzip
def retain(folder):
    assert folder.resolve().is_relative_to(out) and folder.relative_to(out).as_posix() in ['Seven','Refine','Fourth/FinalBake','Fourth/Live','FinalBake']
    files=folder/'baked.gz'
    if not files.exists():return
    if (folder/'issues.csv').exists():
        ids=sorted({int(r['index']) for r in csv.DictReader((folder/'issues.csv').open())})
    else:
        ids=[j for j,r in enumerate(csv.DictReader((folder/'floor-check.csv').open())) if int(r['outside']) or float(r['distanceMM'])<0]
    assert ids
    samples=list(csv.DictReader((folder/'samples.csv').open()))
    with gzip.open(files,'rb') as fp:
        points={}
        for i in range(len(samples)):
            buf=fp.read(13122*12)
            assert len(buf)==13122*12
            if i in ids:points[i]=buf
        assert not fp.read(1)
    assert list(points)==ids
    f=folder/'failed-poses.gz'
    data=b''.join(points.values())
    f.write_bytes(gzip.compress(data,mtime=0))
    assert gzip.decompress(f.read_bytes())==data
    (folder/'failed-poses.json').write_text(json.dumps({'indices':ids,'sourceSHA256':sha(files),'savedSHA256':sha(f)},indent=1))
if __name__=='__main__':
    for job in ['Seven','Refine','Fourth/FinalBake','Fourth/Live','FinalBake']:retain(out/job)
