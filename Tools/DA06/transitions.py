"""Local quaternion interpolation studies. Never present these as Animator output."""
from pathlib import Path
import bpy,csv,math,numpy as np
from mathutils import Matrix
root=Path(__file__).resolve().parents[2]
out=root/'Builds/DA06'
dest=out/'Transitions'
assert dest.resolve()==dest
dest.mkdir(exist_ok=True)
bpy.ops.wm.open_mainfile(filepath=str(out/'A/DA06-Motion.blend'))
sc=bpy.context.scene
arm=bpy.data.objects['Rig_Medium']
bones=[arm.pose.bones[r.split()[0]] for r in (root/'Builds/DA04/B.bones').read_text().splitlines()]
mirror=Matrix.Diagonal((-1,1,1,1))
world=mirror@arm.matrix_world.inverted()
upper=[b.name=='spine' or any(a.name=='spine' for a in b.parent_recursive) for b in bones]
mask=[u or b.name.startswith('Longsash') for u,b in zip(upper,bones)]
def pose(key,f):
    arm.animation_data.action=bpy.data.actions[key]
    sc.frame_set(int(f),subframe=f-int(f))
    return [(b.location.copy(),b.rotation_quaternion.normalized()) for b in bones]
def mix(a,b,h,weights=mask):
    h=min(1,max(0,h))
    return [(x.lerp(y,h),v.slerp(w,h)) if weights[k] else (x,v)
            for k,((x,v),(y,w)) in enumerate(zip(a,b))]
def emit(key,i,t,phase,angle,speed,f,cf,basis):
    arm.animation_data.action=None
    for b,(x,v) in zip(bones,basis):
        b.location=x
        b.rotation_quaternion=v
    bpy.context.view_layer.update()
    mats=[mirror@b.matrix@b.bone.matrix_local.inverted()@mirror for b in bones]
    mats+=[world@bpy.data.objects['WarFan.'+k].matrix_world@world.inverted() for k in 'lr']
    np.array(mats,dtype='f')[:,:3].tofile(data)
    log.writerow([key,i,t,phase,angle,speed,f,cf])
def smooth(x):
    x=min(1,max(0,x))
    return x*x*(3-2*x)
with (dest/'palette.bin').open('wb') as data,(dest/'palette.csv').open('w',newline='') as fp:
    log=csv.writer(fp)
    log.writerow(['study','frame','time','phase','heading','speed','strokeFrame','castFrame'])
    sequence=['Right Slash','Left Slash','Twin Slash A','Trance Opening','Twin Slash B','Twin Slash A','Right Slash']
    for k,(key,a,speed) in enumerate([('Run Forward Right',45,3.10),('Running_A',180,3.41)]):
        for i in range(660):
            t=i/120
            phase=(t*speed/1.71072*(-1 if k else 1))%1
            base=pose(key,36*phase)
            guard=mix(base,pose('Combat Idle',(t*60)%144),1,upper)
            start=.82 if not k else 1.86
            cf=None
            elapsed=t-start
            time=t-min(.375,max(0,elapsed))
            beat=min(6,int(time*1.4))
            f=min(60,(time- beat/1.4)*84)
            strike=pose(sequence[beat],f)
            if beat>0: strike=mix(pose(sequence[beat-1],60),strike,f/6.3)
            basis=mix(guard,strike,min(smooth(time/.075),1-smooth((time-5)/.26)))
            if 0<=elapsed<=.475:
                cf=elapsed*22/.375 if elapsed<=.375 else 22+8*(elapsed-.375)/.1
                basis=mix(basis,pose('Crosswind',cf),min(smooth(elapsed/.09),1-smooth((elapsed-.375)/.1)))
            emit(sequence[beat]+'-'+str(a),i,t,phase,a,speed,f,cf,basis)
    for act,frame in [('Crosswind',11.66),('Crosswind',7.5),('Twin Slash A',6),('Twin Slash A',25),('Left Slash',17)]:
        for i in range(-10,11):
            f=frame+i/20
            emit(act+' refine '+str(frame),i,f/60,0,0,0,f,None,pose(act,f))
    for k in range(3):
        v=pose('Combat Idle',0)
        emit('Negative '+str(k),k,0,0,0,0,0,None,v)
