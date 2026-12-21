"""Audit the approved DA05 direction experiment against the preserved eight-way run."""
from stage import out,old,root,lane,art,sha,wide
from expand import bearings
from results import read,compare
import csv, json, zipfile, re
assert wide
base=out.parent
def table(path):
    with path.open() as f:return list(csv.DictReader(f))
def lines(path):
    return path.read_text(encoding='utf-8-sig').splitlines()
def audit():
    for name in ['ids','bones','body','fan','txt']:
        a=out/('A.'+name)
        assert sha(a)==sha(out/('B.'+name)),name
        if (out/'Verify.ids').exists():assert sha(a)==sha(out/('Verify.'+name)),name
        if name in ['bones','body','fan']:assert sha(a)==sha(old/('B.'+name))==sha(base/('B.'+name))
        print(name,sha(a))
    for name in ['A_Dervish.fbx','reach.csv','roundtrip.json']:
        assert sha(out/'A'/name)==sha(out/'B'/name)
        print(name,sha(out/'A'/name))
    reach=table(out/'A/reach.csv')
    assert all(float(r['margin'])>0 for r in reach)
    print('Minimum reach reserve',min(reach,key=lambda r:float(r['margin'])))
    assert table(base/'A/reach.csv')==[r for r in reach if not r['clip'].startswith('Run Bearing')]
    fbx=json.loads((out/'A/roundtrip.json').read_text())
    for k,v in json.loads((base/'A/roundtrip.json').read_text()).items():assert fbx[k]==v
    orig=set(lines(base/'B.ids'))
    current=set(lines(out/'B.ids'))
    preview=lambda s:'AnimationClip __preview__' in s
    added={r for r in current-orig if not preview(r)}
    assert len(added)==8 and all(map(preview,orig-current))
    for name,_,_,_,fid in bearings():
        assert any(row.endswith(' '+str(fid)+' AnimationClip '+name) for row in added)
    print('Old, new, common IDs',len(orig),len(current),len(orig&current))
    for row in sorted(added):print('New',row)
    previous=lines(base/'B.txt')
    details=lines(out/'B.txt')
    assert [s for s in details if s.startswith(('Mask ','Layer ','Dep ','T '))]==[s for s in previous if s.startswith(('Mask ','Layer ','Dep ','T '))]
    takes=[s[5:].rsplit(' ',3) for s in details if s.startswith('Take ')]
    assert len(takes)==17 and {t[0] for t in takes}==set(fbx)
    def curves(doc,name):
        prefix='Curve '+name+' '
        return {s[len(prefix):] for s in doc if s.startswith(prefix)}
    for name,seconds,loop,fps in takes:
        assert loop=='True' and float(fps)==60 and abs(float(seconds)*60-fbx[name][0])<.001
        paths=curves(details,name)
        assert paths==curves(previous,'Running_A' if name.startswith('Run Bearing') else name) and len(paths)==401
        print(name,seconds,loop,fps,len(paths))
    with zipfile.ZipFile(base/'B-staging.zip') as before,zipfile.ZipFile(out/'B-staging.zip') as after:
        for path in before.namelist():
            if path.endswith('.controller'):
                a,b=[z.read(path).decode() for z in [before,after]]
                i=a.index('  m_BlendParameter: MoveX')
                assert b.startswith(a[:i]) and b.endswith(a[i:])
            if path.endswith('.fbx.meta'):
                a,b=[z.read(path).decode() for z in [before,after]]
                assert re.sub(r'    - serializedVersion: 16\n      name: Run Bearing .*?      additiveReferencePoseFrame: 0\n','',b,flags=re.S)==a
    for p in (root/art/'Animation/Masks').glob('*Dervish*.mask'):assert sha(p)==sha(lane/p.relative_to(root))
def windows(folder,key):
    rows=table(folder/(key+'-support.csv'))
    data={}
    for i in range(0,len(rows),21):
        group=rows[i:i+21]
        row=max(group,key=lambda v:float(v['drift']))
        sid=int(row['side'])
        k=(float(row['speed']),float(row['bearing']),'lr'[sid])
        assert k not in data and [int(r['index']) for r in group]==list(range(21))
        delta=max(abs(float(v['phase'])-(.95 if sid==0 else .45)-int(v['index'])*.005) for v in group)
        hits=[int(v['index']) for v in group if float(v['drift'])>=.006]
        data[k]=[float(row['drift'])*1000,int(row['index']),float(row['time']),float(row['phase']),delta,min(hits,default=''),max(hits,default='')]
    return data
def stats():
    oldrun=windows(base,'Probe')
    if (out/'Eight.xml').exists():
        control=read(out,'Eight')
        assert len(control)==1 and list(control.values())[0][0]=='Failed'
        matched=windows(out,'Eight')
        assert len(matched)==512
        print('Matched control',len(matched),'failures',sum(v[0]>=6 for v in matched.values()),'worst',max(matched.items(),key=lambda item:item[1][0]))
        print('Maximum difference to previous eight-way sample',max(abs(v[0]-matched[k][0]) for k,v in oldrun.items()))
        oldrun=matched
    current=windows(out,'Probe')
    assert len(current)==512
    print('Max phase deviation',max(a[4] for a in current.values()))
    if (out/'Final-support.csv').exists():assert current==windows(out,'Final')
    with (out/'comparison.csv').open('w',newline='') as fp:
        w=csv.writer(fp)
        w.writerow('speed bearing side maxMM sample elapsed phase maxPhaseError firstFail lastFail priorMM'.split())
        for k,r in current.items():w.writerow([*k,*r,oldrun.get(k,[''])[0]])
    for tag,group in [('old principal',lambda a:a%45==0),('added',lambda a:a%45==22.5),('midpoint',lambda a:a%22.5==11.25),('interior',lambda a:a%11.25!=0),('all',lambda a:True)]:
        subset={k:v for k,v in current.items() if group(k[1])}
        print(tag,len(subset),'failures',sum(v[0]>=6 for v in subset.values()),'worst',max(subset.items(),key=lambda item:item[1][0]))
        if tag=='all':
            for speed in [3.1,3.41]:
                for foot in 'lr':
                    print(max(((k,v) for k,v in subset.items() if k[0]==speed and k[2]==foot),key=lambda item:item[1][0]))
    assert max(r[0] for r in current.values())<6
if __name__=='__main__':
    audit()
    compare()
    stats()

