"""Use the DA04 geometry kernel with bounded memory. Always label Blender and Unity separately."""
from stage import root, old, out, sha
import sys, csv, subprocess, shutil
import numpy as np
sys.path.insert(0,str(root/'Tools/DA04'))
from measure import mesh
label=sys.argv[1]
assert label in ('Blender','Unity') and out.resolve()==out
dest=out/label
dest.mkdir(exist_ok=True)
for p in ('B.body','B.fan','surfaces.txt'):
    if label=='Unity' and p.startswith('B.'):
        assert sha(out/p)==sha(old/p)
    shutil.copyfile(old/p,dest/p)
source=(root/'Tools/DA04/Clearance.cs').read_text().replace('Builds/DA04',dest.relative_to(root).as_posix())
source=source.replace('var lines =','''foreach (var side in new[] { ".l", ".r" })
{
    pairs.Add(("Cap" + side, "Hand" + side + ".Thumb"));
    pairs.Add(("WebBlade" + side, "Hand" + side + ".Thumb"));
    pairs.Add(("Boot" + side, "Wrap"));
    pairs.Add(("Hand" + side, "Leg" + side));
}
var lines =''')
source=source[:source.index('var floats =')]+'''using var input = Console.OpenStandardInput();
int count = body.n + 2 * stride + 40;
var reports = new string[lines.Length];
for (int start = 0; start < lines.Length; start += 48)
{
    int end = Math.Min(start + 48, lines.Length);
    byte[] floats = new byte[(end - start) * count * 12];
    input.ReadExactly(floats);
'''+source[source.index('Parallel.For'):].replace('0, lines.Length, new','start, end, new').replace('floats.AsSpan(k *','floats.AsSpan((k - start) *').replace('File.WriteAllLines','}\nFile.WriteAllLines')
(dest/'Clearance.cs').write_text(source,newline='\n')
subprocess.run(['dotnet','format','whitespace','--folder','--include',str(dest/'Clearance.cs')],check=True)
p,_,_,_,w=mesh('body')
f=mesh('fan')[0]
names=np.array((old/'surfaces.txt').read_text().splitlines())
rows=list(csv.DictReader((out/('palette.csv' if label=='Blender' else 'samples.csv')).open()))
if label=='Blender':
    data=np.fromfile(out/'palette.bin','f').reshape(len(rows),42,3,4)
else:
    data=np.memmap(out/'baked.bin','f','r',shape=(len(rows),len(p)+2*(len(f)+4)+40,3))
with (dest/'samples.csv').open('w',newline='') as stream:
    writer=csv.writer(stream)
    writer.writerow('study frame time outside ankleL ankleR'.split())
    for r in rows:
        writer.writerow([r.get(k,'NA') for k in 'study frame time outside ankleL ankleR'.split()])
proc=subprocess.Popen(['dotnet','run','-c','Release','--file',dest/'Clearance.cs'],stdin=subprocess.PIPE)
bind=np.array([list(map(float,r.split()[1:])) for r in (old/'B.bones').read_text().splitlines()]).reshape(-1,4,4)
joints=np.linalg.inv(bind)[:,:3,3].astype('f')
def mul(mat,verts):
    return np.einsum('...ij,...j->...i',mat[...,:3],verts)+mat[...,3]
ref=[]
groups={n:np.char.startswith(names,n) for n in ('Boot.l','Boot.r','Hand.l / Curl','Hand.r / Curl')}
with (dest/'floor.csv').open('w',newline='') as fp:
    writer=csv.writer(fp)
    writer.writerow('study frame time outside minY leftHeel leftToe rightHeel rightToe gapX fanL fanR pivotL pivotR driftL driftR'.split())
    for i,(r,m) in enumerate(zip(rows,data)):
        if label=='Blender':
            skin=sum(mul(m[a['i']],p)*a['w'][:,None] for a in w.T)
            fans=np.array([np.vstack((f@a[:,:3].T+a[:,3],a[:,3],a[:,:3].T)) for a in m[-2:]],dtype='f')
            bones=mul(m[:40],joints)
            proc.stdin.write(np.vstack((skin,*fans,bones)).astype('f').tobytes())
        else:
            skin=m[:len(p)]
            fans=m[len(p):-40].reshape(2,-1,3)
            bones=m[-40:]
            proc.stdin.write(m.tobytes())
        outside=np.any(abs(skin-[0,1.24,0])>[2.42,1.49,1.175],axis=1).sum()
        floor=[]
        gap=[]
        pivots=[]
        drift=[]
        for j,k in enumerate('lr'):
            boot=skin[groups['Boot.'+k]]
            heel=boot[:,2]<bones[24+j*8,2]
            floor.extend([boot[heel,1].min(),boot[~heel,1].min()])
            gap.append(boot[:,0].min() if j else boot[:,0].max())
            fan=fans[j]
            pivots.append(np.linalg.norm(bones[8+j*5]-fan[-4]))
            fingers=(skin[groups['Hand.'+k+' / Curl']]-fan[-4])@fan[-3:].T
            if not i: ref.append(fingers)
            drift.append(abs(fingers-ref[j]).max())
        writer.writerow([r['study'],r['frame'],r['time'],outside,skin[:,1].min(),*floor,gap[1]-gap[0],*fans[:,:-4,1].min(axis=1),*pivots,*drift])
proc.stdin.close()
assert proc.wait()==0
summary=(root/'Tools/DA04/summary.py').read_text().replace('from measure import *','')
exec(summary,dict(OUT=dest,csv=csv))
