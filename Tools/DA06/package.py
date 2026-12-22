"""Bundle only DA06 outputs. Never include player JSON, the lane or generated caches."""
from stage import *
from PIL import Image
import csv
assert out.resolve()==out
partial='--partial' in sys.argv
if not partial:
    for k in ['After.xml','Probe.xml','Final.xml','Retest.xml','Live.xml','Closeout.xml','Persistence.xml',
              'StopDetail.xml','Live/extrema.csv','Unity/extrema.csv','Stops/extrema.csv',
              'Contacts/failures.csv','capture-match.csv','warning-summary.csv','staged-diff.txt']:
        assert (out/k).is_file(),k
files={}
for p in (p for d in out.iterdir() if d.name not in ('Lane','Blender') for p in (d.rglob('*') if d.is_dir() else [d])):
    rel=p.relative_to(out)
    if rel.parts[0] in ('Lane','Blender') or not p.is_file():continue
    if p.suffix=='.gz' and rel.parts[0] not in ('Live','Unity','Stops'):continue
    if p.suffix in ('.dll','.pdb','.rsp') or p.name in ('SHA256SUMS.txt','DA06-Review.zip','DA06-Partial.zip','verified.txt','partial-verified.txt'):continue
    files[rel.as_posix()]=p
for p in src.iterdir():
    if p.is_file():files['Tools/DA06/'+p.name]=p
for key in ('DA05/measure_motion.py','DA05/render.py','DA04/summary.py','DA04/baked_views.py','DA04/measure.py','DA04/DA04Audit.cs','DA04/Clearance.cs','DA05/motion.py','DA05/DA05MotionTests.cs','Blender/dervish_actions.py','Blender/dervish.py','Blender/dervish_bind.py','Blender/dervish_review.py'):
    files['Tools/'+key]=root/'Tools'/key
for n in ('DervishMotionTests.cs','DervishVisualTests.cs','DervishAnimatorTests.cs','DervishAnimatorView.cs','DervishCast.cs','DervishCombat.cs','DervishFlow.cs'):
    p=next((root/art).rglob(n))
    files['D13/'+n]=p
for n in (lane/art).rglob('DA06*.cs'):files['Fixtures/'+n.name]=n
for n in ('DervishBodyTests.cs','DervishAnimatorTests.cs','DervishMotionTests.cs'):
    files['Fixtures/'+n]=next((lane/art).rglob(n))
(out/'DA05').mkdir(exist_ok=True)
for p in (prior/'Gallery').glob('Unity-*.webp'):
    target=out/'DA05'/p.name
    shutil.copyfile(p,target)
    files['DA05/'+p.name]=target
for key in ['comparison.csv','pixels.csv','Unity/ground.csv','Unity/minima.csv','results.txt','B.ids','B.bones']:
    files['DA05/'+key]=prior/key
files['DA06-Prompt.txt']=prior.parent/'DA06-Prompt.txt'
files['Plan.md']=root/'Docs/plan/Dervish-Implementation.md'
index=out/'Review.html'
html="""<!doctype html><meta charset="utf-8"><title>DA06 • Motion review</title>
<style>body{background:#151923;color:#ecedf4;font:17px/1.6 Segoe UI,sans-serif;max-width:1160px;margin:36px auto;padding:0 20px}
a{color:#8edbdd}img{max-width:100%;display:block;margin:12px auto}summary{cursor:pointer}h2{margin-top:42px}
</style><h1>DA06 &nbsp; / &nbsp; Attack and cast review</h1>
<p>Pending approval • <a href="Report.md">Technical report</a> • <a href="results.txt">Tests</a> • <a href="release.csv">Release coordinates</a></p>"""
shutil.copyfile(src/'README.md',out/'Report.md')
files['Report.md']=out/'Report.md'
if partial:html+='<p>Incomplete verification. The staged camera run and the full EditMode suite are outstanding. D13 is the direct PlayMode control. InitialSweeps geometry predates the binding correction.</p>'
groups=[('Blender • simulated sequence',['Combo']),('Blender • isolated takes',['Strokes']+['Stroke'+str(i) for i in range(6)]),
        ('D13 • Unity PlayMode control',['D13']),('DA05 locomotion control',['DA05/Unity-jungle','DA05/Unity-sunscar'])]
