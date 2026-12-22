"""Reproduce the geometry and projections after Live and Probe respectively."""
from gallery import *
job=sys.argv[1]
assert job in ('Unity','Live','InitialSweeps')
folder=out/job
def call(name,args,log):
    with (out/log).open('w') as stream:
        return subprocess.call([sys.executable,'-B',src/name,*args],stdout=stream)
result=0
if job!='InitialSweeps' and 'Redraw' not in sys.argv:
    assert call('geometry.py',[job],job.lower()+'geo.log')==0
    result=call('measurements.py',[job],job.lower()+'metrics.txt')
    with (out/(job+'-projection.log')).open('w') as stream:
        subprocess.run(['C:/Program Files/Blender Foundation/Blender 4.1/blender.exe','-b','--factory-startup',
                        '--python-exit-code','1','-P',src/'worst.py','--',job],env=dict(os.environ,PYTHONHASHSEED='0'),
                       stdout=stream,check=True)
if job=='Unity':
    for i in (10,11):
        for j in (0,1):
            with Image.open(folder/'Worst'/f'{i}-{j}-wide.png') as frame:
                assert frame.size==(1920,1920)
                frame.crop((720,720,1200,1200)).save(folder/'Worst'/f'{i}-{j}.png')
rows=list(csv.DictReader((folder/'worst.csv').open()))
def place(im,index,angle,x,y,size):
    side='Projection' if job=='Live' else 'Worst'
    pic=Image.open(folder/side/f'{index}-{angle}.png').convert('RGBA')
    pic=pic.resize((size,size),Image.Resampling.LANCZOS)
    im.paste('#dde4eb',(x,y,x+size,y+size))
    im.paste(pic,(x,y),pic)
if job=='Live':
    poses=list(csv.DictReader((folder/'samples.csv').open()))
    frames=[]
    for i,r in enumerate(poses[::4]):
        im=board(780,530,'DA06    /    Moving interruption and recovery',
                 'UNITY GEOMETRY    •    PlayMode BakeMesh    /    Player-local projection    /    120 Hz source')
        place(im,i,0,10,80,440)
        label(im,474,100,f"{float(r['time']):.3f} s",28)
        label(im,474,170,r['study'] if float(r['weight'])>0 else 'Guard / locomotion',23)
        for j,k in enumerate(['authored','weight','phase','speed','yaw']):
            label(im,474,226+j*42,k.title(),17,'#92d6da')
            label(im,600,226+j*42,f'{float(r[k]):.3f}',18)
        frames.append(im)
    movie(frames,'Retarget',1000/30)
else:
    for n in range(2):
        im=board(1280,2060,'DA06    /    '+job+'    /    Minimum distances    •    '+str(n+1),
                 'UNITY GEOMETRY    •    Player-local projections    /    Oblique, profile, 57°    /    Run scale')
        for j,r in enumerate(rows[n*7:n*7+7]):
            y=84+j*280
            for a in range(3):place(im,n*7+j,a,10+a*282,y,274)
            for k,s in enumerate([r['pair'],f"{float(r['mm']):.3f} mm",r['study'],
                                   f"Sample {r['frame']}    /    {float(r['time'])*1000:.2f} ms",
                                   f"Frame {float(r['authored']):.3f}    /    {float(r['yaw']):.1f}°"]):
                label(im,870,y+28+42*k,s,19,'#92d6da' if k==1 else '#fcf1e5')
        save(im,job+'-Worst'+str(n))
if job!='InitialSweeps':(folder/'baked.sha').write_text(sha(folder/'baked.gz'))
sys.exit(result)
