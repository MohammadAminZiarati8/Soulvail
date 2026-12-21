"""DA03 | static, socket-centred coloured construction. See README for review commands.

Coordinates below are thousandths of a rig unit. +X is anatomical left,
-Y is forward. Each piece is a closed solid. No binding or production writes.
"""
import hashlib
import json
import os
import sys
from collections import defaultdict
from math import cos, sin, pi, sqrt, radians, tan, isfinite
from pathlib import Path

import bpy
import bmesh
from mathutils import Vector as V, Matrix
from mathutils.bvhtree import BVHTree
import dervish as d

OUT = d.ROOT / 'Builds/DA03'
COLORS = dict(d.PALETTE, skin='A95A40', hair='201E26', lock='28252F', black='18151C',
              iris='281B1C', wine='931632', dark='621126', silk='AF1939', hem='80112C',
              cloth='302D35', fold='26232B', bone='FFEBDA', linen='E2C3B3', hide='422B29',
              leather='624039', steel='9996A2', silver='C6C4CE', polish='EAE8F1', iron='686574')
Z = V((0,0,1))
Y = V((0,1,0))
X = V((1,0,0))


def atlas():
    mat = bpy.data.materials.new('Pomegranate | DA03')
    mat.use_nodes = True
    image = bpy.data.images.new('Review swatches', 128, 64, alpha=False)
    pixels = []
    for y in range(63,-1,-1):
        for x in range(128):
            i = y//16*8+x//16
            rgb = list(COLORS.values())[i] if i<len(COLORS) else '000000'
            pixels.extend([int(rgb[j:j+2],16)/255 for j in (0,2,4)]+[1])
    image.pixels[:] = pixels
    image.pack()
    texture(mat, image)
    return mat


def texture(mat, image):
    mat.use_nodes = True
    node = mat.node_tree.nodes.new('ShaderNodeTexImage')
    node.image = image
    node.interpolation = 'Closest'
    bs = mat.node_tree.nodes.get('Principled BSDF')
    bs.inputs['Roughness'].default_value = .86
    bs.inputs['Specular IOR Level'].default_value = .16
    mat.node_tree.links.new(node.outputs[0],bs.inputs['Base Color'])


def frame(x,y,z):
    return Matrix((x,y,z)).transposed()


