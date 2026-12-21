"""D04 | Dervish and open War Fan, Blender 4.1.

From the project root in PowerShell:
$env:PYTHONHASHSEED='0'
& 'C:/Program Files/Blender Foundation/Blender 4.1/blender.exe' -b --factory-startup --python-exit-code 1 -P Tools/Blender/dervish.py -- review

Model dimensions use the approved turnaround's 972 baseline, +X anatomical
left, +Y back, last ordinate down. Only the mesh writer changes units.
The hand study uses the same geometry with different construction angles.
Use -- build instead of -- review for the skinned FBX, prop and atlas.
Review remains an independent unrigged study. The export keeps the 23 original
KayKit transforms. The prefab poses the hips +0.58 m, knees -0.20 m and
ankles -0.38 m vertically relative to their parents in the rest frame.
ThighEnd and ShinEnd follow the corresponding translations without inheriting
the next joint's rotation. Apply the same position deltas when sampling raw
KayKit clips that key local translations. No animation is exported.
"""

import os
import sys
import datetime
from math import cos, sin, pi, radians, tan
from pathlib import Path

import bmesh
import bpy
from mathutils import Vector as V, Matrix

ROOT = Path(__file__).resolve().parents[2]
OUT = ROOT / 'Builds' / 'D04'
ADVENTURERS = ROOT / 'Assets/ThirdParty/KayKit/Adventurers'
UNIT = 0.0025
SCALE = 0.87  # Unity body root, including both socket props
PALETTE = {
    'skin': 'AE694A', 'cheek': '91442C', 'ear': '743721',
    'hair': '201A20', 'lock': '30262C', 'black': '160F15',
    'eye': 'FFF1DE', 'iris': '5C2D17', 'glint': 'FFFFFF',
    'wine': '721D33', 'dark': '541328', 'silk': '90283F', 'hem': '68172F',
    'bone': 'FFE6C6', 'linen': 'E9C8AA', 'light': 'FFF1D7',
    'cloth': '352D34', 'fold': '29232A', 'seam': '453942',
    'hide': '4A322F', 'sole': '261C20', 'leather': '5B3D36',
    'iron': '776D72', 'silver': 'B9AEB0', 'polish': 'F7EEEB',
    'steel': '9C9293', 'edge': 'FFFDFD', 'shade': '80757A',
}
MATS = {}


def linear(rgb):
    return [((int(rgb[i:i+2], 16) / 255 + .055) / 1.055) ** 2.4 for i in (0, 2, 4)] + [1]


def material(key):
    if key not in MATS:
        m = bpy.data.materials.new(key)
        m.use_nodes = True
        c = linear(PALETTE.get(key, key))
        m.diffuse_color = c
        shader = m.node_tree.nodes.get('Principled BSDF')
        shader.inputs['Base Color'].default_value = c
        metal = key in ('silver', 'steel', 'iron', 'polish', 'edge', 'shade')
        shader.inputs['Roughness'].default_value = .38 if metal else .82
        shader.inputs['Specular IOR Level'].default_value = .45 if metal else .12
        MATS[key] = m
    return MATS[key]


def world(p):
    x, y, d = p
    return V((x, y, 972 - d)) * UNIT


def mesh(name, points, faces, colors):
    data = bpy.data.meshes.new(name)
    data.from_pydata([world(p) for p in points], [], faces)
    keys = list(dict.fromkeys(colors))
    for k in keys:
        data.materials.append(material(k))
    for face, color in zip(data.polygons, colors):
        face.material_index = keys.index(color)
    bm = bmesh.new()
    bm.from_mesh(data)
    bmesh.ops.recalc_face_normals(bm, faces=list(bm.faces))
    bm.to_mesh(data)
    bm.free()
    data.update()
    obj = bpy.data.objects.new(name, data)
    bpy.context.collection.objects.link(obj)
    return obj


def loft(name, rows, color, closed=True, caps=True, facets=False):
    """Connect corresponding vertices, with optional per-strip or per-face colour."""
    n = len(rows[0])
    faces, colors = [], []
    for i in range(len(rows)-1):
        for j in range(n if closed else n-1):
            a, b = i*n+j, i*n+(j+1) % n
            c = color(i, j) if callable(color) else color if isinstance(color, str) else color[i]
            if facets:
                tris = [(a,b,b+n), (a,b+n,a+n)] if (i+j)%2 else [(a,b,a+n), (b,b+n,a+n)]
                faces.extend(tris)
                colors.extend([c, c])
            else:
                faces.append((a,b,b+n,a+n))
                colors.append(c)
    if closed and caps:
        faces.extend([tuple(range(n)), tuple(range((len(rows)-1)*n, len(rows)*n))])
        colors.extend([colors[0], colors[-1]])
    return mesh(name, [p for row in rows for p in row], faces, colors)


def angles(n, phase=0):
    return [2*pi*j/n+phase for j in range(n)]


def oval(x, y, d, w, r, n=12, phase=0, tilt=0):
    return [(x+w*sin(a), y-r*cos(a), d+tilt*sin(a)) for a in angles(n, phase)]


def shape(name, specs, color, n=12, facets=False):
    rows = [oval(*s[:5], n, *s[5:]) for s in specs]
    return loft(name, rows, color, facets=facets)


def axis(name, origin, direction, profile, color, n=12, facets=False):
    v = V(direction).normalized()
    u = V((0,1,0)).cross(v)
    if u.length < .1:
        u = V((1,0,0))
    u.normalize()
    w = u.cross(v)
    return loft(name, [[V(origin)+v*h+u*(r*sin(a))+w*(r*cos(a)) for a in angles(n)]
                       for h, r in profile], color, facets=facets)


