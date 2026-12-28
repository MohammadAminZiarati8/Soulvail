"""The Bell Above the Clouds. Blender 4.1, from the project root (PowerShell):

$env:PYTHONHASHSEED = '0'
& 'C:/Program Files/Blender Foundation/Blender 4.1/blender.exe' -b --factory-startup --python-exit-code 1 -P Tools/Blender/cloud_bell.py

Keep mesh names stable. The Arena prefab references the FBX subassets directly.
Author in gameplay metres (east, up, north). Bake the morning light into sRGB
corner colours. Alpha is a displacement weight for cloth only.
"""
from math import cos, sin, pi, tau, sqrt
from pathlib import Path
from random import Random

import bpy
from mathutils import Vector

OUT = Path(__file__).resolve().parents[2] / "Assets/_Project/Art/Environment/CloudBell.fbx"
rng = Random(30)
bpy.ops.wm.read_factory_settings(use_empty=True)
vertices, faces, paint = [], [], []


def rgb(code):
    return Vector(bytes.fromhex(code)) if isinstance(code, str) else code


def face(points, colour, *, weights=None):
    indices = []
    for i, (x, y, z) in enumerate(points):
        indices.append(len(vertices))
        # Account for the handedness change on FBX import.
        vertices.append((-x, -z, y))
        c = rgb(colour[i] if isinstance(colour, list) else colour)
        paint.append((*[min(1, max(0, v / 255)) for v in c], weights[i] if weights else 0))
    faces.append(indices[::-1])


def finish(name):
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata(vertices, [], faces)
    mesh.update()
    layer = mesh.color_attributes.new(name="Morning", type="BYTE_COLOR", domain="CORNER")
    for loop in mesh.loops:
        layer.data[loop.index].color_srgb = paint[loop.vertex_index]
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    print(name, sum(len(f) - 2 for f in faces), "triangles")
    vertices.clear()
    faces.clear()
    paint.clear()


def export():
    bpy.ops.export_scene.fbx(filepath=str(OUT), object_types={'MESH'},
                             use_triangles=True, bake_space_transform=True, bake_anim=False,
                             apply_scale_options='FBX_SCALE_ALL', colors_type='SRGB')


def slate():
    # Clipped corners, bevel light and a continuous bed under the joints.
    def tile(x, z, w, d, y, r):
        return [(x+u, y, z+v) for u, v in (
            (r, 0), (0, r), (0, d-r), (r, d), (w-r, d), (w, d-r), (w, r), (w-r, 0))]
    face([(-18, -.03, -18), (-18, -.03, 18), (18, -.03, 18), (18, -.03, -18)], "475871")
    for row in range(10):
        z = -18 + row * 3.6
        x = -18
        while x < 17.99:
            w = rng.uniform(4.85, 6.65) if x > -18 or row % 2 else rng.uniform(2.1, 3.4)
            if 18-x-w < 2.8:
                w = 18-x
            col = rgb("596b83") * rng.uniform(.967, 1.034)
            rim = tile(x+.009, z+.009, w-.018, 3.582, -.024, .065)
            top = tile(x+.044, z+.044, w-.088, 3.512, 0, .052)
            tones = [col * (1 + .005*(v-z) + .002*(x-u) + rng.uniform(-.01, .01))
                     for u, _, v in top]
            face(top, tones)
            for i, light in enumerate((.9, 1.1, 1.09, 1.12, 1.03, .86, .86, .89)):
                face([rim[i-1], rim[i], top[i], top[i-1]], col * light)
            x += w
    finish("Slate")


IVORY = "dfc5a9"
BLUE = "39475f"
DARK = "253046"
SUN = Vector((-.68, .68, -.27)).normalized()


def lit(col, normal):
    """Warm sun from the left, cool skylight, soft reflected light below."""
    n = normal.normalized()
    direct = max(0, n.dot(SUN))
    ambient = .74 + .10 * n.y
    return rgb(col) * (ambient + .38 * direct) + Vector((9, 2, -4))*direct + Vector((-4, 1, 12))*(1-direct)


def quad(points, colour, base=.92):
    a, b, _, d = map(Vector, points)
    c = lit(colour, (b-a).cross(d-a))
    face(points, [c*base, c*base, c, c])


def connect(low, high, colour, base=.92):
    for i in range(len(low)):
        quad([low[i-1], low[i], high[i], high[i-1]], colour, base)


