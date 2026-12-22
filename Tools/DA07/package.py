"""Assemble the offline DA07 kit and independently read back all content."""
from candidate import *
def sources():
    for p in (src/'README.md',root/'Docs/plan/Dervish-Implementation.md'):
        shutil.copyfile(p,out/p.name)
    files={}
    for folder in out.iterdir():
        if folder.name=='Lane' or folder.name.startswith('DA07-Review') or folder.name in ('inspect.jpg','SHA256SUMS.txt','pack.txt'):continue
        for p in (folder.rglob('*') if folder.is_dir() else [folder]):
            if not p.is_file() or '__pycache__' in p.parts:continue
            assert p.resolve().is_relative_to(out)
            files[p.relative_to(out).as_posix()]=p
    for p in src.iterdir():
        if p.is_file():files['Tools/DA07/'+p.name]=p
    for p in [stage.old/'DA04-Candidate.zip',stage.prior/'B-staging.zip',prior/'B-staging.zip',prior/'DA07-Prompt.txt',prior/'A/DA06-Motion.blend']:
        files['Inputs/'+p.relative_to(root/'Builds').as_posix()]=p
    for n in (out/'staged-diff.txt').read_text().splitlines():
        p=lane/n
        assert p.resolve().is_relative_to(lane)
        files['Staged/'+n]=p
    for n in ['Tests/PlayMode/DervishVisualTests.cs','Tests/PlayMode/DervishCampaignTests.cs']:
        files['Staged/'+(stage.art/n).as_posix()]=lane/stage.art/n
    for p in (root/'art/Dervish/Review').glob('DA07-*'):
        assert sha(p)==sha(out/'Gallery'/p.name[5:])
        files['art/Dervish/Review/'+p.name]=p
    for ref in re.findall(r'(?:src|href)="([^"]+)"',(out/'Review.html').read_text(encoding='utf8')):
        assert ref in files,ref
    for name in ['A/DA07-Motion.blend','B/A_Dervish.fbx','FinalMotion.xml','Persistence.xml','Campaign.xml','Panel.xml','After.xml','Ground/baked.gz','MotionBake/baked.gz','Live/baked.gz','Stops/baked.gz','Unity/baked.gz','failures.csv','decoding.csv','release.csv','README.md','Review.html']:
        assert files[name].stat().st_size>0
    return dict(sorted(files.items()))
path=out/'DA07-Review.zip'
manifest=out/'SHA256SUMS.txt'
def package():
    ready()
    files=sources()
    total=sum(p.stat().st_size for p in files.values())
    print(len(files),total,flush=True)
    space()
    assert shutil.disk_usage(out).free>total
    assert not path.exists()
    with manifest.open('w',encoding='utf8',newline='\n') as fp:
        for key,p in files.items():fp.write(sha(p)+'  '+key+'\n')
    files[manifest.name]=manifest
    with zipfile.ZipFile(path,'x',allowZip64=True) as z:
        for name,p in files.items():
            entry=zipfile.ZipInfo(name,(2026,1,1,0,0,0))
            if p.suffix.lower() not in ('.jpg','.png','.webp','.zip','.npz','.gz','.blend'):
                entry.compress_type=zipfile.ZIP_DEFLATED
            with z.open(entry,'w') as dest,p.open('rb') as source:
                shutil.copyfileobj(source,dest,1024*1024)
    space()
def check():
    with zipfile.ZipFile(path) as z:
        assert manifest.read_bytes()==z.read(manifest.name)
        rows=[line.split('  ',1) for line in z.read(manifest.name).decode().splitlines()]
        assert len(set(z.namelist()))==len(z.namelist())==1+len(rows)
        assert [n for h,n in rows]==z.namelist()[:-1]
        for h,n in rows:
            with z.open(n) as f:assert hashlib.file_digest(f,'sha256').hexdigest()==h,n
    digest=sha(path)
    path.with_suffix('.zip.sha256').write_text(digest+'  '+path.name+'\n')
    print('Verified',len(rows),'members plus manifest',path.stat().st_size,'bytes',digest)
if __name__=='__main__':
    if 'check' not in sys.argv:package()
    check()
