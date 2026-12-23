"""Cross-check the archived control, full rebuild pilot and refitted sweep."""
from analyze import *
import math

def projection():
    s=(root/'Tools/DA08/sheets.py').read_text()
    part=s[s.index('def metric()'):s.index('def warning(')]
    part=part.replace("'StudioStage','StudioD13','StudioDA07'","'StudioFinal',")
    part=part.replace("root/'Builds/DA04/surfaces.txt'","out/'Geometry/surfaces.txt'")
    exec(part+'\nmetric()',dict(globals(),folder=res))
    before=list(csv.reader((prior/'Results/projection.csv').open()))
    now=list(csv.reader((res/'projection.csv').open()))
    assert now[0]==before[0]
    table('scale',now[0],before[1:]+now[1:])
    for tag in ('StudioDA09','StudioFinal'):
        for r in (before if tag=='StudioDA09' else now):
            if r[0]==tag and r[1]=='Dervish' and r[2] in ('skin','Cheeks','boots'):
                print(*r[:3],*[round(float(x),4) for x in r[3:]])
    for p in (out/'StudioFinal').glob('*.png'):
        if 'armed-' not in p.name and 'bare-' not in p.name:continue
        with Image.open(p) as im:
            x,y,r,b=im.getchannel('A').getbbox()
            assert min(x,y,im.width-r,im.height-b)>0,p

def check():
    rows=[]
    for run in ('Ground','Unity','Stops','Fine','MotionBake','Live'):
        name='Geometry/'+run+'.csv'
        pilot=out/'TemplePilot'/name
        if not pilot.exists():continue
        def data(f):
            with f.open() as fp:
                header=next(csv.reader(fp))[6:]
            return header,np.loadtxt(f,delimiter=',',skiprows=1,usecols=range(6,len(header)+6))
        h,old=data(pilot)
        h2,new=data(out/name)
        assert h2[:-1]==h
        unchanged=[i for i,k in enumerate(h) if 'Head' not in k.split('/') and 'Vane' not in k and k!='head']
        diff=np.abs(old[:,unchanged]-new[:,unchanged])*870
        # The only edit between these two exports was to the temple vanes.
        # Check all exact contact events in the triangle columns independently of rounding.
        pairs=h.index('soleL')
        assert np.array_equal(old[:,:pairs]==0,new[:,:pairs]==0)
        assert np.array_equal(old[:,pairs:pairs+2],new[:,pairs:pairs+2])
        assert new[:,h.index('head')].min()>=0 and new[:,-1].min()>=0
        # The same unchanged body surfaces and both prop meshes go through both kernels.
        rows.append([run,len(old),len(unchanged),float(diff.max()),min(old[:,h.index('head')])*870,
                     min(new[:,h.index('head')])*870,min(new[:,-1])*870])
        print(*rows[-1])
    table('refit',['stream','frames','unchangedColumns','maxDeltaMM','pilotHeadMM','headMM','vaneMM'],rows)

if __name__=='__main__':
    projection()
    check()