def block(x, z, bottom, top, width, depth, colour, bevel=.075, cut=.14, taper=0):
    """Truncated masonry with a narrow chamfer catching light along its crown."""
    def loop(y, inset):
        w, d = width/2-inset, depth/2-inset
        if cut <= .075 or bottom < -2:
            return [(x+u, y, z+v) for u, v in ((-w, -d), (-w, d), (w, d), (w, -d))]
        r = min(cut, w*.8, d*.8)
        return [(x+u, y, z+v) for u, v in (
            (-w+r, -d), (-w, -d+r), (-w, d-r), (-w+r, d),
            (w-r, d), (w, d-r), (w, -d+r), (w-r, -d))]
    if bottom < -2:
        bevel = 0
    crown = loop(top, taper+bevel)
    lip = loop(top-bevel, taper)
    connect(loop(bottom, 0), lip, colour, .79)
    if bevel:
        connect(lip, crown, rgb(colour)*1.07)
    face(crown, lit(colour, Vector((0, 1, 0))))


def base(x, z, w, d, y=0):
    block(x, z, -6, y-1, w*.69, d*.69, DARK, .12, .4, -min(w, d)*.12)
    block(x, z, y-1.42, y-.54, w*.91, d*.92, BLUE, .12, .31)
    block(x, z, y-.62, y-.4, w*.96, d*.96, DARK, .04, .33)
    block(x, z, y-.42, y, w, d, "50617a", .08, .35)


def plinth(x, z, width, depth, y):
    block(x, z, y, y+.17, width+.24, depth+.24, DARK, .04)
    block(x, z, y+.15, y+.5, width, depth, IVORY, .065, .18, .07)
    block(x, z, y+.5, y+.86, width-.32, depth-.32, "cfb99f", .07, .16, .075)


def perimeter():
    block(0, 0, -8, -.45, 35, 35, DARK, .1, 1.25, -1.1)
    for sign in (-1, 1):
        for east in (True, False):
            def stone(u, v, lo, hi, w, d, col, bevel=.045, cut=.07):
                if east:
                    block(sign*v, u, lo, hi, d, w, col, bevel, cut)
                else:
                    block(u, sign*v, lo, hi, w, d, col, bevel, cut)
            stone(0, 18.4, -3, -.41, 36, 1.12, BLUE)
            stone(0, 18.49, -.8, -.52, 36, 1.22, "897e76")
            stone(0, 18.43, -.51, .19, 36, .86, DARK)
            for i in range(-2, 3):
                u = 7.2*i
                stone(u, 18.41, -.15, .235, 7.18, .82, BLUE, .04)
                stone(u, 18.5, .215, .315, 7.18, .48, IVORY, .028, .018)
                for k in (-1, 1):
                    stone(u+k*3.54, 18.13, .22, .263, .12, .25, "ad9e8e", .012, .012)
            for u in (-11, 11):
                stone(u, 18.9, -4.6, -.64, 1.6, 1.15, BLUE, .09, .22)
                stone(u, 18.9, -.75, -.27, 2, 1.35, "52637b", .075, .23)
                stone(u, 19.22, -.28, .1, 1.56, .64, DARK)
        for side in (-1, 1):
            x, z = 18.8*side, 18.8*sign
            base(x, z, 2.92, 2.92, -.41)
            block(x, z, -.41, -.08, 2.35, 2.35, BLUE, .09, .26)
            block(x, z, -.1, .32, 1.6, 1.6, DARK, .06, .12)
            block(x, z, .3, .46, 1.4, 1.4, IVORY, .05, .18)
            block(x, z, .46, .74, 1.1, 1.1, BLUE, .06, .17, .08)
    finish("Parapet")


def relief(mapper, outline, depth, colour, bevel=.085):
    """Raised stone profiles. The local front looks towards negative depth."""
    front = [Vector(mapper(u, v, 0)) for u, v in outline]
    axis = Vector(mapper(0, 0, depth)) - Vector(mapper(0, 0, 0))
    normal = sum((p.cross(front[i-1]) for i, p in enumerate(front)), Vector())
    if normal.dot(axis) < 0:
        front.reverse()
    centre = sum(front, Vector()) / len(front)
    panel = [centre + (p-centre)*(1-bevel) - axis*.14 for p in front]
    face(panel, [lit(colour, -axis) * (1 + .08*(p.y-centre.y)) for p in panel])
    connect([p+axis for p in front], front, rgb(colour)*.86, .78)
    connect(front, panel, rgb(colour)*1.08)


