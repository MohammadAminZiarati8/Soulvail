"""Extend the pinned DA05 measurement runner, never its original destinations."""
from stage import *
assert out.resolve()==out
job=sys.argv[1]
assert job in ('Study','Unity','Transitions','Live','Stops')
folder=out/job
folder.mkdir(exist_ok=True)
code=(root/'Tools/DA05/measure_motion.py').read_text()
code=code.replace("label=sys.argv[1]","label='Blender'" if job in ('Study','Transitions') else "label='Unity'")

code=code.replace("assert sha(out/p)","assert sha(out.parent/p)")
code=code.replace("var lines ='''"+")",'''foreach (var side in new[] { ".l", ".r" })
{
    string opp = side == ".l" ? ".r" : ".l";
    foreach (string part in new[] { "Head.Veil", "Head.Cheeks", "Head.Brow", "Head.Brow.001",
        "Wrap.Long tail", "Wrap.Short tail", "Wrap.Back panel", "Wrap.Under panel", "Arm" + side + ".Bracer",
        "Arm" + opp + ".Bracer", "Arm" + opp + ".Deltoid", "Arm" + side + ".Binding.001",
        "Arm" + opp + ".Binding.001", "Hair" })
        pairs.Add(("Fan" + side, part));
    pairs.Add(("Handle" + side, "Hand" + side + ".Thumb"));
    pairs.Add(("Arm" + side + ".Bracer", "Torso"));
    pairs.Add(("Arm" + side + ".Bracer", "Wrap"));
}
var lines ='''+ "'''"+")")
code=code.replace("subprocess.run(['dotnet','format','whitespace','--folder','--include',str(dest/'Clearance.cs')],check=True)","")
code=code.replace("data=np.memmap(out/'baked.bin','f','r',shape=(len(rows),len(p)+2*(len(f)+4)+40,3))", """import gzip
    def stream_data():
        with gzip.open(out/'baked.gz','rb') as f_in:
            for _ in rows:
                yield np.frombuffer(f_in.read(13122*12),'f').reshape(13122,3)
            assert not f_in.read(1)
    data=stream_data()""")
code=code.replace("            proc.stdin.write(np.vstack", """            if r['study']=='Negative 0':fans[0]=fans[1]
            if r['study']=='Negative 1':skin*=.87
            if r['study']=='Negative 2':fans[1,:,1]-=1.5
            proc.stdin.write(np.vstack""")
exec(compile(code.replace('root, old, out, sha','root, old, sha'),'DA06-measure','exec'),dict(out=folder))
