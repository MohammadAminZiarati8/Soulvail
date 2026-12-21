"""Read the Unity mesh stream, match source corners and preserve per-surface labels."""
import csv
import hashlib
import json
from pathlib import Path
import numpy as np

OUT=Path(__file__).resolve().parents[2]/'Builds/DA04'
def digest(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()

def mesh(key):
    with (OUT/('B.'+key)).open('rb') as f:
        n,count=np.fromfile(f,'i',2)
        faces=np.fromfile(f,'i',count).reshape(-1,3)
        coords,normals=np.fromfile(f,'f',n*6).reshape(2,-1,3)
        uv=np.fromfile(f,'f',n*2).reshape(-1,2)
        weights=np.fromfile(f,[('i','i'),('w','f')]).reshape(-1,2)
    assert np.isfinite(coords).all() and np.isfinite(normals).all()
    assert faces.min()==0 and faces.max()==n-1 and np.max(abs(np.linalg.norm(normals,axis=1)-1))<.001
    return coords,faces,normals,uv,weights

def match(key):
    body=key=='body'
    src=json.loads((OUT/'A'/('Dervish_Body.json' if body else 'WarFan.json')).read_text())
    p,t,n,u,w=mesh(key)
    def convert(v):
        return np.array(v)*[-1,1,1] if body else np.array(v)[:,[0,2,1]]*[-1,1,-1]
    controls=convert(src['vertices'])
    normals=convert(src['normals'])
    uv=np.array(src['uv'])
    # Use nearest position and all corresponding source loops, independent of Unity optimization.
    loops=[[] for _ in controls]
    for j,k in enumerate(np.ravel(src['faces'])):
        loops[k].append(j)
    index=[]
    for a in range(0,len(p),96):
        d=p[a:a+96,None]-controls
        index.extend(np.einsum('ijk,ijk->ij',d,d).argmin(axis=1))
    index=np.array(index)
    # Middle fingers touch at one point per palm. Resolve coincident positions by normal.
    _,first,counts=np.unique(controls,axis=0,return_index=True,return_counts=True)
    for k in first[counts>1]:
        candidates=np.where(np.all(controls==controls[k],axis=1))[0]
        for i in np.where(np.isin(index,candidates))[0]:
            index[i]=max(candidates,key=lambda j:max(normals[loops[j]]@n[i]))
    delta=np.linalg.norm(controls[index]-p,axis=1)
    assert delta.max()<2e-6
    dots=[]
    for i,k in enumerate(index):
        choices=[j for j in loops[k] if np.max(abs(uv[j]-u[i]))<1e-6]
        assert choices,(key,i,k)
        dots.append(max(normals[choices]@n[i]))
    print(key,len(t),len(p),'pos',delta.max(),'normal dot',min(dots),'uv',len(set(map(tuple,u))))
    assert min(dots)>.99998
    assert sorted(map(sorted,index[t]))==sorted(map(sorted,src['faces']))
    if body:
        bones=[l.split()[0] for l in (OUT/'B.bones').read_text().splitlines()]
        for i,k in enumerate(index):
            actual={bones[j]:a for j,a in w[i] if a>0}
            assert abs(sum(actual.values())-1)<.00001
            assert set(actual)==set(dict(src['weights'][k]))
            assert all(abs(actual[j]-a)<.00001 for j,a in src['weights'][k])
        names=np.array(src['parts'])[index]
        assert np.all(names[t]==names[t][:,0,None])
        (OUT/'surfaces.txt').write_text('\n'.join(names))
    else:
        tips=[]
        for i in range(-3,4):
            a=i*(np.pi/7-.011)
            edge=np.array([-np.cos(a),0,np.sin(a)])
            side=np.array([edge[2],0,-edge[0]])
            for aim in [edge*(.5375-.005*abs(i)),.5375*(.73*edge+.13*side),.5375*(.73*edge-.13*side)]:
                assert np.min(np.linalg.norm(p-aim,axis=1))<1e-6
            tips.append(np.min(np.linalg.norm(p-.5375*(1-.0093*abs(i))*edge,axis=1)))
        print('FanWind max tip error',max(tips),'bounds',np.ptp(p,axis=0))

def samples():
    b=mesh('body')
    f=mesh('fan')
    v,m=len(b[0]),len(f[0])
    rows=list(csv.DictReader((OUT/'samples.csv').open()))
    data=np.fromfile(OUT/'baked.bin','f').reshape(len(rows),-1,3)
    return rows,data[:,:v],data[:,v:-40].reshape(len(rows),2,m+4,3),data[:,-40:]

def verify():
    for k in ['Dervish.fbx','WarFan.fbx','T_Dervish_Albedo.png','Dervish_Body.json','WarFan.json','bones.json','poses.json','Dervish.prefab','M_Dervish.mat']:
        assert digest(OUT/'A'/k)==digest(OUT/'B'/k),k
        print(k,digest(OUT/'A'/k))
    for ext in ['body','fan','bones','ids','txt']:
        assert digest(OUT/('A.'+ext))==digest(OUT/('B.'+ext)),ext
    def ids(name):
        return set((OUT/(name+'.ids')).read_text().splitlines())
    old={x for x in ids('D04') if x.startswith(('Assets/_Project/Art/Characters/','Assets/_Project/Prefabs/','Assets/_Project/Materials/'))}
    print('D04',len(old),'D13',len(ids('D13')),'extra',ids('D13')-ids('D04'))
    assert len(old)==197 and old<=ids('D13')==ids('B')
    for a,b in zip((OUT/'D13.bones').read_text().splitlines(),(OUT/'B.bones').read_text().splitlines(),strict=True):
        name=a.split()[0]
        assert name==b.split()[0]
        if name[0].islower() or 'End.' in name:
            assert a==b,name
    match('body')
    match('fan')
    rows,p,f,b=samples()
    names=np.array((OUT/'surfaces.txt').read_text().splitlines())
    print('total',len(rows),'bounds',p.min((0,1)),p.max((0,1)))
    for label in dict.fromkeys(r['study'] for r in rows):
        k=[i for i,r in enumerate(rows) if r['study']==label]
        print(label,len(k),'outside',max(int(rows[i]['outside']) for i in k),'floor',p[k,:,1].min(),f[k,:,:-4,1].min())
    print('rest error',np.max(abs(p[7]-mesh('body')[0])),'prefab vs target',np.max(abs(p[0]-p[1])))
    for side,s in enumerate(['.l','.r']):
        fingers=np.char.startswith(names,'Hand'+s+' / Curl')
        center=f[:,side,-4]
        local=np.einsum('kij,klj->kil',p[:,fingers]-center[:,None],f[:,side,-3:])
        print(s,'pivot',np.linalg.norm(center-b[:,8+side*5],axis=1).max(),'finger min/max',local[0].min(0),local[0].max(0),'drift',abs(local-local[0]).max())
        print('worst drift',rows[np.argmax(abs(local-local[0]).max((1,2)))])
        for hand in ['Thumb','Curl 1','Curl 2','Curl 3','Curl 4']:
            a=(p[0,names==f'Hand{s} / {hand}']-center[0])@f[0,side,-3:].T
            print(hand,a.min(0).round(5),a.max(0).round(5))

if __name__=='__main__':
    verify()
