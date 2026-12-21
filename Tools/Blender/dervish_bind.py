"""DA04. Staged geometry and static pose probes only. See README."""
import datetime
import hashlib
import json
import os
import sys
from math import radians
import bpy
import numpy as np
from mathutils import Matrix, Vector as V, Quaternion
from io_scene_fbx import export_fbx_bin
import dervish as d
import dervish_review as r
from enemy_atlas import save_png

BASE = d.ROOT/'Builds/DA04'
ANCHORS = {
    'Ponytail': [(-26,171,1937),(-254,591,2040),(-385,605,1539),(-645,852,1308)],
    'Upper ribbon': [(-55,83,1950),(-507,64,1954),(-992,258,1727)],
    'Lower ribbon': [(-73,88,1932),(-767,154,1661),(-787,436,1338)],
    'Front tab': [(149,-181,745),(126,-243,603),(124,-256,434)],
    'Back tab': [(-91,143,714),(-126,220,560),(-156,223,450)],
    'Long sash': [(162,-190,745),(343,-173,495),(371,-46,298)],
}


def mix(a, b=None, t=0):
    if t <= .01:
        return [(a,1.)]
    if t >= .99:
        return [(b,1.)]
    return [(a,1-t),(b,t)]


def weights(obj, v):
    group, label = obj.name.split(' / ')
    x,y,z = v.co
    s = group[-2:]
    if group == 'Head' or label == 'High knot':
        return mix('head')
    if group == 'Hair':
        # Use the original sweep rings so the two sides of a fold rotate together.
        if label == 'High tail':
            k = v.index//11
            if k < 2:
                return mix('head','Ponytail1',k*.8)
            if k <= 4:
                return mix('Ponytail1','Ponytail2',(k-2)/2)
            return mix('Ponytail2','Ponytail3',(k-5)/2)
        prefix = label.replace(' ','')
        k = v.index//6
        if k <= 1:
            return mix('head',prefix+'1',k)
        return mix(prefix+'1',prefix+'2',.5+(k-(2 if label.startswith('Upper') else 3))*.45)
    if group == 'Wrap':
        for name,prefix in [('Short tail','Fronttab'),('Under panel','Fronttab'),
                            ('Back panel','Backtab'),('Long tail','Longsash')]:
            if label == name:
                k = v.index//10
                if k == 0:
                    return mix('hips')
                if k == 1:
                    return mix('hips',prefix+'1',.84)
                return mix(prefix+'1',prefix+'2',.55 if k == 2 and prefix=='Longsash' else 1)
        return mix('hips')
    if group == 'Torso':
        if label.startswith('Neck'):
            return mix('chest','head',(z-1.17)/.12)
        if z < .78:
            return mix('hips','spine',(z-.59)/.18)
        return mix('spine','chest',(z-.78)/.21)
    if group.startswith('Leg'):
        if label == 'Trouser':
            if z > .38:
                return mix('hips','upperleg'+s,(.623-z)/.177)
            return mix('ThighEnd'+s,'lowerleg'+s,(.346-z)/.115)
        if label == 'Shin':
            return mix('ShinEnd'+s,'lowerleg'+s,(z-.135)/.12)
        return mix('lowerleg'+s)
    if group.startswith('Boot'):
        if y < -.055:
            return mix('foot'+s,'toes'+s,(-y-.06)/.117)
        return mix('foot'+s,'ShinEnd'+s,(z-.145)/.085)
    if group.startswith('Arm'):
        if label == 'Deltoid':
            if abs(x)<.33:
                return mix('chest','upperarm'+s,(abs(x)-.116)/.131)
            return mix('upperarm'+s,'lowerarm'+s,(abs(x)-.405)/.12)
        if label == 'Bracer' and abs(x) < .48:
            return mix('upperarm'+s,'lowerarm'+s,(abs(x)-.37)/.105)
        if label == 'Bracer' and abs(x) > .67:
            return mix('lowerarm'+s,'wrist'+s,(abs(x)-.668)/.078)
        return mix('lowerarm'+s)
    assert group.startswith('Hand')
    if label == 'Glove' and v.index < 20:
        return mix('lowerarm'+s,'wrist'+s,.55 if v.index<10 else .86)
    return mix('hand'+s)


