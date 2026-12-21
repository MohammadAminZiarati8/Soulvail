"""Blender renders from actual staged Unity BakeMesh frames. No authored animation."""
from pathlib import Path
import sys
sys.dont_write_bytecode=True
sys.path[:0]=[str(Path(__file__).parent),str(Path(__file__).parents[1]/'Blender')]
from measure import *
import bpy
import dervish as d
import dervish_review as review
from mathutils import Vector

rows,p,f,b=samples()
dest=OUT/'Baked'
dest.mkdir(exist_ok=True)
d.fresh()
d.OUT=dest
mat=bpy.data.materials.new('Staged')
review.texture(mat,bpy.data.images.load(str(OUT/'B/T_Dervish_Albedo.png')))
body,fan=mesh('body'),mesh('fan')
objects=[]
for m in (body,fan,fan):
    _,tri,n,uv,_=m
    data=bpy.data.meshes.new('Baked')
    data.from_pydata(m[0].tolist(),[],tri[:,::-1].tolist())
    data.materials.append(mat)
    layer=data.uv_layers.new()
    for loop in data.loops:
        layer.data[loop.index].uv=uv[loop.vertex_index]
    for poly in data.polygons:
        poly.use_smooth=True
    obj=bpy.data.objects.new('Baked',data)
    bpy.context.collection.objects.link(obj)
    obj['part']='Sample'
    objects.append(obj)
sc=review.studio(12)
def xyz(points):
    return points[:,[0,2,1]]*[-1,-1,1]
def select(k):
    for obj,pos,m in zip(objects,(p[k],f[k,0,:-4],f[k,1,:-4]),(body,fan,fan)):
        data=obj.data
        coords=xyz(pos)
        data.vertices.foreach_set('co',coords.astype('f').ravel())
        data.update()
        # Deform source normals using the best local rotation from incident triangles.
        t=m[1]
        base=xyz(m[0])[t]
        nextp=coords[t]
        def frame(a):
            e=a[:,1:]-a[:,:1]
            return np.concatenate([e,np.cross(e[:,0],e[:,1])[:,None]],axis=1)
        u,_,v=np.linalg.svd(frame(base).transpose(0,2,1)@frame(nextp))
        normal=xyz(m[2])[t]@(u@v)
        summed=np.zeros_like(coords)
        np.add.at(summed,t,normal)
        summed/=np.maximum(1e-10,np.linalg.norm(summed,axis=1,keepdims=True))
        data.normals_split_custom_set_from_vertices(summed.tolist())
    bpy.context.view_layer.update()
cases={('Prefab',0),('Rest',0),('Guard',0),('Draw',0),('Glide',0),('Combat',0),
       ('Spread',0),('Track',18),('Cross',36),('Recoil',36),('Flex',36),('Fall',36)}
cases.update(('Running_A',i) for i in [0,12,24,36,48,60,72,84])
cases.update({('Running_A',19),('NeutralSlots',19),('Cross',23),('CrossFit',36),('FlexFit',36)})
cases.update((key,19) for key in ['Panel35','Panel55','Panel75'])
cases.update((key,i) for key in ['Sweep0','Sweep1','Sweep9'] for i in [24,30,36])
cases.update({('Guard-Draw',18),('Glide-Peace',15),('Running_A',13)})
for k,row in enumerate(rows):
    key=row['study']
    frame=int(row['frame'])
    if (key,frame) not in cases:continue
    title=key+str(frame)
    if 'onlynew' in sys.argv and (dest/(title+'Front.png')).exists():continue
    select(k)
    at=xyz(b[k])
    center=(1.03,0,.8) if key=='Fall' and frame==36 else (0,0,1.18)
    for angle,pitch,tag in [(0,2,'Front'),(-70,6,'Side'),(0,57,'Run')]:
        d.render(sc,title+tag,980,940,3.55,center,angle,pitch)
    if key in ['Rest','Flex','Track','Cross','Recoil','Guard']:
        for index,joint in [(4,'Shoulder'),(10,'Elbow'),(11,'Wrist'),(22,'Hip'),(23,'Knee'),(24,'Ankle'),(15,'Knot'),(39,'Tail')]:
            d.render(sc,title+joint,540,540,.69,at[index],42 if index>=22 or index==4 else -45,12)
    if key in ['Prefab','Guard','Flex','Running_A','NeutralSlots'] and (key not in ('Running_A','NeutralSlots') or frame==19):
        for i,s in enumerate(['l','r']):
            for j,(az,pitch) in enumerate([(0,0),(112,0),(0,84),(43,17),(180,0)]):
                d.render(sc,title+s+str(j),700,660,.475,xyz(f[k,i,-4:])[0],az*(1 if i==0 else -1),pitch)

