"""Pair archived DA06 samples by index and retain even sub-millimetre differences."""
from read import *
import gzip,collections,io
def rows(fp):return list(csv.DictReader(fp))
def compare(key):
    folder=out/key
    with zipfile.ZipFile(prior/'DA06-Review.zip') as archive:
        def old(n):return rows(io.StringIO(archive.read(key+'/'+n).decode('utf8')))
        base=old('Unity/floor.csv')
        current=rows((folder/'Unity/floor.csv').open())
        assert len(base)==len(current)
        control=old('samples.csv')
        samples=rows((folder/'samples.csv').open())
        ids=[]
        with archive.open(key+'/baked.gz') as stream,gzip.GzipFile(fileobj=stream) as raw,gzip.open(folder/'baked.gz','rb') as now,(folder/'deltas.csv').open('w',newline='') as fp:
            log=csv.writer(fp)
            log.writerow('index study time DA06floor DA07floor deltaMM maxSkinMM maxBootMM maxFanMM maxBonesMM nearestDeltaSurface'.split())
            boots=np.char.startswith(names,'Boot')
            for i,(r,s) in enumerate(zip(base,current)):
                def read(f):return np.frombuffer(f.read(13122*12),'f').reshape(-1,3)
                a,b=read(raw),read(now)
                d=np.linalg.norm(a-b,axis=1)*870
                u,v=float(r['minY'])*870,float(s['minY'])*870
                if u<0 or v<0:ids.append((i,u,v))
                log.writerow([i,s['study'],s['time'],u,v,v-u,d[:len(p)].max(),d[:len(p)][boots].max(),d[len(p):-40].max(),d[-40:].max(),names[d[:len(p)].argmax()]])
            assert not raw.read(1) and not now.read(1)
        data=rows((folder/'deltas.csv').open())
        print(key,len(data),len(ids),'same inputs',samples==control,'changed failures',[(i,u,v) for i,u,v in ids if (u<0)!=(v<0)])
        for k in ('deltaMM','maxSkinMM','maxBootMM','maxFanMM','maxBonesMM'):
            r=max(data,key=lambda x:abs(float(x[k])))
            print(k,r[k],r['study'],r['time'],r['nearestDeltaSurface'])
        assert not any((u<0)!=(v<0) for i,u,v in ids)
def phase():
    src=rows((out/'stop.csv').open())
    with (out/'phase-minima.csv').open('w',newline='') as fp:
        log=csv.writer(fp)
        log.writerow(['phase','on','off','worstTime','at463ms'])
        for j in range(32):
            a,b=([r for r in src if r['enabled']==v and r['clock']=='view' and int(r['start'])==j] for v in ['True','False'])
            x,y=[min(r,key=lambda t:float(t['soleMM'])) for r in (a,b)]
            log.writerow([j,x['soleMM'],y['soleMM'],x['t'],min(a,key=lambda r:abs(float(r['t'])-.46333333))['soleMM']])
if __name__=='__main__':
    phase()
    for key in sys.argv[1:]:compare(key)
