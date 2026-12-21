"""DA05 only. Called by dervish_actions.py -- da05 A|B in a fresh Blender."""
from pathlib import Path
import bpy, csv, json, os
from math import sin, cos, sqrt, tau, degrees
from mathutils import Quaternion as Q, Vector as V, Matrix
from dervish_actions import (Pose, TAKES, DIRECTIONS, SIDES, RUN, LEFT, RIGHT, STRIDE,
                             TRACK, UP, FORWARD, smooth, movement, export, pitch, turn, dervish)

BASE = dervish.ROOT/'Builds/DA04/A'
DEST = dervish.ROOT/'Builds/DA05'


def references(arm):
    # Recover absolute rotations from the approved local Unity coordinates.
    refs = {}
    for p in json.loads((BASE/'poses.json').read_text()):
        world = {}
        for b in arm.data.bones:
            x,y,z,w = p['rotations'][b.name]
            world[b.name] = world.get(b.parent.name if b.parent else '',Q()) @ Q((w,x,-y,-z))
        refs[p['name']] = {b.name:world[b.name] @ b.matrix_local.to_quaternion().inverted()
                           for b in arm.data.bones}
    return refs


class Dance(Pose):
    def __init__(self, arm):
        self.rest = {b.name:b.matrix_local.copy() for b in arm.data.bones}
        self.rotation = {}

    def solve(self, side, sign, ankle, roll):
        a,b,c = (self.rest[j+side].translation for j in ('upperleg','lowerleg','foot'))
        u,v = b-a,c-b
        ray = ankle-a-self.shift
        d = ray.length
        margin = u.length+v.length-d
        if margin <= 0:
            raise ValueError((side,ankle,margin))
        along = (u.length_squared-v.length_squared+d*d)/(2*d)
        pole = V((sign*.38,0,1))
        knee = ray.normalized()*along+(pole-pole.project(ray)).normalized()*sqrt(u.length_squared-along**2)
        self.rotation['upperleg'+side] = u.rotation_difference(knee)
        self.rotation['lowerleg'+side] = v.rotation_difference(ray-knee)
        self.rotation['foot'+side] = pitch(roll)
        return margin, degrees(knee.angle(ray-knee))

    def compose(self, name, i, refs, samples, log):
        run, guard = name in DIRECTIONS, name=='Combat Idle'
        t = i/TAKES[name]
        p = tau*t
        breath = sin(p)
        dx,dz = DIRECTIONS.get(name,(0,0))
        length = sqrt(dx*dx+dz*dz) or 1
        x,z = dx/length,dz/length
        # Both ankles travel together laterally, with a smooth gathering step.
        half = (t+.25)%.5-.25
        sweep = -STRIDE*half*(1-smooth(.06,.235,abs(half)))*x
        if run:
            self.shift = V((.016*cos(p-.2)+.43*sweep,-.069-.013*cos(2*p-.4),-.045*sin(2*p)*z))
        else:
            self.shift = V((.022*breath,-.041-.042*guard+.003*cos(2*p),0))
        for side,s in SIDES:
            f = (t+(.5 if s>0 else 0))%1-.5
            if run:
                free = smooth(.055,.135,abs(f))
                slide = -STRIDE*f*(1-free)-.203*sin(tau*f)*free
                stock = samples[RUN][i if dz>0 else -i if dz<0 else 0][side][1]
                if dx:
                    stock = stock.slerp(samples[LEFT if dx>0 else RIGHT][i][side][1],abs(x))
                roll = free*(degrees(stock.to_euler().x)*.19+5*sin(tau*f)*z)
                lift = free*(.087-.026*cos(tau*f)+.013*sin(tau*f)*z+.012*sin(tau*f)**2)
                goal = V((s*TRACK+sweep,.150+lift,z*slide-.014))
            else:
                goal,roll = V((s*.122,.148,-.026)),0
            margin,knee = self.solve(side,s,goal,roll)
            log.writerow((name,i,side,*goal,roll,margin,knee))

        spine = pitch(3.2*run+1.5*guard+1.25*breath)
        chest = spine @ turn(UP,(-3*guard+(4.5 if run else 1.8)*sin(p-.22)))
        head = pitch(.8*breath+guard) @ turn(UP,-1.7*sin(p-.39))
        self.rotation.update(spine=spine,chest=chest,head=head)
        for side,s in SIDES:
            anchor = refs['Guard' if guard else 'Peace']
            trail = (41+5*s*cos(p-.4)) if run else (-12 if guard and s<0 else 0)
            for joint in ('upperarm','lowerarm','wrist'):
                key = joint+side
                wing = turn(UP,s*trail) @ turn(FORWARD,s*(1.9*breath+run*2+(2 if guard and s>0 else 0)))
                self.rotation[key] = chest @ wing @ anchor[key]

        for chain,links,lag in [('Ponytail',3,.56),('Upperribbon',2,.71),('Lowerribbon',2,.86)]:
            for j in range(1,links+1):
                wave = sin(p-lag*j)
                self.rotation[chain+str(j)] = head @ turn(UP,(2+run*4)*wave*j*.55) @ pitch(
                    (5*run+(2+run*3)*cos(p-lag*j))*j*.55)
        for j in (1,2):
            wave = sin(p-j*.56)
            self.rotation['Longsash'+str(j)] = turn(FORWARD,(3+run*6)+(2+run*5)*wave*j*.65) @ pitch(-4-run*9+3*wave)
            # Counter the thigh rotations so each panel clears the swinging boot.
            self.rotation['Fronttab'+str(j)] = pitch(-7-run*19+(2+run*7)*wave)
            self.rotation['Backtab'+str(j)] = pitch(7+run*27+(2+run*8)*sin(p-j*.62+.65))


