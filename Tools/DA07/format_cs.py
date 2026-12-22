"""Format only the generated offline kernels and verify all staged C# files."""
from lane import *
ready()
paths=[p for d in out.iterdir() if d.is_dir() and d!=lane for p in d.rglob('*.cs')]
paths.append(out/'Panel.cs')
paths.extend(lane/k for k in (out/'staged-diff.txt').read_text().splitlines() if k.endswith('.cs'))
paths.append(lane/stage.art/'Tests/PlayMode/DervishVisualTests.cs')
assert all(p.resolve().is_relative_to(out) for p in paths)
kernels=[p for p in paths if p.name=='Clearance.cs']
before={p:p.read_bytes().split() for p in kernels}
cmd=['dotnet','format','whitespace','--folder',str(out)]
subprocess.run(cmd+['--include',*kernels],check=True)
assert all(p.read_bytes().split()==before[p] for p in kernels)
subprocess.run(cmd+['--verify-no-changes','--include',*paths],check=True)
print('Verified',len(paths),'files including',len(kernels),'offline kernels')
for p in paths:print(p.relative_to(out))
