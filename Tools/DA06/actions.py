"""Blender 4.1 factory startup. Read the approved action source without regenerating it."""
import bpy, sys, os, hashlib, csv
from pathlib import Path
from mathutils import Matrix, Vector
from math import sin, pi
import numpy as np
sys.dont_write_bytecode=True
src=Path(__file__).resolve().parent
sys.path[:0]=[str(src.parent/'DA05'),str(src.parent/'Blender')]
from motion import Dance, references
from dervish_actions import SIDES, UP, FORWARD, turn, pitch, smooth, STRIKES, TAKES, export
shots=(*STRIKES[:5],'Crosswind')
root=src.parents[1]
out=root/'Builds/DA06'
base=root/'Builds/DA05/Sixteen/A/DA05-Motion.blend'
assert hashlib.sha256(base.read_bytes()).hexdigest()=='609140c433474144acd7b80bdfb2f9745733e032d736bd3c111ae802df800653'
assert os.environ['PYTHONHASHSEED']=='0' and bpy.app.version[:2]==(4,1) and out.resolve()==out
tag=sys.argv[sys.argv.index('--')+1]
assert tag in ('A','B','Study')
dest=out/tag
dest.mkdir(exist_ok=True)
bpy.ops.wm.open_mainfile(filepath=str(base))
sc=bpy.context.scene
arm=bpy.data.objects['Rig_Medium']
assert len(bpy.data.actions)==17 and len(arm.pose.bones)==40 and sc.render.fps==60
refs=references(arm)

# Values are absolute arm-space yaw/elevation for upper arm, forearm and
# wrist, then wrist bank. The hand inherits the wrist, including its roll.
def curve(keys,f):
    for (a,start),(b,end) in zip(keys,keys[1:]):
        if f<=b:
            t=smooth(a,b,f)
            return tuple(x+(y-x)*t for x,y in zip(start,end))
    return keys[-1][1]

def compose(pose,name,f):
    pose.compose('Combat Idle',f,refs,None,noop)
    cross=name=='Crosswind'
    single={'Left Slash':1,'Right Slash':-1}.get(name)
    opening=name=='Trance Opening'
    reverse=name=='Twin Slash B'
    front=12 if cross else 15
    impulse=lambda x:smooth(front-9,front+4,x)-smooth(front+4,30 if cross else 51,x)
    load=smooth(0,7,f)-smooth(7,18,f)
    lean=(3-6*load+6*impulse(f)) if not cross else 1-5*smooth(0,11,f)+9*smooth(12,23,f)
    yaw=(single or 0)*(9+10*load-43*impulse(f+1))
    if not single and not cross:
        yaw=(1 if reverse else -1)*(2.0-4.5*impulse(f))
    chest=turn(UP,yaw)@pitch(lean)
    head=turn(UP,yaw*.13)@pitch(1+2*impulse(f-2))
    pose.rotation.update(spine=turn(UP,yaw*.34)@pitch(lean),chest=chest,head=head)
    for side,s in SIDES:
        carry=(5,-25,44,-6,26,-4,-27*s)
        wide=(-15,-9,14,9,1,4,-33*s)
        high=(17,5,45,28,38,19,-23*s)
        gathered=(59+s*4,-6+9*s,103,1+12*s,82,2+14*s,-8*s)
        if cross:
            x=(91 if s==1 else 79,6 if s==1 else -18,138 if s==1 else 141,
               11 if s==1 else -13,132,22 if s==1 else -19,0)
            keys=[(0,carry),(11,x),(12,x),(24,(-11,-9+8*s,18,8+9*s,6,5+8*s,-32*s)),(30,carry)]
        elif single:
            if single==s:
                keys=[(0,carry),(6,wide),(21,(102,-7,139,3,118,4,-11*s)),
                      (35,(60,-22,115,-6,91,-6,-19*s)),(56,carry)]
            else:
                keys=[(0,carry),(13,(-18,-29,28,-8,6,-6,-39*s)),
                      (24,(-23,-14,10,12,-4,7,-27*s)),(44,wide),(60,carry)]
        elif reverse:
            keys=[(0,carry),(7,gathered),(19,wide),(33,(-21,-21,14,1,4,-9,-41*s)),(58,carry)]
        else:
            keys=[(0,carry),(6,high if opening else wide),(18,gathered),
                  (26,(68,9*s-5,111,12*s,91,16*s,-6*s)),(46,(28,-28,65,-10,42,-8,-38*s)),(60,carry)]
        a,b,c,d,e,g,r=curve(keys,f)
        for key,y,h,roll in [('upperarm',a,b,0),('lowerarm',c,d,0),('wrist',e,g,r)]:
            pose.rotation[key+side]=turn(UP,-s*y)@turn(FORWARD,s*h)@pitch(roll)
    for chain,n,delay in [('Ponytail',3,2.1),('Upperribbon',2,3.3),('Lowerribbon',2,4.1),
                           ('Longsash',2,2.8),('Fronttab',2,1.8),('Backtab',2,2.4)]:
        for i in range(1,n+1):
            u=f-i*delay*(.6 if cross else 1)
            w=(impulse(u)-.38*impulse(u-6))*(single or (-1 if reverse else 1))
            if chain=='Longsash':
                q=turn(FORWARD,5+i*4*w)@pitch(-7-5*i*impulse(u))
            elif chain.endswith('tab'):
                q=pitch((1 if chain=='Backtab' else -1)*(8+4*impulse(u)))
            else:
                q=head@turn(UP,i*4*w)@pitch(i*(3*impulse(u)+4*opening*impulse(u+6)))
            pose.rotation[chain+str(i)]=q

