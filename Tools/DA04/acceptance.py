"""DA04 regression gates for the measured subset. Run after measure, clearance and grounds."""
import datetime as dt
import re
import subprocess
import xml.etree.ElementTree as ET
from PIL import Image
from measure import *

ROOT=OUT.parents[1]
def controls():
    def contract(label):
        return [s for s in (OUT/(label+'.txt')).read_text().splitlines()
                if s.startswith(('Mask ','Layer ','Curve ','Dep ','Assets/'))]
    assert contract('D13')==contract('A')==contract('B')
    def sockets(label):
        return [s for s in (OUT/(label+'.txt')).read_text().splitlines()
                if s.startswith('T ') and '/handslot.' in s]
    assert len(sockets('B'))==4 and sockets('D13')==sockets('A')==sockets('B')
    refs=json.loads((OUT.parent/'DA03/metrics.json').read_text())
    assert digest(OUT.parent/'DA03/metrics.json')=='dcc4cddd08de23bbcf94b8b4eeb1f7f32631df9d6445eb60145c3d9c403bfeee'
    rows,p,f,b=samples()
    names=np.array((OUT/'surfaces.txt').read_text().splitlines())
    contacts=list(csv.DictReader((OUT/'clearance.csv').open()))
    assert len(rows)==len(contacts) and all(int(r['outside'])==0 for r in rows)
    keep=[i for i,r in enumerate(rows) if r['study']!='Running_A']
    assert np.max(abs(p[7]-mesh('body')[0]))<2e-6 and np.max(abs(p[0]-p[1]))<5e-6
    for side,s in enumerate(['.l','.r']):
        fingers=np.char.startswith(names,'Hand'+s+' / Curl')
        center=f[:,side,-4]
        local=np.einsum('kij,klj->kil',p[:,fingers]-center[:,None],f[:,side,-3:])
        drift=abs(local-local[0]).max((1,2))
        pivot=np.linalg.norm(center-b[:,8+side*5],axis=1).max()
        offset=abs(local[:,:,2].max(1)+local[:,:,2].min(1))*.5
        assert pivot<1e-6 and drift[keep].max()<2e-6
        assert abs(offset[keep]-.0005).max()<2e-6 and drift.max()>.04
        for key in ['WebBlade','Cap']:
            col=key+s+'/Hand'+s
            assert min(float(contacts[i][col]) for i in keep)>.001
            assert all(float(r[col])==0 for r in contacts if r['study']=='Running_A')
        for k in range(1,5):
            assert all(float(contacts[i]['Handle'+s+'/Hand'+s+'.Curl '+str(k)])==0 for i in keep)
        for i,k in enumerate(['Peace','Combat','Guard','Draw','Glide','Spread','Rest'],1):
            goal=np.array(refs[k]['links'][9 if side==0 else 4][1])[[0,2,1]]*[-1,1,-1]
            assert np.linalg.norm(center[i]-goal)<.00001
        print(s,'pivot',pivot,'drift except raw',drift[keep].max(),'raw control',drift.max())
    for i,r in enumerate(contacts):
        assert r['study']==rows[i]['study'] and r['frame']==rows[i]['frame']
        if r['study']=='Track':
            assert abs(.87*(float(r['ankleR'])-float(r['ankleL']))-.16632)<.00001
            assert float(r['Boot.l/Boot.r'])>.009 and float(r['Leg.l.Linen cuff/Leg.r.Linen cuff'])>.05
        if r['study'] in ['Cross','CrossFit','Flex','Running_A','NeutralSlots'] or (r['study'].startswith('Sweep') and r['study'] not in ['Sweep0','Sweep1']):
            continue
        for pair,value in list(r.items())[6:]:
            seam=any(k in pair for k in ['Handle','Leg.l.Shin/Boot.l','Leg.r.Shin/Boot.r','Linen cuff/Leg.l.Trouser','Linen cuff/Leg.r.Trouser','Deltoid/Arm','Bracer/Hand','Deltoid/Torso'])
            assert np.isfinite(float(value)) and (float(value)<1e-6)==seam,(i,pair,value)
    print('Accepted pose probes checked. Negative controls and unsolved raw foot contacts remain in the report.')
    for v in ['Before','After']:
        frames=list(csv.reader((OUT/v/'frames.csv').open()))
        assert len(frames)==156
        for i in range(0,len(frames),26):
            seq=frames[i:i+26]
            assert len({r[4] for r in seq})==26
            assert [r[3] for r in seq]==['ground','danger']+[str(a) for a in range(0,360,15)]
    for name in ['Before','After','Final','focus']:
        launched=dt.datetime.fromisoformat((OUT/(name+'.utc')).read_text().strip())
        run=ET.parse(OUT/(name+'.xml')).getroot()
        assert dt.datetime.fromisoformat(run.get('start-time'))>launched
        print(name,launched,*[run.get(k) for k in ('start-time','end-time','total','passed','failed','inconclusive','skipped')])
        if name!='Final':
            assert run.get('result')=='Passed'
            continue
        def outcomes(tree):
            return {c.get('fullname'):(c.get('result'),c.get('label')) for c in tree.iter('test-case')}
        old=outcomes(ET.parse(OUT.parent/'DA03/edit.xml'))
        current=outcomes(run)
        cases=[v for k,v in current.items() if 'Dervish' in k]
        assert len(cases)==143 and all(v[0]=='Passed' for v in cases)
        print('Dervish cases passed',len(cases))
        for key,result in current.items():
            if result[0] in ('Failed','Inconclusive'):
                print(result[0],key,'DA03',old.get(key))
                assert result==old.get(key)
        print('Changes against DA03')
        for key in sorted(set(old)|set(current)):
            if old.get(key)!=current.get(key):
                print(key,old.get(key),current.get(key))

def files():
    for path in sorted((ROOT/'art/Dervish/Review').glob('DA04-*.png')):
        with Image.open(path) as im:im.verify()
        with Image.open(path) as im:im.load()
        rel=path.relative_to(ROOT).as_posix()
        assert subprocess.check_output(['git','check-attr','filter','--',rel],text=True).strip().endswith(': lfs')
        assert digest(path) in subprocess.check_output(['git','lfs','pointer','--file',rel],text=True)
        print(rel,im.size,digest(path))
    for file in ['Docs/Characters.md','Docs/plan/Dervish-Implementation.md','Tools/Blender/README.md','art/Dervish/Concept/Reference.md','Tools/DA04/README.md']:
        path=ROOT/file
        for ref in re.findall(r'\]\(([^)]+)\)',path.read_text('utf8')):
            if '://' in ref:continue
            local=ref.split('#')[0]
            if local:assert (path.parent/local).exists(),(path,ref)

if __name__=='__main__':
    controls()
    files()
