"""Identify the largest same-frame losses on each map and retain the actual crops."""
from review import *

def report():
    res=out/'Results'
    a,b=load('DA09'),load('B02')
    im=board(1290,1670,'Warning visibility    /    Largest increases in occlusion',
             'DA10 left and Bladedancer right    /    1080p crops at 1:1    /    Change in percentage points on the same frame')
    rows=[]
    for i,scenario in enumerate(['moving','held']):
        with (prior/'Results'/(scenario+'.csv')).open() as fp:
            ref={r['frame']:r for r in csv.DictReader(fp) if r['build']=='DA09'}
        with (res/(scenario+'.csv')).open() as fp:
            now={r['frame']:r for r in csv.DictReader(fp)}
        assert ref.keys()==now.keys()
        for j,ground in enumerate(['jungle','sunscar']):
            keys=[k for k in ref if ref[k]['map']==ground]
            for m,metric in enumerate(['area','rim']):
                values={k:float(now[k][metric])-float(ref[k][metric]) for k in keys}
                x=20+633*j
                y=94+(2*i+m)*390
                peak=max(keys,key=values.get)
                label(im,x,y,f'{ground.title()}    /    {scenario} {metric}    /    {values[peak]:+.3f} pp',19,cyan)
                label(im,x,y+34,peak,15)
                for col,g in enumerate([a,b]):
                    im.paste(pic(g,peak,(147,130,453,440)),(x+310*col,y+63))
                row=[scenario,ground,metric,len(keys),sum(v>0 for v in values.values()),sum(v<0 for v in values.values()),
                     min(values.values()),np.mean(list(values.values())),values[peak],peak]
                if scenario=='moving':
                    postfix='Rim' if m else ''
                    row.extend(float(now[peak][p+postfix])-float(ref[peak][p+postfix]) for p in ['model','effect','added'])
                rows.append(row)
                print(*row)
    save(im,'WarningDelta',False)
    with (res/'warningDelta.csv').open('w',newline='') as fp:
        csv.writer(fp).writerows([['scenario','map','metric','N','more','less','best','mean','worst','frame','deltaModel','deltaEffect','deltaAdded'],*rows])

if __name__=='__main__':report()
