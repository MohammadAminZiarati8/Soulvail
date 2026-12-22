"""Read timing distributions per capture-free run. Preserve missing counters as absent."""
from results import *
import statistics
def main():
    timings=[]
    details=[]
    periods=[]
    unload=[]
    for p in sorted(out.glob('*Profile*.xml')):
        for case in ET.parse(p).iter('test-case'):
            output=case.findtext('output') or ''
            for line in output.splitlines():
                if line.startswith('UNLOAD '):
                    unload.append([p.stem,case.get('name'),*[v.split('=')[1] for v in line.split()[1:]]])
                if line.startswith('ENV '):
                    hz=int(re.search(r'clock=(\d+)',line).group(1))
                    details.append([p.stem,line])
                if line.startswith('DATA '):
                    _,key,metric,raw=line.split()
                    vs=list(map(int,raw.split(',')))
                    if metric=='core' and max(vs)<0:continue
                    periods.append([p.stem,key,metric,*vs])
                    # Preserve the raw zero stream without reporting zero GPU cost.
                    if metric=='gpu' and not any(vs):continue
                    scale=1000/hz if metric in ('core','wall','render') else .000001 if metric in ('main','gpu') else 1
                    unit='ms' if metric in ('core','wall','render','main','gpu') else 'bytes' if metric in ('memory','gc') else 'count'
                    v=sorted(n*scale for n in vs)
                    timings.append([p.stem,key,metric,unit,len(v),min(v),statistics.median(v),v[len(v)*95//100],max(v)])
    table('profiles',['run','scene','metric','unit','N','min','median','p95','max'],timings)
    table('frames',['run','scene','metric',*range(180)],periods)
    table('hardware',['run','details'],details)
    table('unloads',['run','case','allocated','reserved','managed'],unload)
    loads={(run,scene,metric):xs for run,scene,metric,*xs in periods if metric in ('flights','enemies')}
    matched=[]
    for (run,scene,metric),xs in sorted(loads.items()):
        if not run.startswith('DA09'):continue
        ref=loads['D13ProfileTimed' if run.endswith('Timed') else 'D13ProfileSingle',scene,metric]
        assert len(xs)==len(ref)==180
        matched.append([run,scene,metric,sum(x!=y for x,y in zip(xs,ref)),max(abs(x-y) for x,y in zip(xs,ref))])
    table('workloads',['candidate','scene','metric','differentFrames','maxDelta'],matched)
    print(len(details),'scenes',len(timings),'streams')
    for tag in ('D13','DA09'):
        xml=out/(tag+'Play.xml')
        if not xml.exists():continue
        for t in ET.parse(xml).iter('test-case'):
            if t.get('methodname')=='PlayThroughEveryGate':
                print(tag,t.get('name'),[line for line in (t.findtext('output') or '').splitlines() if 'stage=24 enemies=' in line])
if __name__=='__main__':main()
