"""Cross-check staged XML against DA04, including labels, and compare import identities."""
import csv, datetime as dt, re, sys, collections
from xml.etree import ElementTree as ET
from stage import old,out,sha,lane,art,root
def read(folder,key):
    doc=ET.parse(folder/(key+'.xml')).getroot()
    start=dt.datetime.fromisoformat(doc.get('start-time').replace('Z','+00:00'))
    submit=dt.datetime.fromisoformat((folder/(key+'.utc')).read_text(encoding='utf-8-sig').strip().replace('Z','+00:00'))
    assert start>=submit,(key,start,submit)
    print(folder.name,key,submit.isoformat(),doc.get('start-time'),doc.get('end-time'),*[doc.get(k) for k in ['total','passed','failed','inconclusive','skipped']])
    return {t.get('fullname'):(t.get('result'),t.get('label')) for t in doc.iter('test-case')}
def compare():
    baseline=read(old,'Final')
    for key in ['Control','Reference','Before','Probe','Focus','Focus62','After','Final','Retest']:
        if not (out/(key+'.xml')).exists():continue
        cases=read(out,key)
        if key=='Focus62':
            assert cases.keys()=={t.get('fullname') for t in ET.parse(old/'focus.xml').iter('test-case')}
        print('Dervish names',dict(collections.Counter(v[0] for k,v in cases.items() if 'Dervish' in k)))
        for k,r in cases.items():
            if r[0] in ('Failed','Inconclusive'):
                print(*r,k,'DA04',baseline.get(k))
        if key=='Final':
            for n in sorted(set(baseline)|set(cases)):
                if cases.get(n)!=baseline.get(n):print('Delta',n,baseline.get(n),cases.get(n))
def audit():
    for name in ['ids','bones','body','fan','txt']:
        a=out/('A.'+name)
        assert sha(a)==sha(out/('B.'+name)),name
        if (out/'Verify.ids').exists():assert sha(a)==sha(out/('Verify.'+name)),name
        print(name,sha(a))
        if name in ['bones','body','fan']:assert sha(a)==sha(old/('B.'+name))
    def lines(tag,suffix):
        return (out/(tag+'.'+suffix)).read_text(encoding='utf-8-sig').splitlines()
    control=set(lines('D13','ids'))
    final=set(lines('B','ids'))
    assert control==set((old/'D13.ids').read_text(encoding='utf-8-sig').splitlines())
    print('Control',len(control),'subset',len(final),'identical',len(final&control))
    for op,changes in [('removed',control-final),('added',final-control)]:
        for item in sorted(changes):print(op,item)
    assert all('AnimationClip ' in row for row in control^final)
    assert all('AnimationClip __preview__' in row for row in final-control)
    details=lines('B','txt')
    takes=[s[5:].rsplit(' ',3) for s in details if s.startswith('Take ')]
    assert len(takes)==9
    for name,seconds,loop,fps in takes:
        assert loop=='True' and float(fps)==60 and abs(float(seconds)*60-{'Peaceful Idle':192,'Combat Idle':144}.get(name,36))<.001
        assert any(row.endswith(' AnimationClip '+name) for row in control&final)
        curves=lambda version:set(line for line in lines(version,'txt') if line.startswith('Curve '+name+' '))
        current,prior=curves('B'),curves('D13')
        print(name,seconds,loop,fps,'curves',len(current),len(prior),'delta',len(current^prior))
        assert current==prior
    assert [s for s in details if s.startswith(('Mask ','Layer ','Dep '))]==[s for s in lines('D13','txt') if s.startswith(('Mask ','Layer ','Dep '))]
    print('Matches D13 layer, mask, dependency and retained curve contracts.')
    for p in (root/art/'Animation/Masks').glob('*Dervish*.mask'):
        assert sha(p)==sha(lane/p.relative_to(root))
def support():
    with (out/'support-unity.csv').open('w',newline='') as fp:
        log=csv.writer(fp)
        log.writerow('version speed bearing side maxMM index elapsed phase firstFailure lastFailure maxPhaseError'.split())
        for label in ('Control','Reference','Probe'):
            if not (out/(label+'-support.csv')).exists():continue
            r=list(csv.DictReader((out/(label+'-support.csv')).open()))
            assert len(r)==1344
            results=[[],[]]
            for i in range(0,len(r),21):
                sub=r[i:i+21]
                a=max(sub,key=lambda v:float(v['drift']))
                errors=[int(v['index']) for v in sub if float(v['drift'])>=.006]
                shift=max(abs(float(v['phase'])-(.95 if a['side']=='0' else .45)-int(v['index'])*.005) for v in sub)
                values=[label,a['speed'],a['bearing'],'lr'[int(a['side'])],1000*float(a['drift']),a['index'],a['time'],a['phase'],min(errors,default=''),max(errors,default=''),shift]
                log.writerow(values)
                results[int(float(a['bearing'])/22.5)%2].append(values)
            for i,group in enumerate(results):
                print(label,['nodes','midpoints'][i],'fails',sum(v[4]>=6 for v in group),'worst',max(group,key=lambda v:v[4]),'phase error',max(v[-1] for v in group))
if __name__=='__main__':
    compare()
    if (out/'Probe-support.csv').exists():support()
    if (out/'B.ids').exists():audit()
