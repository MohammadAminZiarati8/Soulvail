"""Preserve non-passes and compare the entire test case multiset, including labels."""
from pathlib import Path
import collections, csv, datetime, sys, xml.etree.ElementTree as ET

root=Path(__file__).resolve().parents[2]
out=root/'Builds/DA08'
old=root/'Builds/DA07'
assert out.resolve()==out and Path.cwd()==root
keys=('total','passed','failed','inconclusive','skipped')
reports={}
target=out
if len(sys.argv)>1:
    assert sys.argv[1].isalnum()
    target=out/sys.argv[1]
    target.mkdir()
with (target/'results.csv').open('w',newline='') as fp,(target/'exceptions.csv').open('w',newline='',encoding='utf8') as fx:
    results=csv.writer(fp)
    errors=csv.writer(fx)
    results.writerow(['review','submitted','start','duration',*keys])
    errors.writerow(['review','case','result','label','message'])
    for p in [old/(n+'.xml') for n in ('Final','Retest','Persistence','Isolated','Live','After','Campaign')]+sorted(out.glob('*.xml')):
        r=ET.parse(p).getroot()
        submission=p.with_suffix('.utc').read_text().strip()
        assert datetime.datetime.fromisoformat(r.get('start-time'))>datetime.datetime.fromisoformat(submission),p
        tag=('DA07-' if p.parent==old else '')+p.stem
        results.writerow([tag,submission,r.get('start-time'),r.get('duration'),*[r.get(k) for k in keys]])
        rows=collections.Counter()
        for t in r.iter('test-case'):
            key=(t.get('fullname'),t.get('result'),t.get('label',''))
            rows[key]+=1
            if key[1]!='Passed':
                errors.writerow([tag,*key,t.findtext('failure/message') or t.findtext('reason/message') or ''])
        assert sum(rows.values())==int(r.get('total'))
        reports[tag]=rows

with (target/'case-changes.csv').open('w',newline='') as fp:
    changes=csv.writer(fp)
    changes.writerow(['base','review','case','result','label','countChange'])
    for a,b in [('FullD13','FullStage'),('DA07-Final','FullStage'),('Before','After'),('DA07-After','After'),
                ('After','Effects'),('DA07-Persistence','Persistence'),('DA07-Campaign','Campaign'),
                ('DA07-Isolated','Isolated'),('DA07-Retest','Retest'),('DA07-Live','Live'),
                ('FullD13','FullFinal'),('FullStage','FullFinal'),('DA07-Final','FullFinal'),('Visual','VisualFinal'),
                ('EffectsD13','EffectsDA07'),('EffectsRanksD13','EffectsRanksDA07'),('EffectsRanksDA07','EffectsRanksFinal'),
                ('EffectsCleanD13','EffectsCleanDA07'),('EffectsCleanDA07','EffectsFixed'),('EffectsLineDA07','EffectsLineFixed'),
                ('EffectsLineFinal','EffectsLineFixed'),('EffectsLineFixed','EffectsLineIntegrated'),
                ('FocusControl','FocusFinal'),('FocusFinal','RetryFinal'),('RetryFinal','FocusIntegrated'),
                ('EffectsFixed','EffectsIntegrated'),
                ('Campaign','CampaignFinal'),('MenuApproved','MenuFinal'),('Replay','ReplayIntegrated'),('Live','LiveIntegrated'),
                *((n+'Final',n+'Integrated') for n in ('Menu','Focus','Full','Campaign','Visual','EffectsRanks'))]:
        if b not in reports:
            continue
        x,y=reports[a],reports[b]
        print(a,b,'removed',sum((x-y).values()),'added',sum((y-x).values()))
        for k in sorted(x.keys()|y.keys()):
            if y[k]!=x[k]:
                changes.writerow([a,b,*k,y[k]-x[k]])
