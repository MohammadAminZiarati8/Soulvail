"""Read only fresh, named submissions. Keep repeated results and duplicate names."""
from lane import *
from collections import Counter
import csv
result=out/'Results'
result.mkdir(exist_ok=True)
def table(name,header,rows):
    with (result/(name+'.csv')).open('w',newline='',encoding='utf8') as f:
        csv.writer(f).writerows([header,*rows])
def compare(name,a,b):
    rows=[[key,*case,count] for key,c in [('removed',a-b),('added',b-a)] for case,count in sorted(c.items())]
    table(name,['delta','fullname','result','label','count'],rows)
    print(name,len(rows))
def cases(root):
    return Counter((t.get('fullname'),t.get('result'),t.get('label','')) for t in root.iter('test-case'))
def measure(x):
    logs='\n'.join((t.findtext('output') or '') for t in x.iter('test-case') if 'DervishResumeTests' in t.get('fullname'))
    rows={}
    for line in logs.splitlines():
        if not re.match(r'L(1|10) (Apex|Frogs) character\.',line):continue
        row=line.replace('character.','').split()
        key=tuple(row[:5])
        assert key not in rows
        rows[key]=dict(v.split('=') for v in row[5:])
    return rows,sorted(l for l in logs.splitlines() if 'cleanWindows=' in l)
def combat(a,b):
    with (root/'Docs/plan/Dervish-Baseline.csv').open(encoding='utf-8-sig') as f:
        data=list(csv.reader(f))
    assert len(data)==81 and sha(list(inputs)[3])==list(inputs.values())[3]
    records=[r for r in data[1:] if r[0] in ('D11–D13','D13')]
    assert Counter(r[0] for r in records)=={'D11–D13':32,'D13':16}
    baseline={tuple(r[1:6]):dict(zip(data[0][6:],r[6:])) for r in records}
    left,gl=measure(a)
    right,gr=measure(b)
    assert len(baseline)==48 and baseline.keys()==left.keys()==right.keys()
    details=[]
    summary=[]
    for key,fields in baseline.items():
        assert fields.keys()==left[key].keys()==right[key].keys()
        mismatch=[]
        for field,v in fields.items():
            l,r=left[key][field],right[key][field]
            same=l==r and (not v or v==l)
            details.append([*key,field,v,l,r,same])
            if not same:mismatch.append(field)
        summary.append([*key,*[right[key][k] for k in fields],','.join(mismatch) or 'equal'])
    table('fields',data[0][1:6]+['field','historical','D13','DA09','equal'],details)
    table('openings',data[0][1:]+['comparison'],summary)
    print('opening mismatches',[row for row in details if not row[-1]])
    assert len(gl)==len(gr)==2
    table('glide',['D13','DA09'],zip(gl,gr))
    print(gl,gr)
    assert gl==gr
    for token,count in [('CrossingTargets_LeadAtRelease',3),('TapDuringPreparation_UsesLiveReachAndLead',1),
                        ('MovingRankedKitRecyclesDuringRepeatedCastsAndLandings',4)]:
        rows=[]
        for doc in (a,b):
            batch=sorted((t.get('fullname'),t.get('result'),t.findtext('output') or '')
                         for t in doc.iter('test-case') if t.get('name').startswith(token))
            assert len(batch)==count and all(x[1]=='Passed' for x in batch)
            rows.append(batch)
        assert rows[0]==rows[1],rows
        table(token,['case','result','matching output'],rows[0])
def report():
    tests={}
    summary=[]
    other=[]
    for xml in sorted(out.glob('*.xml')):
        job=read(xml.stem+'.json')
        t=ET.parse(xml).getroot()
        assert datetime.datetime.fromisoformat(t.get('start-time')).replace(tzinfo=datetime.UTC)>datetime.datetime.fromisoformat(job['start'])
        tests[xml.stem]=t
        c=cases(t)
        assert sum(c.values())==int(t.get('total'))
        summary.append([xml.stem,job['start'],*[t.get(k) for k in ['start-time','end-time','total','passed','failed','inconclusive','skipped']],job['args'][-1] if '-testFilter' in job['args'] else '*'])
        for row in t.iter('test-case'):
            if row.get('result')!='Passed':
                other.append([xml.stem,row.get('fullname'),row.get('result'),row.get('label',''),row.findtext('failure/message') or row.findtext('reason/message')])
    table('runs',['submission','UTC','start','end','total','passed','failed','inconclusive','skipped','filters'],summary)
    history=[]
    for log in out.glob('*.log'):
        if not log.with_suffix('.json').exists():continue
        job=read(log.stem+'.json')
        if 'args' not in job:continue
        if log.stem in tests:
            status='2' if int(tests[log.stem].get('failed')) else '0'
            with log.open(encoding='utf8',errors='replace') as f:
                assert any('Test run completed. Exiting with code '+status+' ' in line for line in f),log
        else:
            status={'AndroidDev':'interrupted','D13Second':'rejected label'}.get(log.stem,'export')
        history.append([job['start'],log.stem,status,subprocess.list2cmdline(job['args']),json.dumps(job.get('env'))])
    assert set(tests)<={r[1] for r in history}
    table('commands',['UTC','job','test exit or disposition','Windows command','environment overrides'],sorted(history))
    table('nonpass',['submission','fullname','result','label','message'],other)
    fixtures=[]
    for name in ['D13Edit','DA09Edit','DA09EditAgain','D13Play','DA09Play']:
        if name not in tests:continue
        counts=Counter((t.get('classname'),t.get('result'),t.get('label','')) for t in tests[name].iter('test-case'))
        fixtures.extend([[name,*k,n] for k,n in sorted(counts.items())])
    table('fixtures',['suite','fixture','result','label','count'],fixtures)
    for mode in ['Edit','Play','Focus','Visual','Campaign']:
        if 'D13'+mode in tests and 'DA09'+mode in tests:
            a,b=[tests[tag+mode] for tag in ('D13','DA09')]
            compare(mode,cases(a),cases(b))
            if mode=='Edit':combat(a,b)
    if 'DA09EditAgain' in tests:
        compare('EditAgain',cases(tests['D13Edit']),cases(tests['DA09EditAgain']))
        compare('EditAttempts',cases(tests['DA09Edit']),cases(tests['DA09EditAgain']))
    with zipfile.ZipFile(next(iter(inputs))) as z:
        for label,ref in [('D13Edit','FullD13'),('DA09Edit','FullIntegrated'),('DA09EditAgain','FullIntegrated'),('DA09Focus','FocusIntegrated'),('DA09Visual','VisualIntegrated'),('DA09Campaign','CampaignIntegrated')]:
            if label in tests:compare(label+'History',cases(ET.fromstring(z.read(ref+'.xml'))),cases(tests[label]))
    for tag in ('D13','DA09'):
        if tag+'Play' in tests:
            oldnames=(root/'Docs/plan/Dervish-D13-Verification.md').read_text(encoding='utf8').split('### PlayMode')[-1]
            history=Counter(re.findall(r'^Failed (.*)$',oldnames,re.M))
            assert sum(history.values())==35
            actual=Counter(n for n,v,l in cases(tests[tag+'Play']).elements() if v=='Failed')
            print(tag,'batch vs live names only',actual-history,history-actual)
if __name__=='__main__':report()
