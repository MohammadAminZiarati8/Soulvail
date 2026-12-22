import bpy,sys,math
from pathlib import Path
src=Path(__file__).resolve().parents[2]/'Builds/DA07'
for key in ['Fourth/A','A']:
    bpy.ops.wm.open_mainfile(filepath=str(src/key/'DA07-Motion.blend'))
    arm=bpy.data.objects['Rig_Medium']
    arm.animation_data.action=bpy.data.actions['Flinch']
    for n in ('chest','head','Ponytail1','Ponytail2','Ponytail3','Lowerribbon1'):
        v=[]
        for i in range(16):
            bpy.context.scene.frame_set(i)
            q=arm.pose.bones[n].rotation_quaternion.copy()
            if i==0:rest=q.inverted()
            v.append(tuple(round(math.degrees(x),1) for x in (rest@q).to_euler())+(round(math.degrees((rest@q).angle),2),))
        print(key,n,max(v,key=lambda x:x[3]))
