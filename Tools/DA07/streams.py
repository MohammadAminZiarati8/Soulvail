"""Streaming comparison against the full DA06 archive, no staging into DA06."""
from lane import *
import gzip, csv
def digest(fp):
    with gzip.GzipFile(fileobj=fp) as raw:
        return hashlib.file_digest(raw,'sha256').hexdigest()
def compare(key):
    with zipfile.ZipFile(prior/'DA06-Review.zip') as archive:
        n=key+'/baked.gz'
        with archive.open(n) as a, (out/n).open('rb') as b:
            old=digest(a)
            new=digest(b)
        print(key,old,new,old==new)
        (out/key/'paired.sha').write_text('DA06 '+old+'\nDA07 '+new+'\n')
        p=key+'/samples.csv'
        print('rows match',archive.read(p)==(out/p).read_bytes())
        if old==new:
            for name in archive.namelist():
                if name.startswith(key+'/Unity/') and name.endswith('.csv'):
                    (out/name).parent.mkdir(exist_ok=True)
                    (out/name).write_bytes(archive.read(name))
        else:
            subprocess.run([sys.executable,'-B',src/'geometry.py',key],check=True)
    subprocess.run([sys.executable,'-B',src/'surfaces.py',key],check=True)
if __name__=='__main__':compare(sys.argv[1])
