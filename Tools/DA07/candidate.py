from lane import *
from overlay import anim,meta,ctrl,test,play,pat,members,writezip
import difflib, importlib.util
def fixtures():
    spec=importlib.util.spec_from_file_location('six_compile',src.parent/'DA06/compile.py')
    module=importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    data=module.fixtures()
    p=next(iter(data))
    code=data[p].decode()
    data[p]=code.rstrip()[:-1].encode()+(src/'Seven.inc').read_bytes()+b'\n}\n'
    return data

def make(tag):
    assert tag in ('A','B')
    data=members(prior/'B-staging.zip')
    records=lambda t:{m[1]:m[0] for m in re.finditer(pat,t,re.S)}
    original=(root/meta).read_text()
    old=records(original)
    previous=records(data[meta].decode())
    extra=''.join(v for n,v in previous.items() if n not in old)
    result=original.replace(old['Running_A'],old['Running_A']+extra)
    assert len(records(result))==30 and records(result)==old|previous
    data[meta]=result.encode()
    data[anim]=(out/tag/anim.name).read_bytes()
    base=(root/ctrl).read_text()
    previous=data[ctrl].decode()
    new=previous.splitlines(True)
    ins=[(i,j,k,l) for op,i,j,k,l in difflib.SequenceMatcher(None,base.splitlines(True),new,autojunk=False).get_opcodes() if op=='insert']
    assert len(ins)==1
    i,j,k,l=ins[0]
    assert l-k==64
    lines=base.splitlines(True)
    lines[i:i]=new[k:l]
    data[ctrl]=''.join(lines).encode()
    assert data[ctrl].count(b'2743f591d2780c14ca03b114d32976ab')==32
    d13=(root/test).read_text()
    prev=data[test].decode()
    def before(s,key):return s.index('    [Test]\n    public void '+key)
    code=prev[:before(prev,'GenericTakes')]+d13[before(d13,'GenericTakes'):before(d13,'StrikeMask')]+prev[before(prev,'StrikeMask'):]
    code=code.replace('var strikes = controller.layers','''Assert.That(controller.animationClips.Distinct().Count(), Is.EqualTo(30));
        Assert.That(controller.layers.Length, Is.EqualTo(7));
        Assert.That(controller.layers[3].avatarMask.name, Is.EqualTo("AM_DervishStrike"));
        Assert.That(controller.layers[5].avatarMask.name, Is.EqualTo("AM_DervishFlinch"));
        var strikes = controller.layers''')
    code=code.replace('Assert.That(clip.events,','''float frames = clip.name switch
            {
                "Flinch" => 15,
                "Death" => 108,
                "Crosswind" => 30,
                "Peaceful Idle" => 192,
                "Combat Idle" => 144,
                _ when clip.name.Contains("Glide") => 30,
                _ when clip.name.StartsWith("Run") => 36,
                _ => 60,
            };
            Assert.That(clip.length * 60, Is.EqualTo(frames).Within(0.001f));
            Assert.That(clip.frameRate, Is.EqualTo(60));
            if (!clip.name.Contains("Glide") && clip.name != "Flinch" && clip.name != "Death")
                Assert.That(AnimationUtility.GetCurveBindings(clip).Length, Is.EqualTo(401));
            Assert.That(clip.events,''')
    data[test]=code.encode()
    code=data[play].decode()
    code=code.replace('normalizedTime:R}\\n', 'normalizedTime:R},{state.HasGlideProtection},{state.GlideProgress:R},{_animator.GetLayerWeight(2):R},{_animator.GetLayerWeight(5):R},{_animator.GetLayerWeight(6):R},{_view.DeathAge:R},{_view.transform.localEulerAngles.y:R},{_bones["Glide Shadow"].GetComponent<SpriteRenderer>().enabled}\\n')
    code=code.replace('    private void Frame(float dt)',(src/'Reactions.inc').read_text()+'\n\n    private void Frame(float dt)')
    # D13 used a different X window and a narrow head. Compare the same
    # play clock to the measured DA06 crossing and the bound DA07 pivots.
    code=code.replace('if (i == 24)', 'if (i == 19)')
    code=code.replace('Is.LessThan(0.264f)', 'Is.EqualTo(0.38347f).Within(0.002f)')
    code=code.replace('Is.InRange(0.04f, 0.1055f)', 'Is.EqualTo(side == ".l" ? 0.12986f : 0.29676f).Within(0.002f)')
    # A melee hit can overlay the additive layer on a full cast. Seek
    # that layer off and on without advancing the clock. Check both poses.
    code=code.replace('        var clip = _animator.runtimeAnimatorController.animationClips.Single(c => c.name == "Crosswind");','''        float reaction = _animator.GetLayerWeight(5);
        var combined = _bones["head"].localRotation;
        _animator.SetLayerWeight(5, 0);
        _animator.Update(0);
        var clip = _animator.runtimeAnimatorController.animationClips.Single(c => c.name == "Crosswind");''')
    code=code.replace('        while (_shots.Count == 0 && _run.State.Time - start < 0.6f)', '''        _animator.SetLayerWeight(5, reaction);
        _animator.Update(0);
        Assert.That(Quaternion.Angle(combined, _bones["head"].localRotation), Is.LessThan(0.1f));
        while (_shots.Count == 0 && _run.State.Time - start < 0.6f)''')
    data[play]=code.encode()
    return data
def install(tag):
    ready()
    assert all(sha(out/('Control.'+x))==sha(prior/('B.'+x)) for x in ('txt','bones','body','fan','ids'))
    data=make(tag)
    writezip(tag,data)
    for p,b in (data|fixtures()).items():(lane/p).write_bytes(b)
def check():
    ready()
    assert snapshot()==json.loads((out/'live.json').read_text())
    for name in ['ProjectSettings/TimeManager.asset','Assets/_Project/Prefabs/Player/Bodies/Ranger.prefab']:
        if sha(root/name)==sha(lane/name):continue
        diff=list(difflib.unified_diff((root/name).read_text().splitlines(True),(lane/name).read_text().splitlines(True)))
        file=Path(name).name+'.diff'
        (out/file).write_text(''.join(diff))
        assert (out/file).read_text()==(prior/file).read_text(),file
        shutil.copyfile(root/name,lane/name)
    a,b=stage.snapshot(root),stage.snapshot(lane)
    changed=sorted(k for k in a.keys()|b.keys() if a.get(k)!=b.get(k))
    (out/'staged-diff.txt').write_text('\n'.join(changed))
    expected=members(stage.old/'DA04-Candidate.zip')|members(stage.prior/'B-staging.zip')|members(prior/'B-staging.zip')|make('B')|fixtures()
    for p,v in expected.items():assert (lane/p).read_bytes()==v,p
    visual=(root/stage.art/'Tests/PlayMode/DervishVisualTests.cs').read_text()
    visual=visual[:visual.index('    private IEnumerator Capture')].replace('DervishVisualTests','DA06PlayTests')
    visual+=(src.parent/'DA06/Camera.inc').read_text()
    assert (lane/stage.art/'Tests/PlayMode/DA06PlayTests.cs').read_text()==visual
    allowed=set(p.as_posix() for p in expected)
    for p in ('Editor/DA06Audit.cs','Tests/Game/Views/DA06MotionTests.cs','Tests/PlayMode/DA06PlayTests.cs','Tests/PlayMode/DA07PlayTests.cs'):
        allowed.update((stage.art/(p+ext)).as_posix() for ext in ('','.meta'))
    assert not set(changed)-allowed
    print(len(a),len(changed))
