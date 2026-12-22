from stage import *
import csv
def rows(p):
    with p.open() as f:return list(csv.DictReader(f))
def seam(k):
    return any(s in k for s in ('.Curl ','.Shin/Boot.','Linen cuff/Leg.l.Trouser','Linen cuff/Leg.r.Trouser','Deltoid/Arm','Bracer/Hand','Deltoid/Torso'))
def main(job):
    folder=out/job
    samples=rows(folder/'samples.csv')
    floor=rows(folder/'Unity/floor.csv')
    gaps=rows(folder/'Unity/clearance.csv')
    assert len(samples)==len(gaps)==len(floor)>0
    fields=list(gaps[0])[6:]
    print(job,len(samples),len(fields))
    issues=[]
    for i,(r,f,d) in enumerate(zip(samples,floor,gaps)):
        assert r['study']==f['study']==d['study']
        if int(f['outside']) or int(r['outside']) or min(float(f[k]) for k in ('minY','fanL','fanR'))<0:issues.append((i,'bounds or floor'))
        for k in ('pivotL','pivotR','driftL','driftR'):
            if float(f[k])>.00001:issues.append((i,k))
        for k in fields:
            if '.Curl ' in k and float(d[k])>=1e-6 or not seam(k) and float(d[k])<1e-6:issues.append((i,k))
    with (folder/'issues.csv').open('w',newline='') as stream:
        writer=csv.writer(stream)
        writer.writerow(['pair',*samples[0]])
        for i,k in issues:writer.writerow([k,*samples[i].values()])
    print('issues',len(issues),issues[:8])
    with (folder/'extrema.csv').open('w',newline='') as stream:
        writer=csv.writer(stream)
        writer.writerow(['pair','mm',*samples[0]])
        for dataset,keys in [(floor,list(floor[0])[4:]),(gaps,fields)]:
            for k in keys:
                func=max if k.startswith(('pivot','drift')) or '.Curl ' in k else min
                i=func(range(len(samples)),key=lambda j:float(dataset[j][k]))
                val=float(dataset[i][k])*870
                writer.writerow([k,val,*samples[i].values()])
                if k in ['minY','fanL','fanR','pivotL','driftR','Arm.l.Binding/Torso','Arm.r.Binding/Torso','Fan.l/Fan.r','Fan.r/Hair','Boot.l/Boot.r','Hand.l/Hand.r','Arm.l/Arm.r','Fan.l/Head']:
                    print(k,round(val,6),samples[i]['study'],samples[i]['frame'])
    assert not issues
if __name__=='__main__':main(sys.argv[1])
