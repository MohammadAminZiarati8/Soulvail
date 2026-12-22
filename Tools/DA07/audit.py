"""Cross-run numerical comparisons and failure inventories for the review."""
from read import *
from collections import Counter
import gzip,xml.etree.ElementTree as ET
def rows(p):
    with p.open() as f:return list(csv.DictReader(f))
def xml():
    files=[stage.old/'Final.xml',stage.prior/'Final.xml',prior/'Final.xml',out/'Final.xml',out/'Retest.xml',out/'Persistence.xml',out/'Isolated.xml']
    def lookup(f):
        return {r.get('fullname'):r.get('result') for r in ET.parse(f).iter('test-case')}
    db=list(map(lookup,files))
    failures={n for t in db for n in t if t[n]=='Failed'}
    with (out/'failures.csv').open('w',newline='') as fp:
        w=csv.writer(fp)
        w.writerow(['test','DA04','Sixteen','DA06','DA07','Retest','Persistence','Isolated'])
        for n in sorted(failures):w.writerow([n,*[r.get(n,'') for r in db]])
    print('Shared failures',sum(all(t.get(n)=='Failed' for t in db[:4]) for n in failures))
def ground():
    folder=out/'Ground'
    print('Ground',max(float(r['maxDiffMM']) for r in rows(folder/'deltas.csv')))
    a=np.memmap(stage.prior/'baked.bin','f','r',shape=(7563,13122,3))
    mask=np.flatnonzero(np.char.startswith(names,'Boot'))
    h=hashlib.sha256()
    with gzip.open(folder/'baked.gz','rb') as f:
        for i,v in enumerate(a):
            b=np.frombuffer(f.read(v.nbytes),'f').reshape(-1,3)
            assert np.array_equal(v[mask],b[mask]),i
            h.update(b)
        assert not f.read(1)
    print('All boot vertices equal. Full live hash',h.hexdigest(),'Probe', (out/'ground.sha').read_text())
    for k in ('Ground','MotionBake','Study'):
        assert not rows(out/k/'issues.csv')
    controls={n:[] for n in ['Unity','Stops','Live']}
    for r in rows(prior/'Contacts/failures.csv'):controls[r['job']].append(r)
    with (out/'inherited.csv').open('w',newline='') as f:
        w=csv.writer(f)
        w.writerow(['job','surface','baseline','DA07','study','frame','time','phase','speed','yaw','weight'])
        for key,ref in controls.items():
            samples=rows(out/key/'samples.csv')
            floors=rows(out/key/'Unity/floor.csv')
            bad=rows(out/key/'issues.csv')
            assert len(ref)==len(bad)
            for x,y in zip(ref,bad):
                i=int(y['index'])
                assert y['pair']=='floor' and all(x[k]==y[k] for k in ('study','time','frame'))
                d=870*float(floors[i]['minY'])
                assert abs(float(x['mm'])-d)<.00001
                w.writerow([key,x['surface'],x['mm'],d,*[samples[i][k] for k in ('study','frame','time','phase','speed','yaw','weight')]])
def cameras():
    def frames(base):
        with (base/'frames.csv').open() as f:return {r[0]:r[1:] for r in csv.reader(f)}
    b=frames(out/'After')
    for key,folder in [('D13',out/'Before'),('DA06',prior/'After'),('D13 result',out/'Panel')]:
        a=frames(folder)
        assert a.keys()<=b.keys()
        assert all(r[7:11]==b[n][7:11] for n,r in a.items())
        print(key,len(a),'max deltas for time x z yaw speed phase strike cast FOV',*[max(abs(float(r[i])-float(b[n][i])) for n,r in a.items()) for i in [1,2,3,4,5,6,11,12,13]])
    assert all(r[17]==r[18] for r in b.values() if len(r)>14)
    print('Protection pairs',sum(len(r)>14 for r in b.values()))
def live():
    import io
    d=rows(out/'Live/deltas.csv')
    with (out/'Live-timeline.csv').open() as f:
        t={r[2]:r for r in csv.reader(f) if r[0].startswith('LiveSweep_Masked') and r[1]=='pose'}
    for on in ('0','1'):
        s=[r for r in d if t[r['time']][26]==on]
        print('Reaction',on,len(s),'max skin fan bone changes',*[max(float(x[k]) for x in s) for k in ['maxSkinMM','maxFanMM','maxBonesMM']])
    with zipfile.ZipFile(prior/'DA06-Review.zip') as archive:
        with archive.open('Live/baked.gz') as stream,gzip.GzipFile(fileobj=stream) as raw,gzip.open(out/'Live/baked.gz','rb') as now:
            by=[]
            for r in d:
                def read(f):return np.frombuffer(f.read(13122*12),'f').reshape(-1,3)
                disp=np.linalg.norm(read(raw)-read(now),axis=1)*870
                by.append((r['time'],disp[-26],disp[:len(p)][np.char.startswith(names,'Head')].max()))
            print('Head pivot, surface maxima',max(by,key=lambda r:r[1]),max(by,key=lambda r:r[2]))
if __name__=='__main__':
    for op in sys.argv[1:]:globals()[op]()
