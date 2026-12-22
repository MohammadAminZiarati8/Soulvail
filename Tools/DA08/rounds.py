"""Submit distinct Unity jobs serially. Fail closed on missing XML or changed results."""
from review import root,out,lane,assets,marker,space,sha,saves,src
import sys,subprocess,datetime,json,xml.etree.ElementTree as ET
assert marker.read_text()==str(root)
assert saves()==json.loads((out/'save-hashes.json').read_text())
space(.20)
def submit(file,*args,xml=None,expect='0'):
    print(*args,flush=True)
    job=subprocess.run([sys.executable,'-B',src/file,*args])
    if xml:
        path=out/(xml+'.xml')
        r=ET.parse(path).getroot()
        assert datetime.datetime.fromisoformat(r.get('start-time'))>datetime.datetime.fromisoformat(path.with_suffix('.utc').read_text())
        assert r.get('failed') in expect.split(',') and int(r.get('passed'))>0
        assert job.returncode==(0 if r.get('failed')=='0' else 2),job.returncode
    else:
        job.check_returncode()


def setup():
    submit('finalize.py','patch')
    submit('clean.py')
    submit('lineup.py')
    submit('review.py','PlayMode','EffectsCheck','CleanDA08.AttackReview','DervishVisualTests.GlidePearl_DisableAndReset',xml='EffectsCheck')


def cameras():
    for tag in ('D13','DA07'):
        label='EffectsClean'+tag
        submit('resume.py','batch',tag,label,'CleanDA08',xml=label)
        label='EffectsLine'+tag
        submit('resume.py','batch',tag,label,'LineupDA08',xml=label)
    submit('resume.py','select','Final')


def capture(name):
    submit('cycle.py','clean',name,xml='Effects'+('Fixed' if name=='Final' else name))
    lineup(name)


def lineup(name):
    label='EffectsLine'+('Fixed' if name=='Final' else name)
    submit('review.py','PlayMode',label,'LineupDA08',xml=label)
    submit('cycle.py','ranks',name,xml='EffectsRanks'+name)


def views(name):
    submit('cycle.py','menu',name)
    if name=='Integrated':
        submit('review.py','DA08Stage.Run','BakeIntegrated')
        assert sha(out/'BakeIntegrated/Portrait.png')==sha(out/'Bake/Portrait.png')
    submit('review.py','DA08Studio.Run','Studio'+name)
    submit('review.py','DA08Stage.Run','Approved'+name)
    submit('review.py','EditMode','Menu'+name,'DA08Menu',xml='Menu'+name)
    submit('cycle.py','undo',name)


def suites(name):
    submit('cycle.py','ordinary',name)
    try:
        for key in ('visual','campaign','focus','full'):
            submit('cycle.py',key,name,xml=key.title()+name,expect='18,19' if key=='full' else '0')
    finally:
        submit('cycle.py','enable',name)
    submit('cycle.py','audit',name,name)


def imports(name):
    for key in ('First','Second'):
        submit('review.py','DA06Audit.Run',key+name)
        for ext in ('.body','.bones','.fan','.txt','.ids'):
            assert sha(out/(key+name+ext))==sha(out/('First'+ext))
    submit('review.py','EditMode','Replay'+name,'DA08Replay',xml='Replay'+name,expect='1')
    submit('review.py','PlayMode','Live'+name,'DA08Trace.LiveSweep',xml='Live'+name)


if __name__=='__main__':
    name=sys.argv[1]
    assert name in ('Final','Integrated')
    for command in sys.argv[2:]:
        if command in ('setup','cameras'):
            assert name=='Final'
            globals()[command]()
        else:
            assert command in ('views','suites','capture','imports','lineup')
            globals()[command](name)
