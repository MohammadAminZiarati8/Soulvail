"""Preserve local IDs and all base and guard bytes. Disconnect unfinished motions only in staging."""
import re, zipfile
from stage import root, old, art, out, lane, marker, sha, wide
from expand import bearings

def install(label):
    assert marker.read_text()==str(root) and lane.resolve()==lane and label in ('A','B')
    assert not (lane/'Temp/UnityLockfile').exists()
    with zipfile.ZipFile(old/'DA04-Candidate.zip') as archive:
        for key in archive.namelist():
            assert key.startswith('Assets/_Project/') and '..' not in key
            if key.endswith('.meta'):
                assert (root/key).read_bytes()==archive.read(key)==(lane/key).read_bytes()
            else:
                assert (old/'A'/key.split('/')[-1]).read_bytes()==archive.read(key)
                (lane/key).write_bytes(archive.read(key))
    anim = art/'Animation/Clips/A_Dervish.fbx'
    meta = anim.with_suffix('.fbx.meta')
    controller = art/'Animation/Controllers/AC_Dervish.controller'
    (lane/anim).write_bytes((out/label/anim.name).read_bytes())
    ids=[]
    def select(m):
        if 'loopTime: 1' in m[0]:
            ids.append(re.search('internalID: (-?[0-9]+)',m[0])[1])
            return m[0]
        return ''
    text=re.sub(r'    - serializedVersion: 16\n.*?      additiveReferencePoseFrame: 0\n',select,(root/meta).read_text(),flags=re.S)
    assert len(ids)==9 and text.count('takeName:')==9
    if wide:
        template=re.search(r'    - serializedVersion: 16\n      name: Running_A\n.*?      additiveReferencePoseFrame: 0\n',text,flags=re.S)[0]
        extra=''.join(template.replace('Running_A',name).replace('-5895123254272884994',str(fid))
                      for name,_,_,_,fid in bearings())
        text=text.replace(template,template+extra)
        assert text.count('takeName:')==17
    (lane/meta).write_text(text,newline='\n')
    text=re.sub(r'\{fileID: (-?\d+), guid: 2743f591d2780c14ca03b114d32976ab, type: 3\}',
                lambda m:m[0] if m[1] in ids else '{fileID: 0}',(root/controller).read_text())
    assert text.count('2743f591d2780c14ca03b114d32976ab')==11
    if wide:
        template=re.search(r'  - serializedVersion: 2\n    m_Motion: \{fileID: -5895123254272884994,.*?    m_Mirror: 0\n',text,re.S)[0]
        extra=''
        for i,(_,_,x,z,fid) in enumerate(bearings(),9):
            entry=template.replace('-5895123254272884994',str(fid))
            entry=entry.replace('m_Threshold: 0.125',f'm_Threshold: {i/16:g}')
            extra+=entry.replace('{x: 0, y: 1}',f'{{x: {x:.9f}, y: {z:.9f}}}')
        text=text.replace('  m_BlendParameter: MoveX',extra+'  m_BlendParameter: MoveX',1)
        assert text.count('2743f591d2780c14ca03b114d32976ab')==19
    (lane/controller).write_text(text,newline='\n')
    # Reuse the approved DA04 fixture adaptation only. Never invoke its generator.
    prepare=(root/'Tools/DA04/prepare.py').read_text()
    fixture=prepare[prepare.index("test = Path("):prepare.index("with (out/'probe.tsv'")]
    from pathlib import Path
    exec(fixture,dict(root=root,lane=lane,Path=Path))
    test=art/'Tests/Game/Views/DervishAnimatorTests.cs'
    code=(root/test).read_text()
    code=code[:code.index('        var strikes =')] + '''        Assert.That(controller.animationClips.Distinct().Count(), Is.EqualTo(9));
''' + code[code.index('        foreach (AnimationClip clip'):]
    code=code[:code.index('            bool oneShot')] + '''            Assert.That(clip.isLooping, Is.True, clip.name);
            float frames = clip.name == "Peaceful Idle" ? 192 : clip.name == "Combat Idle" ? 144 : 36;
            Assert.That(clip.length * 60, Is.EqualTo(frames).Within(0.001f));
''' + code[code.index('            foreach (string path'):]
    for name in ('DirectHpLoss','Death_Both'):
        start=code.index('    [Test]\n    public void '+name)
        code=code[:start]+code[code.index('    [Test]',start+10):]
    code=code.replace('0.13137f','0.13050f').replace('Is.LessThan(1.081f)','Is.LessThan(0.62f)')
    if wide:
        code=code.replace('Distinct().Count(), Is.EqualTo(9)', 'Distinct().Count(), Is.EqualTo(17)')
        cases=''.join(f'    [TestCase({yaw}f, "{name}", 1)]\n' for name,yaw,_,_,_ in bearings())
        code=code.replace('    public void LocalStride_AlternatesPlantedFeetAtHeroSpeed(int yaw',cases+'    public void LocalStride_AlternatesPlantedFeetAtHeroSpeed(float yaw')
    code=code.replace('        _animator.Rebind();','        _animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;\n        _animator.Rebind();')
    (lane/test).write_text(code,newline='\n')
    with zipfile.ZipFile(out/(label+'-staging.zip'),'w',zipfile.ZIP_DEFLATED) as z:
        for p in (anim,meta,controller,controller.with_suffix('.controller.meta'),test,art/'Tests/Game/Art/DervishBodyTests.cs'):
            z.write(lane/p,p.as_posix())