def badge(name, xyz, r, yaw=0, rays=False):
    side = V((cos(yaw), sin(yaw), 0))
    normal = V((sin(yaw), -cos(yaw), 0))
    down = V((0,0,1))

    def local(x, z, t):
        return V(xyz) + (side*x + down*z + normal*t)*r

    if rays:
        for i, a in enumerate(angles(8)):
            def polar(radius, angle, t):
                return local(radius*sin(angle), -radius*cos(angle), t)
            pts = [polar(.84,a-.29,.06), polar(1.7 if i%2==0 else 1.55,a,.03),
                   polar(.84,a+.29,.06), polar(.98,a,.39), polar(.95,a,-.15)]
            mesh(name+'.Ray', pts, [(0,1,3),(1,2,3),(0,3,2),(0,4,1),(1,4,2),(0,2,4)],
                 ['polish','shade','iron','silver','steel','iron'])
    axis(name, xyz, normal, [(-.22*r,.98*r),(.26*r,1.04*r),(.39*r,.93*r),(.41*r,.82*r)],
         ['iron','silver','silver'], 20)
    pts = [local(x,z,.425) for x,z in [(-.102,-.61),(.102,-.61),(.052,.56),(-.052,.56)]]
    mesh(name+'.Gnomon', pts, [(0,1,2,3)], ['black'])


def eyes(s):
    # A shallow curved patch follows each cheek, keeping the eyelids above the iris.
    def face(name, outline, color, depth):
        pts = [(s*x, -61.4 + .011*x*x - depth*.48 + .001*(d-181)**2, d) for x,d in outline]
        mesh(name, pts, [tuple(range(len(pts)))], [color])

    face('Eye socket', [(6,184),(14,174),(35,169),(39,178),(34,192),(16,196)], 'cheek', 0)
    face('Lid', [(7,190),(14,180),(31,175),(40,174),(35,185),(31,191),(21,194),(12,193)], 'black', 1)
    face('Eye', [(10,190),(16,184),(25,181),(34,180),(31,187),(26,192),(17,193)], 'eye', 2)

    def dot(name, x, d, w, h, color, depth):
        face(name, [(x+w*sin(a), d+h*cos(a)) for a in angles(12)], color, depth)

    dot('Iris rim', 22,186,7.6,7.6,'black',3)
    dot('Iris', 22,186.5,6.1,6.4,'iris',4)
    dot('Pupil', 22,185,4.2,5.6,'black',5)
    dot('Catchlight', 19.8,183.8,1.65,1.65,'glint',6)
    face('Lash', [(8,189),(15,179),(27,176),(40,174),(35,180),(22,182),(15,185)], 'black', 7)
    face('Brow', [(6,174),(15,171),(30,163),(39,170),(29,168),(15,179),(7,180)], 'black', 4)


def head():
    shape('Face', [(0,1,123,27,34),(0,-2,143,45,51),(0,-3,166,48,57),
                   (0,-3,185,48,57),(0,-3,200,45,54),(0,-10,224,35,39),
                   (0,-21,242,14,20)],'skin',16,True)
    shape('Hair cap', [(0,13,105,19,19),(-1,11,110,33,38,.12),(0,7,122,45,52),
                       (0,5,138,52,61,.12),(0,6,160,51,59),(0,13,187,49,48),
                       (0,16,207,40,38,.1),(0,20,225,23,20),(0,21,230,10,10)],
          'hair',16,True)
    rows = []
    for d, w, r in [(145,52,62),(146,54,64),(159,54,64),(161,53,63)]:
        rows.append([(w*sin(a),4-r*cos(a),d-10*cos(a)+4*sin(a)**2) for a in angles(24)])
    loft('Headband',rows,['light','bone','linen'])
    badge('Forehead dial',(0,-61,146),17.5)
    for s in (-1,1):
        eyes(s)
        shape('Ear',[(46*s,-1,181,5,6),(47*s,-2,186,9,10),
                     (47*s,-2,196,8,9),(45*s,-4,207,4,5)],'skin',9)
        axis('Ear inset',(53*s,-3,193),(s,-.2,0),[(0,6),(2,5)],'cheek',9)
        axis('Headband stud',(s*53,-2,157),(s,0,0),[(0,6),(3,6),(6,3)],'silver',10)
        shape('Temple lock',[(40*s,-32,156,6,9),(43*s,-31,176,7,13),
                             (44*s,-31,199,7,14,.2),(46*s,-33,219,9,12),
                             (37*s,-42,239,.6,.8)],'hair',6,True)
    # A peaked centre seam leaves the cheekbones clear.
    rows = []
    for d, y, w, r, peak in [(205,-8,47,60,11),(214,-9,46,63,9),
                             (234,-14,31,45,0),(250,-21,9,24,0)]:
        rows.append([(w*sin(a),y-r*cos(a),d-peak*max(0,1-abs(sin(a))*1.65)
                      -max(0,-cos(a))*20) for a in angles(14)])
    loft('Veil',rows,['wine','hem','dark'],facets=True)
    shape('Neck',[(0,0,208,23,23),(0,0,251,20,20),(0,0,282,30,30)],'skin')
    for i in range(3):
        d = 244+i*10
        shape('Scarf fold',[(0,0,d,30+i*3,31+i*3,0,(-1)**i*8),
                            (0,-1,d+12,29+i*3,31+i*3,.15,-(-1)**i*7),
                            (0,0,d+23,27+i*3,28+i*3,0,2)],['hem','dark'],12,True)