def solid(name, rows, color, smooth=True):
    # Reuse D04's oriented loft and palette order without flattening the normals.
    obj = d.loft(group+' / '+name, [[(p[0]*.4,p[1]*.4,972-p[2]*.4) for p in row]
                                    for row in rows], color)
    data = obj.data
    uv = data.uv_layers.new()
    for f in data.polygons:
        index = list(COLORS).index(data.materials[f.material_index].name)
        for i in f.loop_indices:
            uv.data[i].uv = ((index%8+.5)/8,1-(index//8+.5)/4)
        f.material_index = 0
        f.use_smooth = smooth and f.index<len(data.polygons)-2
    data.materials.clear()
    data.materials.append(paint)
    bm = bmesh.new()
    bm.from_mesh(data)
    for edge in bm.edges:
        if edge.calc_face_angle(0)>radians(49):
            edge.smooth = False
    bm.to_mesh(data)
    bm.free()
    data.update()
    obj['part'] = group
    return obj


def roundel(name, origin, axis, rings, color, n=12, smooth=True, up=Y):
    v = axis.normalized()
    u = up.cross(v).normalized()
    w = v.cross(u)
    return solid(name, [[V(origin)+v*h+u*(r*cos(a))+w*(r*sin(a)) for a in d.angles(n)]
                        for h,r in rings],color,smooth)


def form(name, rings, color, n=16, smooth=True):
    return solid(name, [[V((x+w*sin(a),y-r*cos(a),z)) for a in d.angles(n)]
                        for z,w,r,x,y in rings],color,smooth)


def sweep(name, path, color, n=8, smooth=False, up=Y, phase=0):
    rows = []
    for i,(*p,w,r) in enumerate(path):
        v = (V(path[min(len(path)-1,i+1)][:3])-V(path[max(0,i-1)][:3])).normalized()
        u = up.cross(v).normalized()
        rows.append([V(p)+u*(w*cos(a))+v.cross(u)*(r*sin(a)) for a in d.angles(n,phase)])
    return solid(name,rows,color,smooth)


def dial(name, center, r, angle=0, rays=False):
    a = radians(angle)
    normal = V((sin(a),-cos(a),0))
    u = Z.cross(normal)
    c = V(center)
    if rays:
        solid(name+' rays',[[c+normal*t+r*(u*sin(b)+Z*cos(b))*(1.36 if i%2==0 else .92)
                             for i,b in enumerate(d.angles(16))] for t in (-13,2)],'steel',False)
    roundel(name,c,normal,[(-28,.86*r),(-7,r),(7,r),(16,.87*r),(18,.74*r)],
            ['iron','steel','polish','silver'],16,False,Z)
    solid('Slit',[[c+u*x*r+Z*z*r+normal*t for x,z in [(-.1,.56),(.1,.56),(.08,-.51),(-.08,-.51)]]
                  for t in (15,20)],'black',False)


def head():
    global group
    group = 'Head'
    form('Cheeks',[(1240,121,135,0,0),(1305,237,235,0,-15),(1415,325,318,0,-17),
                   (1530,356,350,0,-13),(1650,352,348,0,-8),(1770,320,310,0,-3),
                   (1880,222,215,0,0)],'skin',24)
    for s in (-1,1):
        # Elliptical inset ear, slightly cupped at its centre.
        solid('Ear',[[V((s*(360+w*sin(a)),y+22*sin(a),1480+r*cos(a))) for a in d.angles(12)]
                     for y,w,r in [(48,35,55),(2,66,95),(-34,65,90),(-51,50,73),(-38,30,45)]],
              ['cheek','skin','skin','cheek'])
        center = V((s*163,-319,1531))
        normal = V((s*.44,-.898,0))
        side = Z.cross(normal)
        solid('Eye',[[center+side*(35*w*sin(a))+Z*(56*w*cos(a))+normal*t
                      for a in d.angles(12)] for t,w in [(-25,.72),(-3,1),(10,.92),(17,.56)]],
              'iris')
        # Broad tilted brow with bevelled ends following forehead curvature.
        rows = []
        for x,y,z,h in [(90,-345,1599,18),(97,-343,1601,25),(183,-302,1633,29),
                        (246,-255,1660,27),(253,-246,1661,19)]:
            rows.append([V((s*x,y+b,z+t*h)) for b,t in
                         [(26,-1),(-14,-1),(-22,-.74),(-22,.74),(-15,1),(26,1)]])
        solid('Brow',rows,'black',False)
        form('Cheek lock',[(1257,4,6,s*257,-252),(1328,49,56,s*300,-220),
                            (1445,43,61,s*315,-199),(1560,44,74,s*309,-191),
                            (1659,63,78,s*292,-160),(1747,43,47,s*254,-136)],'hair',7,False)
    # The veil rises to a shallow point between the eyes.
    solid('Veil',[[V((w*sin(a),y-r*cos(a),z+peak*max(0,cos(a))**5))
                   for a in d.angles(24)] for z,w,r,y,peak in [
                       (1222,125,155,-41,0),(1254,220,253,-39,0),(1325,311,337,-24,0),
                       (1386,348,350,-36,38),(1417,351,358,-28,63),(1419,331,337,-24,55)]],
          ['hem','wine','wine','silk','hem'])
    # Hairline rises at the forehead and falls behind the ears.
    solid('Crown',[[V((w*sin(a),y-r*cos(a),z+lift*cos(a))) for a in d.angles(20)]
                   for z,w,r,y,lift in [(1345,107,105,106,38),(1420,285,282,54,151),
                      (1540,355,359,26,159),(1697,373,371,19,112),(1790,354,350,22,72),
                      (1900,280,282,30,30),(1975,159,165,40,9),(1996,70,78,43,0)]],
          'hair',False)
    solid('Headband',[[V((w*sin(a),16-w*cos(a),z+102*cos(a))) for a in d.angles(32)]
                      for z,w in [(1616,358),(1618,387),(1626,395),(1695,392),(1704,383),(1703,355)]],
          ['linen','bone','bone','light','linen'])
    dial('Meridian',(0,-378,1760),104)
    group = 'Hair'
    sweep('High tail',[(0,125,1900,126,126),(-105,263,2056,144,191),
                       (-196,404,2112,252,297),(-254,591,2040,305,353),
                       (-310,659,1879,298,331),(-358,667,1718,245,268),
                       (-385,605,1539,183,219),(-424,634,1380,127,161),
                       (-511,707,1287,71,87),(-645,852,1308,8,7)],'hair',11,False,X,.12)
    roundel('High knot',(-26,171,1937),V((-.46,.69,.74)),
            [(-73,165),(-39,194),(5,203),(17,196),(49,204),(83,186),(99,154)],
            ['hem','wine','silk','wine','silk','hem'],14,False)
    for name,path in [('Upper ribbon',[(-55,83,1950,32,28),(-293,50,1907,40,22),
            (-507,64,1954,53,24),(-701,126,1969,59,25),(-873,193,1897,52,22),
            (-992,258,1727,4,3)]),('Lower ribbon',[(-73,88,1932,27,24),
            (-305,55,1832,43,20),(-522,73,1761,62,24),(-767,154,1661,76,23),
            (-865,231,1515,70,23),(-864,326,1422,53,21),(-787,436,1338,5,4)])]:
        sweep(name,path,lambda i,j: ['silk','wine','hem','wine','silk','wine'][j],6)


def clothing():
    global group
    group = 'Torso'
    form('Tunic',[(568,225,172,0,3),(788,177,150,0,0),(871,188,153,0,0),
                  (989,222,184,0,-12),(1108,222,149,0,0),(1170,139,112,0,0),
                  (1260,93,85,0,0)],'cloth')
    for i in range(2):
        solid('Neck wrap',[[V((w*sin(a),-r*cos(a),z+(-1)**i*45*sin(a)+31*i))
                    for a in d.angles(16)] for z,w,r in [(1114,110,115),(1126,144,143),
                    (1186,160,151),(1223,128,127)]],['dark','wine','hem'])
    # Bias cut with folded edges. Colour the steps in the weave itself.
    angles = sorted([a for t in range(12) for a in (t*pi/6,t*pi/6+.102)])
    def stripe(i,j):
        if i in (0,6):
            return 'linen'
        return 'wine' if (i==3 and j%2==0 or i==(2 if (j//2)%2 else 4) and j%2 or
                          j%2==0 and i in (2,4)) else 'bone'
    solid('Stepped sash',[[V(((224+t*25+extra)*sin(a),
              -10-(197+extra+5*cos(a)+6*cos(pi*t))*cos(a),
              1008+99*sin(a)+t*(77-25*sin(a))+56*max(0,sin(a))**4))
                 for a in angles] for t,extra in [(-1,-48),(-1,5),(-.38,8),(-.14,9),
                  (.05,9),(.36,8),(1,5),(1,-66)]],stripe)
    group = 'Wrap'
    form('Foundation',[(559,266,195,0,0),(633,303,226,0,0),(749,246,199,0,0),(820,199,164,0,0)],'hem',20)
    for i in range(3):
        def wrap(a,t,p):
            x = sin(a)
            k = (i+t)/3
            w = 205+124*k+p
            r = 171+66*k+p
            h = 830-198*k+(1 if i!=1 else -1)*x*(14+26*k)*cos(a)+23*x*k-32*x*x*k
            return V((w*x,-r*cos(a)*(1+.28*x*x*k),h))
        solid('Fold '+str(i),[[wrap(a,t,p) for a in d.angles(20)] for t,p in
              [(-.29,-10),(-.27,8),(-.15,12),(.95,12),(1,6),(1,-9)]],
              ['dark','silk','wine' if i!=1 else 'hem','wine','dark'])
    # Short panels and divided tails with stepped checks on front and back.
    def tab(name, specs, color, patterned=False):
        rows = []
        for x,y,z,w,lean in specs:
            rows.append([V((x+w*u,y+v*(12-4*u*u)+u*lean,z-u*w*.26)) for v in (-1,1)
                         for u in ([-1,-.5,0,.5,1] if v<0 else [1,.5,0,-.5,-1])])
        def check(i,j):
            if patterned and (i==5 or (2<=i<=4 and (i+j+(j>=5))%2==0)):
                return 'bone'
            return color
        solid(name, rows, check, False)
    tab('Back panel',[(-91,143,714,58,14),(-126,220,560,71,20),(-156,223,450,69,18)],'hem')
    tab('Under panel',[(142,-171,752,42,15),(199,-224,537,49,10),(218,-231,470,9,7)],'bone')
    tab('Short tail',[(149,-181,745,61,23),(126,-243,603,79,16),(118,-247,551,80,13),
         (119,-250,528,81,12),(120,-252,505,81,12),(121,-254,482,82,12),(124,-256,434,84,12)],'wine',True)
    tab('Long tail',[(162,-190,745,47,18),(268,-213,609,57,38),(343,-173,495,59,48),
         (353,-157,471,60,48),(361,-142,447,60,48),(367,-127,423,59,46),
         (374,-96,373,61,43),(371,-46,298,4,3)],'wine',True)
    dial('Hip sundial',(166,-233,751),76,28,True)


def solve(a, b, l, m, pole):
    ray = b-a
    t = ray.length
    assert abs(l-m)<t<=l+m+.001, (a,b,t,l+m)
    h = (l*l-m*m+t*t)/(2*t)
    return a+ray.normalized()*h+(pole-pole.project(ray)).normalized()*sqrt(max(0,l*l-h*h))


def leg(s, pose):
    global group
    group = 'Leg'+side(s)
    root = joints['upperleg'+side(s)]
    foot = joints['foot'+side(s)].copy()
    knee = joints['lowerleg'+side(s)]
    if pose=='Glide':
        foot += V((0,137 if s>0 else 210,46 if s>0 else 92))
    if pose in ('Guard','Combat','Draw'):
        foot += V((s*30,59*s,0))
    foot.z -= min(drop,0)
    knee = solve(root,foot,(root-knee).length,(joints['foot'+side(s)]-knee).length,-Y)
    skeleton.extend([(root,knee),(knee,foot)])
    def pants(z,w,r,p):
        return (z,w,r,p.x,p.y)
    form('Trouser',[pants(knee.z-10,92,96,knee),pants(knee.z+27,123,128,knee),
                    pants(knee.z+83,159,165,knee),pants(knee.z+158,177,183,knee),
                    pants(root.z+25,174,180,root),pants(root.z+119,131,140,root)],'cloth',12)
    shin = (knee-foot).normalized()
    roundel('Shin',foot,shin,[(-13,75),(46,90),(155,98)],'leather')
    roundel('Linen cuff',foot,shin,[(68,96),(69,115),(84,119),(133,112),(139,117),
                (157,118),(164,99)],['linen','bone','bone','linen','bone','light'])
    group = 'Boot'+side(s)
    # Inner edge inside 95.59 mm even at the ball of the foot.
    def boot(name,specs,c):
        rows = []
        for h,w,r,y in specs:
            toe = Matrix.Rotation(radians(21 if s<0 else 13) if pose=='Glide' else 0,3,'X')
            rows.append([foot+toe@V((s*(36+w*sin(a)*(1-.11*cos(a))),y-r*cos(a),h-145.2))
                         for a in d.angles(14)])
        solid(name,rows,c)
    boot('Sole',[(0,112,176,-58),(8,126,189,-58),(43,127,190,-58),
                 (49,121,187,-58)],['sole','hide','sole'])
    boot('Toe',[(39,123,185,-58),(92,122,177,-58),(137,106,149,-43),
                (161,96,120,-13),(197,94,97,-3)],'leather')


def side(s):
    return '.l' if s>0 else '.r'


def arm(s,pose):
    global group
    suffix = side(s)
    group = 'Arm'+suffix
    shoulder,elbow0,wrist0,slot = [joints[k+suffix] for k in ('upperarm','lowerarm','wrist','handslot')]
    l,m = (elbow0-shoulder).length,(wrist0-elbow0).length
    # Wrist offsets relative to shoulder, fan elevation and presentation roll.
    params = {'Open':(304,-78,-376,-62,0),'Peace':(322,-130,-348,-14,9),
              'Spread':(478,-106,-56,0,40),'Glide':(464,92,42,3,61),
              'Rest':((wrist0.x-shoulder.x)*s,0,0,0,80)}
    params.update({'Combat':(374,-268,75,7,23),'Guard':(459,-151,107,9,8),
                   'Draw':(401,174,-119,-16,48)} if s<0 else
                  {'Combat':(313,-196,-282,-12,32),'Guard':(360,-137,-277,-7,15),
                   'Draw':(225,-382,-132,-16,48)})
    dx,y,z,angle,roll = params[pose]
    wrist = shoulder+V((s*dx,y,z))
    elbow = solve(shoulder,wrist,l,m,V((s*.44,1,-.46))) if pose!='Rest' else elbow0
    u,v = (elbow-shoulder)/l,(wrist-elbow)/m
    roundel('Deltoid',shoulder,u,[(-100,38),(-73,77),(-22,91),(26,88),
            (81,77),(134,78),(209,63),(246,65),(281,47),(294,25)],'skin')
    roundel('Bracer',elbow,v,[(-39,47),(-13,65),(22,83),(49,89),(106,88),(112,83),
            (118,87),(178,81),(185,77),(220,71),(251,63),(277,58)],
            ['skin','skin','hide','leather','sole','hide','leather','hide','hide','sole','hide'])
    for t,r in [(22,97),(187,85)]:
        roundel('Binding',elbow,v,[(t-2,r-9),(t+2,r),(t+40,r-2),(t+46,r-10)],
                ['polish','silver','steel'])
    # D13 mirrored socket rotations in Blender basis. Rotate the whole hand frame.
    x = V((s*cos(radians(angle)),0,sin(radians(angle))))
    n = -Y*cos(radians(roll))+Z*sin(radians(roll))
    b = n.cross(x).normalized()
    yaw = {'Peace':12,'Open':14,'Guard':13,'Combat':30,'Draw':0 if s<0 else 56,'Spread':12}.get(pose,0)
    basis = Matrix.Rotation(-s*radians(yaw),3,'Z')@frame(x,b,x.cross(b))
    x,b = basis.col[0],basis.col[1]
    rest = frame(s*X,s*(Y*cos(radians(10))+Z*sin(radians(10))),-Y*sin(radians(10))+Z*cos(radians(10)))
    assert abs((elbow-shoulder).length-l)<.001 and abs((wrist-elbow).length-m)<.001
    assert x.angle(v)<radians(41),(pose,s,x.angle(v))
    grip = wrist+basis@rest.transposed()@(slot-wrist0)
    skeleton.extend([(shoulder,elbow),(elbow,wrist),(wrist,grip)])
    assert abs((grip-wrist).length-(slot-wrist0).length)<.001
    sockets[s] = grip,basis
    group = 'Hand'+suffix
    palm = grip-x*86
    solid('Glove',[[p+b*(w*sin(a))+basis.col[2]*(r*cos(a)) for a in d.angles(10)]
                   for p,w,r in [(wrist-x*22,53,53),(wrist,66,64),(wrist.lerp(palm,.59),84,65),
                                 (palm,98,58),(grip-x*55,96,39),(grip-x*36,84,25)]],'hide')
    def local(p):
        a,h,z = p
        return grip+basis@V((a,h*s,z))
    opened = pose=='Open'
    for i,h in enumerate((70,23,-23,-69)):
        if opened:
            length = (72,88,78,56)[i]
            path = [(-43,h*.9,2,24),(-8,h,5,24),(24,h*1.1,10,22),
                    (length,h*1.22,15,20),(length+10,h*1.22,18,14)]
        else:
            k = 1 if i in (1,2) else 1.14
            path = [(-55,h,-17,24),(0,h,-21,23),(24*k,h,-21,23),(41*k,h,0,22),
                    (27*k,h,23,22),(0,h,21,22),(-41,h,17,20)]
        if opened:
            sweep('Finger '+str(i+1),[(*local((a,h,z)),r,r*.96) for a,h,z,r in path],
                  ['hide','hide','skin','skin'],7,True,b)
        else:
            rows = []
            for j,(a,h,z,r) in enumerate(path):
                q = radians([-5,0,41,90,139,180,191][j])
                w = 15 if abs(h)>45 else (13 if j==3 else 8.5)
                height = 17 if abs(h)<40 and j in (1,5) else r
                rows.append([local((a+sin(q)*w*cos(t),h+height*sin(t),z-cos(q)*w*cos(t))) for t in d.angles(8)])
            solid('Curl '+str(i+1),rows,['hide','hide','skin','skin','skin','skin'])
    thumb = [(-83,50,24,34),(-71,76,45,34),(-48,95,55,33),(3,85,54,30),(25,78,51,17)]
    if opened:
        thumb = [(-99,54,23,30),(-77,96,39,33),(-53,129,46,29),(-25,146,49,24),(-12,150,48,13)]
    sweep('Thumb',[(*local((a,h,z)),r,r) for a,h,z,r in thumb],['hide','hide','skin','skin'],8,True,basis.col[2])


def fan():
    global group
    group = 'Fan'
    radius = 537.5
    for i in range(-3,4):
        angle = i*(pi/7-.011)
        ray = V((cos(angle),sin(angle),0))
        sideway = Z.cross(ray)
        rows = []
        for h,w,t in [(219,44,8),(.73*radius,.13*radius,40)]:
            rows.append([ray*h+sideway*(w*x)+Z*(t*z) for x,z in
                         [(-1,0),(-.83,.24),(0,1),(.83,.24),(1,0),(.83,-.24),(0,-1),(-.83,-.24)]])
        # Eight triangular bevel facets converge to a single actual tip.
        obj = solid('Blade '+str(i),rows,lambda a,j:
                    ['edge','polish','steel','silver','edge','polish','steel','silver'][j],False)
        bm = bmesh.new()
        bm.from_mesh(obj.data)
        cap = max(bm.faces,key=lambda f: f.calc_center_median().dot(ray))
        bm.faces.remove(cap)
        tip = bm.verts.new(ray*((radius-5*abs(i))*.001))
        bm.verts.ensure_lookup_table()
        uv = bm.loops.layers.uv.active
        for j in range(8):
            a,b = bm.verts[8+j],bm.verts[8+(j+1)%8]
            edge = bm.edges.get((a,b))
            sample = edge.link_faces[0].loops[0][uv].uv.copy()
            face = bm.faces.new([a,b,tip])
            for loop in face.loops:
                loop[uv].uv = sample
        bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces))
        bm.to_mesh(obj.data)
        bm.free()
    def polar(a,r,z):
        return V((r*cos(a),r*sin(a),z))
    def ring(name,r,R,t,n,color):
        rows = []
        for j in range(n+1):
            a = pi*(j/n-.5)
            h = t if name!='Pleats' or j%2 else t*.46
            inner = sqrt(68**2+(89*sin(a))**2) if name=='Pleats' else r
            rows.append([polar(a,k,z) for k,z in [(inner,-h),(R,-h),(R,h),(inner,h)]])
        solid(name, rows, color,False)
    ring('Pleats',104,190,16,28,lambda i,j: 'wine' if i%2 else 'dark')
    solid('Arc',[[polar(a,r,z) for r,z in [(174,-19),(184,-21),(208,-21),(259,-18),
                   (259,18),(208,21),(184,21),(174,19)]] for a in [pi*(i/14-.5) for i in range(15)]],
          lambda i,j:'bone' if j in (1,5) else 'wine',False)
    for i in range(-3,4):
        solid('Hour',[[polar(i*pi/7+a,k,z) for k,z in [(204,-23),(241,-23),(241,23),(204,23)]]
                      for a in (-.059,.059)],'bone',False)
    roundel('Grip',(0,0,0),Y,[(-118,14),(118,14)],'hide',8,True,Z)
    roundel('Pin',(0,0,0),Z,[(-35,5),(35,5)],'iron',10)
    for s in (-1,1):
        roundel('Pivot',(0,0,0),Z*s,[(33,45),(37,46),(39,38),(40,26)],
                ['iron','polish','silver'],12)
    parts = [o for o in bpy.context.scene.objects if o.get('part')=='Fan']
    bpy.ops.object.select_all(action='DESELECT')
    for o in parts:
        o.select_set(True)
    bpy.context.view_layer.objects.active = parts[0]
    bpy.ops.object.join()
    obj = bpy.context.object
    for s in (-1,1):
        grip,basis = sockets[s]
        f = obj if s<0 else bpy.data.objects.new('Fan',obj.data)
        if s>0:
            bpy.context.collection.objects.link(f)
        f.name = f['part'] = 'WarFan'+side(s)
        f.matrix_world = Matrix.Translation(grip*.001)@basis.to_4x4()


def construct(pose):
    global paint, sockets, skeleton, drop
    d.fresh()
    sockets,skeleton = {},[]
    drop = {'Combat':-31,'Guard':-23,'Draw':-34,'Glide':310}.get(pose,0)
    paint = atlas()
    head()
    clothing()
    for s in (-1,1):
        leg(s,pose)
        arm(s,pose)
    if pose!='Open':
        fan()
    objects = list(bpy.context.scene.objects)
    for obj in objects:
        obj.location.z += drop*.001
    bpy.context.view_layer.update()
    return objects


def studio(samples):
    sc = d.studio()
    for o in list(sc.objects):
        if o.type=='MESH' and not o.get('part'):
            bpy.data.objects.remove(o,do_unlink=True)
        elif o.type=='LIGHT':
            o.data.color = (1,.966,.97) if o.location.x<0 else (.9,.94,1)
            o.data.size = 4
    sc.render.film_transparent = True
    sc.render.use_persistent_data = True
    sc.cycles.samples = samples
    sc.cycles.max_bounces = 2
    sc.view_settings.view_transform = 'Standard'
    sc.view_settings.look = 'None'
    sc.view_settings.exposure = -.32
    sc.world.node_tree.nodes.get('Background').inputs[0].default_value = (.46,.46,.54,1)
    if 'gpu' in sys.argv:
        prefs = bpy.context.preferences.addons['cycles'].preferences
        prefs.compute_device_type = 'OPTIX'
        prefs.get_devices()
        for device in prefs.devices:
            device.use = device.type=='OPTIX'
        sc.cycles.device = 'GPU'
        sc.cycles.denoiser = 'OPTIX'
    return sc


def run():
    global joints
    assert os.environ.get('PYTHONHASHSEED')=='0'
    OUT.mkdir(parents=True,exist_ok=True)
    d.OUT = OUT
    d.fresh()
    bpy.ops.import_scene.fbx(filepath=str(d.ADVENTURERS/'Characters/Ranger.fbx'),use_anim=False)
    rig = next(o for o in bpy.context.scene.objects if o.type=='ARMATURE')
    joints = {b.name:(rig.matrix_world@b.head_local)*1000 for b in rig.data.bones}
    assert len(joints)==23
    if 'verify' in sys.argv:
        verify()
    elif 'refs' in sys.argv:
        references()
    else:
        studies()


def vector(p):
    return [round(x,6) for x in p]


def bounds(points):
    lo,hi = [V([f(p[i] for p in points) for i in range(3)]) for f in (min,max)]
    return dict(min=vector(lo),max=vector(hi),size=vector(hi-lo))


def vertices(o):
    return [o.matrix_world@v.co for v in o.data.vertices]


def tree(o, faces=None):
    return BVHTree.FromPolygons(vertices(o),[f.vertices[:] for f in o.data.polygons if faces is None or f.index in faces])


def audit(pose,objects):
    report = {}
    stats = defaultdict(lambda: [0,0,0,0])
    points = defaultdict(list)
    trees = {}
    fingerprint = hashlib.sha256(json.dumps(COLORS).encode())
    seen = set()
    for o in objects:
        mesh = o.data
        mesh.calc_loop_triangles()
        p = vertices(o)
        name = o['part']
        assert min(o.scale)>.99999 and not o.modifiers and not o.vertex_groups
        assert all(isfinite(x) for v in p for x in v)
        assert len(mesh.materials)==1 and mesh.materials[0]==paint
        assert not mesh.validate(),o.name
        bm = bmesh.new()
        bm.from_mesh(mesh)
        assert all(e.is_contiguous for e in bm.edges),o.name
        assert bm.calc_volume(signed=True)>0,o.name
        bm.free()
        for f in mesh.loop_triangles:
            assert f.area>1e-10 and f.normal.length>.99 and max(f.vertices)<len(p),o.name
            key = tuple(sorted(tuple(vector(p[i])) for i in f.vertices))
            assert key not in seen,o.name
            seen.add(key)
            fingerprint.update(repr(key).encode())
        corners = [(l.vertex_index,tuple(vector(mesh.corner_normals[l.index].vector)),
                    tuple(mesh.uv_layers.active.data[l.index].uv)) for l in mesh.loops]
        assert all(abs(V(n).length-1)<.001 and int(u*8)+8*int((1-v)*4)<len(COLORS)
                   for _,n,(u,v) in corners)
        fingerprint.update(repr(corners).encode())
        count = [len(mesh.loop_triangles),len(p),len({c[:2] for c in corners}),len(set(corners))]
        trees[o] = tree(o)
        if not name.startswith('War'):
            pairs = [(i,j) for i,j in trees[o].overlap(trees[o]) if i<j and not set(mesh.polygons[i].vertices).intersection(mesh.polygons[j].vertices)]
            assert not pairs,(pose,o.name,pairs[:2])
        for k in (name,'Equipped','Body' if not name.startswith('War') else 'Weapons'):
            stats[k] = [a+b for a,b in zip(stats[k],count)]
            points[k].extend(p)
    report.update(counts=stats,bounds={k:bounds(p) for k,p in points.items()},
                  sha256=fingerprint.hexdigest(),links=[[vector(v*.001+drop*.001*Z) for v in pair] for pair in skeleton])
    hits = []
    joined = set()
    for i,a in enumerate(objects):
        for b in objects[:i]:
            if trees[a].overlap(trees[b]):
                joined.update([a,b])
                if a['part']==b['part']:
                    continue
                hits.append(a.name+' : '+b.name)
    assert len(joined)==len(objects), [o.name for o in objects if o not in joined]
    report['seams'] = hits
    report['sole_gap'] = min(p.x for p in points['Boot.l'])-max(p.x for p in points['Boot.r'])
    assert report['sole_gap']>0 and report['bounds']['Equipped']['min'][2]>=-1e-5
    for s in (-1,1):
        if pose=='Open':
            continue
        f = next(o for o in objects if o.name=='WarFan'+side(s))
        grip,basis = sockets[s]
        error = (f.location-(grip+drop*Z)*.001).length
        p = [v.co for v in f.data.vertices]
        assert error<1e-6 and abs(f.matrix_world.determinant()-1)<1e-5
        assert abs(bounds(p)['size'][1]-1.010573)<1e-5 and abs(bounds(p)['size'][2]-.08)<1e-6
        assert len([v for v in p if v.length>.5])==7
        for i in range(-3,4):
            a = i*(pi/7-.011)
            u = V((cos(a),sin(a),0))
            for landmark in [u*(.5375-.005*abs(i))]+[(u*.73+Z.cross(u)*k)*.5375 for k in (-.13,.13)]:
                assert min((v-landmark).length for v in p)<1e-6
        web = tree(f,{poly.index for poly in f.data.polygons if
                       max(p[i].length for i in poly.vertices)>.14})
        cap = tree(f,{poly.index for poly in f.data.polygons if
                       min(abs(p[i].z) for i in poly.vertices)>.0305})
        for o in objects:
            if o['part']=='Hand'+side(s):
                for title,t in [('web',web),('cap',cap)]:
                    assert not t.overlap(trees[o]),(pose,o.name,title)
        fingers = [o for o in objects if o['part']=='Hand'+side(s) and 'Curl' in o.name]
        assert len(fingers)==4 and all(trees[f].overlap(trees[o]) for o in fingers)
        h = [basis.transposed()@(v-f.location) for o in fingers for v in vertices(o)]
        report['grip'+side(s)] = dict(error=error, fingerBounds=bounds(h),
            axialOffset=abs(max(v.y for v in h)+min(v.y for v in h))*.5)
    assert all('WarFan' not in h or 'Curl' in h for h in hits),hits
    print(pose,stats['Equipped'])
    return report


def studies():
    reports = {}
    for pose in ('Open','Peace','Combat','Guard','Draw','Glide','Spread','Rest'):
        objects = construct(pose)
        reports[pose] = audit(pose,objects)
        if 'render' in sys.argv and ('only' not in sys.argv or pose in sys.argv):
            render_study(pose,objects,reports[pose])
    (OUT/'metrics.json').write_text(json.dumps(reports,indent=2))


def save(sc,name):
    bpy.context.preferences.filepaths.save_version = 0
    bpy.ops.object.select_all(action='DESELECT')
    bpy.context.view_layer.objects.active = None
    for area in bpy.context.screen.areas:
        if area.type=='VIEW_3D':
            view = area.spaces.active
            view.overlay.show_overlays = False
            view.shading.color_type = 'TEXTURE'
            view.shading.light = 'STUDIO'
            view.region_3d.view_distance = 4.65
            view.region_3d.view_location = (0,0,1.2)
            view.region_3d.view_rotation = Matrix.Rotation(pi/2,3,'X').to_quaternion()
            view.region_3d.view_perspective = 'ORTHO'
    sc.render.filepath = '//'+name+'.png'
    sc.cycles.device = 'CPU'
    sc.cycles.denoiser = 'OPENIMAGEDENOISE'
    bpy.ops.wm.save_as_mainfile(filepath=str(OUT/(name+'.blend')),compress=True)
    if 'gpu' in sys.argv:
        sc.cycles.device = 'GPU'
        sc.cycles.denoiser = 'OPTIX'


def perspective(sc,name,size,origin,target,fov):
    sc.render.resolution_x = sc.render.resolution_y = size
    cam = sc.camera
    cam.data.type = 'PERSP'
    cam.data.sensor_fit = 'VERTICAL'
    cam.data.lens = cam.data.sensor_height/(2*tan(radians(fov/2)))
    cam.location = V(origin)
    cam.rotation_euler = (V(target)-cam.location).to_track_quat('-Z','Y').to_euler()
    sc.render.filepath = str(OUT/(name+'.png'))
    bpy.ops.render.render(write_still=True)


def phone(sc,objects,pose):
    for o in objects:
        o.scale *= d.SCALE
        o.location *= d.SCALE
    for o in sc.objects:
        if o.type=='LIGHT':
            o.data.energy = 0
    bpy.ops.object.light_add(type='SUN',rotation=(radians(24),radians(-31),radians(12)))
    bpy.context.object.data.energy = 3.2
    sc.cycles.samples = 32
    sc.cycles.max_bounces = 0
    sc.cycles.use_denoising = False
    sc.world.node_tree.nodes.get('Background').inputs[0].default_value = (.58,.56,.58,1)
    # Centre window of a full-resolution camera. Preserve pixel pitch and optical centre.
    sc.render.use_border = sc.render.use_crop_to_border = True
    for width,height in [(1280,720),(1920,1080),(2340,1080)]:
        sc.render.border_min_x,sc.render.border_max_x = .5-144/width,.5+144/width
        sc.render.border_min_y,sc.render.border_max_y = .5-144/height,.5+144/height
        for az in (range(0,360,15) if pose=='Spread' else [0,90,180]):
            d.render(sc,f'Run-{pose}-{width}-{az}',width,height,None,(0,0,0),az,57)


def render_study(pose,objects,report):
    sc = studio(32)
    center = (0,0,1.2)
    if pose=='Rest':
        wire = [[vector(p[i]) for i in e.vertices] for o in objects for p in [vertices(o)] for e in o.data.edges]
        (OUT/'wire.json').write_text(json.dumps(wire))
    if pose in ('Open','Peace','Rest'):
        span = 3.12 if pose=='Rest' else 2.8
        d.render(sc,pose,1400,1300,span,center,0,0)
        save(sc,'DA03-'+pose)
    if pose in ('Open','Peace'):
        for az in range(0,360,15):
            d.render(sc,f'{pose}-{az}',1100,1100,2.7,center,az,1)
    if pose=='Open':
        for az in (0,33,90,180,236):
            d.render(sc,'Face'+str(az),1200,1100,1.83,(-.218,.265,1.77),az,3)
        for az in (0,45,177):
            d.render(sc,'Costume'+str(az),1200,1080,1.73,(0,0,.65),az,5)
        d.render(sc,'Soles',1000,700,1.07,(0,0,.13),0,-36)
        d.render(sc,'Detail',1200,860,.93,(0,-.12,1.593))
        lineup(sc,objects,'DA03',d.SCALE)
    elif pose=='Peace':
        for s in (-1,1):
            for o in objects:
                o.hide_render = o['part'] not in ['WarFan'+side(s),'Hand'+side(s),'Arm'+side(s)]
            for i,(az,pitch) in enumerate([(0,0),(112*s,0),(0,84),(43*s,17),(180,0)]):
                d.render(sc,'Grip'+side(s)+str(i),920,840,.475,sockets[s][0]*.001,az,pitch)
        for o in objects:
            o.hide_render = o['part'].startswith('War')
        b = report['bounds']['Body']
        band = b['size'][2]*1.05*.6
        h,r,t = band*.5,band*.05,tan(radians(10))
        distance = (h+sqrt(h*h-4*t*t*(r*r-h*r)))/(2*t)
        at = (V(b['min'])+V(b['max']))*.5
        at.z = b['max'][2]+b['size'][2]*.025-h
        perspective(sc,'Portrait',1024,at-Y*distance+Z*r,at,20)
        for o in objects:
            o.hide_render = False
            o.scale *= .66
            o.location *= .66
        for az in range(0,360,90):
            rot = Matrix.Rotation(radians(az),3,'Z')
            perspective(sc,'Heroes'+str(az),960,rot@V((0,-3.4,1)),(0,0,1-3.4*tan(radians(3))),28)
        for o in objects:
            o.hide_render = o.name!='WarFan.l'
        f = bpy.data.objects['WarFan.l']
        f.matrix_world = Matrix.Rotation(pi/2,4,'X')@Matrix.Rotation(pi/2,4,'Z')
        sc.camera.data.sensor_fit = 'AUTO'
        for az in (0,180,90,56):
            d.render(sc,'Fan'+str(az),1300,780,1.14,(0,0,.24),az,0 if az!=56 else 27)
    elif pose!='Rest':
        d.render(sc,pose,1460,1280,3.28,(0,0,1.34),-14 if pose=='Glide' else 0,7)
        d.render(sc,pose+'Side',1200,1080,3.26,(0,0,1.34),-66,9)
        d.render(sc,pose+'Top',1300,1100,3.23,(0,.18,1.36),0,57)
        phone(sc,objects,pose)


def lineup(sc,objects,name,scale):
    floor = min(v.z for o in objects for v in vertices(o))
    for o in objects:
        o.matrix_world = Matrix.Scale(scale,4)@Matrix.Translation(-floor*Z)@o.matrix_world
    for az in (0,39):
        d.render(sc,'Line'+name+str(az),900,1200,2.35,(0,0,1.08),az,0)


def references():
    for name,source,tex,scale in [
        ('Ranger',d.ADVENTURERS/'Characters/Ranger',d.ADVENTURERS/'Textures/ranger_texture',.6615215),
        ('Beastmaster',d.ADVENTURERS/'Characters/Barbarian',d.ART/'Textures/T_Beastmaster_Albedo',.66),
        ('D13',d.ART/'Dervish/Dervish',d.ART/'Textures/T_Dervish_Albedo',.87),
        ('OldFan',d.ART/'Dervish/WarFan',d.ART/'Textures/T_Dervish_Albedo',1)]:
        d.fresh()
        bpy.ops.import_scene.fbx(filepath=str(source)+'.fbx',use_anim=False)
        mat = bpy.data.materials.new(name)
        texture(mat,bpy.data.images.load(str(tex)+'.png'))
        objects = []
        for obj in list(bpy.context.scene.objects):
            if obj.type!='MESH' or 'Quiver' in obj.name:
                obj.hide_render = True
                continue
            obj['part'] = name
            objects.append(obj)
            obj.data.materials.clear()
            obj.data.materials.append(mat)
            m = obj.matrix_world.copy()
            obj.modifiers.clear()
            obj.parent = None
            obj.matrix_world = m
            if name=='D13':
                inv = m.inverted()
                for v in obj.data.vertices:
                    p = m@v.co
                    p.z += sum(d.rise(obj.vertex_groups[g.group].name)*g.weight for g in v.groups)
                    s = 1 if p.x>0 else -1
                    if any('arm' in obj.vertex_groups[g.group].name or 'hand' in obj.vertex_groups[g.group].name or
                           'wrist' in obj.vertex_groups[g.group].name for g in v.groups):
                        c = V((s*.19,0,1.687))
                        p = c+Matrix.Rotation(s*radians(52),3,'Y')@(p-c)
                    v.co = inv@p
            elif '_Arm' in obj.name:
                s = 1 if obj.name.endswith('Left') else -1
                pivot = Matrix.Translation((s*.212,0,1.1068))
                obj.matrix_world = pivot@Matrix.Rotation(s*radians(58),4,'Y')@pivot.inverted()@m
        sc = studio(32)
        if name=='OldFan':
            obj.matrix_world = Matrix.Rotation(-pi/2,4,'Y')
            d.render(sc,'OldFan',1300,780,1.14,(0,0,.24))
        else:
            lineup(sc,objects,name,scale)


def verify():
    """Reopen the review files and probe fit, palette, boot tracks and reach."""
    results = json.loads((OUT/'metrics.json').read_text())
    for name in ('Open','Peace','Rest'):
        bpy.ops.wm.open_mainfile(filepath=str(OUT/f'DA03-{name}.blend'))
        obs = [o for o in bpy.context.scene.objects if o.type=='MESH']
        assert not bpy.data.armatures and not bpy.data.actions
        assert all(not o.vertex_groups and not o.modifiers for o in obs)
        assert len({o.data.materials[0] for o in obs})==1
        assert sum(len(o.data.loop_triangles) for o in obs)==results[name]['counts']['Equipped'][0]
        if name!='Open':
            assert bpy.data.objects['WarFan.l'].data==bpy.data.objects['WarFan.r'].data
        tex = bpy.data.images['Review swatches']
        assert tex.packed_file
        used = defaultdict(float)
        for o in obs:
            for poly in o.data.polygons:
                uv = o.data.uv_layers.active.data[poly.loop_start].uv
                ix = int(uv.x*8)+8*int((1-uv.y)*4)
                start = 4*(int(uv.y*64)*128+int(uv.x*128))
                rgb = ''.join('%02X'%round(v*255) for v in tex.pixels[start:start+3])
                assert rgb==list(COLORS.values())[ix], (ix,rgb)
                assert rgb not in ('22D3EE','FF4A1F','A855F7','FBBF24')
                used[list(COLORS)[ix]] += poly.area
        print(name,len(obs),'parts',len(used),'swatches')
    def inside(p,tree):
        ray = V((.573,.311,.742)).normalized()
        count = 0
        while True:
            hit = tree.ray_cast(p,ray)[0]
            if hit is None:
                return count%2==1
            count += 1
            p = hit+ray*.00001
    # Use parity per shell. Pin and handle overlap at local zero.
    envelopes = {o:tree(o) for o in obs if not o.name.startswith('War')}
    for o in obs:
        if o.name.startswith('War'):
            pin = {f.index for f in o.data.polygons if all(o.data.vertices[i].co.xy.length<.009 for i in f.vertices)}
            assert len(pin)==12
            envelopes[o] = tree(o,pin)
    for key,p in joints.items():
        if key=='root':
            continue
        contains = [o.name for o in obs if inside(p*.001,envelopes[o])]
        print(key,contains)
        if key=='hips':
            # The stock parent lies between the thighs below the crotch.
            assert min(t.find_nearest(p*.001)[3] for t in envelopes.values())<.015
        else:
            assert contains,key
    # Model-space ankle spacing on the forward tracks, with both soles flat.
    gap = results['Rest']['sole_gap']-2*(joints['foot.l'].x*.001-.08316/.87)
    assert gap>0
    samples = []
    for direction in range(8):
        ray = Matrix.Rotation(direction*pi/4,3,'Z')@Y
        for s in (-1,1):
            suffix = side(s)
            hip,knee,ankle = [joints[k+suffix]*.001 for k in ('upperleg','lowerleg','foot')]
            limit = (hip-knee).length+(knee-ankle).length
            for phase in range(-8,9):
                goal = V((s*.08316/.87,0,ankle.z))+ray*(phase*.01*1.71072/.87)
                length = (goal-hip+.1*Z).length
                assert .08<length<limit
                samples.append(length)
    print('Support-only endpoints',len(samples),'max',max(samples),'parallel gap',gap)
    for label,offset in [('X near',(.082,-.255,.05)),('X far',(.074,-.39,.082)),
                         ('Twin close',(-.045,-.429,-.15)),('lift',(.034,-.25,.354))]:
        shoulder = joints['upperarm.r']*.001
        dist = (V(offset)-V((shoulder.x,0,0))).length
        assert .018<dist<.502
        print(label,'wrist demand',dist)
    print('Rest swatches by area', {k:round(v/sum(used.values())*100,2) for k,v in used.items()})
    print('DA03 reopened OK')
