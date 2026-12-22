"""Verify repeat imports and rigid fan edges from fresh Unity vertex buffers."""
from review import out, old, root, sha
import csv
import numpy as np
import re


def compare():
    for key,reference in [('D13','D13'),('First','B'),('Second','B')]:
        for suffix in ('body','fan','ids','bones','txt'):
            path = out/(key+'.'+suffix)
            expected = old/(reference+'.'+suffix)
            assert sha(path) == sha(expected), path
        lines = (out/(key+'.txt')).read_text().splitlines()
        assert sum(x.startswith('Take ') for x in lines) == (22 if key=='D13' else 30)
        assert sum(x.startswith('Layer ') for x in lines) == 7
    a,b = [(out/(tag+'.txt')).read_text().splitlines() for tag in ['D13','First']]
    bindings = [set(x for x in l if x.startswith('Curve ')) for l in (a,b)]
    more = {x for x in bindings[1] if 'Run Bearing ' not in x} - bindings[0]
    assert not (bindings[0] - bindings[1]) and len(more) == 6
    for line in more:
        assert re.fullmatch(r'Curve Flinch Rig_Medium/root/hips/upperleg.l/Fronttab1(/Fronttab2)? m_LocalScale\.[xyz]',line)
    masks = [x for x in b if x.startswith('Mask ') and 'Fronttab' in x]
    assert len(masks) >= 2 and all(x.endswith(' False') for x in masks)
    ids = [(out/(tag+'.ids')).read_text().splitlines() for tag in ('D13','First')]
    print('Rows, intersection',*[len(x) for x in ids],len(set(ids[0])&set(ids[1])))
    d04 = (root/'Builds/DA04/D04.ids').read_text().splitlines()
    historic = {r for r in d04 if r.split()[0].endswith(('/Dervish.fbx','/WarFan.fbx',
                '/T_Dervish_Albedo.png','/M_Dervish.mat','/Dervish.prefab'))}
    assert len(historic)==197 and historic <= set(ids[0]) & set(ids[1])
    print('D04 preserved',len(historic))
    print('D13 Flinch inventory exception',sorted(more))


def fan():
    with (out/'First.fan').open('rb') as f:
        n,count = np.fromfile(f,'i',2)
        faces = np.fromfile(f,'i',count).reshape(-1,3)
        v = np.fromfile(f,'f',n*3).reshape(-1,3)
    radius = -float(v[:,0].min())
    assert abs(radius-.5375) < 1e-6
    transforms = [l for l in (out/'First.txt').read_text().splitlines() if l.startswith('T ') and '/WarFan.' in l]
    assert len(transforms) == 2
    with (out/'landmarks.csv').open('w',newline='') as f:
        rows = csv.writer(f)
        rows.writerow(('prop','blade','edge','front','back','rootErrorMM','tipErrorMM','taperErrorMM','negativeMM'))
        for tr in transforms:
            name = tr.split()[1].split('/')[-1]
            assert '/handslot'+name[-2:]+'/'+name in tr
            position,q,scale = [np.fromstring(s,sep=',') for s in re.findall(r'\((.*?)\)',tr)]
            assert not position.any() and np.array_equal(scale,[1,1,1])
            q /= np.linalg.norm(q)
            def world(x):
                return .87*(position+x+2*np.cross(q[:3],np.cross(q[:3],x)+q[3]*x))
            points = world(v)
            for i in range(-3,4):
                a = i*(np.pi/7-.011)
                edge = np.array([-np.cos(a),0,np.sin(a)])
                side = np.array([edge[2],0,-edge[0]])
                tip = edge*(215-2*abs(i))*.0025
                approx = edge*radius*(1-.0093*abs(i))
                for sign in (-1,1):
                    start = radius*(.73*edge+sign*.13*side)
                    def gaps(p):
                        return np.linalg.norm(points-world(p),axis=1)*1000
                    a0,a1 = gaps(start),gaps(tip)
                    connected = faces[(a0[faces]<.001).any(axis=1)&(a1[faces]<.001).any(axis=1)]
                    y = v[connected,1]
                    assert y.min() < -.001 and y.max() > .001
                    assert max(a0.min(),a1.min()) < .001 and gaps(approx).min() < .004
                    wrong = gaps(approx+.01*edge).min()
                    assert wrong > 8
                    rows.writerow((name,i,sign,y.max(),y.min(),a0.min(),a1.min(),gaps(approx).min(),wrong))


if __name__ == '__main__':
    compare()
    fan()
