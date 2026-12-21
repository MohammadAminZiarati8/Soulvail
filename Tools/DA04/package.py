"""Assemble the local review after stage Check, acceptance and visual inspection."""
import hashlib
import html
import re
import shutil
import zipfile
from pathlib import Path
from PIL import Image
from measure import OUT, digest

ROOT=OUT.parents[1]
ASSETS=ROOT/'Assets/_Project'
ART=ROOT/'art/Dervish/Review'
assets=['Art/Characters/Dervish/Dervish.fbx','Art/Characters/Dervish/WarFan.fbx',
        'Art/Characters/Textures/T_Dervish_Albedo.png','Materials/Characters/M_Dervish.mat',
        'Prefabs/Characters/Dervish.prefab']
diff=(OUT/'staged-diff.txt').read_text()
staged={p.replace('\\','/'):h.lower() for h,p in re.findall(r'([A-F0-9]{64}) (Assets\\.+?) +=>',diff)}
expected={'Assets/_Project/'+p for p in assets if not p.endswith('.mat')}
expected.add('Assets/_Project/Tests/Game/Art/DervishBodyTests.cs')
for file in Path(__file__).parent.glob('DA04*.cs'):
    sub='Tests/PlayMode/' if 'Play' in file.name else 'Editor/'
    name='Assets/_Project/'+sub+file.name
    expected.update([name,name+'.meta'])
    assert staged[name]==digest(file)
assert set(staged)==expected and diff.count('=>')==len(expected) and diff.count('<=')==5
candidate=OUT/'DA04-Candidate.zip'
with zipfile.ZipFile(candidate,'w',zipfile.ZIP_DEFLATED) as z:
    for asset in assets:
        path=ASSETS/asset
        copy=OUT/'A'/path.name
        target=path.relative_to(ROOT).as_posix()
        assert digest(copy)==staged.get(target,digest(path))
        z.write(copy,target)
        z.write(str(path)+'.meta',target+'.meta')
with zipfile.ZipFile(candidate) as z:
    assert z.testzip() is None and len(z.namelist())==10

gallery=OUT/'Gallery'
gallery.mkdir(exist_ok=True)
boards=[
    ('Model and bind',['Overview','Binding','Silhouettes','Rig','Joints']),
    ('Equipment',['Grip-l','Grip-r','FanWind','Controls']),
    ('Temporary poses · Blender from Unity BakeMesh',['Poses','Running','Limits','Solutions','Clearance']),
    ('Unity studio and Heroes',['Studio','Profiles','Capsule','Heroes']),
    ('Unity PlayMode · Jungle and The Sunscar',['Native-1280','Headings-1280','Native-1920','Headings-1920','Native-2340','Headings-2340','FullFrames'])]
names=['DA04-'+k+'.png' for _,keys in boards for k in keys]
assert sorted(names)==sorted(p.name for p in ART.glob('DA04-*.png'))
for name in names:
    shutil.copyfile(ART/name,gallery/name)
shutil.copyfile(Path(__file__).with_name('README.md'),OUT/'Technical.md')
reports=[('A/DA04-Rig.blend','Blender source'),('DA04-Candidate.zip','Five assets + metadata'),
         ('Technical.md','Technical report'),('measured.txt','Build hashes and geometry'),
         ('acceptance.txt','Tests and failures'),('B.ids','Unity identities'),('B.bones','Bind matrices'),
         ('minima.csv','Minimum gaps'),('clearance.csv','All pairs'),('floor.csv','Floor contacts'),
         ('pixels.csv','Warning coverage'),('staged-diff.txt','Staging changes')]
def link(path,label):
    return f'<a href="{path}">{html.escape(label)}</a>'
