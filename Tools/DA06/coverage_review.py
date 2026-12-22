"""Use the native PlayMode image pairs without resampling the warning."""
from gallery import *
from statistics import mean

def rows(path):
    with path.open() as fp:return list(csv.DictReader(fp))

def timeline(run):
    with (out/run/'frames.csv').open() as fp:return {r[0]:r[1:] for r in csv.reader(fp)}

ref=rows(prior/'pixels.csv')
new=rows(out/'pixels.csv')
assert len(new)==576
a,b=timeline('Before'),timeline('After')
assert a.keys()==b.keys()
with (out/'capture-match.csv').open('w',newline='') as fp:
    w=csv.writer(fp)
    w.writerow(['image','timeDelta','xDelta','zDelta','angleDelta','speedDelta','stridePhaseDelta',
                'waves','hits','flow','charges','strikeDelta','castDelta','fovDelta'])
    for n,r in b.items():
        s=a[n]
        assert s[7:11]==r[7:11]
        delta=[float(r[k])-float(s[k]) for k in (1,2,3,4,5,6,11,12,13)]
        if '-t' in n or '-full' in n:
            assert max(map(abs,delta[:5]))<.00001
        w.writerow([n,*delta[:6],*r[7:11],*delta[6:]])
with (out/'warning-summary.csv').open('w',newline='') as fp:
    w=csv.writer(fp)
    w.writerow(['ground','version','set','meanPct','maxPct','peakYaw','maxRimPct'])
    for key in ['jungle','sunscar']:
        priorRows=[r for r in ref if r['version']=='After' and r['set']=='motion' and r['width']=='1920' and r['ground']==key]
        values=[float(r['coveredPct']) for r in priorRows]
        w.writerow([key,'DA05','motion',mean(values),max(values),'',max(float(r['rimCoveredPct']) for r in priorRows)])
        for version in ('Before','After'):
            group=[r for r in new if r['version']==version and r['ground']==key]
            for name in ['all',*shots]:
                subset=[r for r in group if name=='all' or r['action']==name]
                high=max(subset,key=lambda r:float(r['areaPct']))
                w.writerow([key,'D13' if version=='Before' else 'DA06',name,
                            mean(float(r['areaPct']) for r in subset),high['areaPct'],high['yaw'],
                            max(float(r['rimPct']) for r in subset)])
            for angle in [0,90,180,270]:
                values=[float(r['areaPct']) for r in group if int(r['yaw'])==angle]
                w.writerow([key,'D13' if version=='Before' else 'DA06','yaw '+str(angle),mean(values),max(values),angle,''])
        sheet=board(1344,1160,'DA06    /    '+('Jungle' if key=='jungle' else 'The Sunscar')+'    /    Release coverage',
                    'UNITY PLAYMODE    •    Native 1920 × 1080 crops    /    Percent of warning area covered    /    Rows show rear, side, front and opposite side')
        for j,name in enumerate(shots):
            x=14+j*220
            label(sheet,x+5,84,name,18)
            for i,angle in enumerate([0,90,180,270]):
                y=121+i*255
                path=out/'After'/f"mode.{key}-1920-{name.replace(' ','_')}-{angle//15}.png"
                frame=Image.open(path).convert('RGB').crop((193,192,407,406))
                sheet.paste(frame,(x,y))
                row=next(r for r in group if r['action']==name and int(r['yaw'])==angle)
                label(sheet,x+8,y+216,f"{angle}°    /    {float(row['areaPct']):.2f}%",16,'#8de5e0')
        save(sheet,'Warning-'+key)
