"""Blender 4.1 factory start, -- A then B then roundtrip. Only new DA08 destinations."""
import bpy
import hashlib
import os
from pathlib import Path
import shutil
import sys

sys.dont_write_bytecode = True
root = Path(__file__).resolve().parents[2]
src = root/'Tools/DA07'
out = root/'Builds/DA08'
assert out.resolve() == out and Path.cwd() == root
assert (out/'Lane/DA08.marker').read_text() == str(root)
assert bpy.app.version[:2] == (4,1) and os.environ['PYTHONHASHSEED'] == '0'
assert shutil.disk_usage(out).free > 512*1024**2
tag = sys.argv[sys.argv.index('--')+1]
assert tag in ('A','B','roundtrip')
repeat = sys.argv[-1]=='Integrated'
if repeat:
    assert (out/'integration.json').exists()
    out = out/'Rebuilt'
    assert out.resolve()==out
    out.mkdir(exist_ok=True)
file = src/('seven.py' if tag != 'roundtrip' else 'roundtrip.py')
code = file.read_text()
assert code.count("'Builds/DA07'") == 1
code = code.replace("'Builds/DA07'", repr(out.relative_to(root).as_posix()))
if repeat:
    code = code.replace("out.parent/'DA06/A'", "out.parent.parent/'DA06/A'")
if tag != 'roundtrip':
    assert not (out/tag).exists()
else:
    for folder in ('A','B'):
        dest = out/folder
        assert dest.resolve() == dest and not list(dest.glob('*.json'))
        assert hashlib.sha256((dest/'A_Dervish.fbx').read_bytes()).hexdigest() == '0eb64f9124abab97686f23081a66287eece5bd6a421b90e265a7f4dd3ff976a6'
exec(compile(code,str(file),'exec'),{'__file__':str(file),'__name__':'__main__'})
if tag == 'roundtrip':
    for name in ('source.json','roundtrip.json'):
        assert (out/'B'/name).read_bytes() == (root/'Builds/DA07/B'/name).read_bytes()
    print('All DA07 clip digests reproduced')
