from measure import *
rows=list(csv.DictReader((OUT/'clearance.csv').open()))
fields=list(rows[0])[6:]
for key in dict.fromkeys(r['study'] for r in rows):
    group=[r for r in rows if r['study']==key]
    print(group[0]['study'])
    for k in fields:
        hit=[r for r in group if float(r[k])<.000001]
        if any(s in k for s in ['Handle','Leg.l.Shin/Boot.l','Leg.r.Shin/Boot.r','Linen cuff/Leg.l.Trouser','Linen cuff/Leg.r.Trouser','Deltoid/Arm','Bracer/Hand','Deltoid/Torso']):
            if len(hit)!=len(group):print('SEAM',k,len(hit),'max',max(float(r[k]) for r in group))
        elif hit:print(k,len(hit),hit[0]['study'],hit[0]['frame'],hit[-1]['study'],hit[-1]['frame'])
        elif key in ('Track','Prefab') and k in ['Boot.l/Boot.r','Leg.l.Linen cuff/Leg.r.Linen cuff','Arm.l/Arm.r','Cap.l/Hand.l','WebBlade.l/Hand.l']:
            print(k,min(float(r[k]) for r in group))
with (OUT/'minima.csv').open('w',newline='') as fp:
    writer=csv.writer(fp)
    writer.writerow(['study','pair','minRig','frame','time','contacts','maxRig'])
    for key in dict.fromkeys(r['study'] for r in rows):
        group=[r for r in rows if r['study']==key]
        for col in fields:
            i=min(group,key=lambda r:float(r[col]))
            writer.writerow([key,col,i[col],i['frame'],i['time'],sum(float(r[col])<1e-6 for r in group),max(float(r[col]) for r in group)])

