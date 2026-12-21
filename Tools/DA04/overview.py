"""Condensed review and studio silhouettes. All images are from the batch review."""
from boards import *

lineup = [('Ranger',C,'Ranger'),('Beastmaster',C,'Beastmaster'),('D13',C,'Dervish'),('DA04',U,'Dervish')]
def mask(path):
    pixels=np.array(Image.open(str(path)+'.png').convert('RGB'),int)
    return Image.fromarray(np.where((np.max(abs(pixels-pixels[0,0]),axis=2)>12)[:,:,None],
                                    [28,26,34],[231,227,233]).astype('uint8'))
grid('Profiles','Studio silhouettes','Technical masks from Unity captures    /    Same reference floor and orthographic view    /    D13 idle and static DA04',
     [(tag+'   /   '+str(angle)+'°',mask(path/(hero+str(angle))))
      for angle in [0,40,90,180,270] for tag,path,hero in lineup],4,343,343)

im=page(1544,1120,'Dervish    /    Rig review','Blender 4.1    /    Approved DA03 and bound DA04 in peaceful carry                                            Unity 6000.3.23f1    /    Staged prefab')
for i,(src,label) in enumerate([(D/'Peace-0','DA03    /    Approved'),(A/'Peace0','DA04    /    Bound'),(U/'Dervish40','DA04    /    Unity')]):
    x=28+499*i
    put(im,src,x,110,490,490)
    text(im,x+4,607,label,23)
for i,(src,label) in enumerate([(B/'Prefab0l0','Left hand'),(B/'Guard0r0','Right guard'),(B/'Draw0Front','Draw'),(B/'Glide0Side','Glide')]):
    x=28+374*i
    put(im,src,x,696,365,364)
    text(im,x+4,1064,label)
text(im,30,658,'Unity BakeMesh rendered in Blender    /    Temporary poses',20,ACC)
save(im,'Overview')

rows,p,f,b=samples()
labels=np.array((OUT/'surfaces.txt').read_text().splitlines())
# Projection of the entire cheeks shell. Occlusion, antialiasing and visible skin are excluded.
pitch=np.deg2rad(57)
face=p[0,labels=='Head / Cheeks']*.87
z=16-face[:,1]*np.sin(pitch)-face[:,2]*np.cos(pitch)
print("Projected cheek shell, front, pixels at 720 and 1080",
      [h*.5/np.tan(np.pi/6)*np.ptp(face[:,0]/z) for h in [720,1080]])
with (OUT/'floor.csv').open('w',newline='') as stream:
    writer=csv.writer(stream)
    groups=['Head','Hair / High tail','Hair / Upper ribbon','Hair / Lower ribbon','Wrap','Boot.l','Boot.r']
    writer.writerow(['study','frame','time',*groups,'Fan.l','Fan.r','lowestBody','lowestPart'])
    ids=[np.char.startswith(labels,n) for n in groups]
    for i,r in enumerate(rows):
        low=p[i,:,1].argmin()
        writer.writerow([r['study'],r['frame'],r['time'],*[p[i,j,1].min() for j in ids],
                         *f[i,:,:-4,1].min(axis=1),p[i,low,1],labels[low]])

grid('Clearance','Closest approaches','Temporary Unity BakeMesh poses rendered in Blender    /    Distances in rig units    /    Time from probe start',
     [(label+'   /   '+v,B/(key+v)) for key,label in [
       ('Guard-Draw18','Ribbon   0.150 s   +0.06804'),('Glide-Peace15','Veil   0.125 s   +0.04029'),
       ('Sweep136','Binding   0.300 s   +0.00207'),('Running_A13','Sole   0.108 s   −0.01199')]
      for v in ['Front','Side','Run']],3,446,392)
