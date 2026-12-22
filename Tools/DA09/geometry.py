"""Check fresh imports and sample digests before using the bit-identical full precision arrays."""
from lane import *
from results import table
import csv,gzip
import numpy as np
prior=root/'Builds/DA07'
def code(name):
    p=src.parent/'DA08'/name
    data=p.read_bytes()
    with zipfile.ZipFile(next(iter(inputs))) as z:
        assert data.replace(b'\r\n',b'\n')==z.read('Tools/DA08/'+name).replace(b'\r\n',b'\n')
    return data.decode().replace("'Builds/DA08'","'Builds/DA09'")
def invoke(name,s):
    p=src/name
    exec(compile(s,str(p),'exec'),dict(__file__=str(p),__name__='__main__',root=root,out=out,old=prior,sha=sha))
def imports():
    with zipfile.ZipFile(next(iter(inputs))) as z:
        for x,y in [('D13','D13'),('D13Repeat','D13'),('First','FirstIntegrated'),('Second','SecondIntegrated')]:
            for ext in ('.body','.bones','.fan','.ids','.txt'):
                assert (out/(x+ext)).read_bytes()==z.read(y+ext),(x,ext)
    s=code('identity.py').replace('from review import out, old, root, sha','')
    invoke('identity.py',s)
    def lines(tag,ext):
        return (out/(tag+'.'+ext)).read_text().splitlines()
    a,b=[set(lines(tag,'ids')) for tag in ('D13','First')]
    table('identities',['side','asset guid localID type name'],[['both' if k in a&b else 'D13' if k in a else 'DA09',k] for k in sorted(a|b)])
    assert [l.split()[0] for l in lines('D13','bones')]==[l.split()[0] for l in lines('First','bones')]
    info={}
    for tag in ['D13','First']:
        records=lines(tag,'txt')
        info[tag]=[l for l in records if l.startswith(('Dep ','Layer ','Mesh ','Take '))]
        for p in (l[4:] for l in records if l.startswith('Dep ')):
            assert (root/p).is_file() or p.startswith('Packages/'),p
    write('inventory.json',info)
def geometry():
    space('geometry',250)
    with zipfile.ZipFile(next(iter(inputs))) as z:
        expected=json.loads(z.read('verified-replay.json'))
        assert sha(prior/'DA07-Review.zip')==json.loads(z.read('verified.json'))['Builds/DA07/DA07-Review.zip']
        for n in z.namelist():
            if n.startswith(('ReplayIntegrated/','LiveIntegrated/')) or n=='LiveIntegrated-timeline.csv':
                assert (out/n).read_bytes()==z.read(n),n
    with zipfile.ZipFile(prior/'DA07-Review.zip') as archive:
        assert archive.read('SHA256SUMS.txt')==(prior/'SHA256SUMS.txt').read_bytes()
    for k in ['Ground','Fine','Live','Stops','Unity','MotionBake']:
        p=out/('LiveIntegrated' if k=='Live' else 'ReplayIntegrated')
        if k not in ('Live','Ground'):p=p/k
        assert (p/('ground.sha' if k=='Ground' else 'raw.sha')).read_text().strip()==expected[k]['raw']
        assert sha(p/'samples.csv')==expected[k]['samples']
    if not (out/'verified-replay.json').exists():write('verified-replay.json',expected)
    assert read('verified-replay.json')==expected
    for name in ['clearance.py','floor.py']:
        s=code(name).replace("out/'Replay/","out/'ReplayIntegrated/")
        invoke(name,s)
    with zipfile.ZipFile(next(iter(inputs))) as z:
        for p in (out/'Geometry').glob('*.csv'):
            assert p.read_bytes()==z.read('GeometryIntegrated/'+p.name)
        assert (out/'negative.csv').read_bytes()==z.read('negativeIntegrated.csv')
    data=[]
    for p in sorted((out/'Geometry').glob('*.csv')):
        if p.stem=='matched':continue
        with p.open() as f:
            rows=list(csv.DictReader(f))
        for key in list(rows[0])[6:]:
            r=min(rows,key=lambda x:float(x[key]))
            data.append([p.stem,key,r['study'],r['frame'],r['time'],float(r[key])*870])
    table('minima',['set','surfaces','study','frame','time','mm'],data)
    with (prior/'Ground/Unity/floor.csv').open() as f:
        rows=list(csv.DictReader(f))
        print('sole mm',min(float(r['minY']) for r in rows)*870)
    print([x for x in data if x[:2]==['Ground','Boot.l/Boot.r']])
    print('All strict exceptions and geometry tables identical')
if __name__=='__main__':
    for op in sys.argv[1:]:
        assert op in ('imports','geometry')
        globals()[op]()
