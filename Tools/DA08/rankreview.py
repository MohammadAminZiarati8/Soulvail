"""Compare every Core field, pose, release and contact. Separate locomotion phase."""
from pathlib import Path
import collections,csv,hashlib,itertools,json,sys,contextlib

out=Path(__file__).resolve().parents[2]/'Builds/DA08'
assert __debug__ and out.resolve()==out
tags=sys.argv[1:] or ['EffectsRanksD13','EffectsRanksDA07','EffectsRanks']
assert all(n.isalnum() for n in tags)
target=out/('Ranks-'+tags[-1]+'.json')
sessions=set()
maximum=0
same=0
counts=collections.Counter()
sources=collections.Counter()
skews=[collections.Counter() for _ in tags]
examples=[{} for _ in tags]
phase=[0.0]*len(tags)
releases=set()
starts=set()
cases={}
hist=collections.Counter()
with contextlib.ExitStack() as stack:
    readers=[csv.reader(stack.enter_context((out/(t+'-ranks.csv')).open())) for t in tags]
    header=next(readers[0])
    assert all(next(reader)==header for reader in readers[1:])
    for index,records in enumerate(itertools.zip_longest(*readers)):
        first=records[0]
        assert all(r and len(r)==len(header) for r in records),index
        k,e,time=first[:3]
        sessions.add(k)
        counts[e.split('-')[0]]+=1
        maximum=max(maximum,int(first[21]))
        if e=='release':
            releases.add((k,time))
            sources[first[5]]+=1
        if e=='start':
            starts.add((k,time))
        if e=='pose':
            if first[23]=='True':
                assert float(first[24])<=.25001
                hist['protected']+=1
            if float(first[25])>0:
                hist['barrier']+=1
            if float(first[24])>.251:
                hist['vulnerable']+=1
        if e=='end':
            assert k not in cases and first[21:23]==['0','0']
            cases[k]=first[18:21]
        for j,r in enumerate(records[1:],1):
            if first==r:
                continue
            assert first[:2]==r[:2],(index,first[:2],r[:2])
            phase[j]=max(phase[j],abs(float(first[-1])-float(r[-1])))
            if first[:-1]==r[:-1]:
                continue
            for col,(a,b) in enumerate(zip(first[:-1],r[:-1])):
                if a!=b:
                    skews[j][header[col]]+=1
                    examples[j].setdefault(header[col],[index,k,e,a,b])
summary=dict(tags=tags,cases=len(sessions),events=counts,sources=sources,simultaneous=len(releases & starts),
             observations=hist,peak=maximum,differences=skews,examples=examples,phaseDifference=phase)
print(summary)
assert len(sessions)==len(cases)==384 and counts['cast']==counts['cut']==192
summary['caseTotals']=cases
target.write_text(json.dumps(summary,indent=2))
assert not any(skews)
