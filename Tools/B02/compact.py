"""Lossless NTFS compression of unshared B02 files between private Unity jobs."""
from lane import *
import stat

def compress_file(p):
    assert p.is_file() and p.resolve()==p and p.is_relative_to(out) and p.stat().st_nlink==1
    old=sha(p)
    subprocess.run(['compact.exe','/C','/I','/Q',p],stdout=subprocess.DEVNULL,check=True)
    assert old==sha(p)

def compress(folder):
    assert folder.resolve()==folder and folder.is_relative_to(out)
    files=[]
    for p in folder.rglob('*'):
        if p.is_file():
            st=p.stat()
            if st.st_nlink==1 and st.st_size>32768 and not st.st_file_attributes & stat.FILE_ATTRIBUTE_COMPRESSED:
                assert p.resolve()==p and p.is_relative_to(folder)
                files.append(p)
    files.sort(key=lambda p:-p.stat().st_size)
    for i in range(0,len(files),20):
        group=files[i:i+20]
        before=list(map(sha,group))
        subprocess.run(['compact.exe','/C','/I','/Q',*group],stdout=subprocess.DEVNULL,check=True)
        assert list(map(sha,group))==before

if __name__=='__main__':
    ready()
    space('beforeCompression',65)
    for item in sys.argv[1:]:
        if item in ('Project/Library/ArtifactDB','Project/Library/SourceAssetDB','EffectsRanksB02-ranks.csv'):
            compress_file(out/item)
            continue
        assert item in ['Project/Library/PackageCache','Project/Assets','Geometry','TemplePilot','ApprovedLook','Results','Project/Library/Artifacts','Project/Library/Bee']
        compress(out/item)
    space('afterCompression',65)
