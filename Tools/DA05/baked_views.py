"""Blender 4.1 studio projections of measured Unity vertices. Read DA04 topology only."""
import sys, math, csv
from pathlib import Path
sys.dont_write_bytecode=True
tools=Path(__file__).resolve().parents[1]
sys.path[:0]=[str(tools/'DA04'),str(tools/'Blender')]
from measure import mesh, OUT, np
import bpy
import dervish as d
import dervish_review as review
from mathutils import Vector
out=tools.parent/'Builds/DA05'
if '--sixteen' in sys.argv:out=out/'Sixteen'
dest=out/'UnityWorst'
dest.mkdir(exist_ok=True)
rows=list(csv.DictReader((out/'samples.csv').open()))
pcount,fcount=len(mesh('body')[0]),len(mesh('fan')[0])+4
samples=np.memmap(out/'baked.bin','f','r',shape=(len(rows),pcount+2*fcount+40,3))
p=samples[:,:pcount]
f=samples[:,pcount:-40].reshape(len(rows),2,fcount,3)
# Reuse only the mesh builder and normal calculation. The render loop below writes to DA05.
code=(tools/'DA04/baked_views.py').read_text()
exec(code[code.index('d.fresh()'):code.index('cases={')])
sc.render.engine='BLENDER_WORKBENCH'
sc.display.shading.color_type='TEXTURE'
sc.display.shading.show_cavity=True
sc.render.film_transparent=True
sc.render.resolution_percentage=100
sc.render.resolution_x=sc.render.resolution_y=480
sc.view_settings.exposure=0
sc.render.image_settings.color_mode='RGBA'
cam=sc.camera
cam.data.type='ORTHO'
if '--bearings' in sys.argv:
    assert '--sixteen' in sys.argv
    dest=out/'Directions'
    dest.mkdir(exist_ok=True)
    sc.render.resolution_x=sc.render.resolution_y=272
    cam.data.ortho_scale=3.10
    for k in range(16):
        i=next(i for i,v in enumerate(rows) if v['study']=='Base'+str(k*2))
        # Profile on forward and retreat. Oblique view keeps lateral steps visible.
        yaw=65 if k%8==0 else 23
        u,v=map(math.radians,(yaw,7))
        direction=Vector((math.sin(u)*math.cos(v),-math.cos(u)*math.cos(v),math.sin(v)))
        cam.location=Vector((0,0,1.14))+direction*8
        cam.rotation_euler=(-direction).to_track_quat('-Z','Y').to_euler()
        for frame in range(0,72,4):
            select(i+frame)
            for obj in objects:obj.data.update_tag()
            bpy.context.view_layer.update()
            sc.render.filepath=str(dest/f'run{k}-{frame}.png')
            if k==frame==0:
                # Prime the Workbench texture cache before writing the first frame.
                bpy.ops.render.render()
            bpy.ops.render.render(write_still=True)
            if '--first' in sys.argv:sys.exit(0)
    sys.exit(0)
for number,r in enumerate(csv.DictReader((out/'Unity/extrema.csv').open())):
    i=next(i for i,v in enumerate(rows) if (v['study'],v['frame'])==(r['study'],r['frame']))
    select(i)
    for j,(yaw,tilt) in enumerate([(0,3),(90,2),(0,57)]):
        center=Vector((0,0,.37))
        zoom=1.15
        if number in [5,6]:
            center=Vector((-.54,0,1.44))
            zoom=2.05
        if number in [7,8]:
            center=Vector(xyz(f[i,number-7,-4:])[0])
            zoom=.54
            yaw=(35 if j==0 else 116)*(1 if number==7 else -1)
        if j==2:
            center,zoom,yaw=Vector((0,0,1.14)),3.27,0
        # Path trace tight grip views to avoid Workbench prop culling.
        sc.render.engine='CYCLES' if number in (7,8) and j!=2 else 'BLENDER_WORKBENCH'
        sc.render.use_persistent_data=False
        sc.cycles.samples=6
        for obj in objects:
            obj.data.update_tag()
        bpy.context.view_layer.update()
        cam.data.ortho_scale=zoom
        u,v=map(math.radians,(yaw,tilt))
        direction=Vector((math.sin(u)*math.cos(v),-math.cos(u)*math.cos(v),math.sin(v)))
        cam.location=center+direction*8
        cam.rotation_euler=(-direction).to_track_quat('-Z','Y').to_euler()
        sc.render.filepath=str(dest/f'{number}-{j}.png')
        bpy.ops.render.render(write_still=True)

