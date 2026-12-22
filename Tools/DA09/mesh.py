"""Read the Unity dumps independently of the equality checks."""
from geometry import *

def mesh(tag,part):
    with (out/(tag+'.'+part)).open('rb') as f:
        n,length=np.fromfile(f,'<i4',2)
        tri=np.fromfile(f,'<i4',length).reshape(-1,3)
        assert tri.min()>=0 and tri.max()<n
        pos,norm=np.fromfile(f,'<f4',6*n).reshape(2,n,3)
        uv=np.fromfile(f,'<f4',2*n).reshape(n,2)
        assert all(np.isfinite(a).all() for a in [pos,norm,uv])
        a,b,c=pos[tri.T].astype('d')
        area=np.linalg.norm(np.cross(b-a,c-a),axis=1)*.5
        deviation=np.abs(np.linalg.norm(norm,axis=1)-1)
        error=0
        if part=='body':
            weights=np.fromfile(f,[('index','<i4'),('w','<f4')],n*2).reshape(n,2)
            assert weights['index'].min()>=0 and weights['index'].max()<40
            assert np.isfinite(weights['w']).all() and weights['w'].min()>=0
            error=np.max(np.abs(weights['w'].sum(axis=1)-1))
        assert not f.read(1)
    counters=[tag,part,n,len(np.unique(pos,axis=0)),len(tri),area.min(),(area==0).sum(),
              deviation.max(),error,uv.min(),uv.max(),len(np.unique(uv,axis=0))]
    print(counters)
    return counters

if __name__=='__main__':
    rows=[mesh(tag,p) for tag in ('D13','D13Repeat','First','Second') for p in ('body','fan')]
    assert all(rows[k][1:]==rows[k+2][1:] for k in (0,1,4,5))
    table('mesh',['build','mesh','vertices','uniqueXYZ','triangles','minArea','zeroArea',
                  'maxNormalLengthError','maxWeightSumError','uvMin','uvMax','uvPairs'],rows)
    a,b=[set(s[4:] for s in (out/(tag+'.txt')).read_text().splitlines() if s.startswith('Dep ')) for tag in ('D13','First')]
    assert a==b
    print('Dependencies',len(a))
    table('dependencies',['path','guid'],[[n,next((s[6:] for s in (root/(n+'.meta')).read_text().splitlines()
          if s.startswith('guid: ')),'') if n.startswith('Assets/') else 'UPM'] for n in sorted(a)])
