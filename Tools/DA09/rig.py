"""Factory bind exports in an empty DA09 directory."""
from pathlib import Path
import sys,os,shutil
import bpy
root=Path(__file__).resolve().parents[2]
sys.dont_write_bytecode=True
sys.path.insert(0,str(root/'Tools/Blender'))
import dervish_bind as bind
dest=root/'Builds/DA09/Rig'
assert dest.resolve()==dest and Path.cwd()==root and (dest.parent/'verified.json').is_file()
assert bpy.app.version[:2]==(4,1) and os.environ['PYTHONHASHSEED']=='0'
tag=sys.argv[-1]
assert tag in ('A','B') and not (dest/tag).exists()
assert shutil.disk_usage(root).free>250*2**20
bind.BASE=dest
bind.run()
for p in (dest/tag).iterdir():
    if p.suffix in ('.fbx','.png'):
        target=next((root/'Assets/_Project/Art/Characters').rglob(p.name))
        assert p.read_bytes()==target.read_bytes(),p
    if tag=='B' and p.suffix!='.blend':
        assert p.read_bytes()==(dest/'A'/p.name).read_bytes(),p
print('Rig, fan and swatches match',tag)
