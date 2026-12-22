import numpy as np,csv,sys
from lane import *
sys.path.insert(0,str(src.parent/'DA04'))
from measure import mesh
p,_,_,_,w=mesh('body')
f=mesh('fan')[0]
names=np.array((stage.old/'surfaces.txt').read_text().splitlines())
bind=np.array([list(map(float,r.split()[1:])) for r in (stage.old/'B.bones').read_text().splitlines()]).reshape(-1,4,4)
joints=np.linalg.inv(bind)[:,:3,3].astype('f')
def mul(mat,verts):
    return np.einsum('...ij,...j->...i',mat[...,:3],verts)+mat[...,3]
def pose(m):
    skin=sum(mul(m[a['i']],p)*a['w'][:,None] for a in w.T)
    fans=np.array([f@a[:,:3].T+a[:,3] for a in m[-2:]],dtype='f')
    bones=mul(m[:40],joints)
    return skin,fans,bones
if __name__=='__main__':
    data=np.fromfile(out/'Study/palette.bin','f').reshape(-1,42,3,4)
    for i in [0,6,30,56,60,61*4+10]+[len(data)-217+2*i for i in [0,10,26,42,54,60,74,79,83,90,108]]:
        skin,fans,bones=pose(data[i])
        print(i,names[skin[:,1].argmin()],np.round(fans[:,:,1].min(axis=1),3),np.round(bones[[1,14,23,24,4,7,9,12]]*870).astype(int).tolist())
