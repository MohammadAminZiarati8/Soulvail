"""Package available evidence and verify every archived member against its source."""
from stage import old,out,src,root,sha,art,lane
import hashlib,zipfile,html,re,shutil
report=(src/'README.md').read_text(encoding='utf-8')
def rewrite(m):
    p=(src/m[1]).resolve()
    assert p.is_file()
    return ']('+p.relative_to(root).as_posix()+')'
(out/'Technical.md').write_text(re.sub(r'\]\(([^)#]+)\)',rewrite,report),encoding='utf-8')
items={'Technical.md':out/'Technical.md','DA04-Candidate.zip':old/'DA04-Candidate.zip'}
for p in (root/'art/Dervish/Review').glob('DA05-*.png'):
    items[p.relative_to(root).as_posix()]=p
for folder in ['Before','After','Unity','UnityWorst','Initial']:
    for p in (out/folder).iterdir():
        if p.is_file():items[p.relative_to(out).as_posix()]=p
for name in ['D13','A','B','Before','After','Control','Reference','Probe','Focus','Focus62','Final','Verify']:
    for suffix in ['xml','log','utc','ids','bones','body','fan','txt']:
        p=out/(name+'.'+suffix)
        if p.is_file():items[p.name]=p
    for p in out.glob(name+'-support.csv'):items[p.name]=p
for name in ['support-unity.csv','samples.csv','pixels.csv','results.txt','extrema.txt','geometry.log','grounds.txt',
             'baked.bin','format.log','B-staging.zip','preview.log','boards.log','media.txt','UnityWorst.log',
             'verified.txt','Ranger.prefab.diff','TimeManager.asset.diff','unity-reserialization.txt']:
    items[name]=out/name
for folder,pattern in [('A','*'),('B','*.json'),('Gallery','*.png'),('Gallery','*.webp'),('Blender','*.csv'),('Worst','*.png')]:
    for p in (out/folder).glob(pattern):
        items[p.relative_to(out).as_posix()]=p
for p in src.iterdir():
    if p.is_file():items['Tools/DA05/'+p.name]=p
for name in ['A-staging.zip','roundtrip.log','checks.txt','measure.log','first-minima.csv','first-floor.csv',
             'staged-diff.txt','support-blender.csv','support-worst.csv','alternative.csv','palette.csv','palette.bin',
             'buildA.log','buildB.log','scope.txt']:
    items[name]=out/name
for name in ['Blender/dervish_actions.py','Blender/dervish.py','Blender/dervish_bind.py','Blender/dervish_review.py',
             'DA04/prepare.py','DA04/measure.py','DA04/summary.py','DA04/Clearance.cs','DA04/DA04Audit.cs','DA04/baked_views.py']:
    items['Tools/'+name]=root/'Tools'/name
for key in ['A/DA04-Rig.blend','A/poses.json','A/bones.json','B.bones','B.ids','B.body','B.fan','surfaces.txt','D13.ids','SHA256SUMS.txt']:
    items['DA04/'+key]=old/key
for p in ['Editor/DA05Audit.cs','Tests/Game/Views/DervishAnimatorTests.cs','Tests/Game/Art/DervishBodyTests.cs']:
    items['Staged/'+p]=lane/art/p
items['Blender/Clearance.cs']=out/'Blender/Clearance.cs'
for url in re.findall(r'\]\(([^)#]+)',(src/'README.md').read_text()):
    assert (src/url).is_file(),url
page="""<!doctype html><html lang="en"><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1">
<title>DA05 · Motion review</title><style>
body{max-width:1070px;margin:auto;padding:3vw;background:#191a25;color:#faf3ea;font:18px/1.5 system-ui}
a{color:#ffb5ab} img{width:100%;display:block;margin:1em auto} strong{color:#82e0d4}
h1{font-size:clamp(34px,6vw,65px);margin:.2em 0}section{margin-bottom:3em}h2{border-top:1px solid #625663;padding-top:.7em}
</style><main><strong>SOULVAIL　/　DA05　/　UNITY + BLENDER</strong><h1>Motion review</h1>
<p>Approval on hold. Unity recorded at most 1.655 mm of drift on the eight principal bearings. Halfway blends reached 12.372 mm against a 6 mm limit. D13 remains live.</p>
<p><a href="Technical.md">Report</a> · <a href="support-unity.csv">Support</a> · <a href="Unity/minima.csv">Surface gaps</a> · <a href="A/DA05-Motion.blend">Scene</a> · <a href="A-staging.zip">Staging only</a> · <a href="results.txt">Tests</a> · <a href="pixels.csv">Warnings</a></p>"""
for key,title in [('Unity-jungle','Jungle'),('Unity-sunscar','The Sunscar'),('Match','Synchronized control'),('Bearings','Eight bearings'),('Transitions','Guard and steering study'),
                  ('Support','Side view'),('Peace','Peaceful idle'),('Guard','Combat idle'),('Grips','Left and right grip'),
                  ('Support-traces','Technical diagram'),('Start','Fast start at 120 Hz'),('Unity-Extrema','Unity mesh extrema'),('Extrema','Blender extrema'),('Phase1','Phase comparison I'),('Phase2','Phase comparison II')]+[('Unity-'+g+'-'+str(w),g.title()+' / '+str(w)) for w in [1280,1920,2340] for g in ['Lineup','jungle','sunscar']]:
    stem='Gallery/'+key
    path=stem+('.webp' if stem+'.webp' in items else '.png')
    page+=f'<section><h2>{title}</h2><a href="{path}"><img alt="{title}" src="{path}"></a>'
    if stem+'Slow.webp' in items:page+=f'<a href="{stem}Slow.webp">Quarter speed</a>'
    page+='</section>'
page+='</main></html>'
for p in re.findall('(?:src|href)="([^"]+)"',page):assert p in items
(out/'Review.html').write_text(page,encoding='utf-8')
items['Review.html']=out/'Review.html'
manifest=out/'SHA256SUMS.txt'
manifest.write_text(''.join(f'{sha(p)}  {k}\n' for k,p in sorted(items.items())))
items[manifest.name]=manifest
target=out/'DA05-Review.zip'
with zipfile.ZipFile(target,'w',zipfile.ZIP_DEFLATED,compresslevel=2) as z:
    for k,p in sorted(items.items()):
        z.write(p,k,compress_type=zipfile.ZIP_STORED if p.suffix in ('.png','.webp','.zip') else zipfile.ZIP_DEFLATED)
with zipfile.ZipFile(target) as z:
    for k,p in items.items():
        with z.open(k) as f:assert sha(p)==hashlib.file_digest(f,'sha256').hexdigest()
print(len(items),target.stat().st_size,sha(target))
