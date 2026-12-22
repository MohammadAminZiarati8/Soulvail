"""Blender 4.1 factory start with -- A, B or Study. All angles in armature space."""
import bpy, sys, os, hashlib, csv
from pathlib import Path
from mathutils import Matrix, Vector as V, Quaternion as Q
from math import sin, pi
import numpy as np
sys.dont_write_bytecode=True
src=Path(__file__).resolve().parent
sys.path[:0]=[str(src.parent/x) for x in ('DA05','Blender','DA04')]
from motion import Dance, references
from dervish_actions import SIDES, UP, FORWARD, turn, pitch, smooth, GLIDES, TAKES, export, recoil
from measure import mesh
root=src.parents[1]
out=root/'Builds/DA07'
base=root/'Builds/DA06/A/DA06-Motion.blend'
assert hashlib.sha256(base.read_bytes()).hexdigest()=='e9cf2a4e315cd3a1bdb7a6eb1e926ca1fd6fee2760a9dd433362dcbf3250381a'
assert os.environ['PYTHONHASHSEED']=='0' and bpy.app.version[:2]==(4,1) and out.resolve()==out
tag=sys.argv[sys.argv.index('--')+1]
assert tag in ('A','B','Study','Trial')
dest=out/tag
dest.mkdir(exist_ok=True)
hits=recoil()
bpy.ops.wm.open_mainfile(filepath=str(base))
sc=bpy.context.scene
arm=bpy.data.objects['Rig_Medium']
assert len(bpy.data.actions)==23 and len(arm.pose.bones)==40 and sc.render.fps==60
refs=references(arm)
shots=[*GLIDES,'Grand Finale','Flinch','Death']
# Only the pure DA06 Twin pose functions, never its export entry point.
six=(src.parent/'DA06/actions.py').read_text()
exec(six[six.index('def curve'):six.index('for name in shots:')])
twin=compose
order=[r.split()[0] for r in (root/'Builds/DA04/B.bones').read_text().splitlines()]
verts,_,_,_,weights=mesh('body')
verts[:,0]*=-1
parts=np.array((root/'Builds/DA04/surfaces.txt').read_text().splitlines())
lower=np.array([p.startswith(('Boot','Leg','Wrap','Torso','Hair','Head')) for p in parts])
blade={}
bpy.context.view_layer.update()
for side,s in SIDES:
    hand='hand'+side
    mount=arm.data.bones[hand].matrix_local@arm.pose.bones[hand].matrix.inverted()@arm.matrix_world.inverted()@bpy.data.objects['WarFan'+side].matrix_world
    blade[side]=np.asarray([mount@v.co-arm.data.bones[hand].matrix_local.translation for v in bpy.data.objects['WarFan'+side].data.vertices])
def pos(p):
    xyz={}
    rot={}
    for b in arm.data.bones:
        n=b.name
        a=b.parent.name if b.parent else ''
        rot[n]=p.rotation.get(n,rot.get(a,Q()))
        xyz[n]=xyz[a]+rot[a]@(b.head_local-b.parent.head_local) if a else b.head_local.copy()
        if n=='hips':xyz[n]+=p.shift
    return xyz,rot

def floor(p):
    xyz,rot=pos(p)
    mats=np.array([list(rot[n].to_matrix()[1])+[(xyz[n]-rot[n]@arm.data.bones[n].head_local).y] for n in order])
    y=sum((np.sum(mats[a['i'],:3]*verts,axis=1)+mats[a['i'],3])*a['w'] for a in weights.T)
    return y[lower].min()

