"""Recheck the integrated raw streams before reusing verified tables."""
from cycle import check
from review import root,out,src,sha,space,lane
import csv,sys,json,subprocess
check('Integrated')
space(1.0)
assert (out/'integration.json').exists()
for n in ('A_Dervish.fbx','roundtrip.json','source.json'):
    for job in ['A','B']:
        assert sha(out/'Rebuilt'/job/n)==sha(out/job/n)
for ext in ('.body','.bones','.fan','.txt','.ids'):
    assert sha(out/('FirstIntegrated'+ext))==sha(out/('SecondIntegrated'+ext))==sha(out/('First'+ext))
for name in ('Replay','Live','Live-timeline.csv'):
    a=out/name
    b=out/name.replace('Replay','ReplayIntegrated').replace('Live','LiveIntegrated')
    if a.is_dir():
        for p in a.rglob('*'):
            if p.is_file():
                assert sha(p)==sha(b/p.relative_to(a)),p
    else:
        assert sha(a)==sha(b),b
print('All source, roundtrip, import, support, event, sample and raw stream hashes matched')
directory=out/'GeometryIntegrated'
assert directory.resolve()==directory and not (out/'negativeIntegrated.csv').exists()
if directory.exists():
    completed=list(csv.reader((directory/'matched.csv').open()))
    assert completed==list(csv.reader((out/'Geometry/matched.csv').open()))[:len(completed)]
    for key,count,h in completed:
        assert sha(directory/(key+'.csv'))==h
for n in ('clearance','floor'):
    script=src/(n+'.py')
    code=script.read_text().replace("out/'Geometry'","out/'GeometryIntegrated'").replace("out/'negative.csv'","out/'negativeIntegrated.csv'")
    code=code.replace("out/'Replay/","out/'ReplayIntegrated/")
    exec(compile(code,str(script),'exec'),{'__file__':str(script),'__name__':'__main__'})
for p in (out/'Geometry').glob('*.csv'):
    assert sha(p)==sha(directory/p.name),p
assert sha(out/'negative.csv')==sha(out/'negativeIntegrated.csv')
print('All 69 floor failures reproduced')
