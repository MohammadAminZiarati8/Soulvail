"""Report-only integrity gate. No promotion or save contents."""
from review import root, out, lane, sha, saves, snapshot
from pathlib import Path
import collections
import datetime
import json
import subprocess
import xml.etree.ElementTree as ET


def cases(p):
    data=ET.parse(p).getroot()
    start=datetime.datetime.fromisoformat(data.get('start-time'))
    assert start>datetime.datetime.fromisoformat(p.with_suffix('.utc').read_text())
    rows=collections.Counter((t.get('fullname'),t.get('result'),t.get('label','')) for t in data.iter('test-case'))
    print(p.stem,start,*[data.get(k) for k in ('total','passed','failed','inconclusive','skipped')])
    for key in rows:
        if key[1]!='Passed':
            print(*key)
    return rows


if __name__=='__main__':
    before=json.loads((out/'before.json').read_text())
    assert saves()==json.loads((out/'save-hashes.json').read_text())
    files=subprocess.check_output(['git','lfs','ls-files','--long'],text=True).splitlines()
    for line in files:
        h,mode,p=line.split(' ',2)
        assert mode=='*' and sha(root/p)==h,p
    print(len(files),'LFS working files match')
    live=snapshot(root)
    changes={k for k in live.keys()|before.keys() if live.get(k)!=before.get(k)}
    print('Live changes',sorted(changes))
    assert all(k.startswith(('Tools/DA08/','art/Dervish/Review/DA08-')) or k=='Docs/plan/Dervish-Implementation.md' for k in changes)
    base=snapshot(lane)
    delta={k:[before.get(k),base.get(k)] for k in before.keys()|base.keys() if before.get(k)!=base.get(k)}
    (out/'lane-diff.json').write_text(json.dumps(delta,indent=2,sort_keys=True))
    print('Staged differences',*sorted(delta),sep='\n')
    portraits=[k for k in before if '/Art/UI/Heroes/Portrait_' in k]
    print('Portraits and metadata',len(portraits))
    assert len(portraits)==12 and [k for k in portraits if k in delta]==['Assets/_Project/Art/UI/Heroes/Portrait_Dervish.png']
    permitted=set(json.loads((out/'overlay.json').read_text()))
    permitted.update(json.loads((out/'candidate.json').read_text()))
    permitted.add('Assets/_Project/Game/Views/DervishEffectsView.cs')
    permitted.update(('Assets/_Project/Art/UI/Heroes/Portrait_Dervish.png',
                      'Assets/_Project/Tests/Game/Presentation/HeroesTabTests.cs',
                      'ProjectSettings/TimeManager.asset','Assets/_Project/Prefabs/Player/Bodies/Ranger.prefab'))
    for tag in ('Editor/DA06Audit','Editor/DA08Stage','Tests/PlayMode/DA07PlayTests',
                'Tests/PlayMode/DA08Trace','Tests/Game/Views/DA08Replay'):
        permitted.update('Assets/_Project/'+tag+suffix for suffix in ('.cs','.cs.meta'))
    assert not delta.keys()-permitted
    reports={p.stem:cases(p) for p in out.glob('*.xml')}
    for a,b in [('Before','After'),('MenuD13','MenuB')]:
        print(a,b,'removed',reports[a]-reports[b],'added',reports[b]-reports[a])