def wings(p,name,f):
    x,z=GLIDES[name]
    bank=V((z,0,-x))
    dip=smooth(0,3,f)-smooth(3,8,f)
    air=smooth(3,10,f)-smooth(21,28,f)
    land=smooth(23,28,f)
    lift=.304*air
    p.shift=V((.012*x*air,-.047-.065*dip+lift-.060*land,.008*z*air))
    lean=turn(bank,(8 if z<0 else 10)*air)@pitch(5*dip+6*land)
    head=turn(bank,(-3 if z<0 else 3)*air)@pitch(2*(dip+land))
    p.rotation.update(spine=lean,chest=lean if x==0 else lean@turn(UP,2*x*sin(f*.24)),head=head)
    for side,s in SIDES:
        tuck=.105 if s>0 else .19
        ankle=V((s*.128,.148+lift+.009*(1-air)+.009*smooth(28,30,f),-.026))+air*V((-.133*x,tuck,-.222*z))
        p.solve(side,s,ankle,air*(14-4*s))
        for key,y,h,r in [('upperarm',7-5*air,-29-10*dip+39*air-6*land,0),
                          ('lowerarm',35-16*air,-8-6*dip+22*air-5*land,0),
                          ('wrist',20-7*air,-7-8*dip+14*air-3*land,-s*(36-8*air))]:
            p.rotation[key+side]=turn(UP,-s*y)@turn(FORWARD,s*h)@pitch(r)
    for chain,n in [('Ponytail',3),('Upperribbon',2),('Lowerribbon',2),('Longsash',2),('Fronttab',2),('Backtab',2)]:
        for i in range(1,n+1):
            t=f-i*(1.3 if chain.startswith('Lower') else 1)
            w=smooth(1,10,t)-smooth(20,28,t)
            q=head@turn(bank,i*5*w)@pitch((4*w-2*land)*i)
            if chain=='Ponytail':
                # Fold the lower links toward the back on the bank.
                # A head check can otherwise carry them beyond the DA04 skin box.
                q=q@pitch(5*w if z<0 else 0)
                q=q@pitch((-18 if z<0 else -10)*w if i>1 else 0)
            if chain.endswith('tab'):q=pitch((1 if chain=='Backtab' else -1)*(10+18*w))
            if chain=='Longsash':q=turn(FORWARD,6+7*w)@pitch(-7-13*w)
            p.rotation[chain+str(i)]=q

def fall(p,f):
    k=smooth(10,42,f)
    bow=smooth(38,59,f)
    tip=smooth(62,90,f)
    impact=smooth(84,90,f)-smooth(90,99,f)
    lower=smooth(9,31,f)
    p.shift=V((.235*tip,0,-.078*k))
    pelvis=turn(FORWARD,-64*tip)
    p.rotation.update(hips=pelvis,spine=turn(FORWARD,-91*tip)@pitch(6+9*k+28*bow-25*tip),
        chest=turn(FORWARD,-90*tip)@pitch(5+11*k+23*bow-19*tip),
        head=turn(FORWARD,-93*tip)@pitch(4+9*k+27*bow-24*tip+4*impact))
    for side,s in SIDES:
        p.rotation['upperleg'+side]=turn(FORWARD,s*6-(59+8*s)*tip)@pitch(-26+15*k-38*sin(pi*k)-23*tip)
        p.rotation['lowerleg'+side]=turn(FORWARD,-65*tip)@pitch(28+63*smooth(0,.82,k)-11*tip)
        p.rotation['foot'+side]=turn(FORWARD,-65*tip)@pitch(148*smooth(0.28,1,k)-25*tip)
        arc=5+(-121 if s>0 else 68)*tip
        down=1+39*lower+6*bow-(49)*tip
        p.rotation['upperarm'+side]=turn(UP,-s*arc)@turn(FORWARD,-s*down)
        p.rotation['lowerarm'+side]=p.rotation['wrist'+side]=turn(UP,-s*(arc+10+(-13 if s>0 else 18)*tip))@turn(FORWARD,-s*(down+5+(0 if s>0 else 40)*tip))
    for chain,n in [('Ponytail',3),('Upperribbon',2),('Lowerribbon',2),('Longsash',2),('Fronttab',2),('Backtab',2)]:
        for i in range(1,n+1):
            t=f-2*i
            w=smooth(73,89,t)-smooth(89,101,t)
            lag=smooth(15,35,t)-smooth(35,53,t)
            q=turn(FORWARD,-84*tip)@pitch(22*bow-16*tip+7*lag+8*w)
            if chain.endswith('tab'):q=pelvis@pitch((-1 if chain=='Fronttab' else 1)*(9+21*k))
            if chain=='Longsash':q=pelvis@turn(FORWARD,7+64*tip+4*w)@pitch(-7-55*k)
            p.rotation[chain+str(i)]=q
    p.shift.y=.003-floor(p)
    if f<9:
        # Match the stride as it gives way. Keep the torso path and
        # articulate the knees into the receiving pose by frame nine.
        for side,s in SIDES:
            weight=1-smooth(5,9,f)
            old=[p.rotation[k+side] for k in ('upperleg','lowerleg','foot')]
            p.solve(side,s,V((s*.128,.166,-.026)),0)
            for k,q in zip(('upperleg','lowerleg','foot'),old):
                p.rotation[k+side]=q.slerp(p.rotation[k+side],weight)
    xyz,_=pos(p)
    for side,s in SIDES:
        # Keep the web near horizontal. Solve elevation on the actual bevels
        # and tips relative to the hand, including the offset of the slot.
        h=xyz['hand'+side].y
        yaw=turn(UP,-s*(12+(-94 if s>0 else 24)*tip))
        def palm(angle):return yaw@turn(FORWARD,-s*angle)@pitch(-10 if s>0 else 10)
        lo,hi=-20,85
        for _ in range(17):
            a=(lo+hi)*.5
            if h+(blade[side]@np.array(palm(a).to_matrix()[1])).min()>.004:lo=a
            else:hi=a
        factor=smooth(23,57,f)
        p.rotation['hand'+side]=palm(min(lo,(4+7*lower)*(1-factor)+lo*factor))

