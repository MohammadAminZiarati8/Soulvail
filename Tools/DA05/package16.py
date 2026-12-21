"""Create the self-contained motion gate review with raw captured data and verified members."""
from stage import out,old,src,root,art,lane,wide,sha
from pathlib import Path
import zipfile,hashlib,re,shutil
assert wide and not (lane/'Temp/UnityLockfile').exists()
prior=out.parent
items={}
def include(key,p):
    assert key not in items and p.is_file() and '..' not in key
    items[key]=p
for p in (src).glob('*'):
    if p.is_file():include('Tools/DA05/'+p.name,p)
for name in ['Blender/dervish_actions.py','Blender/dervish.py','Blender/dervish_bind.py','Blender/dervish_review.py',
             'DA04/prepare.py','DA04/measure.py','DA04/summary.py','DA04/Clearance.cs','DA04/DA04Audit.cs','DA04/baked_views.py']:
    include('Tools/'+name,root/'Tools'/name)
for key in ['A/DA04-Rig.blend','A/poses.json','A/bones.json','B.bones','B.ids','B.body','B.fan','surfaces.txt','D13.ids','SHA256SUMS.txt','DA04-Candidate.zip','Final.xml','Final.utc']:
    include('DA04/'+key,old/key)
for key in ['A/roundtrip.json','A/reach.csv','B-staging.zip','B.ids','B.txt','B.body','B.fan','B.bones','D13.ids','D13.txt',
            'Reference.xml','Reference.utc','Reference-support.csv','Probe.xml','Probe.utc','Probe-support.csv','Before.xml','Before.utc','Final.xml','Final.utc','pixels.csv','results.txt','first-floor.csv','first-minima.csv']:
    include('Previous/'+key,prior/key)
for key in ['Before','After']:
    for p in (prior/key).iterdir():include('Previous/'+key+'/'+p.name,p)
for key in ['Peace','Guard','Grips','SupportSlow','Match','Phase1','Phase2']:
    name=key+('.png' if key.startswith('Phase') else '.webp')
    target=out/'Gallery'/('Previous-'+name)
    shutil.copyfile(prior/'Gallery'/name,target)
for key in ['Editor/DA05Audit.cs','Tests/Game/Views/DervishAnimatorTests.cs','Tests/Game/Art/DervishBodyTests.cs',
            'Tests/Game/Views/DA05MotionTests.cs','Tests/PlayMode/DA05PlayTests.cs']:
    include('Staged/'+key,lane/art/key)
for p in (root/'art/Dervish/Review').glob('DA05-*.png'):
    include(p.relative_to(root).as_posix(),p)
for key in ['A','B','After','Gallery','Unity','UnityWorst']:
    for p in (out/key).iterdir():include(key+'/'+p.name,p)
for p in out.iterdir():
    if p.is_file() and p.suffix in ('.xml','.utc','.log','.csv','.ids','.txt','.bones','.fan','.body','.diff','.bin') and p.name not in ['package.txt','SHA256SUMS.txt']:
        include(p.name,p)
for key in ['A-staging.zip','B-staging.zip']:include(key,out/key)
page="""<!doctype html><html lang="en"><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1">
<title>DA05 · Motion review · 16 directions</title><style>
body{max-width:1070px;margin:auto;padding:3vw;background:#191a25;color:#faf3ea;font:18px/1.5 system-ui}
a{color:#ffb5ab} img{width:100%;display:block;margin:1em auto} strong{color:#82e0d4}
h1{font-size:clamp(34px,6vw,65px);margin:.2em 0}section{margin-bottom:3em}h2{border-top:1px solid #625663;padding-top:.7em}
</style><main><strong>SOULVAIL　/　DA05　/　MOTION APPROVAL</strong><h1>Sixteen directions</h1>
<p>All 512 support windows passed. Peak drift fell from 12.372 to 2.818 mm. Awaiting motion approval. D13 remains live.</p>
<p><a href="Technical.md">Report</a> · <a href="comparison.csv">Paired results</a> · <a href="Unity/minima.csv">Surface gaps</a> · <a href="A/DA05-Motion.blend">Scene</a> · <a href="B-staging.zip">Staged delta</a> · <a href="results.txt">Tests</a> · <a href="pixels.csv">Warnings</a></p>"""
sections=[('Comparison','Jungle • three versions in sync'),('Sixteen','All directions • baked Unity geometry'),
          ('Support','Measured drift • matched headings'),('Unity-sunscar','The Sunscar'),('Unity-jungle','Jungle'),
          ('Phases','New bearings • stride phases'),('Unity-Extrema','Smallest gaps • measured geometry')]
sections+=[('Unity-'+g+'-'+str(w),g.title()+' / '+str(w)) for w in [1280,1920,2340] for g in ['Lineup','jungle','sunscar']]
sections+=[('Previous-'+key,'Prior eight-way review • '+title) for key,title in [('Peace','idle'),('Guard','guard'),('Grips','grips'),('SupportSlow','side view, quarter speed'),('Match','matched stride'),('Phase1','phases I'),('Phase2','phases II')]]
for key,title in sections:
    stem='Gallery/'+key
    path=stem+('.webp' if stem+'.webp' in items else '.png')
    page+=f'<section><h2>{title}</h2><a href="{path}"><img alt="{title}" src="{path}"></a>'
    if stem+'Slow.webp' in items:page+=f'<a href="{stem}Slow.webp">Quarter speed</a>'
    page+='</section>'
page+='</main></html>'
(out/'Review.html').write_text(page,encoding='utf-8')
shutil.copyfile(src/'Sixteen.md',out/'Technical.md')
for key in ['Technical.md','Review.html']:include(key,out/key)
for key in re.findall('(?:src|href)="([^"]+)"',page)+re.findall(r'\]\(([^)#]+)',(out/'Technical.md').read_text(encoding='utf-8')):
    assert key in items and (out/key).is_file(),key
manifest=out/'SHA256SUMS.txt'
manifest.write_text(''.join(f'{sha(p)}  {k}\n' for k,p in sorted(items.items())),encoding='utf-8')
include(manifest.name,manifest)
target=out/'DA05-16-Review.zip'
with zipfile.ZipFile(target,'w',zipfile.ZIP_DEFLATED,compresslevel=1) as z:
    for k,p in sorted(items.items()):
        z.write(p,k,compress_type=zipfile.ZIP_STORED if p.suffix in ('.png','.webp','.zip','.blend') else zipfile.ZIP_DEFLATED)
with zipfile.ZipFile(target) as z:
    assert len(items)==len(z.namelist())
    for k,p in items.items():
        with z.open(k) as f:assert sha(p)==hashlib.file_digest(f,'sha256').hexdigest()
print(len(items),target.stat().st_size,sha(target))

