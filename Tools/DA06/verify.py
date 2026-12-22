from stage import *
from overlay import make,members
from collections import Counter
import csv,xml.etree.ElementTree as ET
def checks():
    for tag in ('A','B'):
        assert make(tag)==members(out/(tag+'-staging.zip'))
        assert sha(out/tag/'A_Dervish.fbx')==sha(out/'A/A_Dervish.fbx')
    assert sha(out/'A-staging.zip')==sha(out/'B-staging.zip')
    for ext in ('txt','bones','body','fan','ids'):
        assert sha(out/('A.'+ext))==sha(out/('B.'+ext)),ext
        if ext not in ('txt','ids'):assert sha(prior/('B.'+ext))==sha(out/('B.'+ext)),ext
    def load(tag,suffix):
        return (out/(tag+'.'+suffix)).read_text(encoding='utf-8-sig').splitlines()
    def clips(tag):
        return {r[7:].rsplit(' ',1)[0]:r.split(' ')[-1] for r in load(tag,'txt') if r.startswith('Values ')}
    candidate=clips('B')
    control=clips('Control')
    assert len(control)==17 and len(candidate)==23
    assert candidate.keys()-control.keys()==set(shots)
    assert all(candidate[k]==control[k] for k in control)
    for name in ('Control','D13'):
        a=set(load(name,'ids'))
        b=set(load('B','ids'))
        print(name,len(a),'candidate',len(b),'common',len(a&b))
        baseline=prior/'B.ids' if name=='Control' else old/'D13.ids'
        print('previous manifest differences',len(set(baseline.read_text(encoding='utf-8-sig').splitlines())^a))
        (out/(name+'-ids.diff')).write_text('\n'.join(['- '+l for l in sorted(a-b)]+['+ '+l for l in sorted(b-a)]))
        for l in a-b:
            assert '__preview__' in l or (' AnimationClip ' in l and l.split(' AnimationClip ')[1] in set(clips(name))-set(candidate)),l
        source=load(name,'txt')
        target=load('B','txt')
        for prefix in ('Mask ','Layer '):
            assert [r for r in source if r.startswith(prefix)]==[r for r in target if r.startswith(prefix)]
        for k in clips(name).keys()&candidate.keys():
            prefix='Curve '+k+' '
            assert sorted(r for r in source if r.startswith(prefix))==sorted(r for r in target if r.startswith(prefix)),k
    support=out/'Probe-support.csv'
    print('Support byte identity',sha(support)==sha(prior/'Probe-support.csv'))
    by={}
    for p in (prior/'Probe-support.csv',support):
        result={}
        for r in csv.DictReader(p.open()):
            index=(r['speed'],r['bearing'],r['side'])
            result[index]=max(result.get(index,0),float(r['drift'])*1000)
        assert len(result)==512 and max(result.values())<6
        by[p]=result
    ref,current=by.values()
    with (out/'support.csv').open('w',newline='') as f:
        writer=csv.writer(f)
        writer.writerow(['speed','heading','side','DA05','DA06','deltaMM'])
        for key,v in current.items():writer.writerow([*key,ref[key],v,v-ref[key]])
    print('Support max',max(current.values()),'maximum delta',max(abs(v-ref[k]) for k,v in current.items()))
    print('Samples equal',sha(out/'samples.csv')==sha(prior/'samples.csv'))
    expected=sha(prior/'baked.bin')
    actual=(out/'ground.sha').read_text().strip()
    print('Baked SHA',actual,expected)
    assert actual==expected
def cases(path):
    root=ET.parse(path).getroot()
    return Counter((t.get('fullname'),t.get('result'),t.get('label','')) for t in root.iter('test-case'))
def xml():
    for p in sorted(out.glob('*.xml'))+sorted(out.glob('*/Live.xml')):
        r=ET.parse(p).getroot()
        submitted=datetime.datetime.fromisoformat(p.with_suffix('.utc').read_text().strip())
        started=datetime.datetime.fromisoformat(r.get('start-time'))
        print(p.relative_to(out).as_posix(),submitted,started,*(r.get(k) for k in ['total','passed','failed','inconclusive','skipped']))
        assert started>=submitted
        for t in r.iter('test-case'):
            if t.get('result')=='Failed':
                print(t.get('fullname'),t.get('label',''),(t.findtext('failure/message') or '')[:180])
    for label in ('Focus','Focus62','Probe','Final','Retest','Persistence'):
        if not (out/(label+'.xml')).exists():continue
        for key,base in [('DA04',old),('Sixteen',prior)]:
            control=cases(base/'Final.xml')
            current=cases(out/(label+'.xml'))
            if label!='Final':
                names={t[0] for t in current}
                control=Counter({t:n for t,n in control.items() if t[0] in names})
            with (out/(label+'-'+key+'-cases.csv')).open('w',newline='') as f:
                w=csv.writer(f)
                w.writerow(['test','result','label',key,'DA06'])
                for row in sorted(set(control)|set(current)):w.writerow([*row,control[row],current[row]])
            print(label,key,'new or changed',list((current-control).elements()))
            print(label,key,'removed or changed',list((control-current).elements()))
if __name__=='__main__':
    sys.stdout.reconfigure(encoding='utf-8')
    xml()
    if 'identity' in sys.argv:checks()