def compose(p,name,f):
    if name=='Grand Finale':
        twin(p,'Twin Slash A',f)
        release=smooth(16,34,f)-smooth(34,60,f)
        for side,s in SIDES:
            for j,y,h,r in [('upperarm',-14,-4,0),('lowerarm',8,7,0),('wrist',0,4,-33*s)]:
                q=turn(UP,-s*y)@turn(FORWARD,s*h)@pitch(r)
                p.rotation[j+side]=p.rotation[j+side].slerp(q,release)
        for n in list(p.rotation):
            if n.startswith(('Longsash','Ponytail','Upperribbon','Lowerribbon')):
                p.rotation[n]=turn(UP,12*release)@p.rotation[n]
    elif name=='Flinch':
        p.compose('Combat Idle',0,refs,None,noop)
        p.shift=V()
        for key in list(p.rotation):
            if key.startswith(('upperleg','lowerleg','foot','Fronttab','Backtab','spine')):
                del p.rotation[key]
        p.flinch(hits,f)
        for n in ('chest','head'):
            p.rotation[n]=Q().slerp(p.rotation[n],.75)
        for n in list(p.rotation):
            if n.startswith(('Ponytail','Upperribbon','Lowerribbon')):
                p.rotation[n]=p.rotation['head']@Q().slerp(hits[f]['head'].inverted()@p.rotation[n],.8)
                impulse=smooth(0,2.5,f)-smooth(3,10,f)
                if n.startswith('Ponytail') and n[-1]!='1':
                    p.rotation[n]=p.rotation[n]@pitch(-14*impulse)
                if n.startswith('Lowerribbon'):
                    p.rotation[n]=p.rotation[n]@turn(FORWARD,-16*impulse)
    elif name=='Death':fall(p,f)
    else:wings(p,name,f)

for name in shots:
    action=bpy.data.actions.new(name)
    action.use_fake_user=True
    arm.animation_data.action=action
    previous={}
    for i in range(TAKES[name]+1):
        p=Dance(arm)
        compose(p,name,i)
        p.bake(arm,i,previous,stock=True)
        if name=='Flinch':
            for joint in ('Fronttab1','Fronttab2'):
                tab=arm.pose.bones[joint]
                tab.rotation_quaternion=Q()
                tab.keyframe_insert('rotation_quaternion',frame=i,group=joint)
        if name in ('Wind Glide','Glide Back'):
            # Both links bank together. Remove floating point residue in the relative turn.
            chest=arm.pose.bones['chest']
            chest.rotation_quaternion=Q()
            chest.keyframe_insert('rotation_quaternion',frame=i,group='chest')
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
    sc.frame_start,sc.frame_end=0,108
    arm.animation_data.action=bpy.data.actions[shots[0]]
    sc.frame_set(15)
    bpy.context.preferences.filepaths.save_version=0
    bpy.ops.wm.save_as_mainfile(filepath=str(dest/'DA07-Motion.blend'),compress=True)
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