def assemble(name, parts, mat, rig, out):
    verts, faces, corners, normals, skin, names = [],[],[],[],[],[]
    basis = rig.matrix_world.inverted().to_3x3() if rig else Matrix.Identity(3)
    for o in parts:
        mesh = o.data
        mesh.calc_loop_triangles()
        base = len(verts)
        for v in mesh.vertices:
            verts.append(basis@v.co)
            names.append(o.name)
            if rig:
                skin.append(weights(o,v))
        for tri in mesh.loop_triangles:
            faces.append(tuple(base+i for i in tri.vertices))
            for i in tri.loops:
                corners.append(tuple(mesh.uv_layers.active.data[i].uv))
                normals.append(basis@mesh.corner_normals[i].vector)
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata(verts,[],faces)
    mesh.materials.append(mat)
    layer = mesh.uv_layers.new()
    for i,uv in enumerate(corners):
        layer.data[i].uv = uv
    for p in mesh.polygons:
        p.use_smooth = True
    mesh.update()
    assert not mesh.validate()
    for e in mesh.edges:
        e.use_edge_sharp = True
    mesh.normals_split_custom_set(normals)
    print('min normal dot',min(n.dot(mesh.corner_normals[i].vector) for i,n in enumerate(normals)))
    assert min(n.dot(mesh.corner_normals[i].vector) for i,n in enumerate(normals))>.99998
    obj = bpy.data.objects.new(name,mesh)
    bpy.context.collection.objects.link(obj)
    obj['part'] = name
    if rig:
        groups = {b.name:obj.vertex_groups.new(name=b.name) for b in rig.data.bones}
        for i,w in enumerate(skin):
            assert 1<=len(w)<=2 and abs(sum(t for _,t in w)-1)<1e-6
            for n,t in w:
                assert 0<t<=1 and not n.startswith('handslot')
                groups[n].add([i],t,'REPLACE')
        obj.parent = rig
        obj.modifiers.new('Rig_Medium','ARMATURE').object = rig
    (out/(name+'.json')).write_text(json.dumps(dict(vertices=[list(p) for p in verts],
        faces=faces,uv=corners,normals=[list(n) for n in normals],weights=skin,parts=names)))
    return obj


def pose(arm, study, rest):
    world = arm.matrix_world.to_quaternion()
    q = {}
    for i,s in enumerate(('.r','.l')):
        for j,key in enumerate(('upperleg','lowerleg','upperarm','lowerarm')):
            k = i*5+j
            a,b = rest[0][k]
            c,e = study[0][k]
            q[key+s] = (b-a).rotation_difference(e-c)
        q['foot'+s] = Quaternion((1,0,0),radians((21 if i==0 else 13) if study[2]>0 else 0))
        q['wrist'+s] = (study[1][i]@rest[1][i].transposed()).to_quaternion()
    result = {}
    for b in arm.pose.bones:
        b.matrix_basis = Matrix.Identity(4)
        if b.name in q:
            bind = world@b.bone.matrix_local.to_quaternion()
            parent = q.get(b.parent.name,Quaternion())
            b.rotation_quaternion = bind.inverted()@parent.inverted()@q[b.name]@bind
        if b.name=='root':
            b.location = (0,study[2]*.001,0)
        local = (b.parent.bone.matrix_local.inverted()@b.bone.matrix_local if b.parent else b.bone.matrix_local)@b.matrix_basis
        w,x,y,z = local.to_quaternion()
        result[b.name] = [x,-y,-z,w]
    bpy.context.view_layer.update()
    return result


def read_stock():
    bpy.ops.import_scene.fbx(filepath=str(d.ADVENTURERS/'Characters/Ranger.fbx'),use_anim=False)
    return next(o for o in bpy.context.scene.objects if o.type=='ARMATURE')


