"""Audit actual connected components after welding identical imported positions."""
from analyze import *

def components(path):
    with (path/'First.fan').open('rb') as f:
        n,k=np.fromfile(f,'i',2)
        tri=np.fromfile(f,'i',k).reshape(-1,3)
        v,index=np.unique(np.fromfile(f,'f',3*n).reshape(n,3),axis=0,return_inverse=True)
    links=[set() for _ in v]
    edges=Counter()
    for t in index[tri]:
        for i,j in zip(t,np.roll(t,1)):
            links[i].add(j)
            links[j].add(i)
            edges[tuple(sorted((i,j)))]+=1
    assert set(edges.values())=={2}
    seen=set()
    blades={}
    base=set()
    for i in range(len(v)):
        if i in seen:continue
        queue={i}
        part=set()
        while queue:
            j=queue.pop()
            part.add(j)
            queue.update(links[j]-part)
        seen.update(part)
        p=v[list(part)].astype(float)
        tip=p[np.linalg.norm(p,axis=1).argmax()]
        if np.linalg.norm(tip)<.3:
            base.update(map(tuple,p))
            continue
        key=round(np.arctan2(tip[2],-tip[0])/(np.pi/7-.011))
        assert key not in blades
        blades[key]=(p,tip)
    assert sorted(blades)==list(range(-3,4))
    return v,blades,base

def check():
    control,original,old=components(prior)
    pts,blades,base=components(out)
    assert base==old
    for op in [np.min,np.max]:
        assert np.array_equal(op(pts,axis=0),op(control,axis=0))
    rows=[]
    for i,(p,tip) in sorted(blades.items()):
        before,oldTip=original[i]
        assert np.array_equal(tip,oldTip)
        angle=i*(np.pi/7-.011)
        ray=np.array([-np.cos(angle),0,np.sin(angle)])
        side=np.array([np.sin(angle),0,np.cos(angle)])
        root=.73*.5375
        end=.5375-.005*abs(i)
        t=p@ray
        width=np.interp(t,[.219,root,end],[.044,.13*.5375,0])
        depth=np.interp(t,[.219,root,end],[.008,.04,0])
        error=max((abs(p@side)-width).max(),(abs(p[:,1])-depth).max(),.219-t.min(),t.max()-end)
        assert error<2e-6
        for sign in (-1,1):
            start=root*ray+sign*side*.13*.5375
            assert np.linalg.norm(before-start,axis=1).min()<2e-6
            for fraction in (0,.32,.64,1):
                expected=start*(1-fraction)+fraction*oldTip
                assert np.linalg.norm(p-expected,axis=1).min()<2e-6
        reflected=blades[-i][0]*[1,1,-1]
        symmetry=np.linalg.norm(p[None,:,:]-reflected[:,None,:],axis=2).min(axis=1).max()
        assert symmetry<2e-6
        rows.append([i,len(p),*tip,error,symmetry])
    table('blades',['blade','positions','tipX','tipY','tipZ','maxEnvelopeRoundoff','maxMirrorError'],rows)
    print('Seven closed blades, fourteen paths, identical tips,',len(base),'other positions unchanged')

if __name__=='__main__':check()
