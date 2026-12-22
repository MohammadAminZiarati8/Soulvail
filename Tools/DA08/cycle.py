"""DA08 verification steps in one unlocked lane. No working-tree mutation."""
from review import root,src,out,lane,assets,marker,space,sha,saves,run,snapshot
import json,shutil,sys,subprocess,re,hashlib,zipfile
import xml.etree.ElementTree as ET
assert marker.read_text()==str(root)
assert saves()==json.loads((out/'save-hashes.json').read_text())
before=json.loads((out/'before.json').read_text())
assert subprocess.check_output(['git','rev-parse','--short=8','HEAD']).strip()==b'faf6c4f9'
transient={
    'Assets/_Project/Prefabs/Player/Bodies/Ranger.prefab':'ace82e94ab4233962088605960d7a82628f99f7523ce984eed1ac794f5860090',
    'ProjectSettings/TimeManager.asset':'3396f52fdc16d445024e01d7a2d99db6f0a37569d1d73c0302e9ffb857d90287'}
helpers=[assets/(name+'.cs') for name in ['Editor/DA06Audit','Editor/DA08Stage','Editor/DA08Studio',
    'Tests/Game/Views/DA08Replay',*('Tests/PlayMode/'+name for name in ('DA07PlayTests','DA08Trace','MatchedDA08',
    'CleanDA08','LineupDA08','Support/LineupDriverDA08','GalleryDA08','BossDA08','LifecycleDA08','RankDA08'))]]
menu='Assets/_Project/Tests/Game/Presentation/HeroesTabTests.cs'
endpoints=['RankDA08','BossDA08.SunscarWarnings','BossDA08.JungleBoss','LifecycleDA08.DanceAndFinale']
prefix=b'#if DA08_PRIVATE_REVIEW\n'
suffix=b'\n#endif\n'


def restore():
    for key,h in transient.items():
        assert sha(root/key)==before[key]
        if sha(lane/key)!=before[key]:
            assert sha(lane/key)==h,(key,sha(lane/key))
            shutil.copyfile(root/key,lane/key)


def check(name):
    m=json.loads((out/'rollback-final.json').read_text())
    assert m['additions']==[] and len(m['files'])==32
    assert sha(out/m['archive'])==m['staged'] and sha(out/'D13-backup.zip')==m['backup']
    with zipfile.ZipFile(out/m['archive']) as z, zipfile.ZipFile(out/'D13-backup.zip') as backup:
        assert sorted(z.namelist())==sorted(backup.namelist())==sorted(m['files'])
        for n,r in m['files'].items():
            assert before[n]==r['before']==hashlib.sha256(backup.read(n)).hexdigest()
            assert sha(lane/n)==r['after']==hashlib.sha256(z.read(n)).hexdigest(),n
            assert sha(root/n)==r['after' if name=='Integrated' else 'before'],n
    return m


def audit(name,stamp):
    assert stamp.isalnum()
    restore()
    m=check(name)
    live=snapshot(root)
    base=snapshot(lane)
    permitted={p.relative_to(lane).as_posix()+ext for p in helpers for ext in ('','.meta')}
    approved={n for n,r in m['files'].items() if r['before']!=r['after']}
    delta={k:[before.get(k),base.get(k)] for k in before.keys()|base.keys() if before.get(k)!=base.get(k)}
    actual={k for k in before.keys()|live.keys() if before.get(k)!=live.get(k)
            and not k.startswith(('Tools/DA08/','art/Dervish/Review/DA08-')) and k!='Docs/plan/Dervish-Implementation.md'}
    assert actual==(approved if name=='Integrated' else set()),actual
    assert set(delta)==approved|permitted,(set(delta)-approved)^permitted
    assert not (out/(stamp+'-scope.json')).exists()
    (out/(stamp+'-scope.json')).write_text(json.dumps(delta,indent=2,sort_keys=True))
    for line in subprocess.check_output(['git','lfs','ls-files','--long'],text=True).splitlines():
        h,mode,n=line.split(' ',2)
        if name=='Integrated' and n in approved:
            assert h in (m['files'][n]['before'],m['files'][n]['after'])
            assert sha(root/n)==m['files'][n]['after'] and not (root/n).read_bytes().startswith(b'version https://git-lfs')
        else:
            assert mode=='*' and sha(root/n)==h,n
    print(len(approved),'replacements, all other assets unchanged',len(live))