if not partial:
    html+='<p><strong>Approval on hold.</strong> The rapid stop reaches −2.059 mm with either cast weight. See the <a href="Gallery/Phase.png">paired phase test</a>, <a href="Gallery/Contacts.png">contact sheet</a> and <a href="Contacts/failures.csv">failure log</a>. Twin A covers up to 54.50% of the warning in The Sunscar.</p>'
    groups.insert(0,('Unity PlayMode',['Unity-jungle','Unity-sunscar']))
for group,items in groups:
    html+='<h2>'+group+'</h2>'
    for item in items:
        stem=item if '/' in item else 'Gallery/'+item
        assert stem+'.webp' in files and stem+'Slow.webp' in files
        name=shots[int(item[-1])] if re.fullmatch('Stroke[0-5]',item) else item
        opened=' open' if item=='Unity-jungle' else ''
        html+=f'<details{opened}><summary>{name} &nbsp; <a href="{stem}.webp">1×</a> &nbsp; <a href="{stem}Slow.webp">Quarter speed</a></summary><img loading="lazy" src="{stem}.webp"></details>'
if 'Gallery/Retarget.webp' in files:
    html+='<h2>PlayMode geometry projection</h2><a href="Gallery/RetargetSlow.webp">Quarter speed</a><img loading="lazy" src="Gallery/Retarget.webp">'
html+='<h2>Review sheets</h2>'
for n in sorted(files,key=lambda s:('Initial' in s,s)):
    if n.startswith('Gallery/') and n.endswith('.png'):html+=f'<a href="{n}">{n}</a><img loading="lazy" src="{n}">'
for link in re.findall(r'(?:src|href)="([^"]+)"',html):assert link in files,link
index.write_text(html,encoding='utf8')
files['Review.html']=index
counts=[0,0]
for key,p in files.items():
    if p.suffix not in ('.png','.jpg','.webp'):continue
    with Image.open(p) as im:
        for i in range(im.n_frames):
            im.seek(i)
            im.load()
            counts[1]+=1
        counts[0]+=1
print('decoded',counts,flush=True)
manifest=out/'SHA256SUMS.txt'
manifest.write_text(''.join(f'{sha(p)}  {key}\n' for key,p in sorted(files.items())),newline='\n')
files[manifest.name]=manifest
target=out/('DA06-Partial.zip' if partial else 'DA06-Review.zip')
assert not target.exists()
target.touch(exist_ok=False)
# NTFS otherwise reserves a second copy during sequential writes on compressed volumes.
if os.name=='nt' and target.stat().st_file_attributes & 0x800:
    subprocess.run(['compact.exe','/U',str(target)],check=True)
    assert not target.stat().st_file_attributes & 0x800
with zipfile.ZipFile(target,'w',zipfile.ZIP_DEFLATED,compresslevel=5) as z:
    for key,p in sorted(files.items()):
        z.write(p,key,compress_type=zipfile.ZIP_STORED if p.suffix in ('.gz','.webp','.png','.npz','.zip','.blend') else zipfile.ZIP_DEFLATED)
with zipfile.ZipFile(target) as z:
    assert set(z.namelist())==set(files)
    for line in z.read(manifest.name).decode().splitlines():
        h,key=line.split('  ',1)
        with z.open(key) as f:assert hashlib.file_digest(f,'sha256').hexdigest()==h,key
info=f'{len(files)} members, {counts[0]} media, {counts[1]} decoded frames, {target.stat().st_size} bytes, SHA-256 {sha(target)}'
(out/('partial-verified.txt' if partial else 'verified.txt')).write_text(info)
print(info)
