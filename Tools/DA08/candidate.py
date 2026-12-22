"""Build the DA08 test candidate inside the existing, unlocked review lane only."""
from review import root,src,out,lane,assets,marker,overlay,sha
import json
import sys
import zipfile

assert marker.read_text()==str(root)
before=json.loads((out/'before.json').read_text())
changes={}


def write(name,text):
    path=assets/name
    assert path.resolve()==path and path.is_file()
    key=path.relative_to(lane).as_posix()
    assert sha(root/key)==before[key]
    path.write_text(text,newline='\n')
    changes[key]=sha(path)


def source(name):
    return (root/'Assets/_Project'/name).read_text()


def append(name,text):
    s=source(name).rstrip()
    assert s.endswith('}')
    return s[:-1]+'\n'+text.rstrip()+'\n}\n'


def motion():
    name='Tests/PlayMode/DervishMotionTests.cs'
    # This input is hash-pinned by prepare. Retain the combo, deadline and bounds
    # assertions. Binary streams and per-frame file writes stay in the review harness.
    with zipfile.ZipFile(root/'Builds/DA07/B-staging.zip') as archive:
        lines=archive.read('Assets/_Project/'+name).decode().splitlines(True)
    def span(first,last):
        return ''.join(lines[first-1:last])
    assert 'LiveSweep_MaskedCombo' in span(233,233) and 'outside++' in span(307,307)
    code=(span(1,71)+'        _lastId = 0;\n'+span(73,73)+
          '        _hub.Subscribe<CrescentStarted>(e => _deadline = _run.State.Time + e.DrawSeconds);\n'+
          '        _hub.Subscribe<CrosswindStarted>(e => _deadline += e.Duration);\n'+
          span(80,82)+span(84,128)+span(142,231)+'\n'+span(232,234)+span(242,243)+span(246,247)+span(259,259)+
          '        try\n        {\n'+span(266,266)+span(284,292)+
          '            skin.BakeMesh(mesh, true);\n            mesh.GetVertices(verts);\n'+
          '            var bounds = skin.localBounds;\n'+
          '            foreach (var vertex in verts)\n                if (!bounds.Contains(vertex))\n'+
          '                    Assert.Fail($"Skin escaped bounds at sample {i}, {vertex}");\n'+
          span(333,333)+span(335,337)+'        }\n        finally\n        {\n'+
          '            Object.DestroyImmediate(mesh);\n        }\n'+span(338,len(lines)))
    code=code.replace('        Trace("pose");\n','')
    assert all(s not in code for s in ('Trace(', 'DA06_', '_contacts', 'System.IO.', '_log'))
    write(name,code)


def build():
    if not (out/'overlay.json').exists():
        overlay()
    for key,(_,expected) in json.loads((out/'overlay.json').read_text()).items():
        assert sha(lane/key)==expected,key
    portrait=assets/'Art/UI/Heroes/Portrait_Dervish.png'
    assert sha(portrait) in (before[portrait.relative_to(lane).as_posix()],sha(out/'Bake/Portrait.png'))
    portrait.write_bytes((out/'Bake/Portrait.png').read_bytes())
    name='Game/Presentation/CharacterPreview.cs'
    s=source(name).replace('private float _yaw;', 'private float _yaw;\n        private bool _framingFans;')
    s=s.replace('_camera.targetTexture = Texture;', '''_camera.targetTexture = Texture;
                if (_framingFans)
                    FrameFans();''')
    s=s.replace('            DestroyBody();','            RestoreFraming();\n            DestroyBody();')
    s=s.replace('        [ContextMenu', (src/'Preview.inc').read_text().rstrip()+'\n\n        [ContextMenu')
    write(name,s)
    name='Game/Presentation/HeroesTabPresenter.cs'
    s=source(name).replace('_preview.Show(look);','_preview.ShowInHeroes(look);')
    s=s.replace('            if (!_wired)','            if (_preview != null)\n                _preview.RestoreFraming();\n            if (!_wired)',1)
    write(name,s)
    name='Tests/Game/Presentation/CharacterPreviewTests.cs'
    write(name,append(name,(src/'PreviewTests.inc').read_text()))
    name='Tests/PlayMode/DervishVisualTests.cs'
    visual()
    motion()
    (out/'candidate.json').write_text(json.dumps(changes,indent=2))


def visual():
    name='Tests/PlayMode/DervishVisualTests.cs'
    write(name,append(name,(src/'Swap.inc').read_text()).replace('using Soulvail.Game.Composition;',
          'using Soulvail.Game.Authoring;\nusing Soulvail.Game.Composition;'))


def pearl():
    name='Game/Views/DervishEffectsView.cs'
    s=source(name).replace('private SkinnedMeshRenderer _outline;', '''private SkinnedMeshRenderer _outline;
        private SkinnedMeshRenderer _skin;''')
    s=s.replace('var skin = _pose.GetComponentInChildren<SkinnedMeshRenderer>();',
                '_skin = _pose.GetComponentInChildren<SkinnedMeshRenderer>();')
    s=s.replace('SetParent(skin.transform, false);','SetParent(_skin.transform, false);')
    start=s.index('            _outline.sharedMesh = skin.')
    end=s.index('            _outline.sharedMaterial',start)
    s=s[:start]+'''            _outline.bones = _skin.bones;
            _outline.rootBone = _skin.rootBone;
            SyncOutline();
'''+s[end:]
    s=s.replace('        private void ResetEffects()', '''        private void SyncOutline()
        {
            // A compatible look replaces the mesh on the same bones. Keep the Pearl material.
            Mesh mesh = _skin.sharedMesh;
            if (_outline.sharedMesh == mesh)
                return;
            _outline.sharedMesh = mesh;
            _outline.localBounds = _skin.localBounds;
        }

        private void ResetEffects()''')
    s=s.replace('            _outline.enabled = state.HasGlideProtection;',
                '            SyncOutline();\n            _outline.enabled = state.HasGlideProtection;')
    write(name,s)


if __name__=='__main__':
    if sys.argv[1:]==['visual']:
        visual()
    elif sys.argv[1:]==['pearl']:
        pearl()
    else:
        build()
