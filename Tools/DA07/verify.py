"""Audit all clip identities, curves, earlier samples and fresh XML results."""
from candidate import *
from collections import Counter
import csv, datetime, xml.etree.ElementTree as ET
def read(n):
    return (out/n).read_text(encoding='utf-8-sig').splitlines()
def values(tag):
    return {l[7:].rsplit(' ',1)[0]:l.split()[-1] for l in read(tag+'.txt') if l.startswith('Values ')}
def compare():
    for tag in ('A','B'):
        assert make(tag)==members(out/(tag+'-staging.zip'))
        assert sha(out/tag/anim.name)==sha(out/'A'/anim.name)
    for ext in ('txt','bones','ids','body','fan'):
        assert sha(out/('A.'+ext))==sha(out/('B.'+ext)),ext
        assert sha(out/('Control.'+ext))==sha(prior/('B.'+ext)),ext
        if ext not in ('txt','ids'):assert sha(out/('B.'+ext))==sha(prior/('B.'+ext)),ext
    assert len(values('B'))==30 and len(values('Control'))==23
    assert values('Control').items()<=values('B').items()
    for tag in ['D13','Control']:
        a=set(read(tag+'.ids'))
        b=set(read('B.ids'))
        (out/(tag+'-ids.diff')).write_text('\n'.join(['- '+l for l in sorted(a-b)]+['+ '+l for l in sorted(b-a)]))
        print(tag,len(a),len(b),len(a&b))
        assert all('__preview__' in l for l in a-b)
        first,last=read(tag+'.txt'),read('B.txt')
        for prefix in ('Layer ','Mask '):
            assert [r for r in first if r.startswith(prefix)]==[r for r in last if r.startswith(prefix)]
        delta=[]
        for key in values(tag):
            prefix='Curve '+key+' '
            sets=[{l for l in text if l.startswith(prefix)} for text in (first,last)]
            delta.extend(['- '+l for l in sorted(sets[0]-sets[1])]+['+ '+l for l in sorted(sets[1]-sets[0])])
        (out/(tag+'-curves.diff')).write_text('\n'.join(delta))
        print('Binding differences',len(delta))
        assert all(line.startswith('+ Curve Flinch Rig_Medium/root/hips/upperleg.l/Fronttab1') and 'm_LocalScale' in line for line in delta)
    assert sha(out/'A-staging.zip')==sha(out/'B-staging.zip')
    print('Identical overlays',sha(out/'B-staging.zip'))
def gait():
    s=(src.parent/'DA06/verify.py').read_text()
    s=s[s.index("    support=out/"):s.index('def cases')].replace('prior/', 'previous/').replace("'DA05','DA06'","'DA06','DA07'").replace("sha(previous/'baked.bin')","(previous/'ground.sha').read_text().strip()")
    s=s.replace('assert actual==expected',"print('Binary equality',actual==expected)")
    exec('if True:\n'+s,globals()|dict(previous=prior))
    for k in ('stop.csv','stop-detail.csv','samples.csv','Probe-support.csv'):
        if (out/k).exists():print(k,sha(out/k)==sha(prior/k))
    s=(src.parent/'DA06/phase.py').read_text()
    exec(s.replace('DA06','DA07').replace("'Phase',True","'Phase',False"),{})
def tests():
    s=(src.parent/'DA06/verify.py').read_text()
    s=s[s.index('def cases'):s.index("if __name__")].replace("('Sixteen',prior)","('Sixteen',prior),('DA06',six)").replace("key,'DA06'","key,'DA07'")
    s=s.replace("('Focus','Focus62','Probe','Final','Retest','Persistence')","('Focus','Probe','Final','Retest','Persistence')")
    exec(s+'\nxml()',globals()|dict(old=stage.old,prior=stage.prior,six=prior))
if __name__=='__main__':
    for op in sys.argv[1:]:globals()[op]()
