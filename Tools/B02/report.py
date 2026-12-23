"""Preserve timestamped suite results and compare matching Editor draw counters."""
from analyze import *
import re

def draws():
    rows=[]
    for f,tag in [(prior/'DA09Profile.xml','DA09-DX12'),(out/'Control11.xml','DA10-DX11'),(out/'Draws11.xml','B02-DX11')]:
        if not f.exists():continue
        for case in ET.parse(f).iter('test-case'):
            lines=case.findtext('output','').splitlines()
            for l in lines:
                if not l.startswith('ENV '):continue
                key=l.split()[1]
                row=[tag,key,*map(int,re.search(r'renderers=(\d+) materials=(\d+)',l).groups())]
                for field in ('editorDraws','editorTris'):
                    values=next(s.split(' ')[-1] for s in lines if s.startswith('DATA '+key+' '+field+' '))
                    counts=np.array(list(map(int,values.rstrip(',').split(','))))
                    row.extend([len(counts),np.median(counts),np.percentile(counts,95)])
                rows.append(row)
    table('draws',['build','sample','renderers','materials','samples','medianDraws','p95Draws','samples','medianTris','p95Tris'],rows)
    for row in rows:
        print(','.join(map(str,row)))

def failures():
    tests()
    def cases(p):
        return {t.get('fullname'):(t.get('result'),t.get('label')) for t in ET.parse(p).iter('test-case')}
    lines=['# B02 Unity test ledger','','All times are UTC. Each XML file is under `Builds/B02/`. [Case names and messages](nonpass.csv) include skips and all attempts.','','| Suite | Start | End | Total | Passed | Failed | Inconclusive | Skipped |','|---|---|---|---:|---:|---:|---:|---:|']
    runs=list(csv.DictReader((res/'runs.csv').open()))
    for item in sorted((out/'TemplePilot').glob('*.xml')):
        r=ET.parse(item).getroot()
        runs.append(dict(job='TemplePilot/'+item.stem,start=r.get('start-time'),end=r.get('end-time'),
                         **{k:r.get(k) for k in ('total','passed','failed','inconclusive','skipped')}))
        for t in r.iter('test-case'):
            if t.get('result')!='Passed':
                with (res/'nonpass.csv').open('a',newline='',encoding='utf8') as f:
                    csv.writer(f).writerow(['TemplePilot/'+item.stem,t.get('fullname'),t.get('result'),t.get('label'),t.findtext('failure/message') or t.findtext('reason/message')])
    for r in sorted(runs,key=lambda r:r['start']):
        lines.append('| '+' | '.join(r[k] for k in ['job','start','end','total','passed','failed','inconclusive','skipped'])+' |')
    for tag in ['Edit','FinalEdit','Focus','ProfileIO','FocusAgain','ReplayIntegrated','LiveIntegrated','Play']:
        if not (out/(tag+'.xml')).exists():continue
        ref=prior/((tag if tag.endswith('Integrated') else 'DA09'+('Focus' if tag in ('ProfileIO','FocusAgain') else tag.replace('Final','')))+'.xml')
        baseline=cases(ref)
        vals=cases(out/(tag+'.xml'))
        lines.extend(['','## '+tag,''])
        for k,r in vals.items():
            if r[0] in ('Failed','Inconclusive'):
                lines.append('- `'+k+'` · '+r[0]+' · '+('same as '+ref.name if baseline.get(k)==r else 'different from '+ref.name))
        if not any(r[0] in ('Failed','Inconclusive') for r in vals.values()):lines.append('No failures or inconclusive results.')
    (res/'Tests.md').write_text('\n'.join(lines)+'\n',encoding='utf8')

if __name__=='__main__':
    failures()
    if (out/'Draws11.xml').exists():draws()
