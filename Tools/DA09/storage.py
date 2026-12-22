"""NTFS compression of DA09's own closed evidence. Verify every file before and after."""
from lane import *
import stat

if __name__=='__main__':
    ready()
    space('evidenceCompression',100)
    paths=[]
    for folder in out.iterdir():
        if folder in (lane,out/'Scratch'):continue
        for p in ([folder] if folder.is_file() else folder.rglob('*')):
            if not p.is_file() or p.suffix not in ('.csv','.xml','.log','.txt','.json','.body','.cs','.blend'):continue
            info=p.stat()
            if info.st_size>65536 and not info.st_file_attributes & stat.FILE_ATTRIBUTE_COMPRESSED:
                assert p==p.resolve() and info.st_nlink==1 and p.is_relative_to(out)
                paths.append(p)
    for i in range(0,len(paths),20):
        group=paths[i:i+20]
        hashes=list(map(sha,group))
        subprocess.run(['compact.exe','/C','/I','/Q',*group],check=True,stdout=subprocess.DEVNULL)
        assert list(map(sha,group))==hashes
    space('evidenceCompressed',100)
