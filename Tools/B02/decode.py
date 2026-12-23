"""Restore a single full-size RGB capture to Builds/B02/Decoded."""
from capture import *
if sys.argv[1:]==['all']:
    for g in (Frames('MenuLook','MenuIntegrated'),group('B02',True),group('B02')):
        rows=[]
        for n in sorted(g.done):
            rgb=g.load(n)
            rows.append([g.dest.name,n,*rgb.shape[:2],digest(rgb.tobytes())])
        with (out/'Results'/(g.dest.name+'Decode.csv')).open('w',newline='') as f:
            csv.writer(f).writerows([['set','image','height','width','SHA256'],*rows])
        print(g.dest.name,len(rows),flush=True)
    sys.exit(0)

folder,name=sys.argv[1:]
assert folder in ('EffectsCleanB02','EffectsLineB02','MenuLook')
assert Path(name).name==name and name.endswith('.png')
with (out/folder/'pixels.csv').open() as f:
    ref=next(csv.reader(f))[1]
frame=Frames(folder,ref)
assert name in frame.done or (frame.dest/name).exists()
rgb=frame.load(name)
dest=out/'Decoded'
dest.mkdir(exist_ok=True)
p=dest/(folder+'-'+name)
if not p.exists():
    with p.open('xb') as f:
        Image.fromarray(rgb).save(f,format='PNG')
assert np.array_equal(pixels(p.read_bytes()),rgb)
print(p)
