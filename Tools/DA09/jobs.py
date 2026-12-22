"""Serial DA09 runs. No review scripts or environment during ordinary suites."""
from lane import *
from concurrent.futures import ThreadPoolExecutor
from threading import Event
import csv
menu='Assets/_Project/Tests/Game/Presentation/HeroesTabTests.cs'
testpaths=['Core/Combat/DervishAllocationTests','Game/Composition/DervishResumeTests','Game/Composition/ResumeFlowTests','PlayMode/DervishVisualTests']
testpaths=['Assets/_Project/Tests/'+p+'.cs' for p in testpaths]
def control():
    return (lane/'DA09.candidate').exists() is False
def check():
    ready()
    baseline=read('before.json')
    for n,h in {'Assets/_Project/Prefabs/Player/Bodies/Ranger.prefab':'ace82e94ab4233962088605960d7a82628f99f7523ce984eed1ac794f5860090',
                'ProjectSettings/TimeManager.asset':'3396f52fdc16d445024e01d7a2d99db6f0a37569d1d73c0302e9ffb857d90287'}.items():
        if sha(lane/n)!=baseline[n]:
            assert sha(lane/n)==h and sha(root/n)==baseline[n],n
            with (out/'transients.csv').open('a') as f:print(utc(),n,h,sep=',',file=f)
            shutil.copyfile(root/n,lane/n)
    for n,r in read('payload.json').items():
        expected=r['before'][0] if control() else sha(root/n) if n in testpaths else r['after'][0]
        assert sha(lane/n)==expected,n
def change():
    check()
    assert control() and not (lane/'DA09.marker').exists()
    baseline=read('before.json')
    space('candidate',220)
    paths=set(read('payload.json'))|set(testpaths)
    for n in paths:
        if n not in testpaths:assert sha(root/n)==baseline[n]
        if n not in read('payload.json'):assert sha(lane/n)==baseline[n]
    for n in paths:
        if sha(lane/n)!=sha(root/n):shutil.copyfile(root/n,lane/n)
    write('candidate.json',{n:sha(lane/n) for n in paths})
    (lane/'DA09.candidate').write_text(head)
    check()
def adapt(s):
    return s.replace('DA08.marker','DA09.marker').replace('"Builds", "DA08"','"Builds", "DA09"').replace('"Lane"','"Project"').replace('DA08_LABEL','DA09_LABEL').replace('DA08_OUT','DA09_OUT')
def private(active):
    check()
    marker=lane/'DA09.marker'
    assert marker.exists()!=active
    z=zipfile.ZipFile(old/'IntegratedHarness.zip')
    with zipfile.ZipFile(next(iter(inputs))) as complete:
        assert complete.read('IntegratedHarness.zip')==(old/'IntegratedHarness.zip').read_bytes()
    for n in z.namelist():
        if n.endswith(('DA07PlayTests.cs','MatchedDA08.cs')):continue
        if control() and n.endswith(('DA08Trace.cs','DA08Replay.cs')):continue
        p=assets/n
        assert p.resolve()==p and p.is_relative_to(assets) and not (root/p.relative_to(lane)).exists()
        s=adapt(z.read(n).decode('utf8'))
        if n.endswith('DA06Audit.cs'):
            s=s.replace('_label == "D13" ?', '_label is "D13" or "D13Repeat" ?')
        if n.endswith('CleanDA08.cs'):
            s=s.replace('if (tick % 60 == 0 || tick == 234', 'if (tick is 496 or 500 or 568 || tick % 60 == 0 || tick == 234')
        if n.endswith('DA08Stage.cs'):
            s=s.replace('File.WriteAllBytes(Portrait, image);','if (!File.ReadAllBytes(Portrait).SequenceEqual(image)) throw new InvalidDataException("Portrait");')
            s=s.replace('AssetDatabase.ImportAsset(Portrait, ImportAssetOptions.ForceSynchronousImport);','')
        code=s.encode()
        disabled=b'#if DA09_PRIVATE\n'+code+b'\n#endif\n'
        if active:
            assert not p.exists() or p.read_bytes()==disabled
        else:assert p.read_bytes()==code
        p.write_bytes(code if active else disabled)
    p=lane/menu
    original=(root/menu).read_bytes()
    temp=((root/menu).read_text().rstrip()[:-1]+adapt((src.parent/'DA08/Menu.inc').read_text())+'}\n').encode()
    assert p.read_bytes()==(original if active else temp)
    p.write_bytes(temp if active else original)
    if active:
        marker.write_text(str(root))
    else:
        assert marker.read_text()==str(root)
        marker.rename(out/(tag+'Parked.txt'))