page="""<!doctype html><html lang="en"><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1">
<title>Soulvail · DA04 review</title>
<style>
*{box-sizing:border-box}body{margin:auto;max-width:1280px;padding:3vw;background:#191820;color:#fff4e0;font:17px/1.5 system-ui}
a{color:#ffd2be;text-underline-offset:.2em}h1{font-size:clamp(34px,6vw,72px);line-height:1.04;margin:.4em 0}
h2{border-top:1px solid #625663;padding-top:1em;margin-top:2em}p{max-width:76ch}strong{color:#f9bda8}
nav,.gallery{display:grid;grid-template-columns:repeat(auto-fit,minmax(min(100%,255px),1fr));gap:14px}
nav a,.gallery a{padding:10px;background:#282530;border-radius:6px}img{display:block;width:100%;margin-bottom:10px}
.gallery img{object-fit:contain;height:280px;background:#211f2a}details{margin-top:22px}summary{cursor:pointer;color:#ffc8ae}
</style><main><strong>SOULVAIL　 /　 DA04　 /　 21 DEC 2026</strong>
<h1>Dervish rig review</h1>
<p>Base model awaiting approval · Live D13 unchanged · Static staging assets only</p>
<a href="Gallery/DA04-Overview.png"><img alt="Matched carry and Unity import" src="Gallery/DA04-Overview.png"></a>
<p>40 transforms · 9,786 skinned vertices · 10,968 equipped triangles · 1,376 pose samples</p>
<p>Review the larger warning overlap and toe crop at the existing scales. Preserve neutral weapon slots. The raw run and extreme bends include failed controls. The 22 old takes are incompatible with stock-length playback.</p>
<p>143 Dervish tests passed. Full EditMode has 19 existing failures and one inconclusive. The two PlayMode ground tests passed on both models.</p><nav>"""
page+=''.join(link(path,label) for path,label in reports)+'</nav>'
for heading,keys in boards:
    page+='<h2>'+heading+'</h2><section class="gallery">'
    for key in keys:
        src='Gallery/DA04-'+key+'.png'
        page+=f'<a href="{src}"><img loading="lazy" alt="{key}" src="{src}">{key.replace("-"," ")}</a>'
    page+='</section>'
page+='<h2>Full resolution</h2>'
for folder in ['After','Before','ReviewStudio','BaselineStudio','A','Baked']:
    page+='<details><summary>'+folder+'</summary><nav>'
    page+=''.join(link(folder+'/'+p.name,p.name) for p in sorted((OUT/folder).glob('*.png')))
    page+='</nav></details>'
page+='</main></html>'
(OUT/'Review.html').write_text(page,encoding='utf8')
files={}
for folder in ['A','B','Baked','ReviewStudio','BaselineStudio','After','Before','Gallery']:
    for path in (OUT/folder).iterdir():
        if path.is_file() and path.suffix not in ['.blend1','.tmp'] and (folder!='Gallery' or path.name in names):
            files[path.relative_to(OUT).as_posix()]=path
for stem in ['D04','D13','A','B']:
    for ext in ['ids','bones','body','fan','txt','utc']:
        name=stem+'.'+ext
        files[name]=OUT/name
for stem in ['Before','After','Final','focus']:
    for ext in ['xml','utc']:
        name=stem+'.'+ext
        files[name]=OUT/name
for name in ['Review.html','DA04-Candidate.zip','Technical.md','acceptance.txt','measured.txt','checks.txt',
             'minima.csv','samples.csv','clearance.csv','pixels.csv','floor.csv','probe.tsv','surfaces.txt',
             'staged-diff.txt','baked.bin']:
    files[name]=OUT/name
for path in (OUT/'Trial').glob('*.diff'):
    files['Incidental/'+path.name]=path
for path in [*Path(__file__).parent.glob('*.*'),*(ROOT/'Tools/Blender').glob('dervish*.py')]:
    if path.suffix in ['.cs','.ps1','.md','.py'] and path.name!='dervish_actions.py':
        files[path.resolve().relative_to(ROOT).as_posix()]=path
files['DA03/metrics.json']=OUT.parent/'DA03/metrics.json'
files['DA03/edit.xml']=OUT.parent/'DA03/edit.xml'
assert set(re.findall(r'(?:href|src)="([^"]+)"',page))<=set(files)
for path in files.values():
    if path.suffix=='.png':
        with Image.open(path) as im:im.verify()
        with Image.open(path) as im:im.load()
manifest=''.join(digest(path)+'  '+name+'\n' for name,path in sorted(files.items()))
(OUT/'SHA256SUMS.txt').write_text(manifest,encoding='utf8')
archive=OUT/'DA04-Review.zip'
with zipfile.ZipFile(archive,'w',zipfile.ZIP_DEFLATED,compresslevel=2) as z:
    for name,path in sorted(files.items()):
        z.write(path,name,compress_type=zipfile.ZIP_STORED if path.suffix in ['.zip','.png','.blend'] else zipfile.ZIP_DEFLATED)
    z.write(OUT/'SHA256SUMS.txt','SHA256SUMS.txt')
with zipfile.ZipFile(archive) as z:
    assert z.testzip() is None
    print(len(z.namelist()),'verified entries',len(names),'boards')
for path in [candidate,archive]:
    with path.open('rb') as f:print(path.name,path.stat().st_size,hashlib.file_digest(f,'sha256').hexdigest())

