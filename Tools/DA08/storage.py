"""Optional lossless NTFS compression of large private cache entries between Unity jobs."""
from review import root,lane,marker,out,sha
import subprocess,shutil,os,stat,sys
assert __debug__ and marker.read_text()==str(root)
assert os.name=='nt' and lane.resolve()==lane and lane==root/'Builds/DA08/Lane'
copies=sys.argv[1:]==['copies']
cache=lane if copies else lane/'Library'
files=[]
for directory in (('Assets','Tools','Docs') if copies else ('PackageCache','Artifacts','Bee','ScriptAssemblies')):
    base=cache/directory
    assert base.resolve()==base
    for p in base.rglob('*'):
        if not p.is_file():
            continue
        st=p.stat()
        if st.st_nlink!=1 or st.st_size<1024*16 or st.st_file_attributes & stat.FILE_ATTRIBUTE_COMPRESSED:
            continue
        if p.suffix.lower() in ('.png','.jpg','.webp','.zip','.ogg','.mp3','.jpeg'):
            continue
        assert p.resolve()==p and p.is_relative_to(cache)
        files.append(p)
print('Private cache files',len(files),'free before',shutil.disk_usage(out).free,flush=True)
files.sort(key=lambda p:-p.stat().st_size)
for i in range(0,len(files),20):
    assert not (lane/'Temp/UnityLockfile').exists()
    group=files[i:i+20]
    old=list(map(sha,group))
    subprocess.run(['compact.exe','/C','/I','/Q',*group],stdout=subprocess.DEVNULL,check=True)
    assert list(map(sha,group))==old
print('Free after',shutil.disk_usage(out).free)
