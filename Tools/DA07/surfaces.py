"""Report minima in Run mm directly from validated vertices. Keep all failures."""
from read import *
from measurements import rows,seam
import gzip
radius=np.linalg.norm(f[:,[0,2]],axis=1)
tip=radius>.52
ridge=(radius>.37)&(abs(f[:,1])>.039)
assert len(np.unique(f[tip].round(5),axis=0))==7
groups=['Boot.l','Boot.r','Head','Head / Veil','Head / Slit','Hair','Hair / High tail','Hair / Upper ribbon','Hair / Lower ribbon','Arm.l / Deltoid','Arm.r / Deltoid','Wrap','Leg','Torso']
masks=[np.flatnonzero(np.char.startswith(names,n)) for n in groups]
def samples(folder,records):
    if folder.name=='Study':
        for m in np.fromfile(folder/'palette.bin','f').reshape(-1,42,3,4):yield pose(m)
    else:
        with gzip.open(folder/'baked.gz','rb') as fp:
            for r in records:
                m=np.frombuffer(fp.read(13122*12),'f').reshape(-1,3)
                yield m[:len(p)],m[len(p):-40].reshape(2,-1,3)[:,:-4],m[-40:]
            assert not fp.read(1)
def inspect(job):
    folder=out/job
    study=job=='Study'
    path=folder/('Blender' if study else 'Unity')
    records=rows(folder/('palette.csv' if study else 'samples.csv'))
    data=rows(path/'clearance.csv')
    floor=rows(path/'floor.csv')
    assert len(records)==len(data)==len(floor)
    defects=[]
    allkeys=list(data[0])[6:]
    with (folder/'surfaces.csv').open('w',newline='') as fp:
        log=csv.writer(fp)
        log.writerow([*records[0],'nearest',*groups,'L tip','L ridge','R tip','R ridge','L full','R full','head pivot','left knee','left ankle','left grip','right grip'])
        for i,(skin,fan,bones) in enumerate(samples(folder,records)):
            d=data[i]
            feet=[skin[group,1].min() for group in masks]
            edge=[v[mask,1].min() for v in fan for mask in (tip,ridge)]
            mins=fan[:,:,1].min(axis=1)
            assert all(abs(float(floor[i][k])-v)<1e-5 for k,v in zip(('fanL','fanR'),mins))
            log.writerow([*records[i].values(),names[skin[:,1].argmin()],*np.round(np.array([*feet,*edge,*mins,*bones[[14,23,24,8,13],1]])*870,6)])
            if int(floor[i]['outside']) or int(records[i].get('outside',0)):defects.append((i,'outside'))
            if min(skin[:,1].min(),*mins)<0:defects.append((i,'floor'))
            for k in allkeys:
                if '.Curl ' in k and float(d[k])>=1e-6 or not seam(k) and float(d[k])<1e-6:defects.append((i,k))
            for k in ('pivotL','pivotR','driftL','driftR'):
                if float(floor[i][k])>.00001:defects.append((i,k))
    with (folder/'issues.csv').open('w',newline='') as fp:
        log=csv.writer(fp)
        log.writerow(['index','pair',*records[0]])
        for i,k in defects:log.writerow([i,k,*records[i].values()])
    with (folder/'extrema.csv').open('w',newline='') as fp:
        log=csv.writer(fp)
        log.writerow(['index','pair','mm',*records[0]])
        for dataset,keys in [(data,allkeys),(floor,list(floor[0])[4:])]:
            for k in keys:
                func=max if k.startswith(('pivot','drift')) or '.Curl ' in k else min
                i=func(range(len(records)),key=lambda i:float(dataset[i][k]))
                log.writerow([i,k,float(dataset[i][k])*870,*records[i].values()])
    print(job,len(records),'issues',len(defects),defects[:5])
    if defects:sys.exit(1)
if __name__=='__main__':inspect(sys.argv[1])
