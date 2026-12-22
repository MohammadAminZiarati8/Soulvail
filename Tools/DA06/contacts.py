"""Reproject the measured floor failures and matched positive controls in Blender."""
from pathlib import Path
import sys, csv, gzip, math
import bpy
from mathutils import Vector
sys.dont_write_bytecode=True
tools=Path(__file__).resolve().parents[1]
sys.path[:0]=[str(tools/'DA04'),str(tools/'Blender')]
from measure import mesh, OUT, np
import dervish as d
import dervish_review as review
out=tools.parent/'Builds/DA06'
dest=out/'Contacts'
assert dest.resolve()==dest
dest.mkdir(exist_ok=True)
samples=[]
records=[]
with (dest/'failures.csv').open('w',newline='') as fp:
    w=csv.writer(fp)
    for job in ['Unity','Stops','Live']:
        folder=out/job
        rows=list(csv.DictReader((folder/'samples.csv').open()))
        floors=list(csv.DictReader((folder/'Unity/floor.csv').open()))
        assert len(rows)==len(floors)
        if job=='Unity':w.writerow(['job','surface','mm',*rows[0]])
        for r,q in zip(rows,floors):
            if float(q['minY'])<0:
                side=min(('leftHeel','leftToe','rightHeel','rightToe'),key=lambda k:float(q[k]))
                assert q[side]==q['minY']
                w.writerow([job,side,float(q['minY'])*870,*r.values()])
        i=min(range(len(rows)),key=lambda k:float(floors[k]['minY']))
        pick=[i]
        if job!='Live':
            key='Stop-2' if job=='Stops' else 'Crosswind-4'
            pick.append(next(k for k,r in enumerate(rows) if r['study']==key and r['time']==rows[i]['time']))
        with gzip.open(folder/'baked.gz','rb') as stream:
            for k in sorted(pick):
                stream.seek(k*13122*12)
                samples.append(np.frombuffer(stream.read(13122*12),'f').reshape(-1,3))
                records.append([job,rows[k]['study'],rows[k]['time'],float(floors[k]['minY'])*870])
with (dest/'index.csv').open('w',newline='') as fp:csv.writer(fp).writerows(records)
samples=np.array(samples)
np.savez_compressed(dest/'poses.npz',samples=samples)
pcount,fcount=len(mesh('body')[0]),len(mesh('fan')[0])+4
p=samples[:,:pcount]
f=samples[:,pcount:-40].reshape(len(samples),2,fcount,3)
code=(tools/'DA04/baked_views.py').read_text()
exec(code[code.index('d.fresh()'):code.index('cases={')])
sc.render.engine='BLENDER_WORKBENCH'
sc.display.shading.color_type='TEXTURE'
sc.display.shading.show_cavity=True
sc.render.film_transparent=True
sc.render.resolution_percentage=100
sc.render.resolution_x=sc.render.resolution_y=720
sc.render.image_settings.color_mode='RGBA'
sc.view_settings.exposure=0
cam=sc.camera
cam.data.type='ORTHO'
for i in range(len(samples)):
    select(i)
    for obj in objects:obj.data.update_tag()
    bpy.context.view_layer.update()
    for j,(yaw,tilt) in enumerate([(0,0),(90,0),(20,13)]):
        u,v=map(math.radians,(yaw,tilt))
        direction=Vector((math.sin(u)*math.cos(v),-math.cos(u)*math.cos(v),math.sin(v)))
        cam.data.ortho_scale=1.35 if j<2 else 3.40
        cam.location=Vector((0,0,.32 if j<2 else 1.12))+direction*8
        cam.rotation_euler=(-direction).to_track_quat('-Z','Y').to_euler()
        sc.render.filepath=str(dest/f'{i}-{j}.png')
        bpy.ops.render.render(write_still=True)
