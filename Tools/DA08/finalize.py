"""Reproduce the two lifecycle failures before applying the staged-only correction."""
from resume import root, old, src, out, lane, marker, assets, saves, space, sha, payload, manifest
import xml.etree.ElementTree as ET
import json,sys,zipfile,hashlib,subprocess

effects='Assets/_Project/Game/Views/DervishEffectsView.cs'
visual='Assets/_Project/Tests/PlayMode/DervishVisualTests.cs'
updated=out/'DA08-final-staged.zip'
record=out/'rollback-final.json'


def patch():
    space(1.0)
    assert not updated.exists() and not record.exists()
    data=payload('Stage')
    for n,b in data.items():
        assert (lane/n).read_bytes()==b,n
    failed=[t.findtext('failure/message','') for t in ET.parse(out/'EffectsLifecycle.xml').iter('test-case') if t.get('result')=='Failed']
    assert len(failed)==2 and any('Reset retained' in m for m in failed) and any('Pearl still visible' in m for m in failed)
    s=data[effects].decode()
    s=s.replace('        private void ResetEffects()', '''        private void OnDisable()
        {
            // The Pearl lives on the player, outside the wind object's active hierarchy.
            if (_outline != null)
                _outline.enabled = false;
        }

        private void OnEnable()
        {
            if (_outline == null || _skin == null)
                return;
            SyncOutline();
            _outline.enabled = !_dead && _session.IsRunning && _session.State.HasGlideProtection;
        }

        private void ResetEffects()''')
    s=s.replace('''                _outline.enabled = false;
            _takeoff''','''            {
                _outline.enabled = false;
                if (_skin != null)
                    SyncOutline();
            }
            _takeoff''')
    assert s.count('SyncOutline();')==4
    (lane/effects).write_text(s,newline='\n')
    test=data[visual].decode().rstrip()[:-1]+'\n'+(src/'Reset.inc').read_text()+'}\n'
    test=test.replace('                _wind.enabled = true;\n                Assert.That(_outline.sharedMesh',
                      '''                _wind.enabled = true;
                Assert.That(_outline.enabled, Is.EqualTo(State.HasGlideProtection));
                Assert.That(_outline.sharedMesh''')
    (lane/visual).write_text(test,newline='\n')
    paths=[str((lane/n).relative_to(root)) for n in (visual,effects)]
    subprocess.run(['dotnet','format','whitespace','--folder','--include',*paths],check=True)
    subprocess.run(['dotnet','format','whitespace','--folder','--verify-no-changes','--include',*paths],check=True)
    with zipfile.ZipFile(updated,'x',zipfile.ZIP_DEFLATED) as z:
        for n,r in manifest['files'].items():
            assert sha(root/n)==r['before']
            if n in [visual,effects]:
                r['after']=sha(lane/n)
            assert sha(lane/n)==r['after']
            z.write(lane/n,n)
    manifest['staged']=sha(updated)
    manifest['archive']=updated.name
    manifest['revision']='Pearl activation and reset'
    record.write_text(json.dumps(manifest,indent=2))


def check():
    m=json.loads(record.read_text())
    assert sha(updated)==m['staged'] and sha(out/'D13-backup.zip')==m['backup']
    with zipfile.ZipFile(updated) as z:
        assert sorted(z.namelist())==sorted(m['files'])
        for n,r in m['files'].items():
            assert sha(lane/n)==r['after']==hashlib.sha256(z.read(n)).hexdigest(),n
    print(m['staged'])


if __name__=='__main__':
    if 'patch' in sys.argv:
        patch()
    check()