class Skip:
    def writerow(self,row):pass
noop=Skip()
for name in shots:
    action=bpy.data.actions.new(name)
    action.use_fake_user=True
    arm.animation_data.action=action
    previous={}
    for i in range(TAKES[name]+1):
        p=Dance(arm)
        compose(p,name,i)
        p.bake(arm,i,previous,stock=True)
    action.frame_range=(0,TAKES[name])
    action.use_frame_range=True
    for c in action.fcurves:
        for k in c.keyframe_points:k.interpolation='LINEAR'
if tag!='Study':
    arm.animation_data.action=None
    for b in arm.pose.bones:b.matrix_basis=Matrix.Identity(4)
    bpy.context.view_layer.update()
    bpy.ops.object.select_all(action='DESELECT')
    arm.select_set(True)
    bpy.context.view_layer.objects.active=arm
    export(dest/'A_Dervish.fbx')
    sc.frame_start,sc.frame_end=0,60
    arm.animation_data.action=bpy.data.actions[shots[0]]
    sc.frame_set(15)
    bpy.context.preferences.filepaths.save_version=0
    bpy.ops.wm.save_as_mainfile(filepath=str(dest/'DA06-Motion.blend'),compress=True)
else:
    order=[r.split()[0] for r in (root/'Builds/DA04/B.bones').read_text().splitlines()]
    bones=[arm.pose.bones[n] for n in order]
    mirror=Matrix.Diagonal((-1,1,1,1))
    world=mirror@arm.matrix_world.inverted()
    with (dest/'palette.bin').open('wb') as data,(dest/'palette.csv').open('w',newline='') as fp:
        log=csv.writer(fp)
        log.writerow(['study','frame','time'])
        for name in shots:
            arm.animation_data.action=bpy.data.actions[name]
            for i in range(TAKES[name]*2+1):
                sc.frame_set(i//2,subframe=i%2*.5)
                mats=[mirror@b.matrix@b.bone.matrix_local.inverted()@mirror for b in bones]
                mats+=[world@bpy.data.objects['WarFan.'+k].matrix_world@world.inverted() for k in 'lr']
                np.array(mats,dtype='f')[:,:3].tofile(data)
                log.writerow([name,i/2,i/120])
