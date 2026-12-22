"""Compose the DA06 delta from the two immutable candidate archives and D13."""
from stage import *
anim=art/'Animation/Clips/A_Dervish.fbx'
meta=anim.with_suffix('.fbx.meta')
ctrl=art/'Animation/Controllers/AC_Dervish.controller'
test=art/'Tests/Game/Views/DervishAnimatorTests.cs'
play=art/'Tests/PlayMode/DervishMotionTests.cs'
pat=r'    - serializedVersion: 16\n      name: (.*?)\n.*?      additiveReferencePoseFrame: 0\n'
def members(p):
    with zipfile.ZipFile(p) as z:
        assert all(n.startswith('Assets/_Project/') and '..' not in n for n in z.namelist())
        return {Path(n):z.read(n) for n in z.namelist()}
def make(tag):
    assert tag in ('A','B')
    data=members(prior/'B-staging.zip')
    assert data[anim]==(prior/'A/A_Dervish.fbx').read_bytes()
    text=data[meta].decode()
    records={m[1]:m[0] for m in re.finditer(pat,(root/meta).read_text(),re.S)}
    assert len(records)==22
    staging={m[1]:m[0] for m in re.finditer(pat,text,re.S)}
    assert all(records[n]==v for n,v in staging.items() if n in records)
    for name in shots:assert 'loopTime: 0' in records[name]
    extra=''.join(records[n] for n in shots)
    text=text.replace(staging['Combat Idle'],staging['Combat Idle']+extra)
    assert text.count('takeName:')==23
    data[meta]=text.encode()
    data[anim]=(out/tag/anim.name).read_bytes()
    text=data[ctrl].decode()
    for name in shots:
        fid=re.search(r'internalID: (-?\d+)',records[name])[1]
        ref='{fileID: '+fid+', guid: 2743f591d2780c14ca03b114d32976ab, type: 3}'
        assert (root/ctrl).read_text().count(ref)==1
        pattern=r'(  m_Name: '+name+r'\n  m_Speed: [^\n]+\n(?:  m_.*\n)*?  m_Motion: )\{fileID: 0\}'
        text,c=re.subn(pattern,lambda m:m[1]+ref,text)
        assert c==1,(name,c)
    assert text.count('2743f591d2780c14ca03b114d32976ab')==25
    data[ctrl]=text.encode()
    code=data[test].decode()
    code=code.replace('Assert.That(controller.animationClips.Distinct().Count(), Is.EqualTo(17));','''Assert.That(controller.animationClips.Distinct().Count(), Is.EqualTo(23));
        Assert.That(controller.layers.Length, Is.EqualTo(7));
        var strikes = controller.layers.Single(l => l.name == DervishAnimatorView.StrikeLayer);
        var cast = controller.layers.Single(l => l.name == DervishAnimatorView.CastLayer);
        Assert.That(strikes.avatarMask.name, Is.EqualTo("AM_DervishStrike"));
        Assert.That(cast.avatarMask, Is.EqualTo(strikes.avatarMask));
        Assert.That(controller.layers[5].blendingMode, Is.EqualTo(AnimatorLayerBlendingMode.Additive));
        Assert.That(controller.layers[6].avatarMask, Is.Null);
        var actions = strikes.stateMachine.states.Select(s => s.state).Where(s => s.name != "Grand Finale")
            .Append(cast.stateMachine.defaultState).ToArray();
        Assert.That(actions.Select(s => s.name), Is.EquivalentTo(new[]
            { "Right Slash", "Left Slash", "Twin Slash A", "Twin Slash B", "Trance Opening", "Crosswind" }));
        foreach (var action in actions)
        {
            Assert.That(action.motion.name, Is.EqualTo(action.name));
            Assert.That(action.iKOnFeet, Is.False);
            Assert.That(action.timeParameterActive, Is.True);
            Assert.That(action.timeParameter, Is.EqualTo(action.name + " Time"));
        }''')
    code=code.replace('Assert.That(clip.isLooping, Is.True, clip.name);','''bool oneShot = actions.Any(a => a.motion == clip);
            Assert.That(clip.isLooping, Is.EqualTo(!oneShot), clip.name);
            Assert.That(clip.frameRate, Is.EqualTo(60));
            Assert.That(AnimationUtility.GetCurveBindings(clip).Length, Is.EqualTo(401));''')
    code=code.replace('float frames = clip.name', 'float frames = oneShot ? (clip.name == "Crosswind" ? 30 : 60) : clip.name')
    assert 'Is.EqualTo(23)' in code and 'bool oneShot' in code
    data[test]=code.encode()
    code=(root/play).read_text()
    for snippet,at in [('Motion','    private void Frame(float dt)'),('Trace','        _hub.Subscribe<GrandFinaleStarted>'),('Tick','        if (before == _shots.Count)')]:
        code=code.replace(at,(src/(snippet+'.inc')).read_text()+at)
    code=code.replace('    private void Frame(float dt)',(src/'Live.inc').read_text()+'\n    private void Frame(float dt)')
    data[play]=code.encode()
    return data
def writezip(tag,data):
    with zipfile.ZipFile(out/(tag+'-staging.zip'),'w') as z:
        for path,b in sorted(data.items()):
            z.writestr(zipfile.ZipInfo(path.as_posix(),(2026,1,1,0,0,0)),b,compress_type=zipfile.ZIP_DEFLATED)
    assert members(out/(tag+'-staging.zip'))==data
def install(tag):
    assert marker.read_text()==str(root) and lane.resolve()==lane and not (lane/'Temp/UnityLockfile').exists()
    assert tag in ('Control','D13','A','B')
    for path in (old/'DA04-Candidate.zip',prior/'B-staging.zip'):
        for p,b in members(path).items():
            (lane/p).write_bytes((root/p).read_bytes() if tag=='D13' else b)
    visual=(root/art/'Tests/PlayMode/DervishVisualTests.cs').read_text()
    visual=visual[:visual.index('    private IEnumerator Capture')].replace('DervishVisualTests','DA06PlayTests')
    visual+=(src/'Camera.inc').read_text()
    (lane/art/'Tests/PlayMode/DA06PlayTests.cs').write_text(visual,newline='\n')
    (lane/play).write_bytes((root/play).read_bytes())
    if tag in ('A','B'):
        data=make(tag)
        writezip(tag,data)
        for p,b in data.items():(lane/p).write_bytes(b)

if __name__=='__main__':
    assert out.resolve()==out
    for tag in ('A','B'):writezip(tag,make(tag))
    assert sha(out/'A-staging.zip')==sha(out/'B-staging.zip')