def hair():
    # The sweep has both lateral and rearward travel, as in the two orthographic projections.
    path = [(0,31,110,23),(-14,60,78,40),(-47,101,64,55),(-100,139,92,55),
            (-107,143,150,35),(-111,130,206,40),(-90,96,257,26),
            (-109,95,298,15),(-142,119,317,10),(-172,165,337,.8)]
    rows = []
    for i,(x,y,d,r) in enumerate(path):
        tangent = (V(path[min(i+1,len(path)-1)][:3])-V(path[max(i-1,0)][:3])).normalized()
        u = V((.77,.64,0))
        w = tangent.cross(u).normalized()
        u = w.cross(tangent)
        rows.append([V((x,y,d))+u*(r*1.14*sin(a))+w*(r*cos(a)) for a in angles(9,.18*(i%2))])
    loft('Ponytail',rows,lambda i,j: 'lock' if (i,j) in ((1,4),(2,4),(3,5)) else 'hair',facets=True)
    for i in range(2):
        axis('Hair tie',(-5-6*i,37+10*i,109-10*i),(-.2+(-1)**i*.26,.65,-.8),
             [(-14,30),(-7,36),(5,36),(12,31)],['dark','wine','hem'],14,True)
    for name, path in [
        ('Upper ribbon',[(-22,53,108,5),(-60,66,133,7),(-113,79,145,10),
                         (-161,120,133,16),(-204,185,139,17),(-229,226,155,12),(-243,249,199,.5)]),
        ('Lower ribbon',[(-21,51,111,5),(-62,58,150,8),(-132,67,182,14),(-165,111,189,16),
                         (-197,160,214,21),(-214,202,243,21),(-209,203,278,15),(-188,173,308,.5)])]:
        rows = []
        for i,(x,y,d,width) in enumerate(path):
            h = V(path[min(i+1,len(path)-1)][:3])-V(path[max(i-1,0)][:3])
            across = V((h.z*1.6,-h.z*1.6,h.y-h.x)).normalized()*width
            p = V((x,y,d))
            rows.append([p-across,p+V((-4,-5,2)),p+across,p+V((2,2,1))])
        loft(name,rows,lambda i,j: ('wine','silk','wine','hem')[j],facets=True)


def torso():
    shape('Shoulders',[(0,1,262,25,25),(0,0,274,63,31),(0,0,293,69,34),
                       (0,0,327,55,43)],'skin',14,True)
    shape('Tunic',[(0,-2,291,48,29,0,-23),(0,-5,317,57,42,0,-21),(0,-10,334,57,51),
                   (0,-5,357,49,44,.12),(0,0,386,36,35),(0,0,412,42,37,.1),
                   (0,0,410,43,38,0,9)],'cloth',14,True)
    shape('Waist',[(0,1,396,34,32),(0,0,428,43,37),(0,0,461,56,41)],'skin')
    # Continuous bias wrap. Shift the side of the loop as it climbs the left shoulder.
    def sash(a, t, offset=0):
        x = sin(a)
        h = 315-34*x+42*t+14*max(0,x)**6*t
        return V(((79-23*t+offset)*x-7+7*t, -(54+offset+6*sin(pi*t))*cos(a)-5, h))

    rows = [[sash(a,t,offs) for a in angles(24)]
            for t,offs in [(-.16,-4),(-.1,2),(.35,2),(.98,2),(1,-8)]]
    loft('Ivory sash',rows,['light','bone','bone','linen'],caps=False)
    rows = [[sash(a,t,offs)+V((0,0,6*cos(2*a))) for a in angles(24)]
            for t,offs in [(-.43,-19),(-.32,-5),(-.13,3),(.05,3),(.08,0)]]
    loft('Rolled edge',rows,['linen','light','bone','linen'],caps=False,facets=True)
    for k in (0,12):
        # Follow the same polygon edges as the underlying wrap, including the risers.
        for j,t in enumerate([.57,.57,.32,.32,.57,.57,.32,.32,.57,.57,.32,.32]):
            rows = [[sash(a,v,4.2) for v in (t,t+.18)] for a in [(j+k)*pi/12,(j+k+1)*pi/12]]
            loft('Sash trim',rows,'hem',False)
            if j%2==1:
                a = (j+k+1)*pi/12
                loft('Sash step', [[sash(b,v,4.5) for v in (.32,.75)] for b in (a-.06,a+.06)],'hem',False)


def belt():
    shape('Seat',[(0,1,430,45,39),(0,1,465,59,48),(0,1,492,72,54),
                  (0,2,514,70,53),(0,0,533,45,36)],'fold',16)
    # Each overlap shares its lower silhouette with the foundation below it.
    def wrap(a,t,puff):
        x,y = sin(a),cos(a)
        d = 414 + 96*t + (10-23*t)*x*y - 19*x*t + 12*t*x*x - 12*t*cos(a)
        w = 47 + 61*t + puff
        depth = 44 + 36*t + puff
        return (w*x,-depth*y*(1+.34*t*x*x),d)
    loft('Belt',[[wrap(a,t,0) for a in angles(24)] for t in (0,.28,.56,.82,1)],'dark')
    for i in range(4):
        rows = []
        for t,bulge in [(0,1),(.2,5),(.87,6),(1,1)]:
            row = []
            for a in angles(24):
                k = (i+t)/4
                k += (.155 if i%2 else -.13)*sin(a)*cos(a)*sin(pi*k)
                row.append(wrap(a,k,bulge))
            rows.append(row)
        loft('Waist wrap',rows,['wine','wine' if i%2 else 'hem','dark'],caps=False,facets=True)
    axis('Clasp seat',(42,-63,453),(.34,-1,0),[(-16,26),(8,27),(13,22)],'dark')
    badge('Hip sundial',(46,-78,452),22,.35,True)


def panel(name, path, back=False, ivory=False):
    """Folded hanging fabric with the stepped borders built into the topology."""
    params = [0,.28,.295,.58,.595,.8,.815,1]
    steps = [0,0,14,14,-4,-4,9,9]
    sign = 1 if back else -1

    def row(spec, border=0, step=False):
        x,y,d,w,dy,dz = spec
        return [(x+u*w,y+dy*u+sign*7*sin(pi*u),d+dz*u+border+(steps[k] if step else 0))
                for k,u in enumerate(params)]
    rows = [row(p) for p in path[:-1]]
    if ivory:
        rows.append(row(path[-1]))
        colors = ['bone']*(len(rows)-1)
    else:
        rows.extend(row(path[-1],b,st) for b,st in [(-66,True),(-53,True),(-31,True),(-18,False),(0,False)])
        colors = ['wine']*(len(path)-1)+['bone','wine','bone','bone']
    loft(name,rows,colors,False,facets=True)


