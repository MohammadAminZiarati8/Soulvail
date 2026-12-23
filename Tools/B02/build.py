"""Two deterministic clean exports. Use two new labels and optional --install."""
from lane import *
tags=sys.argv[1:3]
assert len(tags)==2 and all(t.isalnum() for t in tags)
for t in tags:
    space(t,180)
    with (out/(t+'.log')).open('xb') as f:
        subprocess.run(['C:/Program Files/Blender Foundation/Blender 4.1/blender.exe',
                        '--background','--factory-startup','--python-exit-code','1',
                        '--python',root/'Tools/Blender/bladedancer.py','--',t],
                        creationflags=subprocess.CREATE_NO_WINDOW,env=dict(os.environ,PYTHONHASHSEED='0'),
                        stdout=f,stderr=subprocess.STDOUT,check=True)
paths=list((out/tags[0]).iterdir())
assert len(paths)==5
for p in paths:
    assert sha(p)==sha(out/tags[1]/p.name)
    print(p.name,sha(p))
if '--install' in sys.argv:
    for p in paths:
        if p.suffix in ('.png','.fbx'):
            dest=root/'Assets/_Project/Art/Characters'/('Textures' if p.suffix=='.png' else 'Dervish')/p.name
            shutil.copyfile(p,dest)
