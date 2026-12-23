"""Audit imported topology, the full sweep, clocked warning images and NUnit deltas."""
from capture import *
from collections import Counter

res=out/'Results'
res.mkdir(exist_ok=True)

def table(name,headers,rows):
    with (res/(name+'.csv')).open('w',newline='',encoding='utf8') as f:
        csv.writer(f).writerows([headers,*rows])

def imported():
    s=(root/'Tools/DA09/mesh.py').read_text()
    env=dict(np=np,out=out)
    exec(s[s.index('def mesh'):s.index("if __name__")],env)
    rows=[env['mesh'](tag,part) for tag in ('First','Second') for part in ('body','fan')]
    assert all(r[5]>0 and r[6]==0 and r[7]<2e-7 and r[8]==0 for r in rows)
    table('mesh',['build','mesh','vertices','uniqueXYZ','triangles','minArea','zeroArea',
                  'maxNormalLengthError','maxWeightSumError','uvMin','uvMax','uvPairs'],rows)
    for ext in ['body','fan','bones','ids','txt']:
        assert sha(out/('First.'+ext))==sha(out/('Second.'+ext)),ext
    assert sha(out/'First.bones')==sha(prior/'First.bones')
    first=(prior/'First.txt').read_text().splitlines()
    last=(out/'First.txt').read_text().splitlines()
    for prefix in ('T ','Layer ','Take ','Override '):
        assert [x for x in first if x.startswith(prefix)]==[x for x in last if x.startswith(prefix)],prefix
    before,after=[set((p/'First.ids').read_text().splitlines()) for p in (prior,out)]
    common=lambda s:{l for l in s if '/Animation/' in l or '/Prefabs/' in l}
    print('shared IDs',len(before&after),'lost',common(before)-common(after))
    assert common(before)<=common(after)
    table('ids',['change','asset guid localID type path'],
        [[('shared' if l in before&after else 'base' if l in before else 'look'),l] for l in sorted(before|after)])

