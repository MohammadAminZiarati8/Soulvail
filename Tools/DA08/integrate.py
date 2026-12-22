"""Guarded DA08 working-byte exchange. No Git index, checkout, reset or save access."""
from cycle import root,out,lane,src,space,sha,saves,check,audit,before,marker
import hashlib,sys,os,zipfile,subprocess,datetime,json
import xml.etree.ElementTree as ET
assert __debug__ and marker.read_text()==str(root)
assert sys.argv[1:] in (['apply'],['rollback'],['preflight'])
apply=sys.argv[1]!='rollback'
log=out/('integration.json' if apply else 'restored.json')
assert not log.exists()
space(3.0 if apply else .1)
m=json.loads((out/'rollback-final.json').read_text())
assert m['staged']=='f71d92b32bb421238f78c140b159d864dcb25e43262cfdfa9f7cdb4667f7f326'
assert m['backup']=='f6607eef2d76a6cdbef2666e257b32ac5a5e119e1d538c52f6d5502367b38e51'
assert len(m['files'])==32 and not m['additions']
keys=[n for n,r in m['files'].items() if r['action']=='replace']
assert len(keys)==16
for n,r in m['files'].items():
    assert (root/n).resolve()==root/n and (root/n).is_relative_to(root/'Assets/_Project')
    assert (r['before']!=r['after'])==(n in keys) and before[n]==r['before']
    assert n in before
    if n.endswith('.meta'):
        guid=lambda p:next(row for row in p.read_text().splitlines() if row.startswith('guid: '))
        assert guid(root/n)==guid(lane/n)
assert not (root/'Temp/UnityLockfile').exists()
assert not subprocess.check_output(['git','diff','--cached','--name-only','--',*keys])
if apply:
    check('Final')
    for n,h in json.loads((out/'verified.json').read_text()).items():
        if not n.endswith(' entries'):
            assert sha(root/n)==h
    assert (out/'Final-scope.json').exists()
    for tag in ('VisualFinal','FocusFinal','FullFinal','CampaignFinal','MenuFinal','EffectsFixed',
                'RetryFinal','IsolatedFinal','PersistenceFinal','FocusControl',
                'EffectsLineFixed','EffectsRanksFinal','EffectsCleanD13','EffectsCleanDA07',
                'EffectsLineDA07','EffectsLineD13','EffectsRanksDA07','EffectsRanksD13'):
        xml=ET.parse(out/(tag+'.xml')).getroot()
        assert datetime.datetime.fromisoformat(xml.get('start-time'))>datetime.datetime.fromisoformat((out/(tag+'.utc')).read_text())
        if tag=='FullFinal':
            def failures(t):
                return sorted((e.get('fullname'),e.get('result'),e.get('label')) for e in t.iter('test-case') if e.get('result')!='Passed')
            assert failures(xml) in [failures(ET.parse(out/(s+'.xml'))) for s in ('FullStage','FullD13')]
        elif tag=='FocusFinal':
            # Keep the first failure in the record. Check the precise stack and both
            # controls, including every name in the repeated 462-test selection.
            failed=[t for t in xml.iter('test-case') if t.get('result')!='Passed']
            assert len(failed)==1 and xml.get('total')=='462'
            case='Soulvail.Tests.Game.Adapters.LocalJsonSaveStoreTests.Store_RoundTripsClaimed'
            assert failed[0].get('fullname')==case
            assert 'Unable to remove the file to be replaced' in failed[0].findtext('failure/message')
            assert 'LocalJsonSaveStore.cs:302' in failed[0].findtext('failure/stack-trace')
            for other in ('FullD13','FullFinal','FocusControl','IsolatedFinal','PersistenceFinal','RetryFinal'):
                data=ET.parse(out/(other+'.xml'))
                assert [t.get('result') for t in data.iter('test-case') if t.get('fullname')==case]==['Passed']
                if other=='RetryFinal':
                    assert sorted(t.get('fullname') for t in data.iter('test-case'))==sorted(t.get('fullname') for t in xml.iter('test-case'))
        else:
            assert xml.get('total')==xml.get('passed'),tag
    assert not any(json.loads((out/'Ranks-EffectsRanksFinal.json').read_text())['differences'])
    assert (out/'observations-EffectsFixed.json').is_file()
    assert len((out/'negative.csv').read_text().splitlines())==70
    files=[str((lane/n).relative_to(root)) for n in keys if n.endswith('.cs')]
    subprocess.run(['dotnet','format','whitespace','--folder','--verify-no-changes','--include',*files],check=True)
    subprocess.run(['git','diff','--check'],check=True)
    if sys.argv[1]=='preflight':
        print('Preflight only. No replacement.')
        sys.exit()
    audit('Final','Preflight')
else:
    record=json.loads((out/'integration.json').read_text())
    assert record['promoted'] and record['files']==m['files']
for f,key in [('D13-backup.zip','backup'),(m['archive'],'staged')]:
    assert sha(out/f)==m[key]
    with zipfile.ZipFile(out/f) as z:
        assert sorted(z.namelist())==sorted(m['files'])
        for n,r in m['files'].items():
            assert hashlib.sha256(z.read(n)).hexdigest()==r['before' if key=='backup' else 'after']
if apply:
    assert all(sha(root/n)==r['before'] for n,r in m['files'].items())
directory=out/('Delivery' if apply else 'Recovery')
assert directory.resolve()==directory
directory.mkdir()
def install(n,forward):
    dest=root/n
    expected,target=('before','after') if forward else ('after','before')
    with zipfile.ZipFile(out/(m['archive'] if forward else 'D13-backup.zip')) as z:
        tmp=directory/(str(keys.index(n))+'-'+target)
        with tmp.open('xb') as f:
            f.write(z.read(n))
            f.flush()
            os.fsync(f.fileno())
    assert sha(tmp)==m['files'][n][target]
    if sha(dest)!=m['files'][n][expected]:
        if not forward:
            return False
        raise RuntimeError(n)
    os.replace(tmp,dest)
    return True
done=[]
conflicts=[]
try:
    for n in keys:
        if install(n,apply):
            done.append(n)
        else:
            conflicts.append(n)
    assert all(sha(root/n)==m['files'][n]['after' if apply else 'before'] for n in done)
    if apply:
        check('Integrated')
        assert all((root/n).read_bytes()==(lane/n).read_bytes() for n in m['files'])
except BaseException:
    if apply:
        for n in reversed(done):
            if not install(n,False):
                conflicts.append(n)
    print('Conflict paths',conflicts)
    raise
m.update(promoted=apply,conflicts=conflicts,exchanged=done,utc=datetime.datetime.now(datetime.UTC).isoformat())
log.write_text(json.dumps(m,indent=2))
print('Exchanged',len(done),'conflicts',conflicts)
assert not conflicts