def wings(mapper, size, colour=IVORY):
    # The long primaries overlap the smaller feathers underneath them.
    profiles = [
        [(0,.12), (1.72,-1.24), (1.11,-1.41), (.85,-1.36), (0,-.61)],
        [(0,.06), (2.79,-.85), (2.24,-1.18), (1.86,-1.18), (.95,-.84), (0,-.33)],
        [(0,.18), (1.23,.14), (3.85,-.22), (3.36,-.65), (2.91,-.77), (2.28,-.73), (.9,-.31)],
        [(0,.23), (1.31,.78), (4.62,.65), (4.2,.19), (3.74,-.03), (3.17,-.11), (2.1,-.05), (.67,.19)],
        [(0,.45), (1.37,1), (2.53,1.045), (3.82,1.34), (5.16,1.91),
         (4.8,1.37), (4.35,1.01), (3.66,.78), (2.46,.63), (.71,.51)]
    ]
    for i, points in enumerate(profiles):
        def feather(u, v, d):
            return mapper(u*size, v*size, (d-i*.17)*size)
        relief(feather, points, .54, rgb(colour)*(.75+.069*i), .16)
    relief(lambda u,v,d: mapper(size*u, size*v, size*(d-.85)),
           [(-.2,.27), (.54,.48), (1.07,1.045), (1.59,1.02), (1.15,.42),
            (.62,-.06), (-.18,-.44)], .55, colour)


def insignia(mapper, scale):
    for side in (-1, 1):
        for i in range(3):
            def mark(u, v, d):
                return mapper(side*u*scale, v*scale, d*scale)
            x, y = 1.15-.16*i, .58-.32*i
            relief(mark, [(.13, .04-i*.145), (x, y), (x-.11, y-.205),
                          (.37, -.13-i*.16)], .064, "dac9ae", .12)
    relief(lambda u,v,d: mapper(u*scale,v*scale,d*scale),
           [(0,.18), (.23,-.33), (0,-.68), (-.23,-.33)], .12, "eedac0")


def banner(x, z, h, width, foot=0):
    block(x, z, foot, h+.03, .15, .15, "918678", .03, .04)
    block(x, z, h, h+.14, width+.48, .19, IVORY, .03)
    for sign in (-1, 1):
        block(x+sign*(width/2+.24), z, h-.1, h+.27, .25, .31, "b69b7a", .06)
    length = min(h-foot-.23, width*2.15)

    def cloth(u, v, offset):
        return (x+u*width, h-length*v, z-.12-v*.51+.1*sin(u*5+v*3)+offset)

    for i in range(8):
        u, v = i/8-.5, (i+1)/8-.5
        a, b = 1-.27*(1-2*abs(u)), 1-.27*(1-2*abs(v))
        col = rgb("354765")*(.88+.12*sin(5*u))
        face([cloth(u, 0, 0), cloth(v, 0, 0), cloth(v, b, 0), cloth(u, a, 0)],
             [col*.76, col*.82, col*1.12, col], weights=[0, 0, b, a])
    start = len(paint)
    insignia(lambda u,v,d: cloth(u*.335, .36-v*.16, d-.055), 1)
    for i in range(start, len(paint)):
        paint[i] = (*paint[i][:3], (h-vertices[i][2])/length)


def metal(x, z, profile, segments=32):
    def ring(y, r):
        return [(x+cos(i*tau/segments)*r, y, z-sin(i*tau/segments)*r)
                for i in range(segments)]
    previous = None
    for y, radius, colour in profile:
        loop = ring(y, radius)
        if previous:
            for i in range(segments):
                # Broad reflected sky band and a narrow sun glint on the bronze.
                s = cos((i-.5)*tau/segments-2.27)
                tint = rgb(colour) + Vector((1, .77, .5)) * ((0 if y <= 1.37 else 108)*max(0,s)**22)
                quad([previous[i-1], previous[i], loop[i], loop[i-1]], tint, .83)
        previous = loop
    if radius < 1:
        face(loop, colour)


