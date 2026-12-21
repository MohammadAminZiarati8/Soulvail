"""Bake Dervish's in-place locomotion and War Fan takes with Blender 4.1.

$env:PYTHONHASHSEED='0'
& 'C:/Program Files/Blender Foundation/Blender 4.1/blender.exe' -b --factory-startup --python-exit-code 1 -P Tools/Blender/dervish_actions.py

Coordinates below are armature space (left, up, forward). The FBX contains
only the skeleton. Rebuilds leave the model, grips and Unity importer alone.
"""

import datetime
import os
import sys
from math import cos, sin, tau, sqrt, radians, asin, degrees
from pathlib import Path

import bpy
from io_scene_fbx import export_fbx_bin
from mathutils import Matrix, Quaternion, Vector

sys.dont_write_bytecode = True
sys.path.insert(0, str(Path(__file__).parent))
import dervish

MOVES = dervish.ADVENTURERS.parent / 'Animations/Rig_Medium'
OUT = dervish.ROOT / 'Assets/_Project/Animation/Clips/A_Dervish.fbx'
FPS = 60
# Keep the D12 ground tracks in metres as the visible body grows.
STRIDE = 1.71072 / dervish.SCALE
TRACK = .08316 / dervish.SCALE
UP = Vector((0, 1, 0))
FORWARD = Vector((0, 0, 1))
SIDES = (('.l', 1), ('.r', -1))
RUN = 'Running_A'
LEFT = 'Running_Strafe_Left'
RIGHT = 'Running_Strafe_Right'
DIRECTIONS = {
    RUN: (0, 1), LEFT: (1, 0), RIGHT: (-1, 0),
    'Run Forward Left': (1, 1), 'Run Forward Right': (-1, 1),
    'Run Back Left': (1, -1), 'Run Back Right': (-1, -1),
}
STRIKES = ('Right Slash', 'Left Slash', 'Twin Slash A', 'Twin Slash B', 'Trance Opening', 'Grand Finale')
GLIDES = {'Wind Glide': (0, 1), 'Glide Left': (1, 0), 'Glide Right': (-1, 0), 'Glide Back': (0, -1)}
TAKES = {'Peaceful Idle': 192, 'Combat Idle': 144, **dict.fromkeys(DIRECTIONS, 36),
         **dict.fromkeys(STRIKES, 60), **dict.fromkeys(GLIDES, 30), 'Crosswind': 30,
         'Flinch': 15, 'Death': 108}


def turn(axis, degrees):
    return Quaternion(Vector(axis), radians(degrees))


def pitch(degrees):
    return turn((1, 0, 0), degrees)


def smooth(a, b, x):
    u = min(1, max(0, (x-a)/(b-a)))
    return u*u*(3-2*u)


def movement(stock=False):
    # Keep the source armatures separate so the exported skeleton never
    # acquires KayKit animation data or a numbered name.
    samples = {}
    for pack, names in [('Basic', [RUN]), ('Advanced', [LEFT, RIGHT])]:
        path = MOVES / f'Rig_Medium_Movement{pack}.fbx'
        bpy.ops.import_scene.fbx(filepath=str(path))
        rig = next(o for o in bpy.context.selected_objects if o.type == 'ARMATURE')
        for name in names:
            action = next(a for a in bpy.data.actions if a.name.endswith('|'+name))
            rig.animation_data.action = action
            first, last = action.frame_range
            frames = []
            for i in range(TAKES[name]):
                # Centre left support at phase zero, also the pivot of the
                # reversed take. Both strafe clips plant a little later.
                t = first + (last-first) * ((i/TAKES[name] + (3 if name == RUN else 4)/24) % 1)
                bpy.context.scene.frame_set(int(t), subframe=t-int(t))
                frame = {}
                for side, _ in SIDES:
                    def delta(joint):
                        b = rig.pose.bones[joint+side]
                        return b.matrix.to_quaternion() @ b.bone.matrix_local.to_quaternion().inverted()

                    ankle = rig.pose.bones['foot'+side].matrix.translation.copy()
                    if not stock:
                        ankle += UP*.58 - delta('upperleg') @ (UP*.20) - delta('lowerleg') @ (UP*.38)
                    frame[side] = ankle, delta('foot')
                frames.append(frame)
            samples[name] = frames
    return samples


