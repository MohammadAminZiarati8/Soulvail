"""Final read-only checks of the integrated project and the complete local evidence set."""
from cycle import root,lane,src,out,check,saves,sha,marker,before,snapshot
import json,csv,subprocess,re,sys,datetime,collections,zipfile,hashlib
import xml.etree.ElementTree as ET
from pathlib import Path
assert marker.read_text()==str(root) and __debug__
decision=json.loads((out/'integration.json').read_text())
assert decision['promoted'] and not decision['conflicts'] and len(decision['exchanged'])==16
assert decision['files']==check('Integrated')['files']
assert saves()==json.loads((out/'save-hashes.json').read_text())
expected=set(decision['exchanged'])|{'Docs/plan/Dervish-Implementation.md'}
assert set(subprocess.check_output(['git','diff','--name-only'],text=True).splitlines())==expected
assert not subprocess.check_output(['git','diff','--cached','--name-only'])
subprocess.run(['git','diff','--check'],check=True)
untracked=subprocess.check_output(['git','ls-files','--others','--exclude-standard'],text=True).splitlines()
assert all(n.startswith(('art/Dervish/Review/DA08-','Tools/DA08/')) for n in untracked)
live=snapshot(root)
for key in before.keys()|live.keys():
    if key not in expected and not key.startswith(('Tools/DA08/','art/Dervish/Review/DA08-')):
        assert before.get(key)==live.get(key),key
for n in decision['exchanged']:
    if n.endswith(('.png','.fbx')):
        info=subprocess.check_output(['git','check-attr','filter','--',n],text=True)
        assert info.strip().endswith(': lfs'),n
sources=sorted(n for n in expected if n.endswith('.cs'))
assert len(sources)==8
subprocess.run(['dotnet','format','whitespace','--folder','--verify-no-changes','--include',*sources],check=True)
for path in src.iterdir():
    assert path.is_file(),path
    code=path.read_text(encoding='utf8')
    assert all(line.rstrip()==line for line in code.splitlines()),path
    if path.suffix=='.py':
        compile(code,str(path),'exec')
plan=root/'Docs/plan/Dervish-Implementation.md'
for path in (plan,src/'README.md'):
    targets=re.findall(r'\]\(([^)]+)\)',path.read_text(encoding='utf8'))
    missing=[]
    for link in targets:
        if link.startswith(('#','https:','http:')):
            continue
        file=(path.parent/link.split('#')[0]).resolve()
        if not file.exists():
            missing.append(link)
    print(path.name,'links',len(targets),'missing',missing)
    assert not missing
def report(tag):
    p=out/(tag+'.xml')
    r=ET.parse(p).getroot()
    assert datetime.datetime.fromisoformat(r.get('start-time'))>datetime.datetime.fromisoformat(p.with_suffix('.utc').read_text())
    return collections.Counter((t.get('fullname'),t.get('result'),t.get('label')) for t in r.iter('test-case'))
for left,right in [('MenuFinal','MenuIntegrated'),('VisualFinal','VisualIntegrated'),('CampaignFinal','CampaignIntegrated'),
                   ('RetryFinal','FocusIntegrated'),('FullFinal','FullIntegrated'),('EffectsFixed','EffectsIntegrated'),
                   ('EffectsLineFixed','EffectsLineIntegrated'),('EffectsRanksFinal','EffectsRanksIntegrated'),
                   ('Live','LiveIntegrated'),('Replay','ReplayIntegrated')]:
    a,b=report(left),report(right)
    print(left,right,'removed',list((a-b).keys())[:3],'added',list((b-a).keys())[:3])
    assert a==b,left
assert sha(out/'negative.csv')==sha(out/'negativeIntegrated.csv')
assert sha(out/'Geometry/matched.csv')==sha(out/'GeometryIntegrated/matched.csv')
assert sha(out/'BakeIntegrated/Portrait.png')==sha(root/'Assets/_Project/Art/UI/Heroes/Portrait_Dervish.png')
assert not any(json.loads((out/'Ranks-EffectsRanksIntegrated.json').read_text())['differences'])
for tag in ('Fixed','Integrated'):
    obs=json.loads((out/('observations-Effects'+tag+'.json')).read_text())
    assert obs['area']['worstAbsolutePixels'][2]==0 and obs['rim']['worstAbsolutePixels'][2]==0
for n in ('FinalHarness.zip','IntegratedHarness.zip'):
    with zipfile.ZipFile(out/n) as z:
        assert z.testzip() is None
        print(n,len(z.namelist()))
print('Verified',len(live),'live hashes including selected evidence and tools,',len(sources),'formatted C# files')