def tails(armed):
    panel('Front tab', [(-4,-62,465,39,1,5),(-9,-84,532,52,4,8),(-16,-83,610,73,9,54)])
    panel('Ivory lining', [(39,-74,461,17,7,0),(60,-85,544,24,7,0),(88,-82,647,12,5,-29)], ivory=True)
    q = 60 if armed else 0
    panel('Back tab',[(-48,53,462,44,10,0),(-75,78,533,56,8,-12),(-108-q*.55,82+q*.3,665,73,7,-44)],True)
    if armed:
        panel('Long sash',[(48,-58,455,26,19,15),(124,-40,534,47,14,-20),
                           (180,-48,609,58,0,-13),(225,-54,735,49,-6,-8)])
        loft('Sash reverse', [[(225,-54,735),(274,-60,727)],
                              [(235,-56,785),(236,-54,784)]],'hem',False)
        return
    panel('Long sash',[(48,-58,455,26,19,15),(85,-56,538,47,38,-21),
                        (110,-35,609,55,42,-19),(140,32,735,42,45,-8)])
    loft('Sash reverse', [[(140,32,735),(182,77,727)],
                          [(148,85,785),(149,88,784)]],'hem',False)


def legs(s, armed):
    def leg(name, specs, color, n=10, facets=True):
        rows = []
        for d,x,y,w,r,phase in specs:
            stride = (max(0,d-490)/482) if armed else 0
            x += stride*78
            y += s*stride*70
            row = oval(x,y,d,w,r,n,phase)
            rows.append([(s*(x0-.24*y0),y0,h) for x0,y0,h in row])
        loft(name,rows,color,facets=facets)

    leg('Trousers',[(469,36,0,18,24,0),(492,40,0,29,39,.2),(534,49,2,46,63,.1),
                    (588,60,-4,55,75,0),(641,72,-13,59,76,.18),
                    (686,68,-7,47,58,0),(726,76,1,62,69,.15),
                    (760,80,3,44,49,.31),(785,81,5,26,29,0)],'cloth',9)
    leg('Shin',[(770,81,5,32,34,0),(804,84,4,27,32,.12),
                (851,88,3,22,25,.05),(900,92,4,19,23,0)],'hide')
    for d,x,w in [(799,84,31),(878,92,26)]:
        leg('Cuff',[(d-1,x,4,w-2,w+1,0),(d+2,x,4,w,w+4,0),
                    (d+18,x,4,w,w+4,0),(d+20,x,4,w-3,w+1,0)],
            ['polish','silver','iron'],12,False)
    for d in (827,852):
        x = 86+(d-827)*.12
        w = 26-(d-827)*.12
        leg('Wrap seam',[(d,x,3,w,w+3,0),(d+3,x,3,w,w+3,0)],'sole',10,False)
    leg('Boot',[(889,92,5,21,24,0),(907,93,4,26,28,.06),
                (923,94,-3,29,37,0),(938,96,-22,32,58,.12),
                (948,97,-26,34,65,0),(965,97,-26,34,65,0)],
        ['hide','hide','hide','leather','hide'],12)
    leg('Sole',[(960,97,-26,35,66,0),(969,97,-26,36,67,0),
                (972,97,-26,35,66,0)],'sole',12,False)
    leg('Instep',[(915,93,0,30,36,0),(921,94,-5,32,41,0)],'sole',10,False)


def arm(s, armed, bind=False):
    angle = radians((64 if s==1 else 54) if armed else 31)
    u = V((s*sin(angle),-.23 if armed else 0,cos(angle))).normalized()
    shoulder = V((s*61,0,297))
    elbow = shoulder+u*115
    angle += radians(16 if armed else 4)
    v = V((s*sin(angle),-.48 if armed else -.12,cos(angle))).normalized()
    wrist = elbow+v*107
    if bind:
        shoulder = V((s*67,0,297))
        elbow = V((s*181,5.55,297))
        wrist = V((s*285,0,297))
        u = (elbow-shoulder).normalized()
        v = (wrist-elbow).normalized()
    axis('Upper arm',shoulder,u,[(-27,9),(-21,21),(-5,27),(17,26),(41,20),
                                  (64,23),(95,16),(116,17),(126,12)],'skin',10,True)
    if s<0:
        axis('Shoulder wrap',shoulder,u,[(30,24),(37,29),(59,31),(63,25)],
             ['linen','bone','linen'],10,True)
    axis('Forearm',elbow,v,[(-9,13),(0,17),(23,24),(64,19),(107,13),(121,13)],'skin',10,True)
    axis('Bracer',elbow,v,[(7,25),(11,27),(36,25),(62,20),(93,16),(111,15)],
         ['leather','hide','hide','hide','sole'],12)
    for t,r in [(22,29),(91,20)]:
        axis('Bracer rim',elbow,v,[(t-2,r-2),(t,r),(t+14,r),(t+16,r-3)],
             ['polish','silver','iron'],12)
    axis('Bracer seam',elbow,v,[(61,21),(63,21)],'sole')
    if bind:
        # Closed glove around the slot, leaving the boss exposed on the outer edge.
        grip = V((s*353.25,0,320.3))
        axis('Gauntlet',wrist,(s,0,.32),[(-4,15),(16,19),(38,24),(55,23),(66,17)],'hide',10,True)
        for i in range(4):
            p = grip + V((-s*11,(i-1.5)*9,12))
            axis('Finger',p,(s,0,-.8),[(-10,6),(0,6),(11,5),(16,4)],'skin',7)
        axis('Thumb',grip+V((-s*22,-14,-13)),(s,.3,.2),[(-6,8),(10,8),(22,6)],'skin',8)
        return grip
    palm = wrist+v*26
    axis('Glove',wrist,v,[(-4,14),(12,16),(25,20),(38,19),(46,15)],'hide',10,True)
    across = V((0,1,0)).cross(v).normalized()*s
    if armed:
        grip = palm+v*11
        for i in range(4):
            p = grip + across*(i-1.5)*9
            axis('Finger',p,v,[(0,5),(11,5),(14,4)],'skin',7)
        axis('Thumb',palm-across*12+V((0,-13,-7)),v,[(0,7),(15,7),(26,4)],'skin',8)
        return grip
    for i in range(4):
        p = wrist+v*35+across*(i-1.5)*7.25
        direction = V((s*(.25+i*.018),-.15,.97))
        axis('Fingerless glove',p,direction,[(-4,5.6),(14,5.2),(17,5)],'hide',7)
        axis('Finger',p,direction,[(14,4.7),(27,4.2),([43,48,46,38][i],3.7)],'skin',7)
    p = palm-across*14+V((0,-6,0))
    axis('Thumb',p,(-s*.14,-.3,1),[(-6,7),(10,7),(22,6),(26,4)],'skin',8)


