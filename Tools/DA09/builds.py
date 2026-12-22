from lane import *
for tag in ('A','B','roundtrip'):
    space('Blender'+tag,510)
    with (out/('Build'+tag+'.log')).open('xb') as f:
        subprocess.run(['C:/Program Files/Blender Foundation/Blender 4.1/blender.exe',
                        '--background','--factory-startup','--python-exit-code','1',
                        '--python',src/'rebuild.py','--',tag,'Integrated'],
                        creationflags=subprocess.CREATE_NO_WINDOW,env=dict(os.environ,PYTHONHASHSEED='0'),
                        stdout=f,stderr=subprocess.STDOUT,check=True)
with zipfile.ZipFile(next(iter(inputs))) as z:
    for folder in ('A','B'):
        for name in ('A_Dervish.fbx','source.json','roundtrip.json'):
            assert (out/'Rebuilt'/folder/name).read_bytes()==z.read(folder+'/'+name)
print('Two builds and roundtrip match')
