"""Reproject selected Unity BakeMesh extrema using the DA04 topology."""
import sys, math, csv, gzip
from pathlib import Path
sys.dont_write_bytecode=True
tools=Path(__file__).resolve().parents[1]
sys.path[:0]=[str(tools/'DA04'),str(tools/'Blender')]
from measure import mesh, OUT, np
import bpy
import dervish as d
import dervish_review as review
from mathutils import Vector
live='Live' in sys.argv
out=tools.parent/'Builds/DA06'/('Live' if live else 'Unity')
dest=out/('Projection' if live else 'Worst')
assert dest.resolve()==dest
dest.mkdir(exist_ok=True)
rows=list(csv.DictReader((out/'samples.csv').open()))
gaps=list(csv.DictReader((out/'Unity/clearance.csv').open()))
assert len(rows)==len(gaps)>0
wanted=['Fan.l/Fan.r','Hand.l/Hand.r','Arm.l/Arm.r','Arm.l.Binding/Torso','Arm.r.Binding/Torso',
        'Fan.l/Head','Fan.r/Hair','Fan.l/Hand.r','Fan.r/Hand.l','Arm.l.Deltoid/Head.Veil',
        'WebBlade.l/Hand.l','WebBlade.r/Hand.r','Arm.l.Bracer/Head','Boot.l/Boot.r']
indices=[min(range(len(rows)),key=lambda i:float(gaps[i][key])) for key in wanted]
with (out/'worst.csv').open('w',newline='') as fp:
    log=csv.writer(fp)
    log.writerow(['index','pair','mm',*rows[0]])
    for i,(key,k) in enumerate(zip(wanted,indices)):
        log.writerow([i,key,870*float(gaps[k][key]),*rows[k].values()])
if live:
    indices=list(range(0,len(rows),4))
    wanted=['live']*len(indices)
if 'Redraw' in sys.argv:
    saved=np.load(out/'selected.npz')
    assert np.array_equal(saved['indices'],indices)
    samples=saved['samples']
else:
    selected={}
    with gzip.open(out/'baked.gz','rb') as data:
        for k in range(len(rows)):
            buf=data.read(13122*12)
            if k in indices:selected[k]=np.frombuffer(buf,'f').reshape(-1,3)
    samples=np.array([selected[k] for k in indices])
    np.savez_compressed(out/'selected.npz',samples=samples,indices=indices)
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
sc.render.resolution_x=sc.render.resolution_y=480
sc.view_settings.exposure=0
sc.render.image_settings.color_mode='RGBA'
cam=sc.camera
cam.data.type='ORTHO'
for i,key in enumerate(wanted):
    select(i)
    for obj in objects:obj.data.update_tag()
    bpy.context.view_layer.update()
    for j,(yaw,tilt) in enumerate([(18,5),(90,4),(0,57)]):
        if live and j:continue
        center=Vector((0,-.25,1.08))
        zoom=2.16
        if i==13:center,zoom=Vector((0,0,.32)),1.12
        if i in (10,11):
            center=Vector(xyz(f[i,i-10,-4:])[0])
            zoom=.62
        if i==6:center,zoom=Vector((-.5,0,1.38)),2.3
        if j==2:center,zoom=Vector((0,0,1.14)),3.16
        if live:
            center,zoom=Vector((0,0,1.10)),3.60
            yaw,tilt=24,14
        u,v=map(math.radians,(yaw,tilt))
        direction=Vector((math.sin(u)*math.cos(v),-math.cos(u)*math.cos(v),math.sin(v)))
        # Give Workbench a wide culling frustum even on tight hand details.
        close=not live and i in (10,11) and j!=2
        cam.data.ortho_scale=zoom*(4 if close else 1)
        sc.render.resolution_x=sc.render.resolution_y=1920 if close else 480
        cam.location=center+direction*8
        cam.rotation_euler=(-direction).to_track_quat('-Z','Y').to_euler()
        sc.render.filepath=str(dest/f'{i}-{j}{"-wide" if close else ""}.png')
        bpy.ops.render.render(write_still=True)
