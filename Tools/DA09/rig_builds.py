from lane import *
for tag in ('A','B'):
    space('Rig'+tag,260)
    with (out/('Rig'+tag+'.log')).open('xb') as f:
        subprocess.run(['C:/Program Files/Blender Foundation/Blender 4.1/blender.exe',
                        '--background','--factory-startup','--python-exit-code','1',
                        '--python',src/'rig.py','--','da04',tag],
                        creationflags=subprocess.CREATE_NO_WINDOW,env=dict(os.environ,PYTHONHASHSEED='0'),
                        stdout=f,stderr=subprocess.STDOUT,check=True)
