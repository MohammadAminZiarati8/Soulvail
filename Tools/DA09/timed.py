"""Summarize the completed Editor runs individually. Arrival was not synchronized."""
from results import *
from perf import main

if __name__=='__main__':
    main()
    def records(key):
        return list(csv.DictReader((result/(key+'.csv')).open()))
    runs=['D13ProfileSingle','DA09Profile','DA09ProfileRepeat']
    workloads=[r for r in records('workloads') if r['candidate'] in runs]
    assert Counter(r['candidate'] for r in workloads)=={run:18 for run in runs[1:]}
    print('Workload differences',[r for r in workloads if int(r['differentFrames'])])
    rows=records('profiles')
    details=records('hardware')
    timings=[]
    counts=[]
    for tag,run in zip(['D13','DA09','Repeat'],runs):
        t=ET.parse(out/(run+'.xml'))
        assert t.getroot().get('passed')=='3'
        for key in ['body','armed','glide','overlap18','ticks18','overlap28','ticks28','overlap40','ticks40']:
            r={x['metric']:x for x in rows if x['run']==run and x['scene']==key}
            env=next(x['details'] for x in details if x['run']==run and x['details'].startswith('ENV '+key+' '))
            assert all(x['N']=='180' for x in r.values())
            def value(k,field='median',factor=1):
                if k not in r:return '—'
                return format(float(r[k][field])/factor,'.3f').rstrip('0').rstrip('.')
            def pair(k):
                return ' / '.join(value(k,stat) for stat in ['median','p95']) if k in r else '—'
            timing=[tag,key,pair('core'),value('core','max'),pair('render'),pair('main'),pair('wall'),
                    value('gc',factor=1024),value('memory',factor=2**20),value('queries')]
            timings.append(timing)
            want=[re.search(k+r'=(\d+)',env)[1] for k in ['renderers','materials','waves']]
            counts.append([tag,key,*want,pair('draws'),value('batches'),value('setpass'),pair('triangles')])
    for filename,columns,data in [
        ('time',['Run','Scene','Core ms','Core max','Render call ms','Main ms','Wall ms','GC KiB','Used MiB','Queries'],timings),
        ('draw',['Run','Scene','Renderers','Materials','Waves','Draws','Batches','SetPass','Triangles'],counts)]:
        table(filename,columns,data)
        with (result/(filename+'.md')).open('w',encoding='utf8') as f:
            for row in [columns,['---']*len(columns),*sorted(data,key=lambda x:(x[1],x[0]))]:
                print('| '+' | '.join(row)+' |',file=f)