def run():
    assert os.environ.get('PYTHONHASHSEED')=='0' and bpy.app.version[:2]==(4,1)
    label = sys.argv[sys.argv.index('da04')+1]
    assert label in ('A','B')
    out = BASE/label
    out.mkdir(exist_ok=True,parents=True)
    d.OUT = out
    d.fresh()
    stock = read_stock()
    r.joints = {b.name:(stock.matrix_world@b.head_local)*1000 for b in stock.data.bones}
    studies, reports = {},{}
    for name in ('Open','Peace','Combat','Guard','Draw','Glide','Spread','Rest'):
        objects = r.construct(name)
        reports[name] = r.audit(name,objects)
        if name!='Open':
            studies[name] = (r.skeleton,[r.sockets[s][1] for s in (-1,1)],r.drop)
    assert hashlib.sha256(json.dumps(reports,indent=2).replace('\n','\r\n').encode()).hexdigest()=='dcc4cddd08de23bbcf94b8b4eeb1f7f32631df9d6445eb60145c3d9c403bfeee'
    arm = read_stock()
    d.extend(arm,ANCHORS)
    assert len(arm.data.bones)==40
    for o in list(bpy.context.scene.objects):
        if o!=arm and o not in objects:
            bpy.data.objects.remove(o,do_unlink=True)
    paint = bpy.data.materials.new('Dervish')
    body = assemble('Dervish_Body',[o for o in objects if not o.name.startswith('WarFan')],paint,arm,out)
    # DA03's radial face filter omitted the inner pleat wall. Relieve that
    # wall only, leaving knuckles, outer contour, caps, pin and bevels intact.
    src = bpy.data.objects['WarFan.l']
    moved = []
    for v in src.data.vertices:
        if v.co.x>.020 and v.co.length<.114 and abs(v.co.y)>.044:
            moved.append(v.index)
            v.co.x += .006
    src.data.update()
    assert moved and not src.data.validate()
    print('Inner wall',len(moved),'vertices')
    for s in ('.l','.r'):
        web = r.tree(bpy.data.objects['WarFan'+s],{p.index for p in src.data.polygons
                     if max(src.data.vertices[i].co.length for i in p.vertices)>.065
                     and not all(abs(src.data.vertices[i].co.y)>.117 and abs(src.data.vertices[i].co.x)<.016
                                 for i in p.vertices)})
        assert all(not web.overlap(r.tree(o)) for o in objects if o['part']=='Hand'+s)
    prop = assemble('WarFan',[src],paint,None,out)
    sockets = {s:bpy.data.objects['WarFan'+s].matrix_world.copy() for s in ('.l','.r')}
    for o in objects:
        bpy.data.objects.remove(o,do_unlink=True)
    pixels = np.zeros((64,128,3),np.float32)
    for i,col in enumerate(r.COLORS.values()):
        y,x = divmod(i,8)
        pixels[16*y:16*y+16,16*x:16*x+16] = [int(col[j:j+2],16)/255 for j in (0,2,4)]
    save_png(pixels,str(out/'T_Dervish_Albedo.png'))
    header = export_fbx_bin.fbx_header_elements
    export_fbx_bin.fbx_header_elements = lambda root,scene: header(root,scene,datetime.datetime(2026,1,1))
    try:
        d.export('Dervish',[arm,body],out)
        d.export('WarFan',[prop],out)
    finally:
        export_fbx_bin.fbx_header_elements = header
    r.texture(paint,bpy.data.images['Review swatches'])
    bones = {b.name:dict(parent=b.parent.name if b.parent else '',rest=[list(row) for row in b.matrix_local],
             head=list(arm.matrix_world@b.head_local),tip=list(arm.matrix_world@b.tail_local)) for b in arm.data.bones}
    (out/'bones.json').write_text(json.dumps(bones,indent=2))
    fans = []
    for s in ('.l','.r'):
        fan = prop if not fans else prop.copy()
        if fans:
            bpy.context.collection.objects.link(fan)
        fan.name = 'WarFan'+s
        fan.parent,fan.parent_type,fan.parent_bone = arm,'BONE','handslot'+s
        bpy.context.view_layer.update()
        fan.matrix_world = sockets[s]
        fans.append(fan)
    sc = r.studio(24)
    poses = []
    for name,study in studies.items():
        rotations = pose(arm,study,studies['Rest'])
        poses.append(dict(name=name,dy=study[2]*.001,rotations=rotations))
        for i,fan in enumerate(reversed(fans)):
            target = V(reports[name]['links'][i*5+4][1])
            assert (fan.matrix_world.translation-target).length<.00002,(name,fan.name,fan.matrix_world.translation,target,arm.pose.bones["hips"].location)
        if 'render' in sys.argv:
            for a in ([0,90,180,270,45] if name=='Peace' else [0]):
                d.render(sc,name+str(a),1300,1300,2.7 if name=='Peace' else 3.25,(0,0,1.2),a,1)
            if name in ('Peace','Guard'):
                for s,f in zip((1,-1),fans):
                    for j,(az,p) in enumerate([(0,0),(112*s,0),(0,84),(43*s,17),(180,0)]):
                        d.render(sc,name+f.name+str(j),920,840,.475,f.matrix_world.translation,az,p)
    (out/'poses.json').write_text(json.dumps(poses))
    pose(arm,studies['Peace'],studies['Rest'])
    sc.camera.data.type='ORTHO'
    sc.camera.data.ortho_scale=2.7
    sc.camera.location=(0,-8,1.2)
    sc.camera.rotation_euler=(radians(90),0,0)
    arm.show_in_front=True
    arm.data.display_type='STICK'
    r.OUT=out
    r.save(sc,'DA04-Rig')