def north():
    for side in (-1, 1):
        x = side*3.58
        base(x, 20.48, 3.64, 4.2)
        plinth(x, 20.45, 2.85, 2.69, 0)
        block(x, 20.51, .84, 3.46, 2.06, 1.83, IVORY, .07, .27, .33)
        block(x, 20.51, 3.32, 3.95, 1.86, 2.03, IVORY, .09, .18)
        wings(lambda u,v,d: (side*(3.74+u), 3.66+v, 20.87+.49*v+d), 1.045)
        bx = side*8.6
        base(bx, 19.63, 2.02, 2.28, -.2)
        plinth(bx, 19.64, 1.48, 1.39, -.2)
        banner(bx, 19.66, 3.74, 1.34, .65)
    start = len(vertices)
    # Dressed voussoirs follow a flattened arch, with a protruding keystone.
    for i in range(13):
        key = i == 6
        a, b = (i+.009)*pi/13, (i+.991)*pi/13
        def arch(t, r):
            return ((3.58+r)*cos(t), 3.65+(2.67+r)*sin(t))
        w = .67 if key else .48
        relief(lambda x,y,d: (x, y, 20.14+.18*(y-3.65)+d-(.25 if key else 0)),
               [arch(a,-w), arch(a,w), arch(b,w), arch(b,-w)], 1.29,
               rgb(IVORY) * (1 if i%2 else 1.04), .085)
    block(0, 20.77, 4.28, 6, .59, .71, "615652", .08)
    block(0, 20.73, 4.73, 5.38, .81, .9, "8c7c69", .095, .2)
    for i in range(start, len(vertices)):
        x, z, y = vertices[i]
        vertices[i] = x, z+.26*(y-3.65), 3.65+.78*(y-3.65)
    start = len(vertices)
    # Dark recessed throat and rolled return under the striking rim.
    metal(0, 20.69, [(1.52, .12, ""), (1.47, 1.77, "251f2c"),
                     (1.36, 1.88, "312936"), (1.37, 2.09, "66565a"), (1.55, 2.06, "726564"), (1.82, 1.83, "93816e"),
                     (1.91, 1.8, "ad9679"), (1.98, 1.73, "4c4851"),
                     (2.29, 1.6, "64575a"), (3.84, 1.36, "5b5660"),
                     (3.92, 1.41, "423d48"), (4.05, 1.42, "a68e76"),
                     (4.22, 1.32, "685d5e"), (4.51, 1.03, "796961"),
                     (4.79, .55, "696065"), (4.85, .44, "ac947d")])
    insignia(lambda x,y,d: (x, 2.96+y, 20.69-sqrt((1.54-.16*y)**2-x*x)+d-.095), .85)
    metal(0, 20.52, [(.24,.13,""), (.49,.39,"736158"), (.74,.4,"81726c"),
                      (1.02,.19,"504956"), (1.92,.14,"64585a")], 12)
    # Pitch the bell mouth outwards. Keep the hanging point under the key.
    for i in range(start, len(vertices)):
        x, z, y = vertices[i]
        dz = -z-20.69
        vertices[i] = x, -(20.15+.46*dz+.23*(y-3)), .93*y-.85*dz
    finish("WingedBell")


def sides():
    # The east feathers stand in tandem, separate from the playable corner.
    base(20.76, 0, 4.65, 6.25, -.53)
    for x, z, s in ((20.28, 1.38, .98), (21.09, -1.19, .69)):
        plinth(x, z, 2.21, 2, -.53)
        block(x, z, .31, .87, 1.34, 1.2, IVORY, .075, .23, .19)
        wings(lambda u,v,d: (x+.78*u-.27*v, .71+.43*u+.8*v, z+.28*u+.61*v+d), s)
    finish("TwinWings")

    # Three staggered standards on individual piers. The centre leads.
    for i, h in enumerate((3.35, 4.91, 3.82)):
        x, z = -20.25-(1.14 if i == 1 else .16), (i-1)*3.25
        base(x, z, 5.12 if i == 1 else 3.13, 3.24, -.25)
        plinth(x, z, 1.92, 1.89, -.25)
        banner(x, z, h, 2.1 if i == 1 else 1.6, .61)
    finish("WindBanners")

    base(0, -19.78, 13.95, 2.65, -.46)
    block(0, -19.88, -.46, -.24, 13.65, 2.38, DARK, .05, .26)
    block(0, -20.95, -.54, -.28, 12.52, .49, "a49485", .035)
    block(0, -20.62, -3.2, -.62, 9.8, 1.24, BLUE, .07, .29, -.36)
    for side in (-1, 1):
        wings(lambda u,v,d: (side*(.42+u), -.045-d*.22, -19.98+.57*v+.015*u), 1.16)
    block(0, -19.85, -.24, .12, 1.2, 1.98, IVORY, .07, .3)
    block(0, -19.85, .12, .21, .8, 1.58, BLUE, .04, .36)
    finish("SouthFrieze")