def ordinary(name,hide):
    check(name)
    record=out/(name+'Harness.zip')
    if hide and not record.exists():
        restore()
        with zipfile.ZipFile(record,'x',zipfile.ZIP_DEFLATED) as z:
            for p in helpers:
                assert p.is_relative_to(assets) and p.resolve()==p and p.relative_to(lane).as_posix() not in before
                assert not p.read_bytes().startswith(prefix)
                z.write(p,p.relative_to(assets).as_posix())
    with zipfile.ZipFile(record) as z:
        for p in helpers:
            b=z.read(p.relative_to(assets).as_posix())
            hidden=prefix+b+suffix
            assert p.read_bytes()==(b if hide else hidden),p
            p.write_bytes(hidden if hide else b)


def instrument(name):
    check(name)
    assert sha(lane/menu)==before[menu]==sha(root/menu)
    a=lane/menu
    code=(src/'Menu.inc').read_text()
    a.write_text(a.read_text().rstrip()[:-1]+code+'}\n',newline='\n')
    p=assets/'Editor/DA08Stage.cs'
    assert sha(p)==sha(src/p.name)
    p.write_text(p.read_text().replace('label == "Approved"', 'label == "Approved'+name+'"').replace(
        'label == "Bake"', 'label == "Bake'+name+'"'),newline='\n')
    if name=='Integrated':
        for p,key in [(assets/'Tests/PlayMode/DA08Trace.cs','Live'),(assets/'Tests/Game/Views/DA08Replay.cs','Replay')]:
            code=p.read_text()
            assert '"'+key+'"' in code and not (out/(key+name)).exists()
            p.write_text(code.replace('"'+key+'"','"'+key+name+'"'),newline='\n')


def undo(name):
    check(name)
    a=lane/menu
    assert a.read_text()==(root/menu).read_text().rstrip()[:-1]+(src/'Menu.inc').read_text()+'}\n'
    shutil.copyfile(root/menu,a)
    p=assets/'Editor/DA08Stage.cs'
    assert p.read_text()==(src/p.name).read_text().replace('label == "Approved"', 'label == "Approved'+name+'"').replace(
        'label == "Bake"', 'label == "Bake'+name+'"')
    shutil.copyfile(src/p.name,p)


if __name__=='__main__':
    command,name,*args=sys.argv[1:]
    assert name in ('Final','Integrated')
    space(1.1 if command=='clean' else .6 if command in ('ranks','menu') else .05)
    if command=='audit':
        audit(name,*args)
    elif command=='ordinary':
        ordinary(name,True)
    elif command=='enable':
        ordinary(name,False)
    elif command=='menu':
        instrument(name)
    elif command=='undo':
        undo(name)
    else:
        check(name)
        restore()
        if command=='ranks':
            run('PlayMode','EffectsRanks'+name,*endpoints,capture=True)
        if command=='clean':
            run('PlayMode','Effects'+('Fixed' if name=='Final' else name),'CleanDA08','GalleryDA08',capture=True)
        if command=='visual':
            run('PlayMode','Visual'+name,'DervishVisualTests','DervishMotionTests','WindGlideMotionTests')
        if command=='focus':
            filters=(out/'Focus.log').read_text(encoding='utf8',errors='replace').split('\n-testFilter\n')[1].splitlines()[0]
            run('EditMode','Focus'+name,*filters.split(';'),'BeastmasterEntryTests','Marksman','Skirmisher','EchoArcher','SoulBond')
        if command=='full':
            run('EditMode','Full'+name)
        if command=='campaign':
            run('PlayMode','Campaign'+name,'DervishCampaignTests')
        raise ValueError(command)