def war_fan():
    # A single pivot-local mesh with the folded web, two decorated faces and
    # seven solid, ridged blades. Blade pairs share the same radial profile.
    verts, faces, colors = [], [], []
    step = pi/7
    def point(a,r,z):
        return (r*cos(a), r*sin(a), 972-z)

    def add(pts, polys, keys):
        offset = len(verts)
        verts.extend(pts)
        faces.extend(tuple(offset+i for i in poly) for poly in polys)
        colors.extend(keys)

    def arc(a,b,r,R,z,h,key):
        row = [point(t,radius,level) for level in (z,h) for t,radius in ((a,r),(b,r),(b,R),(a,R))]
        add(row,[(0,1,2,3),(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)],[key]*6)

    for i in range(-3,4):
        a,b,c = (i-.5)*step,i*step,(i+.5)*step
        # The loft closes at a sharpened point with short bevels catching the light.
        pts = [point(a,91,0),point(b,91,2),point(c,91,0),point(a,148,0),
               point(b,160,16),point(c,148,0),point(b-i*.011,215-abs(i)*2,0),
               point(b,91,-2),point(b,160,-16),point(b-.154,151,3.8),point(b+.154,151,-3.8)]
        polys = [(0,1,4,3),(1,2,5,4),(3,9,6),(9,4,6),(4,5,6),
                 (0,3,8,7),(7,8,5,2),(5,10,6),(10,8,6),(8,3,6),
                 (0,7,1),(1,7,2),(3,4,9),(5,8,10)]
        add(pts,polys,['silver','shade','edge','polish','steel']*2+['iron']*4)
        for t0,t1,k in [(a,b,'wine'),(b,c,'hem')]:
            arc(t0,t1,4,95,-5,5,k)
            arc(t0,t1,62,71,-8,8,'bone')
        arc(b-.061,b+.061,68,88,-8.3,8.3,'bone')
        arc(a,a+.025,8,96,-5.5,5.5,'dark')
    for a in (-pi/2,pi/2-.046):
        arc(a,a+.046,4,147,-6,6,'steel')
    for r,z,k in [(18,11,'steel'),(13,13,'silver'),(6,15,'polish')]:
        pts = [point(a,r,h) for h in (-z,z) for a in angles(16)]
        rim = [(i,(i+1)%16,(i+1)%16+16,i+16) for i in range(16)]
        add(pts,rim+[tuple(range(16)),tuple(range(16,32))],[k]*18)
    tips = [(x,y) for x,y,z in verts if x*x+y*y > 200**2]
    assert len(tips) == 7 and abs(tips[3][1]) < 1e-6
    for (x,y),(mx,my) in zip(tips,reversed(tips)):
        assert abs(x-mx) < 1e-6 and abs(y+my) < 1e-6
    return mesh('War Fan',verts,faces,colors)


def model(armed):
    head()
    hair()
    torso()
    belt()
    tails(armed)
    grips = []
    for s in (-1,1):
        legs(s,armed)
        grips.append(arm(s,armed))
    body = list(bpy.context.scene.objects)
    fan = war_fan()
    fans = [fan, bpy.data.objects.new('War Fan.L',fan.data)]
    bpy.context.collection.objects.link(fans[1])
    fan.name = 'War Fan.R'
    for s,obj,grip in zip((-1,1),fans,grips):
        if not armed:
            obj.location = world((s*525,0,490))
            obj.rotation_euler = (pi/2,0,0 if s==1 else pi)
            continue
        x = V((s,-.08,.23 if s==1 else .12)).normalized()
        y = V((0,.96,.28))
        z = x.cross(y).normalized()
        y = z.cross(x)
        obj.matrix_world = Matrix((x,y,z)).transposed().to_4x4()
        obj.location = world(grip)
    bpy.context.view_layer.update()
    assert len(fans)==2 and fans[0].data==fans[1].data
    assert all(o.type=='MESH' and not o.modifiers and not o.vertex_groups for o in body+fans)
    for o in body+fans:
        assert not o.data.validate(), o.name
        assert min(f.area for f in o.data.polygons)>0, o.name
    for part in [body, fans[:1]]:
        points = [o.matrix_world@v.co for o in part for v in o.data.vertices]
        print('D04:',len(part),'objects,',sum(len(p.vertices)-2 for o in part for p in o.data.polygons),
              'tris, height',round(SCALE*(max(p.z for p in points)-min(p.z for p in points)),4))
    return body, fans


