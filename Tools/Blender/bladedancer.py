"""B02. Run through Tools/B02/build.py in a factory Blender 4.1 process."""
from pathlib import Path
import datetime
import os
import sys
from math import cos, sin, pi
import bpy
import bmesh
import numpy as np
from mathutils import Vector as V
from io_scene_fbx import export_fbx_bin

sys.dont_write_bytecode = True
sys.path.insert(0, str(Path(__file__).resolve().parent))
import dervish as d
import dervish_bind as bind
import dervish_review as r
from enemy_atlas import save_png

X, Y, Z = r.X, r.Y, r.Z
base_weights = bind.weights


def weights(obj, v):
    if ' / Guard' in obj.name:
        return bind.mix('upperarm.l')
    if ' / Band' in obj.name:
        return bind.mix('upperarm.r')
    return base_weights(obj, v)


def paint(obj, colors):
    mesh = obj.data
    for face in mesh.polygons:
        i = list(r.COLORS).index(colors(face.index))
        for loop in face.loop_indices:
            mesh.uv_layers.active.data[loop].uv = ((i % 8 + .5)/8, 1-(i//8+.5)/4)


def fittings(objects):
    # The compressed forms follow the DA10 rings, leaving the face and grip untouched.
    for obj in objects:
        group, _, name = obj.name.partition(' / ')
        mesh = obj.data
        if name == 'High knot':
            paint(obj, lambda i: ['iron','silver','polish','iron','silver','polish'][min(5,i//14)])
        elif name == 'Headband':
            for v in mesh.vertices:
                a = v.index % 32 * pi/16
                mid = 1.66+.102*cos(a)
                v.co.z = mid + (v.co.z-mid)*.68
            paint(obj, lambda i: ['iron','steel','silver','polish','steel'][min(4,i//32)])
        elif name.startswith('Binding'):
            # Both front and reverse form a V around the forearm.
            s = 1 if group.endswith('.l') else -1
            distal = name.endswith('.001')
            for v in mesh.vertices:
                a = v.index % 12 * pi/6
                v.co.x += s*((.041 if not distal else -.037)+.062*(.5-abs(cos(a))))
                if distal:
                    v.co.y *= 1.075
                    v.co.z = 1.10676+(v.co.z-1.10676)*1.075
            paint(obj, lambda i: ['steel','polish','silver'][min(2,i//12)])
        elif name == 'Linen cuff':
            for v in mesh.vertices:
                a = v.index % 12 * pi/6
                v.co.z += .029 * max(0,-sin(a)) - .045 * max(0,.95-abs(cos(a)))
                v.co.z += (.019 if group.endswith(".l") else -.019)*cos(a)
            paint(obj, lambda i: ['iron','steel','silver','polish','silver','steel'][min(5,i//12)])
        elif name == 'Hip sundial rays':
            # Replace the star with a bevelled diamond behind the existing round dial.
            bpy.data.objects.remove(obj,do_unlink=True)
            continue
        mesh.update()

    r.group = 'Head'
    for s in (-1,1):
        for j in (0,1):
            rows = []
            for a,h,w,t in [(12,0,20,6),(26,-8,30,12),(43,-14,34,14),
                            (58,-7,31,16),(68,24,21,14),(72,77,2,2)]:
                if j:
                    a = 34 + (a-12)*.75
                    h = h*.74-59
                    w *= .8
                # Keep the swept points inside the ear contact plane in the held side fall.
                a *= pi/180
                radial = V((s*sin(a),-cos(a),0))
                center = V((0,16,1660+102*cos(a)+h)) + radial*(397+max(0,h+59*j)*.31)
                rows.append([center+radial*(t*x)+Z*(w*y) for x,y in
                             [(-1,-1),(.65,-1),(1,.15),(.55,1),(-1,1)]])
            r.solid('Vane', rows, lambda i,k: ['steel','silver','polish','silver','iron'][k], False)

    r.group = 'Wrap'
    normal = V((sin(28*pi/180),-cos(28*pi/180),0))
    c = V((166,-233,751))
    r.solid('Diamond',[[c+normal*t+size*(Z*cos(a)+Z.cross(normal)*sin(a))
                       for a in r.d.angles(4)] for t,size in
                       [(-18,106),(-5,119),(6,119),(12,104),(12,97),(6,84)]],
            ['iron','steel','polish','silver','iron'],False)
    for s in (-1,1):
        side = r.side(s)
        r.group = 'Arm'+side
        joint = r.joints['upperarm'+side]
        axis = (r.joints['lowerarm'+side]-joint).normalized()
        if s < 0:
            r.roundel('Band',joint,axis,[(89,76),(92,84),(132,84),(136,75)],['hem','wine','silk'])
        else:
            # Two shallow, overlapping shells ride the upper arm.
            for j in range(2):
                r.roundel('Guard',joint,axis,
                          [(-48,65),(-20,94),(17,104),(48,114),(53,115),(59,87)] if not j else
                          [(18,89),(46,101),(94,109),(100,108),(103,78)],
                          ['steel','silver','silver','polish','iron'] if not j else
                          ['iron','silver','polish','iron'])


def blades(mesh):
    # Retain the DA04 pleats, arc, teeth, pin, handle and both caps. Replace only
    # the seven connected blades. The bevel runs straight from each root to its
    # tip. Facet boundaries curve inward inside the accepted triangular faces.
    bm = bmesh.new()
    bm.from_mesh(mesh)
    remove = {v for v in bm.verts if v.co.length > .30}
    remove.update(n for v in list(remove) for edge in v.link_edges for n in edge.verts)
    assert len(remove)==7*17
    bmesh.ops.delete(bm,geom=list(remove),context='VERTS')
    uv = bm.loops.layers.uv.active
    def face(points, color):
        f = bm.faces.new(points)
        k = list(r.COLORS).index(color)
        for loop in f.loops:
            loop[uv].uv = ((k%8+.5)/8,1-(k//8+.5)/4)

    for i in range(-3,4):
        angle = i*(pi/7-.011)
        ray = V((cos(angle),sin(angle),0))
        side = Z.cross(ray)
        root = .73*.5375
        end = .5375-.005*abs(i)
        tip = bm.verts.new(ray*end)
        rows = []
        for h,w,t,b in [(.219,.044,.008,.90),(root,.13*.5375,.040,.72),
                        (root+.32*(end-root),.68*.13*.5375,.0272,.31),
                        (root+.64*(end-root),.36*.13*.5375,.0144,.25)]:
            # The central slit is integrated into the two faces, with no floating decal.
            row = []
            for sign in (1,-1):
                for x in ([-1,-b,-.044,.044,b] if not i else [-1,-b,0,b]):
                    z = min(1-abs(x)*.92, (1-abs(x))*.24/.17)
                    row.append(bm.verts.new(ray*h+side*(sign*w*x)+Z*(sign*t*z)))
            rows.append(row)
        colors = (['polish','silver','black','polish','edge'] if i==0 else
                  ['polish','cloth','seam','silver'])
        face(rows[0],'iron')
        for k,row in enumerate(rows):
            for j,a in enumerate(row):
                n = (j+1)%len(row)
                polygon = [a,row[n]]
                if k+1==len(rows):
                    polygon.append(tip)
                else:
                    polygon.extend([rows[k+1][n],rows[k+1][j]])
                color = colors[j%len(colors)]
                if i and k==0 and color in ('polish','silver'):
                    color = 'steel'
                if i and (j%len(colors) in (0,3)) and k:
                    color = 'polish' if (j%len(colors)==0)==(i>0) else 'edge'
                face(polygon,color)
    bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces))
    assert all(e.is_manifold for e in bm.edges)
    bm.to_mesh(mesh)
    bm.free()
    mesh.update()
    assert not mesh.validate()


def generate():
    assert bpy.app.version[:2]==(4,1) and os.environ['PYTHONHASHSEED']=='0'
    dest = d.ROOT/'Builds/B02'/sys.argv[-1]
    dest.mkdir()
    d.OUT = dest
    d.fresh()
    stock = bind.read_stock()
    r.joints = {b.name:(stock.matrix_world@b.head_local)*1000 for b in stock.data.bones}
    for key in ('wine','bone','cloth','silver','polish','steel','iron'):
        r.COLORS[key] = d.PALETTE[key]
    objects = r.construct('Rest')
    fittings(objects)
    objects = list(bpy.context.scene.objects)
    arm = bind.read_stock()
    d.extend(arm,bind.ANCHORS)
    assert len(arm.data.bones)==40
    paint = bpy.data.materials.new('Dervish')
    bind.weights = weights
    body = bind.assemble('Dervish_Body',[o for o in objects if not o.name.startswith('WarFan')],paint,arm,dest)
    src = bpy.data.objects['WarFan.l']
    for v in src.data.vertices:
        if v.co.x>.020 and v.co.length<.114 and abs(v.co.y)>.044:
            v.co.x += .006
    blades(src.data)
    prop = bind.assemble('WarFan',[src],paint,None,dest)
    pixels = np.zeros((64,128,3),np.float32)
    for i,col in enumerate(r.COLORS.values()):
        y,x = divmod(i,8)
        pixels[16*y:16*y+16,16*x:16*x+16] = [int(col[j:j+2],16)/255 for j in (0,2,4)]
    save_png(pixels,str(dest/'T_Bladedancer_Albedo.png'))
    header = export_fbx_bin.fbx_header_elements
    export_fbx_bin.fbx_header_elements = lambda root,scene: header(root,scene,datetime.datetime(2026,1,1))
    d.export('Bladedancer',[arm,body],dest)
    d.export('BladedancerFan',[prop],dest)


generate()
