"""Blender diagnostic. Check authored keys at native rate before Unity import."""
import bpy, json, csv, numpy as np
from pathlib import Path
from mathutils.bvhtree import BVHTree
from mathutils import Vector
out=Path(__file__).resolve().parents[2]/'Builds/DA05'
s=bpy.context.scene
arm=bpy.data.objects['Rig_Medium']
body=bpy.data.objects['Dervish_Body']
src=json.loads((out.parent/'DA04/A/Dervish_Body.json').read_text())
names=np.array(src['parts'])
faces=np.array(src['faces'])
groups=['Boot.l','Boot.r','Leg.l / Linen cuff','Leg.r / Linen cuff','Wrap / Under panel','Wrap / Long tail','Wrap / Back panel','Wrap / Short tail','Head','Hair','Wrap','Arm.l','Arm.r','Hand.l','Hand.r','Torso']
masks={n:np.char.startswith(names,n) for n in groups}
polys={n:faces[m[faces[:,0]]].tolist() for n,m in masks.items()}
pairs=[(0,1),(2,3)]+[(i,j) for i in [0,1] for j in range(4,8)]+[(i,j) for i in [13,14] for j in [8,9,10,15]]
for act in bpy.data.actions:
    arm.animation_data.action=act
    errors={}
    m=np.full(3,np.inf)
    for i in range(0,int(act.frame_range[1]),1 if act.frame_range[1]==36 else 8):
        s.frame_set(i)
        dg=bpy.context.evaluated_depsgraph_get()
        vertices=body.evaluated_get(dg).data.vertices
        a=np.empty((len(vertices),3),np.float32)
        vertices.foreach_get('co',a.ravel())
        m=np.minimum(m,[a[masks['Boot.l'],1].min(),a[masks['Boot.r'],1].min(),a[masks['Boot.l'],0].min()-a[masks['Boot.r'],0].max()])
        if not i:
            print(act.name,[(n,tuple(round(x,3) for x in arm.pose.bones[n].matrix.translation)) for n in ('foot.l','handslot.l','handslot.r')])
        trees={}
        pts=a.tolist()
        def tree(k):
            if k not in trees:
                trees[k]=BVHTree.FromPolygons(pts,polys[groups[k]],all_triangles=True)
            return trees[k]
        for j,k in pairs:
            if tree(j).overlap(tree(k)):
                errors.setdefault((groups[j],groups[k]),[]).append(i)
    print('Soles / gap',m,'hits',errors,flush=True)
