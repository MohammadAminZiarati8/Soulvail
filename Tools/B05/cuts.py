"""Blender 4.1 factory startup, PYTHONHASHSEED=0. Bake only the new masked action."""
import os
import sys
from pathlib import Path
import bpy
from mathutils import Matrix, Vector

root = Path(__file__).resolve().parents[2]
sys.dont_write_bytecode = True
sys.path[:0] = [str(root/"Tools/Blender"), str(root/"Tools/DA05")]
from dervish_actions import SIDES, UP, FORWARD, turn, pitch, smooth, export, dervish
from motion import Dance
import dervish_bind as bind

assert os.environ["PYTHONHASHSEED"] == "0" and bpy.app.version[:2] == (4, 1)
dervish.fresh()
arm = bind.read_stock()
dervish.extend(arm, bind.ANCHORS)
arm.animation_data_create()
action = bpy.data.actions.new("Thousand Cuts")
arm.animation_data.action = action
bpy.context.scene.render.fps = 60


def curve(f, keys):
    for (a, start), (b, end) in zip(keys, keys[1:]):
        if f <= b:
            t = smooth(a, b, f)
            return tuple(x+(y-x)*t for x, y in zip(start, end))
    return keys[-1][1]


# Wind the leading fan high, fold the other underneath, snap both out in
# offset diagonals. Wrist banking trails the elbows. Hips/feet stay masked.
def pose_at(f):
    pose = Dance(arm)
    pose.shift = Vector()
    yaw, lean = curve(f, [(0, (0, 3)), (6, (-16, -3)), (12, (13, 1)),
                          (19, (-6, 8)), (25, (0, 3))])
    head = turn(UP, yaw*.17) @ pitch(1+lean*.34)
    pose.rotation.update(spine=turn(UP, yaw*.35) @ pitch(lean),
                         chest=turn(UP, yaw) @ pitch(lean), head=head)
    for side, s in SIDES:
        carry = (5, -25, 44, -6, 26, -4, -27*s)
        flare = (-16, -7, 17, 15, 5, 12, -32*s)
        fold = (67+4*s, -6+10*s, 111, 1+13*s, 90, 2+15*s, -8*s)
        high = (19, 6, 50, 29, 43, 22, -21*s)
        low = (-12, -26, 19, -6, 8, -9, -38*s)
        keys = [(0, carry), (5, high), (11, fold), (18, low), (25, carry)] if s > 0 else [
            (0, carry), (5, low), (9, fold), (13, fold), (20, flare), (25, carry)]
        a, b, c, d, e, g, bank = curve(f, keys)
        for key, y, h, roll in [("upperarm", a, b, 0), ("lowerarm", c, d, 0), ("wrist", e, g, bank)]:
            pose.rotation[key+side] = turn(UP, -s*y) @ turn(FORWARD, s*h) @ pitch(roll)
    for name, count, lag in [("Ponytail", 3, 1.3), ("Upperribbon", 2, 1.7), ("Lowerribbon", 2, 2.1)]:
        for i in range(1, count+1):
            u = f-i*lag
            sweep = smooth(0, 7, u)-2*smooth(7, 14, u)+smooth(14, 22, u)
            pose.rotation[name+str(i)] = head @ turn(UP, 4*i*sweep) @ pitch(3*i*smooth(7, 16, u))
    for i in (1, 2):
        u = f-i*1.7
        sweep = smooth(0, 7, u)-2*smooth(7, 14, u)+smooth(14, 22, u)
        pose.rotation["Longsash"+str(i)] = turn(FORWARD, 5+3*i*sweep) @ pitch(-7-4*i*sweep)
    return pose


previous = {}
for i in range(26):
    pose_at(i).bake(arm, i, previous, stock=True)
action.frame_range = (0, 25)
action.use_frame_range = True
action.use_fake_user = True
for curve_data in action.fcurves:
    for key in curve_data.keyframe_points:
        key.interpolation = "LINEAR"
arm.animation_data.action = None
for bone in arm.pose.bones:
    bone.matrix_basis = Matrix.Identity(4)
bpy.context.view_layer.update()
bpy.ops.object.select_all(action="DESELECT")
arm.select_set(True)
bpy.context.view_layer.objects.active = arm
export(root/"Assets/_Project/Animation/Clips/A_ThousandCuts.fbx")
