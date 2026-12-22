"""Compress only private generated cache files. Never compact a shared package or older lane."""
from lane import *
import stat
ready()
space('compactStart',155)
files=[]
for sub in ['Artifacts','Bee','ScriptAssemblies','BurstCache']:
    d=lane/'Library'/sub
    assert d.resolve()==d
    for p in d.rglob('*'):
        if p.is_file():
            st=p.stat()
            if st.st_nlink==1 and st.st_size>32768 and not st.st_file_attributes & stat.FILE_ATTRIBUTE_COMPRESSED:
                assert p.resolve()==p and p.is_relative_to(lane)
                files.append(p)
files.sort(key=lambda p:-p.stat().st_size)
for i in range(0,len(files),24):
    ready()
    group=files[i:i+24]
    oldbytes=list(map(sha,group))
    subprocess.run(['compact.exe','/C','/I','/Q',*group],stdout=subprocess.DEVNULL,check=True)
    assert list(map(sha,group))==oldbytes
space('compactEnd',155)