def spire(x, z, y, radius):
    sectors = 7
    lean = rng.uniform(-.28, .28)*radius
    angles = [(i+.18+rng.uniform(-.2,.2))*tau/sectors for i in range(sectors)]
    prev = None
    for level, scale in ((-21, 1.45), (y-6.2, .92), (y-2.65, .49), (y-.32, .055)):
        ring = [(x+cos(t)*scale*radius*.78+lean*(1-scale)-x*.087*(1-scale), level+rng.uniform(-.23,.21),
                 z-sin(t)*radius*scale*.61+2.55*(1-scale)) for t in angles]
        if prev:
            for i, t in enumerate(angles):
                # Western planes catch the first sun. Bases fade into the haze.
                sun = max(0, -cos(t-.71))**4
                peak = rgb("526586") + Vector((142, 79, 24))*sun
                side = [prev[i-1], prev[i], ring[i], ring[i-1]]
                face(side, [rgb("859cc2").lerp(peak, max(0, min(1, (p[1]+16)/13))) for p in side])
        prev = ring
    face(prev, "ada19e")


def cloud(x, z, y, radius, depth, light):
    # Sink the skirts into the deep layer. Shade by height, with soft facet variation.
    sectors = 8 if abs(x) < 45 and z < 44 else 6
    angles = [(i+rng.uniform(-.21,.21))*tau/sectors for i in range(sectors)]
    prev = None
    profile = [(-1, 1.24), (.21, 1.05), (.77, .69), (1, .26)]
    for h, extent in profile if sectors == 8 else [profile[0], profile[2], profile[3]]:
        ring = [(x+radius*cos(t)*extent, max(-22.3, y+(h+rng.uniform(-.063,.063))*depth) if h > 0 else -22.3,
                 z-radius*sin(t)*extent*.87) for t in angles]
        if prev:
            for i in range(sectors):
                side = [prev[i-1], prev[i], ring[i], ring[i-1]]
                c = rng.uniform(.98, 1.015)*light
                face(side, [rgb("7288aa") if v < -22 else rgb("566f9c").lerp(rgb("b5bfda"),
                            .22+.59*(v-y)/depth-.11*(u-x)/radius)*c for u,v,_ in side])
        prev = ring
    face(prev, rgb("9cafd3")*light)


def sky():
    # 2.4:1 at a corner projects beyond 100 m at the lowest cloud level.
    face([(-145,-22,-55), (-145,-22,105), (145,-22,105), (145,-22,-55)], "7288aa")
    for x, z, y, r in ((-42,30,-4,4), (-27,36,-4,3.65), (34,17,-6,3), (-24,50,-6,6), (0,59,-3,4), (25,39,-4,3.8),
                       (49,22,-7,4), (-37,1,-7,4), (38,-9,-5,4), (-18,34,-6,3),
                       (11,44,-4,4.6), (-43,-19,-5,3.8)):
        spire(x, z, y, r)
        spire(x-r*.82, z-1.6, y-2.85, r*.52)
    # Offset banks reveal the mountains at different depths from each approach.
    for z, count, size, offset in ((64,9,13,0), (46,10,10,6), (31,13,7.6,0),
                                   (18,12,7,3), (6,12,7,0), (-6,12,7,5),
                                   (-18,12,6,0), (-28,14,6,4)):
        for i in range(count):
            x = (i-count/2)*size*1.39+offset
            if abs(x) < 16 and -17 < z < 22 or abs(x) > 46 and z < -15:
                continue
            y = rng.uniform(-18,-14)
            r = size*rng.uniform(.78,1.3)
            cloud(x, z+rng.uniform(-2,2), y, r, r*.52, rng.uniform(.86,1.02))
            if abs(x)<47 and z<45:
                cloud(x+r*.62, z-2.3, y+.78, r*.71, r*.39, rng.uniform(.86,1.0))
    finish("CloudSea")

slate()
perimeter()
north()
sides()
sky()
export()