def studio(floor='EAC9AF'):
    sc = bpy.context.scene
    sc.render.engine = 'CYCLES'
    sc.render.resolution_percentage = 100
    sc.cycles.samples = 12 if 'review' in sys.argv else 6
    sc.cycles.use_denoising = True
    sc.cycles.max_bounces = 3
    sc.view_settings.view_transform = 'AgX'
    sc.view_settings.look = 'AgX - Medium High Contrast'
    sc.world = bpy.data.worlds.new('Studio')
    sc.world.use_nodes = True
    sc.world.node_tree.nodes.get('Background').inputs[0].default_value = (.31,.28,.31,1)
    sc.view_settings.exposure = -.31
    bpy.ops.mesh.primitive_plane_add(size=200, location=(0,0,-.006))
    bpy.context.object.data.materials.append(material(floor))
    if floor == 'EAC9AF':
        # A distant seamless studio wall avoids a horizon across the turntable.
        bpy.ops.mesh.primitive_plane_add(size=200, location=(0,5,0), rotation=(pi/2,0,0))
        bpy.context.object.data.materials.append(material(floor))
    for pos, power, size, color in [((-3,-4,6),540,2.7,(1,.86,.75)),((4,-3,3),128,4,(.88,.92,1)),
                                    ((1,3,5),490,3,(1,.87,.79))]:
        bpy.ops.object.light_add(type='AREA',location=pos)
        light = bpy.context.object
        light.data.energy = power
        light.data.color = color
        light.data.shape = 'DISK'
        light.data.size = size
        light.rotation_euler = (V((0,0,1.3))-light.location).to_track_quat('-Z','Y').to_euler()
    bpy.ops.object.camera_add()
    sc.camera = bpy.context.object
    return sc


def render(sc,name,width,height,span,center,az=0,pitch=0):
    cam = sc.camera
    sc.render.resolution_x = width
    sc.render.resolution_y = height
    cam.data.type = 'ORTHO' if span else 'PERSP'
    if span:
        cam.data.ortho_scale = span
    else:
        cam.data.sensor_fit = 'VERTICAL'
        cam.data.lens = cam.data.sensor_height / (2*tan(radians(30)))
    a,p = radians(az),radians(pitch)
    direction = V((sin(a)*cos(p),-cos(a)*cos(p),sin(p)))
    cam.location = V(center)+direction*(8 if span else 16)
    cam.rotation_euler = (-direction).to_track_quat('-Z','Y').to_euler()
    sc.render.filepath = str(OUT / (name+'.png'))
    bpy.ops.render.render(write_still=True)


def fresh():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    MATS.clear()


