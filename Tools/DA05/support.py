"""Sample Blender poses and halfway local rotations. Diagnostic only, never substitutes for Animator."""
import bpy, math, csv, sys
from pathlib import Path
from mathutils import Vector
from functools import lru_cache
out=Path(__file__).resolve().parents[2]/'Builds/DA05'
s=bpy.context.scene
a=bpy.data.objects['Rig_Medium']
names=['Running_A','Run Forward Right','Running_Strafe_Right','Run Back Right',
       'Running_A','Run Back Left','Running_Strafe_Left','Run Forward Left']
bones=[b for b in a.pose.bones if b.name=='hips' or b.name.startswith(('upperleg','lowerleg','foot.'))]
@lru_cache(None)
def state(j,t):
    a.animation_data.action=bpy.data.actions[names[j]]
    u=((1 if j!=4 else -1)*t*36)%36
    s.frame_set(int(u),subframe=u-int(u))
    return [(b.location.copy(),b.rotation_quaternion.normalized()) for b in bones]
def sample(j,t,side):
    q,r=state(j//2,t),state(((j+1)//2)%8,t)
    a.animation_data.action=None
    for b,(x,v),(y,w) in zip(bones,q,r):
        b.location=(x+y)*.5
        b.rotation_quaternion=v.slerp(w,.5)
    bpy.context.view_layer.update()
    return a.pose.bones['foot.'+side].matrix.translation*.87
with (out/'support-blender.csv').open('w',newline='') as f:
    log=csv.writer(f)
    log.writerow(['bearing','side','speed','phase','elapsed','ankleX','ankleY','ankleZ','driftMM'])
    for j in range(16):
        for side in 'lr':
            angle=math.radians(j*22.5)
            travel=Vector((-math.sin(angle),0,math.cos(angle)))
            errors=[]
            for i in range(21):
                u=i*.005
                t=(.95 if side=='l' else .45)+u
                p=sample(j,t,side)
                if i==0: start=p
                errors.append((p-start+travel*(1.71072*u)).length*1000)
                for speed in [3.1,3.41]:
                    log.writerow([j*22.5,side,speed,t%1,u*1.71072/speed,*p,errors[-1]])
            print(j*22.5,side,round(max(errors),3),errors.index(max(errors)))