def geometry():
    minima=[]
    bad=[]
    counts=[]
    for run in ('Ground','Unity','Stops','Fine','MotionBake','Live'):
        p=out/'Geometry'/(run+'.csv')
        if not p.exists():continue
        samples=Path('LiveIntegrated' if run=='Live' else 'ReplayIntegrated')
        if run not in ('Live','Ground'):samples/=run
        assert sha(out/samples/'samples.csv')==sha(prior/samples/'samples.csv'),run
        with p.open() as f:
            headers=next(csv.reader(f))
            data=[row for row in csv.reader(f)]
        assert len(data)==json.loads((prior/'verified-replay.json').read_text())[run]['count']
        a=np.array([row[6:] for row in data],dtype=float)*870
        assert np.isfinite(a).all() and not any(int(r[3]) for r in data)
        for i,k in enumerate(headers[6:]):
            j=a[:,i].argmin()
            minima.append([run,k,*data[j][:3],a[j,i]])
        index=headers.index('soleL')
        soles=np.min(a[:,index-6:index-4],axis=1)
        for j in np.flatnonzero(soles<0):
            bad.append([run,*data[j][:3],soles[j]])
        counts.append([run,len(data),soles.min(),a[:,headers.index('Boot.l/Boot.r')-6].min(),(soles<0).sum()])
        print(counts[-1],index-6,'pairs')
        print('contacts', [k for k,v in zip(headers[6:index],a.min(0)) if v==0])
    table('minima',['stream','surfaces','study','frame','time','mm'],minima)
    table('negative',['stream','study','frame','time','mm'],bad)
    table('geometry',['stream','frames','soleMinMM','bootGapMM','negative'],counts)
    if len(counts)==6:
        old={(r['job'],r['study'],r['frame'],r['time']):np.float32(float(r['DA08'])/870) for r in csv.DictReader((prior/'negative.csv').open())}
        diff={tuple(r[:4]):np.float32(r[-1]/870) for r in bad}
        assert old==diff
        support='ReplayIntegrated/Probe-support.csv'
        assert sha(out/support)==sha(prior/support)
        rows=list(csv.DictReader((out/support).open()))
        print('support',len(rows)//21,max(float(r['drift']) for r in rows)*1000)

def views():
    margins=list(csv.DictReader((out/'ApprovedLook/margins.csv').open()))
    assert len(margins)==193*72*3
    print('margin',min((float(r[k]),k,r['part'],r['frame'],r['yaw']) for r in margins for k in ('left','right','bottom','top')))
    assert len(Frames('MenuLook','MenuIntegrated').done)==48
    assert len({(r['frame'],r['part'],r['yaw']) for r in margins})==len(margins)
    for name in ['EffectsClean','EffectsRanks']:
        a,b=[set(tuple(r[:2]) for r in csv.reader((p/(name+tag+'Gallery')/'frames.csv').open())) for p,tag in [(prior,'DA09'),(out,'B02')]]
        assert a==b
        print(name,len(a))
    print('ranks identical',sha(prior/'EffectsRanksDA09-ranks.csv')==sha(out/'EffectsRanksB02-ranks.csv'))
    audit=(root/'Tools/DA09/audit.py').read_text()
    env=dict(globals())
    exec(audit[audit.index('def readcsv'):audit.index('def views')]+audit[audit.index('def masks'):audit.index('def review')],env)
    for line in (True,False):
        g=group('B02',line)
        clock=env['validate'](g,line)
        old=env['index'](prior/('EffectsLineDA09' if line else 'EffectsCleanDA09')/'frames.csv')
        assert clock.keys()==old.keys()
        diff=np.abs(np.array([[float(clock[k][i])-float(old[k][i]) for i in range(1,14)] for k in old]))
        print('clocks',line,diff.max(0))
        assert diff.max()<.00001
        assert all(clock[k][14:]==old[k][14:] for k in old)
        if not line:
            assert sum(r[17]=='True' for r in clock.values() if len(r)>17)==48
            assert all(r[17]==r[18] for r in clock.values() if len(r)>18)
    held,moving=env['masks'](g,'B02')
    summary=[]
    for name,rows,keys in [('held',held,['area','rim','width','height','pixels']),('moving',moving,['area','model','effect','added','rim','modelRim','effectRim','addedRim'])]:
        table(name,['build','map','frame',*keys],rows)
        ref={r['frame']:r for r in csv.DictReader((prior/('Results/'+name+'.csv')).open()) if r['build']=='DA09'}
        for place in ('jungle','sunscar'):
            subset=[r for r in rows if r[1]==place]
            assert len(subset)==(144 if name=='held' else 653)
            for i,k in enumerate(keys,3):
                peak=max(subset,key=lambda t:t[i])
                worst=max(subset,key=lambda t:t[i]-float(ref[t[2]][k]))
                prev=[float(ref[t[2]][k]) for t in subset]
                summary.append([name,place,k,np.mean(prev),np.mean([t[i] for t in subset]),max(prev),peak[i],peak[2],worst[i]-float(ref[worst[2]][k]),worst[2]])
                if k in ('area','rim'):print(summary[-1])
    table('warnings',['protocol','map','metric','oldMean','newMean','oldPeak','newPeak','peakFrame','worstDelta','deltaFrame'],summary)

def tests():
    runs=[]
    nonpass=[]
    for p in sorted(out.glob('*.xml')):
        r=ET.parse(p).getroot()
        start=read(p.stem+'.json')['start']
        assert datetime.datetime.fromisoformat(r.get('start-time')).replace(tzinfo=datetime.UTC)>datetime.datetime.fromisoformat(start)
        runs.append([p.stem,start,*[r.get(k) for k in ['start-time','end-time','total','passed','failed','inconclusive','skipped']]])
        for t in r.iter('test-case'):
            if t.get('result')!='Passed':
                nonpass.append([p.stem,t.get('fullname'),t.get('result'),t.get('label'),t.findtext('failure/message') or t.findtext('reason/message')])
    table('runs',['job','submitted','start','end','total','passed','failed','inconclusive','skipped'],runs)
    table('nonpass',['job','case','result','label','reason'],nonpass)
    def cases(p):
        return Counter((t.get('fullname'),t.get('result'),t.get('label')) for t in ET.parse(p).iter('test-case') if t.get('result')!='Passed')
    for tag in ('Edit','FinalEdit','Play'):
        if (out/(tag+'.xml')).exists():
            cur=cases(out/(tag+'.xml'))
            ref=cases(prior/('DA09'+('Play' if tag=='Play' else 'Edit')+'.xml'))
            print(tag,'added',cur-ref)
            if tag!='Play':print('recovered',ref-cur)

if __name__=='__main__':
    for action in sys.argv[1:]:
        assert action in ('geometry','tests','views','imported')
        globals()[action]()