def comparison(draft):
    fresh()
    body,fans = model(False)
    for o in body:
        o.scale *= SCALE
    for o in fans:
        o.hide_render = True
    for hero,scale,x in [('Ranger',.6615215,-1.23),('Barbarian',.66,1.22)]:
        bpy.ops.import_scene.fbx(filepath=str(ADVENTURERS/'Characters'/(hero+'.fbx')),use_anim=False)
        mat = bpy.data.materials.new(hero)
        mat.use_nodes = True
        nodes = mat.node_tree.nodes
        tex = nodes.new('ShaderNodeTexImage')
        tex.image = bpy.data.images.load(str(ADVENTURERS/'Textures'/(hero.lower()+'_texture.png')))
        tex.interpolation = 'Closest'
        mat.node_tree.links.new(tex.outputs['Color'],nodes.get('Principled BSDF').inputs['Base Color'])
        points = []
        for obj in list(bpy.context.selected_objects):
            if obj.type!='MESH' or obj.name=='Ranger_Quiver':
                obj.hide_render = True
                continue
            obj.data.materials.clear()
            obj.data.materials.append(mat)
            # Study the static FBX without posing or applying the imported rig.
            m = obj.matrix_world.copy()
            obj.modifiers.clear()
            obj.parent = None
            if '_Arm' in obj.name:
                s = 1 if obj.name.endswith('Left') else -1
                pivot = Matrix.Translation((s*.212,0,1.1068))
                m = pivot @ Matrix.Rotation(s*radians(58),4,'Y') @ pivot.inverted() @ m
            obj.matrix_world = Matrix.Translation((x,0,0)) @ Matrix.Scale(scale,4) @ m
            points.extend(obj.matrix_world@v.co for v in obj.data.vertices)
        print(hero, 'scaled height', max(p.z for p in points)-min(p.z for p in points))
    sc = studio()
    w = 1200 if draft else 2200
    render(sc,'Scale',w,w//2,3.8,(0,0,.795),pitch=1.5)


def phone(objects, ground, name, az, draft):
    # Reproduce Run's vertical FOV in landscape. These are colour studies, not game captures.
    sc = bpy.context.scene
    floor = bpy.data.objects['Plane']
    floor.data.materials[0] = material(ground)
    for o in objects:
        o.scale *= SCALE
        o.location *= SCALE
    sc.cycles.samples = 8 if draft else 20
    sc.cycles.use_denoising = False
    sc.cycles.max_bounces = 0
    sc.world.node_tree.nodes.get('Background').inputs[0].default_value = (.58,.56,.58,1)
    # A directional key keeps the full 16-unit camera footprint evenly lit.
    for o in sc.objects:
        if o.type == 'LIGHT':
            o.data.energy = 0
    bpy.ops.object.light_add(type='SUN',rotation=(radians(24),radians(-31),radians(12)))
    bpy.context.object.data.energy = 3.2
    bpy.context.object.data.angle = .14
    render(sc,name+'-phone',840,390,0,(0,0,0),az,57)
    if not draft:
        render(sc,name+'-1080',2340,1080,0,(0,0,0),az,57)


def save_study(name, armed):
    for area in bpy.context.screen.areas:
        if area.type == 'VIEW_3D':
            space = area.spaces.active
            space.shading.color_type = 'MATERIAL'
            space.overlay.show_overlays = False
            rot = Matrix.Rotation(radians(33 if armed else 90),3,'X')
            space.region_3d.view_rotation = rot.to_quaternion()
            space.region_3d.view_location = (0,0,1.2)
            space.region_3d.view_distance = 4
            space.region_3d.view_perspective = 'ORTHO'
    bpy.ops.wm.save_as_mainfile(filepath=str(OUT/(name+'.blend')))


def review(draft):
    fresh()
    body,fans = model(False)
    if not draft:
        bpy.context.preferences.filepaths.save_version = 0
        save_study('Dervish', False)
    for o in fans:
        o.hide_render = True
    sc = studio()
    # Rotate the same body into a row. Orthographic camera keeps a common floor line.
    for angle,offset in [(90,1.45),(180,2.78)]:
        for obj in body:
            inst = bpy.data.objects.new(obj.name,obj.data)
            bpy.context.collection.objects.link(inst)
            inst.location.x = offset
            inst.rotation_euler.z = radians(-angle)
    w = 1320 if draft else 2400
    render(sc,'Turnaround',w,w*2//3,4.25,(1.36,0,1.195),pitch=1.5)
    fresh()
    body,fans = model(True)
    if not draft:
        save_study('Dervish-in-hand', True)
    sc = studio('E8B786')
    render(sc,'Armed',w,w*2//3,3.85,(0,0,1.22),-23,57)
    phone(body+fans,'E8B786','Sand',-23,draft)
    fresh()
    body,fans = model(True)
    sc = studio('648155')
    render(sc,'Rear',w,w*2//3,3.85,(0,0,1.22),169,57)
    phone(body+fans,'648155','Grass',169,draft)


ART = ROOT / 'Assets/_Project/Art/Characters'
CHAINS = {
    'Ponytail': ('head', [(0,31,110),(-100,139,92),(-90,96,257),(-172,165,337)]),
    'Upper ribbon': ('head', [(-22,53,108),(-120,79,145),(-243,249,199)]),
    'Lower ribbon': ('head', [(-21,51,111),(-132,67,182),(-188,173,308)]),
    'Front tab': ('upperleg.l', [(18,-65,462),(16,-83,547),(20,-84,650)]),
    'Back tab': ('upperleg.r', [(-26,61,462),(-46,80,540),(-71,85,652)]),
    'Long sash': ('hips', [(58,-48,455),(136,-16,609),(154,60,780)]),
}


def extend(arm, anchors=None):
    original = {b.name:b.matrix_local.copy() for b in arm.data.bones}
    assert arm.name == 'Rig_Medium' and len(original) == 23
    bpy.context.view_layer.objects.active = arm
    bpy.ops.object.mode_set(mode='EDIT')
    bones = arm.data.edit_bones
    inv = arm.matrix_world.inverted()
    for name,(parent,points) in CHAINS.items():
        if anchors:
            points = anchors[name]
        for i,(a,b) in enumerate(zip(points,points[1:])):
            bone = bones.new(name.replace(' ','')+str(i+1))
            bone.parent = bones[parent]
            bone.head, bone.tail = [inv @ (V(p)*.001 if anchors else world(p)-V((0,0,.58))) for p in (a,b)]
            parent = bone.name
    for side in ('.l','.r'):
        for name,parent,tip in [('ThighEnd','upperleg','lowerleg'),('ShinEnd','lowerleg','foot')]:
            bone = bones.new(name+side)
            bone.parent = bones[parent+side]
            bone.head = bones[tip+side].head
            bone.tail = bone.head + V((0,-.05,0))
    bpy.ops.object.mode_set(mode='OBJECT')
    for name,m in original.items():
        assert all((a-b).length<1e-5 for a,b in zip(m,arm.data.bones[name].matrix_local)), name


def skin(part, label, p):
    x,y,d = p.x/UNIT,p.y/UNIT,972-p.z/UNIT
    side = '.l' if x>0 else '.r'
    def blend(a,b,t):
        if t<=0:
            return [(a,1)]
        if t>=1:
            return [(b,1)]
        return [(a,1-t),(b,t)]
    if label in ('Ivory lining','Sash reverse'):
        label = 'Front tab' if label=='Ivory lining' else 'Long sash'
    if label in CHAINS:
        parent,points = CHAINS[label]
        prefix = label.replace(' ','')
        if label == 'Ponytail':
            if d>172:
                return blend('Ponytail2','Ponytail3',(d-195)/90)
            return blend('Ponytail1','Ponytail2',(-x-67)/40)
        if 'ribbon' in label:
            return blend(prefix+'1',prefix+'2',(-x-90)/72)
        # The two short panels ride the adjacent thigh, anchored under the belt.
        # This leaves the long, free tail on the hips for independent motion.
        if label in ('Front tab','Back tab') and d<530:
            return blend('hips',prefix+'1',(d-470)/60)
        split = points[1][2]
        return blend(prefix+'1',prefix+'2',(d-split+35)/70)
    if part=='head':
        if label=='Neck':
            return blend('head','chest',(d-223)/45)
        return [('chest' if label=='Scarf fold' else 'head',1)]
    if part=='torso':
        return blend('chest','spine',(d-322)/69)
    if part=='belt':
        return [('hips',1)]
    if part=='arm':
        t = abs(x)
        if t<118:
            return blend('chest','upperarm'+side,(t-62)/40)
        if t<250:
            return blend('upperarm'+side,'lowerarm'+side,(t-161)/40)
        if t<302:
            return blend('lowerarm'+side,'wrist'+side,(t-275)/20)
        return blend('wrist'+side,'hand'+side,(t-302)/20)
    if d<520:
        return blend('hips','upperleg'+side,(d-470)/50)
    if d<660:
        return blend('upperleg'+side,'ThighEnd'+side,(d-520)/140)
    if d<725:
        return blend('ThighEnd'+side,'lowerleg'+side,(d-660)/65)
    if d<898:
        return blend('lowerleg'+side,'ShinEnd'+side,(d-725)/173)
    if d<929:
        return blend('ShinEnd'+side,'foot'+side,(d-898)/31)
    return blend('foot'+side,'toes'+side,(-y-36)/34)


def rise(name):
    if name.startswith(('foot.', 'toes.', 'ShinEnd.')):
        return 0
    return .38 if name.startswith(('lowerleg.', 'ThighEnd.')) else .58


def assemble(name, parts, mat, arm=None):
    verts,faces,keys,weights = [],[],[],[]
    for part,obj in parts:
        label = obj.name.split('.')[0]
        offset = len(verts)
        for v in obj.data.vertices:
            p = v.co.copy()
            if arm:
                w = skin(part,label,p)
                weights.append(w)
                p.z -= sum(rise(n)*amount for n,amount in w)
                p = arm.matrix_world.inverted() @ p
            verts.append(p)
        obj.data.calc_loop_triangles()
        for f in obj.data.loop_triangles:
            faces.append(tuple(i+offset for i in f.vertices))
            keys.append(obj.data.materials[f.material_index].name)
    data = bpy.data.meshes.new(name)
    data.from_pydata(verts,[],faces)
    data.materials.append(mat)
    layer = data.uv_layers.new()
    for f,k in zip(data.polygons,keys):
        index = list(PALETTE).index(k)
        for i in f.loop_indices:
            layer.data[i].uv = ((index%8+.5)/8,1-(index//8+.5)/4)
    data.update()
    assert not data.validate()
    obj = bpy.data.objects.new(name,data)
    bpy.context.collection.objects.link(obj)
    if arm:
        groups = {b.name:obj.vertex_groups.new(name=b.name) for b in arm.data.bones}
        for i,w in enumerate(weights):
            assert 1<=len(w)<=2 and abs(sum(t for n,t in w)-1)<1e-6
            for n,t in w:
                groups[n].add([i],t,'REPLACE')
        obj.parent = arm
        obj.modifiers.new('Rig_Medium','ARMATURE').object = arm
    return obj


def export(name,objects,folder=None):
    bpy.ops.object.select_all(action='DESELECT')
    bpy.context.view_layer.objects.active = objects[0]
    for obj in objects:
        obj.select_set(True)
    bpy.ops.export_scene.fbx(filepath=str((folder or ART/'Dervish')/(name+'.fbx')),
        use_selection=True,object_types={'ARMATURE','MESH'},apply_scale_options='FBX_SCALE_ALL',
        mesh_smooth_type='FACE',use_mesh_modifiers=False,add_leaf_bones=False,
        use_armature_deform_only=False,armature_nodetype='NULL',bake_anim=False,
        path_mode='STRIP',bake_space_transform=len(objects)==1)


def build():
    if os.environ.get('PYTHONHASHSEED')!='0':
        raise RuntimeError('Set PYTHONHASHSEED=0 for stable FBX node ids.')
    import numpy as np
    from io_scene_fbx import export_fbx_bin
    sys.dont_write_bytecode = True
    sys.path.insert(0,str(Path(__file__).parent))
    from enemy_atlas import save_png

    fresh()
    (ART/'Dervish').mkdir(exist_ok=True)
    pixels = np.zeros((64,128,3),np.float32)
    assert len(PALETTE)<=32
    for i,k in enumerate(PALETTE):
        x,y = i%8*16,i//8*16
        pixels[y:y+16,x:x+16] = [int(PALETTE[k][j:j+2],16)/255 for j in (0,2,4)]
    save_png(pixels,str(ART/'Textures/T_Dervish_Albedo.png'))
    parts = []
    for part,make in [('head',head),('head',hair),('torso',torso),('belt',belt),
                      ('belt',lambda:tails(False)),('leg',lambda:[legs(s,False) for s in (-1,1)]),
                      ('arm',lambda:[arm(s,True,True) for s in (-1,1)])]:
        before = set(bpy.context.scene.objects)
        make()
        parts.extend((part,o) for o in bpy.context.scene.objects if o not in before)
    prop = war_fan()
    bpy.ops.import_scene.fbx(filepath=str(ADVENTURERS/'Characters/Ranger.fbx'),use_anim=False)
    rig = next(o for o in bpy.context.scene.objects if o.type=='ARMATURE')
    extend(rig)
    mat = bpy.data.materials.new('Dervish')
    body = assemble('Dervish_Body',parts,mat,rig)
    fan = assemble('WarFan',[('fan',prop)],mat)
    # Pin Blender 4.1's otherwise wall-clock-dependent header for byte-identical rebuilds.
    header = export_fbx_bin.fbx_header_elements
    export_fbx_bin.fbx_header_elements = lambda root,scene: header(root,scene,datetime.datetime(2026,1,1))
    try:
        export('Dervish',[rig,body])
        export('WarFan',[fan])
    finally:
        export_fbx_bin.fbx_header_elements = header
    print('D04:',len(rig.data.bones),'bones, triangles',len(body.data.polygons),len(fan.data.polygons))


if __name__ == '__main__' and 'da04' in sys.argv:
    sys.dont_write_bytecode = True
    sys.path.insert(0, str(Path(__file__).parent))
    import dervish_bind
    dervish_bind.run()
elif __name__ == '__main__' and 'da03' in sys.argv:
    sys.dont_write_bytecode = True
    sys.path.insert(0, str(Path(__file__).parent))
    import dervish_review
    dervish_review.run()
elif __name__ == '__main__':
    OUT.mkdir(parents=True,exist_ok=True)
    if 'build' in sys.argv:
        build()
    else:
        review('review' not in sys.argv)
        comparison('review' not in sys.argv)