def recoil():
    # Hit_A folds forward into the cut. Use Hit_B's backward shoulder
    # check, reducing the much larger head snap and discarding its step.
    bpy.ops.import_scene.fbx(filepath=str(MOVES/'Rig_Medium_General.fbx'))
    rig = next(o for o in bpy.context.selected_objects if o.type == 'ARMATURE')
    action = next(a for a in bpy.data.actions if a.name.endswith('|Hit_B'))
    rig.animation_data.action = action
    first, last = action.frame_range
    bpy.context.scene.frame_set(int(first))
    rest = {n: rig.pose.bones[n].matrix.to_quaternion().inverted() for n in ('chest', 'head')}
    samples = []
    for i in range(TAKES['Flinch']+1):
        t = first + (last-first)*min(1, i/12)
        bpy.context.scene.frame_set(int(t), subframe=t-int(t))
        pose = {}
        for joint, scale in [('chest', .85), ('head', .43)]:
            delta = rig.pose.bones[joint].matrix.to_quaternion() @ rest[joint]
            pose[joint] = Quaternion().slerp(delta, scale)
        samples.append(pose)
    return samples


class Pose:
    """Absolute joint deltas from bind, resolved in parent order at bake time."""

    def __init__(self, arm):
        self.rest = {b.name: b.matrix_local for b in arm.data.bones}
        self.rotation = {}
        self.shift = Vector()
        self.rise = 0
        # D04's mirrored grip, expressed in the rig's local coordinates.
        for side, s in SIDES:
            q = Quaternion((.360392, -.628019, -s*.324950, -s*.608373))
            for joint, local in [('upperarm', q),
                                 ('lowerarm', Quaternion((.982229, .000148, s*.073750, -s*.172592))),
                                 ('wrist', Quaternion()),
                                 ('hand', Quaternion((.956305, .281046, s*.068342, s*.042700)))]:
                if joint != 'upperarm':
                    q = q @ local
                self.rotation[joint+side] = q @ self.rest[joint+side].to_quaternion().inverted()

    def leg(self, side, goal, tilt):
        # Offline two-link solve. The joint lengths include D04's prefab
        # translations. Keep the two skinned end bones on those same pivots.
        a, b, c = [self.rest[n+side].translation + UP*offset for n, offset in
                   [('upperleg', .58), ('lowerleg', .38), ('foot', 0)]]
        ray = goal - (a + self.shift)
        d = ray.length
        u, v = b-a, c-b
        assert d < u.length + v.length, (side, goal, d)
        reach = (u.length_squared - v.length_squared + d*d)/(2*d)
        pole = FORWARD - FORWARD.project(ray)
        knee = ray.normalized()*reach + pole.normalized()*sqrt(u.length_squared-reach*reach)
        self.rotation['upperleg'+side] = u.rotation_difference(knee)
        self.rotation['lowerleg'+side] = v.rotation_difference(ray-knee)
        self.rotation['foot'+side] = tilt

    def legs(self, phase, guard, samples, name, frame):
        if name not in DIRECTIONS:
            self.shift = Vector((.035*sin(phase), -.028-.068*guard+.009*cos(phase*2), 0))
            for side, s in SIDES:
                self.leg(side, Vector((s*(.202+.074*guard), .1452, -.018-s*.117*guard)), turn(UP, s*9))
            return

        # Resolve the diagonals before solving the knees. Blending the four
        # cardinal poses alone pushes the planted boot below the floor.
        lateral, forward = DIRECTIONS[name]
        line = Vector((lateral, 0, forward)).normalized()
        # Transfer weight over the supporting leg, yielding at the knee.
        self.shift = Vector((.020*cos(phase-.16), -.083-.023*cos(2*phase-.20), 0))
        # A chasse closes and opens on each half beat. Keep the two boots
        # on separate tracks even where a diagonal blends into a strafe.
        half = (phase/tau) % .5
        sideways = STRIDE*(.5*smooth(.093, .407, half) - half)*line.x
        for side, s in SIDES:
            t = ((phase/tau + (0 if s == 1 else .5) + .5) % 1) - .5
            # Match ground speed through support. Ease into the recovery
            # arc with the original toe roll and a lighter heel lift.
            free = smooth(.093, .295, abs(t))
            ankle, rotation = samples[RUN][forward*frame][side]
            if lateral:
                foot, tilt = samples[LEFT if lateral > 0 else RIGHT][frame][side]
                ankle = ankle.lerp(foot, abs(line.x))
                rotation = rotation.slerp(tilt, abs(line.x))
            reach = -STRIDE*t*(1-free) - .30*sin(t*tau)*free
            spread = TRACK + .055*free*abs(line.x)
            lift = (.046 + .25*max(0, ankle.y-.145))*free
            # Allow the sole to settle through compression and blends between bearings.
            goal = Vector((s*spread + sideways, .151 + lift, -.01 + line.z*reach - s*line.x*.065))
            roll = .41-.19*abs(line.x)
            self.leg(side, goal, Quaternion().slerp(rotation, roll*free))

    def torso(self, phase, guard, running):
        breath = sin(phase)
        lean = 6 if running else 3*guard
        spine = pitch(lean + 1.8*breath)
        chest = spine @ turn(UP, -12*guard + (5*sin(phase-.18) if running else 2*cos(phase)))
        self.rotation.update(spine=spine, chest=chest, head=pitch(1.2*breath+guard*3))
        for side, s in SIDES:
            # Relax the elbows below the belt on the run, trailing the
            # blades. Keep the grip open through the raised right guard.
            raised = guard and s < 0
            lift = (4 if guard else -14) - 4*running + s*2*breath
            sweep = (-39 if running else -8) + s*4*cos(phase)
            shoulder = chest @ turn(UP, -s*sweep) @ turn(FORWARD, s*lift)
            elbow = shoulder
            if raised:
                shoulder = chest @ turn(UP, 24) @ turn(FORWARD, 10)
                elbow = turn(UP, 16) @ turn(FORWARD, -99+3*breath)
            for joint in ('upperarm', 'lowerarm', 'wrist', 'hand'):
                n = joint+side
                q = shoulder if joint == 'upperarm' else elbow
                if joint == 'hand':
                    q = (turn(UP, 24) @ turn(FORWARD, -16)) if raised else (
                        turn(UP, -s*sweep) @ turn(FORWARD, s*(lift*.42+5*guard)))
                self.rotation[n] = q @ self.rotation[n]

        # A small delayed arc down each chain. The tabs follow the thighs.
        for chain, parent in [('Ponytail', 'head'), ('Upperribbon', 'head'),
                              ('Lowerribbon', 'head'), ('Longsash', None)]:
            for i in range(1, 4 if chain == 'Ponytail' else 3):
                lag = sin(phase - .52*i)
                swing = (3+running*6)*lag
                trail = (10*running + swing)*i*.55
                self.rotation[chain+str(i)] = self.rotation.get(parent, Quaternion()) @ pitch(trail)

    def glide(self, name, t):
        # Four samples in aim space. Bend into the push, float 27 cm above
        # standing height at 0.87 scale, then absorb the landing on both knees.
        x, z = GLIDES[name]
        travel = Vector((x, 0, z))
        bank = Vector((z, 0, -x))
        dip = smooth(0, .10, t) - smooth(.10, .25, t)
        air = smooth(.10, .34, t) - smooth(.70, .92, t)
        land = smooth(.78, .95, t)
        self.shift = UP*(-.04 - .12*dip + .31*air - .11*land)
        for side, s in SIDES:
            tuck = .5 if s == 1 else 1
            ankle = Vector((s*.214, .1452, -.06*s))
            ankle += air*(UP*(.34+.23*tuck) - travel*(.29+.17*tuck))
            self.leg(side, ankle, pitch(24*air*tuck))

        lean = turn(bank, 14*air) @ pitch(8*(dip+land))
        self.rotation.update(spine=lean, chest=lean, head=turn(bank, 4*air))
        spread = smooth(.10, .32, t) - smooth(.73, 1, t)
        for side, s in SIDES:
            lift = 7 - 29*dip + 28*spread - 10*land
            wing = turn(UP, s*(12+9*spread)) @ turn(FORWARD, s*lift)
            palm = turn(UP, s*12) @ turn(FORWARD, s*(lift-26))
            for joint in ('upperarm', 'lowerarm', 'wrist', 'hand'):
                n = joint+side
                self.rotation[n] = (palm if joint == 'hand' else wing) @ self.rotation[n]

        for chain in ('Ponytail', 'Upperribbon', 'Lowerribbon', 'Longsash'):
            for i in range(1, 4 if chain == 'Ponytail' else 3):
                u = t - i*.035
                lag = smooth(.04, .27, u) - smooth(.69, .97, u)
                root = turn(FORWARD, 16*lag) if chain == 'Longsash' else pitch(10*lag)
                self.rotation[chain+str(i)] = turn(bank, i*9*lag) @ root

    def crosswind(self, t):
        # Cross at different heights so the blades clear each other. Frame
        # 22 is the outward cut. The remaining frames carry the wrists apart.
        draw = smooth(0, .45, t)
        cut = smooth(.56, .81, t)
        lean = pitch(3-15*draw+20*cut)
        self.rotation.update(spine=lean, chest=lean, head=pitch(-3*draw+6*cut))
        for side, s in SIDES:
            arc = 20 + 81*draw - 110*cut
            cross = draw-cut
            height = 16 + 25*draw - 11*cut + s*(7*draw-34*cut)
            shoulder = turn(UP, -s*(arc-15-17*cross)) @ turn(FORWARD, s*(height-8-34*cross))
            elbow = turn(UP, -s*(arc+40*cross)) @ turn(FORWARD, s*(height+6+13*cross))
            palm = turn(UP, -s*(arc+40*cross)) @ turn(FORWARD, s*(height-19+18*cross))
            for joint, q in [('upperarm', shoulder), ('lowerarm', elbow),
                             ('wrist', elbow), ('hand', palm)]:
                self.rotation[joint+side] = q @ self.rotation[joint+side]
        for chain in ('Ponytail', 'Upperribbon', 'Lowerribbon', 'Longsash'):
            for i in range(1, 4 if chain == 'Ponytail' else 3):
                u = t-i*.04
                self.rotation[chain+str(i)] = pitch(i*(12*smooth(.58, .92, u)-5*draw))

    def strike(self, name, t):
        # All takes pass the cutting edge at frame 15. The opposite hand
        # prepares during recovery, so consecutive takes need no idle bridge.
        single = {'Right Slash': -1, 'Left Slash': 1}.get(name)
        opening = name == 'Trance Opening'
        finale = name == 'Grand Finale'
        reverse = name == 'Twin Slash B' or finale
        # The view pivots the visual body after the forward release. Carry
        # the fan span through the turn like Melee_2H_Attack_Spin, then fold in.
        spin = (smooth(.25, .48, t) - smooth(.71, .98, t)) if finale else 0
        gather = smooth(0, .11, t)
        cut = smooth(.10, .40, t)
        recover = smooth(.43, .96, t)
        lift = (gather - smooth(.15, .41, t)) if opening else 0
        self.rise = .047*lift
        twist = -single*(-12 - 12*gather + 56*cut - 20*recover) if single else 0
        lean = 3 + 6*(cut-recover) - 7*lift
        self.rotation.update(spine=pitch(lean) @ turn(UP, twist*.36),
                             chest=turn(UP, twist) @ pitch(lean),
                             head=pitch(2+2*(cut-recover)) @ turn(UP, twist*.12))
        for side, s in SIDES:
            if single:
                # Sweep through the centre line with the arm extended. Draw
                # the free elbow back in counterpoint, ready for the next beat.
                if s == single:
                    arc = 8 - 16*gather + 136*cut - 107*recover
                    height = 12 + 19*gather - 4*cut - 20*recover
                    blade = arc - 10 + 8*recover
                else:
                    arc = 23 - 28*cut + 12*recover
                    height = 7 + 7*cut - 2*recover
                    blade = arc - 6
            else:
                # Leave room between the two inner edges even at full reach.
                inward = 1-cut if reverse else cut
                settle = smooth(.40, .72, t) - smooth(.72, 1, t)
                arc = -16 + 78*inward + (1 if reverse else -1)*(11*recover+5*settle)
                height = 20 + 7*gather - 8*cut - 11*settle + 17*lift
                blade = arc*.76 - 3
                height += (10+s*9)*spin
                arc -= s*15*spin
                blade -= s*21*spin
            shoulder = turn(UP, -s*(arc-9)) @ turn(FORWARD, s*height)
            elbow = turn(UP, -s*(arc+6)) @ turn(FORWARD, s*(height+3))
            palm = turn(UP, -s*blade) @ turn(FORWARD, s*(height-23))
            for joint, q in [('upperarm', shoulder), ('lowerarm', elbow),
                             ('wrist', elbow), ('hand', palm)]:
                self.rotation[joint+side] = q @ self.rotation[joint+side]

        # Offset each tip behind its root. Only the free sash chain joins
        # the upper-body action. The thigh tabs follow the planted legs.
        for chain in ('Ponytail', 'Upperribbon', 'Lowerribbon', 'Longsash'):
            for i in range(1, 4 if chain == 'Ponytail' else 3):
                u = t - i*.046
                pull = smooth(.08, .36, u) - smooth(.36, .86, u)
                rise = (smooth(0, .15, u) - smooth(.15, .55, u)) if opening else 0
                drift = (single or (-1 if reverse else 1))*pull*i*6
                if chain == 'Longsash':
                    q = turn(FORWARD, i*(3*pull+13*rise)) @ pitch(6*i*pull)
                else:
                    q = turn(UP, drift) @ pitch(i*(4*pull+10*rise))
                self.rotation[chain+str(i)] = turn(UP, i*13*spin) @ q

    def flinch(self, samples, frame):
        self.rotation.update(samples[frame])
        for chain in ('Ponytail', 'Upperribbon', 'Lowerribbon', 'Longsash'):
            for i in range(1, 4 if chain == 'Ponytail' else 3):
                u = max(0, frame-i)
                pull = smooth(0, 3, u) - smooth(3, 10, u)
                follow = smooth(4, 8, u) - smooth(8, 12, u)
                lag = pitch(i*(6*pull-3*follow))
                parent = Quaternion() if chain == 'Longsash' else self.rotation['head']
                self.rotation[chain+str(i)] = parent @ lag

    def death(self, f):
        # Frames 0-9 receive the landing from any heading. Knees take
        # the weight before the bow, then the left shoulder goes down.
        lower = smooth(9, 28, f)
        kneel = smooth(19, 42, f)
        bow = smooth(38, 59, f)
        fall = smooth(63, 90, f)
        impact = smooth(85, 90, f) - smooth(90, 97, f)
        roll = turn(FORWARD, -97*fall)
        hips = turn(FORWARD, -76*fall)
        self.rotation['hips'] = hips
        # The toe rolls under the shin before weight transfers to the knee.
        toe = kneel*(1-kneel)*(.62-.31*kneel+.66*kneel*(1-kneel))
        pivot = .012*(smooth(63, 69, f)-smooth(69, 77, f))
        self.shift = Vector((.21*fall, -.06-.49*kneel-.045*bow-.085*fall+toe+pivot, -.12*kneel))
        for side, s in SIDES:
            thigh = pitch(-17-10*kneel-10*bow-32*fall)
            shin = turn(FORWARD, -(84+4*s)*fall)
            self.rotation['upperleg'+side] = turn(FORWARD, -(76+40*s-20*fall*sin(tau*.5*fall))*fall) @ thigh
            self.rotation['lowerleg'+side] = shin @ pitch(21+71*kneel-36*fall**5+67*fall*(1-fall))
            self.rotation['foot'+side] = shin @ pitch(108*kneel-27*fall**4)

        spine = roll @ pitch(6+10*kneel+46*bow-41*fall)
        chest = roll @ pitch(6+10*kneel+52*bow-48*fall)
        head = turn(FORWARD, -122*fall) @ pitch(6+10*kneel+63*bow-63*fall+4*impact)
        self.rotation.update(spine=spine, chest=chest, head=head)
        for side, s in SIDES:
            # Keep both open blades clear of the legs. Slide the lower
            # forearm forward and let the far hand trail the falling torso.
            arc = 10 + (38 if s > 0 else 45)*fall
            down = 13+48*lower+11*bow-(81 if s > 0 else 41)*fall
            shoulder = turn(UP, -s*arc) @ turn(FORWARD, -s*down)
            elbow = turn(UP, -s*(arc+12)) @ turn(FORWARD, -s*(down+7))
            self.rotation['upperarm'+side] = shoulder
            self.rotation['lowerarm'+side] = self.rotation['wrist'+side] = elbow

            # At shallow angles the raised ridge touches before the tip.
            # Use both radii and their offsets about D04's wrist pivot.
            height = self.rest['hips'].translation.y + .58 + self.shift.y + (hips @ (UP*.192)).y
            height += (spine @ (UP*.375)).y + (chest @ Vector((s*.212, .1342, 0))).y
            height += (shoulder @ Vector((s*.2415, 0, -.0139))).y
            height += (elbow @ Vector((s*.3335, 0, .0139))).y
            tip = degrees(asin(min(1, height/.635)))-5.25
            ridge = degrees(asin(min(1, height/.506)))-11.2
            angle = 3+14*lower
            angle += (min(tip, ridge)-angle)*smooth(40, 59, f)
            normal = Vector((-s*.097, .955, .281))
            level = turn(UP, s*16) @ normal.rotation_difference(UP)
            palm = turn(UP, -s*arc) @ turn(FORWARD, -s*angle) @ level
            self.rotation['hand'+side] = palm @ self.rotation['hand'+side]

        for chain in ('Ponytail', 'Upperribbon', 'Lowerribbon', 'Longsash'):
            for i in range(1, 4 if chain == 'Ponytail' else 3):
                u = f-i*2
                settle = smooth(76, 91, u)-smooth(91, 102, u)
                lag = smooth(18, 35, u)-smooth(35, 54, u)
                if chain == 'Longsash':
                    q = pitch(73*kneel+8*lag+12*fall) @ turn(FORWARD, 7*fall+13*settle)
                else:
                    q = turn(FORWARD, -84*fall) @ pitch(36*bow-17*fall+10*lag+13*settle)
                self.rotation[chain+str(i)] = q

    def bake(self, arm, frame, previous, stock=False):
        posed = {}
        for bone in arm.pose.bones:
            name = bone.name
            rest = self.rest[name]
            parent = bone.parent
            delta = self.rotation.get(name, Quaternion())
            if parent:
                p = parent.name
                inherited = posed[p] @ self.rest[p].inverted()
                delta = self.rotation.get(name, inherited.to_quaternion())
                pos = inherited @ rest.translation
                if stock:
                    if name == 'hips':
                        pos += self.shift
                elif name == 'hips':
                    pos += self.shift + UP*.58
                elif name == 'spine':
                    pos += UP*self.rise
                elif name.startswith(('lowerleg.', 'ThighEnd.')):
                    pos -= inherited.to_quaternion() @ (UP*.20)
                elif name.startswith(('foot.', 'ShinEnd.')):
                    pos -= inherited.to_quaternion() @ (UP*.38)
                bind = inherited @ rest
            else:
                pos, bind = rest.translation, rest
            posed[name] = Matrix.LocRotScale(pos, delta @ rest.to_quaternion(), None)
            basis = bind.inverted() @ posed[name]
            q = basis.to_quaternion()
            if name in previous and previous[name].dot(q) < 0:
                q.negate()
            previous[name] = q
            bone.rotation_mode = 'QUATERNION'
            bone.location = basis.translation if not stock or name == 'hips' else Vector()
            bone.rotation_quaternion = q
            bone.keyframe_insert('location', frame=frame, group=name)
            bone.keyframe_insert('rotation_quaternion', frame=frame, group=name)


