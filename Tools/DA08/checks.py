"""Read back the approval, candidate allowlist, sample clocks and selected art."""
from review import root,src,out,lane,sha,saves
from framing import summary, read
import csv,json,sys
from PIL import Image

assert saves()==json.loads((out/'save-hashes.json').read_text())
actual=summary('Approved',read('Approved'))
assert all(v[0]>20 and not v[3] for group in actual.values() for v in group.values())
p=out/'approved.json'
if not p.exists():
    p.write_text(json.dumps(actual,indent=2))
assert json.loads(p.read_text())==actual
for n in ('Ranger.png','Beastmaster.png'):
    assert sha(out/'Approved'/n)==sha(out/'ControlStage'/n)
hashes=dict(csv.reader((out/'MenuApproved/hashes.csv').open()))
assert len(hashes)==48
studies=[n for n in hashes if 'owned-en' in n]
assert len(studies)==12
for n in studies:
    assert hashes[n]==sha(out/'MenuB'/('study-'+n))
for n,h in hashes.items():
    if n.endswith('-0.png'):
        assert sha(out/'MenuApproved'/n)==h
for n in ('source.json','roundtrip.json','A_Dervish.fbx'):
    assert sha(out/'A'/n)==sha(out/'B'/n)
for n in ['Edge','Framing','Menu','Portraits']:
    art=root/'art/Dervish/Review'/('DA08-'+n+'.png')
    assert sha(art)==sha(out/'Gallery'/(n+'.png'))
    with Image.open(art) as im:
        im.verify()
for stem,count,duration in [('Turn',24,3200),('Run',432,17280)]:
    for suffix,factor in [('',1),('-quarter',4)]:
        with Image.open(out/'Gallery'/(stem+suffix+'.webp')) as im:
            assert im.n_frames==count
            ms=0
            for i in range(count):
                im.seek(i)
                im.load()
                ms+=im.info['duration']
            assert ms==duration*factor
            print(stem+suffix,count,ms)
pairs=list(csv.reader((out/'Effects/recheck.csv').open()))
held=[r for r in pairs if r[0].split('-')[-2] in ('Right_Slash','Left_Slash','Twin_Slash_A','Twin_Slash_B','Trance_Opening','Crosswind')]
assert len(pairs)==2070 and len(held)==288 and all(r[-1]=='1' for r in held)
assert sum(r[-1]=='0' for r in pairs)==1258
records=json.loads((out/'rollback.json').read_text())['files']
diff=json.loads((out/'lane-diff.json').read_text())
for n,r in records.items():
    assert sha(lane/n)==r['after'] and sha(root/n)==r['before']
    assert (n in diff)==(r['action']=='replace')
extra=set(diff)-records.keys()
allowed={f'Assets/_Project/{folder}/{file}.cs{meta}' for folder,file in (
    ('Editor','DA06Audit'),('Editor','DA08Stage'),('Tests/PlayMode','DA07PlayTests'),
    ('Tests/Game/Views','DA08Replay'),('Tests/PlayMode','DA08Trace')) for meta in ('','.meta')}
assert extra==allowed,extra^allowed
for p in src.iterdir():
    if p.is_file():
        lines=p.read_text().splitlines()
        assert all(line.rstrip()==line for line in lines),p
        if p.suffix=='.py':
            compile(p.read_text(),str(p),'exec')
print('Approved menu, both build tables, 288 releases, all working and staged paths verified.')
