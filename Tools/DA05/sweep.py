"""Blender-only local-transform blends. Store small skin palettes for offline surface checks."""
import bpy, math, sys, csv
from mathutils import Vector, Matrix
from pathlib import Path
import numpy as np
from functools import lru_cache
out=Path(__file__).resolve().parents[2]/'Builds/DA05'
s=bpy.context.scene
arm=bpy.data.objects['Rig_Medium']
names=['Running_A','Run Forward Right','Running_Strafe_Right','Run Back Right',
       'Running_A','Run Back Left','Running_Strafe_Left','Run Forward Left']
order=[r.split()[0] for r in (out.parent/'DA04/B.bones').read_text().splitlines()]
bones=[arm.pose.bones[n] for n in order]
mirror=Matrix.Diagonal((-1,1,1,1))
world=mirror@arm.matrix_world.inverted()
masks=[b.name=='spine' or 'spine' in [p.name for p in b.parent_recursive] for b in bones]
assert len(bones)==40
@lru_cache(1200)
def pose(key,phase):
    arm.animation_data.action=bpy.data.actions[key]
    u=(phase%1)*arm.animation_data.action.frame_range[1]
    s.frame_set(int(u),subframe=u-int(u))
    return [(b.location.copy(),b.rotation_quaternion.normalized()) for b in bones]
def mix(a,b,h,upper=False):
    return [(x.lerp(y,h),v.slerp(w,h)) if not upper or masks[k] else (x,v)
            for k,((x,v),(y,w)) in enumerate(zip(a,b))]
def run(j,t):
    j=j%8
    return pose(names[j],t if j!=4 else -t)
def evaluate(phase,degrees,travel,guard,guardPhase):
    j=math.floor(degrees/45)
    f=degrees/45-j
    moving=mix(run(j,phase),run(j+1,phase),f)
    idle=mix(pose('Peaceful Idle',phase),pose('Combat Idle',phase),guard)
    state=mix(mix(idle,moving,travel),pose('Combat Idle',guardPhase),guard,True)
    arm.animation_data.action=None
    for b,(x,v) in zip(bones,state):
        b.location=x
        b.rotation_quaternion=v
    bpy.context.view_layer.update()
def record(key,i,t,phase,angle,travel,guard):
    evaluate(phase,angle,travel,guard,t/2.4)
    mats=[mirror@b.matrix@b.bone.matrix_local.inverted()@mirror for b in bones]
    mats+=[world@bpy.data.objects['WarFan.'+k].matrix_world@world.inverted() for k in 'lr']
    np.array(mats,dtype='f')[:,:3].tofile(data)
    for k in range(2):
        assert (mats[k+40].translation-mirror@bones[8+5*k].matrix.translation).length<.00001
    log.writerow([key,i,t,phase,angle,travel,guard])
    if 'render' in sys.argv and key in ('FastTurn','Acquire','Move') and i%4==0:
        draw(key,i,angle if key=='FastTurn' else 0)
def draw(key,i,yaw):
    cam=s.camera
    cam.data.ortho_scale=3.25
    a,b=map(math.radians,(yaw+12,17))
    direction=Vector((math.sin(a)*math.cos(b),-math.cos(a)*math.cos(b),math.sin(b)))
    cam.location=Vector((0,0,1.14))+direction*8
    cam.rotation_euler=(-direction).to_track_quat('-Z','Y').to_euler()
    s.render.filepath=str(out/'Dynamics'/f'{key}{i}.png')
    bpy.ops.render.render(write_still=True)
s.render.engine='BLENDER_WORKBENCH'
s.display.shading.color_type='TEXTURE'
s.display.shading.show_cavity=True
s.render.film_transparent=True
s.render.resolution_percentage=100
s.render.resolution_x=s.render.resolution_y=304
s.view_settings.exposure=0
s.render.image_settings.color_mode='RGBA'
if 'worst' in sys.argv:
    rows=list(csv.DictReader((out/'palette.csv').open()))
    for key,i in [('FastTurn',19),('FastTurn',195),('FastTurn',168),('Node11',63),
                  ('Turn',113),('Node2',62),('Acquire',165),('Idle1',24)]:
        r=next(r for r in rows if r['study']==key and int(r['frame'])==i)
        evaluate(*[float(r[k]) for k in ['phase','heading','travel','guard']],float(r['time'])/2.4)
        s.render.resolution_x=s.render.resolution_y=480
        upper=(key,i) in [('FastTurn',168),('Idle1',24)]
        for view,(yaw,tilt) in enumerate([(0,3),(90,2),(0,57)]):
            cam=s.camera
            cam.data.ortho_scale=3.15 if view==2 else 1.94 if upper else 1.12
            center=Vector((0,0,1.14) if view==2 else (-.56,0,1.29) if upper else (0,0,.37))
            u,v=map(math.radians,(yaw,tilt))
            direction=Vector((math.sin(u)*math.cos(v),-math.cos(u)*math.cos(v),math.sin(v)))
            cam.location=center+direction*8
            cam.rotation_euler=(-direction).to_track_quat('-Z','Y').to_euler()
            s.render.filepath=str(out/'Worst'/f'{key}{i}-{view}.png')
            bpy.ops.render.render(write_still=True)
    sys.exit(0)
with (out/'palette.bin').open('wb') as data,(out/'palette.csv').open('w',newline='') as stream:
    log=csv.writer(stream)
    log.writerow(['study','frame','time','phase','heading','travel','guard'])
    for j in range(16):
        for i in range(72):
            record('Node'+str(j),i,.552*i/72,i/72,j*22.5,1,0)
    for j in (0,1):
        for i in range((384,288)[j]):
            record('Idle'+str(j),i,i/120,i/(384,288)[j],0,0,j)
    for key in ('Acquire','Move','Turn','FastTurn'):
        weight=phase=0
        for i in range(240):
            t=i/120
            speed=3.41 if key=='FastTurn' else 3.1
            aim=18<=i<67 or 80<=i<150
            weight=max(0,min(1,weight+(1/.18 if aim else -1/.26)/120))
            guard=weight*weight*(3-2*weight)
            pace=0 if key=='Acquire' else speed*max(0,min(1,(t-.15)/.06,(1.64-t)/.08))*.6/1.71072
            travel=min(1,math.sqrt(pace))
            phase+=max(1/(3.2-.8*guard),max(travel,pace)/.6)/120
            angle=(1 if key=='Turn' else -1)*720*min(1,max(0,t-.34)) if 'Turn' in key else 0
            record(key,i,t,phase,angle,travel,guard)