def generate(label):
    assert label in ('A','B') and os.environ['PYTHONHASHSEED']=='0' and bpy.app.version[:2]==(4,1)
    out = DEST/label
    assert out.resolve()==out
    out.mkdir(exist_ok=True,parents=True)
    samples = movement(stock=True)
    bpy.ops.wm.open_mainfile(filepath=str(BASE/'DA04-Rig.blend'))
    sc = bpy.context.scene
    sc.render.fps,sc.render.fps_base = 60,1
    arm = bpy.data.objects['Rig_Medium']
    bpy.context.view_layer.objects.active=arm
    arm.select_set(True)
    bpy.ops.object.mode_set(mode='EDIT')
    arm.data.edit_bones['hips'].use_connect=False
    bpy.ops.object.mode_set(mode='OBJECT')
    bones = json.loads((BASE/'bones.json').read_text())
    assert len(arm.data.bones)==len(bones)==40
    for b in arm.data.bones:
        assert max(abs(u-v) for row,line in zip(b.matrix_local,bones[b.name]['rest']) for u,v in zip(row,line))<1e-6
    refs = references(arm)
    arm.animation_data_create()
    with (out/'reach.csv').open('w',newline='') as stream:
        log=csv.writer(stream)
        log.writerow(('clip','frame','side','x','y','z','roll','margin','knee'))
        for name in ('Peaceful Idle','Combat Idle',*DIRECTIONS):
            action=bpy.data.actions.new(name)
            action.use_fake_user=True
            arm.animation_data.action=action
            previous={}
            for frame in range(TAKES[name]+1):
                pose=Dance(arm)
                try:
                    pose.compose(name,frame%TAKES[name],refs,samples,log)
                except ValueError as e:
                    raise ValueError((name,frame,e)) from e
                pose.bake(arm,frame,previous,stock=True)
            action.frame_range=(0,TAKES[name])
            action.use_frame_range=True
            for curve in action.fcurves:
                assert abs(curve.evaluate(0)-curve.evaluate(TAKES[name]))<1e-5
                for k in curve.keyframe_points:
                    k.interpolation='LINEAR'
    arm.animation_data.action=None
    for b in arm.pose.bones:
        b.matrix_basis=Matrix.Identity(4)
    bpy.context.view_layer.update()
    bpy.ops.object.select_all(action='DESELECT')
    arm.select_set(True)
    bpy.context.view_layer.objects.active=arm
    export(out/'A_Dervish.fbx')
    sc.frame_start,sc.frame_end=0,35
    arm.animation_data.action=bpy.data.actions[RUN]
    sc.frame_set(0)
    bpy.context.preferences.filepaths.save_version=0
    bpy.ops.wm.save_as_mainfile(filepath=str(out/'DA05-Motion.blend'),compress=True)
