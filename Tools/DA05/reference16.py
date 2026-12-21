"""Replay both archived staging overlays with the same 128-heading Unity fixture."""
from stage import out,root,lane,marker,wide,main,sha
from zipfile import ZipFile
import subprocess,sys
assert wide and lane.resolve()==lane and marker.read_text()==str(root)
assert subprocess.check_output(['git','branch','--show-current']).strip()==b'main'
assert not (lane/'Temp/UnityLockfile').exists()
with ZipFile(out/'B-staging.zip') as current,ZipFile(out.parent/'B-staging.zip') as original:
    assert current.namelist()==original.namelist()
    assert len(current.namelist())==6
    for name in current.namelist():
        assert name.startswith('Assets/_Project/') and '..' not in name
        assert (lane/name).read_bytes()==current.read(name),name
    try:
        for name in original.namelist():(lane/name).write_bytes(original.read(name))
        try:main('EditMode','Eight','DA05MotionTests.SupportAtBothSpeeds')
        except SystemExit as result:print('Eight-way control exit',result.code,flush=True)
    finally:
        assert not (lane/'Temp/UnityLockfile').exists()
        for name in current.namelist():(lane/name).write_bytes(current.read(name))
main('audit','Verify')