def build():
    if os.environ.get('PYTHONHASHSEED') != '0':
        raise RuntimeError('Set PYTHONHASHSEED=0 for stable FBX node ids.')
    dervish.fresh()
    samples = movement()
    hits = recoil()
    dervish.fresh()
    bpy.context.scene.render.fps = FPS
    bpy.ops.import_scene.fbx(filepath=str(dervish.ADVENTURERS/'Characters/Ranger.fbx'), use_anim=False)
    arm = next(o for o in bpy.context.scene.objects if o.type == 'ARMATURE')
    dervish.extend(arm)
    bpy.ops.object.mode_set(mode='EDIT')
    for b in arm.data.edit_bones:
        b.use_connect = False  # allow the D04 position channels
    bpy.ops.object.mode_set(mode='OBJECT')
    arm.animation_data_create()
    for name, count in TAKES.items():
        action = bpy.data.actions.new(name)
        action.use_fake_user = True
        arm.animation_data.action = action
        previous = {}
        for i in range(count+1):
            pose = Pose(arm)
            phase = tau*(i % count)/count
            guard = name == 'Combat Idle'
            if name == 'Death':
                pose.death(i)
            elif name == 'Flinch':
                pose.flinch(hits, i)
            elif name in GLIDES:
                pose.glide(name, i/count)
            else:
                pose.legs(phase, guard, samples, name, i % count)
            if name == 'Crosswind':
                pose.crosswind(i/count)
            elif name in STRIKES:
                pose.strike(name, i/count)
            elif name not in GLIDES and name not in ('Death', 'Flinch'):
                pose.torso(phase, guard, name in DIRECTIONS)
            pose.bake(arm, i, previous)
        action.frame_range = (0, count)
        action.use_frame_range = True
    arm.animation_data.action = None
    for bone in arm.pose.bones:
        bone.matrix_basis = Matrix.Identity(4)
    bpy.context.view_layer.update()
    bpy.ops.object.select_all(action='DESELECT')
    arm.select_set(True)
    bpy.context.view_layer.objects.active = arm
    export(OUT)


def export(destination):
    header = export_fbx_bin.fbx_header_elements
    export_fbx_bin.fbx_header_elements = lambda root, scene: header(root, scene, datetime.datetime(2026, 1, 1))
    try:
        bpy.ops.export_scene.fbx(filepath=str(destination), use_selection=True, object_types={'ARMATURE'},
            apply_scale_options='FBX_SCALE_ALL', add_leaf_bones=False, use_armature_deform_only=False,
            armature_nodetype='NULL', bake_anim=True, bake_anim_use_all_bones=True,
            bake_anim_use_nla_strips=False, bake_anim_use_all_actions=True, bake_anim_step=1.0,
            bake_anim_force_startend_keying=True, bake_anim_simplify_factor=0.0, path_mode='STRIP')
    finally:
        export_fbx_bin.fbx_header_elements = header


if __name__ == '__main__':
    if '--' in sys.argv:
        args = sys.argv[sys.argv.index('--')+1:]
        if args not in (['da05', 'A'], ['da05', 'B']):
            raise ValueError('Expected -- da05 A or -- da05 B')
        sys.path.insert(0, str(Path(__file__).resolve().parents[1]/'DA05'))
        from motion import generate
        generate(args[1])
    else:
        build()