def ordinary(key):
    check()
    assert not (lane/'DA09.marker').exists() and sha(lane/menu)==sha(root/menu)
    filters={'Visual':['DervishVisualTests','DervishMotionTests','WindGlideMotionTests'],
             'Campaign':['DervishCampaignTests'],'Boot':['BootSmokeTests.Dervish','BeastmasterEntryTests'],
             'Focus':(old/'FocusIntegrated.log').read_text(encoding='utf8',errors='replace').split('\n-testFilter\n')[1].splitlines()[0].split(';'),
             'Edit':[],'Play':[],'Store':['LocalJsonSaveStoreTests.Store_RoundTripsClaimed','AxeMasterRewardTests'],
             'Resume':['ResumeFlowTests','DervishResumeTests','SaveMigrations','AxeMasterResumeTests']}
    run(tag+key,'EditMode' if key in ['Focus','Edit','Store','Resume'] else 'PlayMode',*filters[key],minimum=195)
def study(key):
    check()
    assert (lane/'DA09.marker').read_text()==str(root)
    label,mode,*filters={
        'audit':['D13' if control() else 'First','DA06Audit.Run'],
        'second':['D13Repeat' if control() else 'Second','DA06Audit.Run'],
        'studio':['Studio'+tag,'DA08Studio.Run'],
        'margin':['Baseline' if control() else 'Approved','DA08Stage.Run'],
        'bake':['Bake','DA08Stage.Run'],
        'menu':['Menu'+tag,'EditMode','DA08Menu'],
        'replay':['ReplayIntegrated','EditMode','DA08Replay'],
        'live':['LiveIntegrated','PlayMode','DA08Trace.LiveSweep'],
        'clean':['EffectsClean'+tag,'PlayMode','CleanDA08','GalleryDA08'],
        'line':['EffectsLine'+tag,'PlayMode','LineupDA08'],
        'ranks':['EffectsRanks'+tag,'PlayMode','RankDA08','BossDA08.SunscarWarnings','BossDA08.JungleBoss','LifecycleDA08.DanceAndFinale']
        }[key]
    env=dict(DA09_LABEL=label,DA09_OUT=str(out))
    assert not (out/label).exists()
    if key in ('clean','ranks'):
        env.update(SOULVAIL_CAPTURE=str(out/(label+'Gallery')))
    if key in ('clean','line'):
        from frames import Frames
        ref=('EffectsLine' if key=='line' else 'EffectsClean' if control() else 'Effects')+('D13' if control() else 'Integrated')
        stop=Event()
        with ThreadPoolExecutor(max_workers=1) as pool:
            task=pool.submit(Frames(label,ref).pack,stop)
            try:
                run(label,mode,*filters,envextra=env,minimum=270)
            finally:
                stop.set()
                task.result()
    else:run(label,mode,*filters,envextra=env,minimum=265 if key=='ranks' else 185)
if __name__=='__main__':
    tag=sys.argv[1]
    for key in sys.argv[2:]:
        assert tag==('D13' if control() else 'DA09')
        if key=='candidate':change()
        elif key in ('on','off'):private(key=='on')
        elif key=='profile':
            import profile_run
            profile_run.profile(tag)
        elif key[0].isupper():ordinary(key)
        else:study(key)
