"""Read back every archived byte and compare the external evidence inventory in place."""
from lane import *
from integrity import git

target=out/'B02-Review.zip'
manifest=out/'SHA256SUMS.txt'
receipt=out/'readback.json'
digest=out/'B02-Review.sha256'

def members():
    for name in read('runtime.json'):
        yield root/name
    yield from src.glob('*.py')
    yield root/'Tools/Blender/bladedancer.py'
    yield root/'Docs/plan/Dervish-Implementation.md'
    yield root/'Docs/plan/Dervish-B02-Verification.md'
    yield from (root/'art/Dervish/Review').glob('B02-*.png')
    for folder in out.iterdir():
        if folder in [manifest,target,receipt,digest]:continue
        if folder.name in ('Project','Scratch','Kernel','Decoded'):continue
        for p in ([folder] if folder.is_file() else folder.rglob('*')):
            if not p.is_file() or set(p.relative_to(out).parts)&{'obj','Kernel','Scratch'}:continue
            yield p

def inventory():
    return {p.relative_to(root).as_posix():sha(p) for p in sorted(members())}

def verify():
    hashes={l[66:]:l[:64] for l in manifest.read_text(encoding='utf8').splitlines()}
    assert hashes==inventory()
    archiveHash=sha(target)
    assert digest.read_text().split()[0]==archiveHash
    with zipfile.ZipFile(target) as z:
        assert len(z.infolist())==1+len(hashes)
        assert z.read(manifest.name)==manifest.read_bytes()
        for name,h in hashes.items():
            with z.open(name) as f:
                assert hashlib.file_digest(f,'sha256').hexdigest()==h,name
    print(len(hashes),'files verified',archiveHash)
    if not receipt.exists():
        write(receipt.name,dict(utc=utc().isoformat(),files=len(hashes),zipSHA256=archiveHash,
              manifestSHA256=sha(manifest),zipBytes=target.stat().st_size,readback='All paths, bytes, CRC and SHA-256 verified'))
    else:
        assert archiveHash==read(receipt.name)['zipSHA256'] and sha(manifest)==read(receipt.name)['manifestSHA256']

def pack():
    ready()
    assert not any(p.exists() for p in (target,receipt,manifest,digest))
    assert not git('diff','--cached','--name-only')
    space('archive',sum(p.stat().st_size for p in members())/2**20+80)
    hashes=inventory()
    with manifest.open('x',encoding='utf8',newline='\n') as f:
        for name,h in hashes.items():
            f.write(h+'  '+name+'\n')
    with zipfile.ZipFile(target,'x',zipfile.ZIP_DEFLATED,compresslevel=5) as z:
        z.write(manifest,manifest.name)
        for name in hashes:
            p=root/name
            method=zipfile.ZIP_STORED if p.suffix.lower() in ('.png','.jpg','.webp','.z') else zipfile.ZIP_DEFLATED
            z.write(p,name,compress_type=method)
    with digest.open('x') as f:
        f.write(sha(target)+'  '+target.name+'\n')

if __name__=='__main__':
    if sys.argv[1:]==['pack']:pack()
    verify()
