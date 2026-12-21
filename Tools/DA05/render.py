"""Blender Workbench, isolated D13 control and DA05 renders, identical floor and projection."""
from pathlib import Path
import bpy, sys, math
from mathutils import Vector
sys.dont_write_bytecode=True
sys.path.insert(0,str(Path(__file__).resolve().parents[1]/'Blender'))
from dervish_actions import RUN, LEFT, RIGHT
from dervish_review import texture
root=Path(__file__).resolve().parents[2]
out=root/'Builds/DA05'
tag=sys.argv[sys.argv.index('--')+1]
assert tag in ('D13','DA05')
dest=out/tag
dest.mkdir(exist_ok=True)
bpy.ops.wm.open_mainfile(filepath=str(out/'A/DA05-Motion.blend'))
arm=bpy.data.objects['Rig_Medium']
if tag=='D13':
    # Mirrored mounting frames are shared. Do not retain any DA05 object or action.
    bpy.context.view_layer.update()
    mounts={k:(arm.matrix_world@arm.pose.bones['handslot.'+k].matrix).inverted()@bpy.data.objects['WarFan.'+k].matrix_world for k in 'lr'}
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.context.scene.render.fps=60
    assets=root/'Assets/_Project'
    bpy.ops.import_scene.fbx(filepath=str(assets/'Animation/Clips/A_Dervish.fbx'),anim_offset=0)
    arm=bpy.data.objects['Rig_Medium']
    bpy.context.view_layer.objects.active=arm
    bpy.ops.object.mode_set(mode='EDIT')
    for b in arm.data.edit_bones:
        b.use_connect=False
    bpy.ops.object.mode_set(mode='OBJECT')
    for key in ('Dervish','WarFan'):
        bpy.ops.import_scene.fbx(filepath=str(assets/f'Art/Characters/Dervish/{key}.fbx'),use_anim=False)
        obj=next(o for o in bpy.context.selected_objects if o.type=='MESH')
        mat=bpy.data.materials.new(key)
        texture(mat,bpy.data.images.load(str(assets/'Art/Characters/Textures/T_Dervish_Albedo.png')))
        obj.data.materials.clear()
        obj.data.materials.append(mat)
        if key=='Dervish':
            obj.parent=arm
            obj.modifiers[0].object=arm
        else:
            fans=[obj,obj.copy()]
            bpy.context.collection.objects.link(fans[1])
    cam=bpy.data.objects.new('Review',bpy.data.cameras.new('Review'))
    bpy.context.collection.objects.link(cam)
    bpy.context.scene.camera=cam
s=bpy.context.scene
cam=s.camera
cam.data.type='ORTHO'
s.render.engine='BLENDER_WORKBENCH'
s.display.shading.color_type='TEXTURE'
s.display.shading.show_cavity=True
s.render.film_transparent=True
s.render.image_settings.file_format='PNG'
s.render.image_settings.color_mode='RGBA'
s.render.resolution_percentage=100
s.view_settings.view_transform='Standard'
s.view_settings.exposure=0
acts={a.name.split('|')[-1]:a for a in bpy.data.actions}
def draw(key,act,t,yaw=0,tilt=6,center=(0,0,1.14),width=2.95,size=320):
    if 'quick' in sys.argv and t!=0:return
    path=dest/(key+'.png')
    arm.animation_data.action=acts[act]
    s.frame_set(int(t),subframe=t-int(t))
    if tag=='D13':
        if act==RUN and t==0:
            assert abs(arm.pose.bones['foot.l'].matrix.translation.y-.151)<.00001
        for f,k in zip(fans,'lr'):
            f.matrix_world=arm.matrix_world@arm.pose.bones['handslot.'+k].matrix@mounts[k]
    cam.data.ortho_scale=width
    a,b=map(math.radians,(yaw,tilt))
    v=Vector((math.sin(a)*math.cos(b),-math.cos(a)*math.cos(b),math.sin(b)))
    cam.location=Vector(center)+v*8
    cam.rotation_euler=(-v).to_track_quat('-Z','Y').to_euler()
    s.render.resolution_x=s.render.resolution_y=size
    s.render.filepath=str(path)
    bpy.ops.render.render(write_still=True)

for j,act in enumerate([RUN,'Run Forward Right',RIGHT,'Run Back Right',RUN,'Run Back Left',LEFT,'Run Forward Left']):
    for i in range(0,36,2):
        draw(f'run{j}-{i}',act,(-i)%36 if j==4 else i,27 if j%4 else 65,size=240)
for i in range(36):
    draw(f'foot{i}',RUN,i,90,0,(0,0,.33),1.04,364)
for j,act in enumerate(['Peaceful Idle','Combat Idle']):
    for i in range(0,[192,144][j],4):
        draw(f'idle{j}-{i}',act,i,0,4,width=3.12,size=420)
        if tag=='DA05':
            draw(f'back{j}-{i}',act,i,155,15,width=3.12,size=420)
            if j:
                for k in 'lr':
                    arm.animation_data.action=acts[act]
                    s.frame_set(i)
                    center=arm.matrix_world@arm.pose.bones['handslot.'+k].matrix.translation
                    draw(f'{k}{i}',act,i,25 if k=='l' else -25,14,center,.56,300)
