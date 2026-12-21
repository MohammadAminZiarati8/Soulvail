"""In-memory leg-only sensitivity study. No new take, controller, export or runtime editing."""
import bpy, math, sys, csv
from mathutils import Vector as V, Quaternion as Q
from pathlib import Path
from functools import lru_cache
sys.dont_write_bytecode=True
sys.path[:0]=[str(Path(__file__).parent),str(Path(__file__).parents[1]/'Blender')]
from motion import Dance, TRACK, STRIDE, smooth, tau
a=bpy.data.objects['Rig_Medium']
out=Path(__file__).resolve().parents[2]/'Builds/DA05'
rest=Dance(a).rest
def blend(l,r,h):
    return [l[0].lerp(r[0],h),l[1].slerp(r[1],h),l[2].slerp(r[2],h)]
@lru_cache(None)
def key(angle,side,i):
    # Only the support window plus adjacent keys. Same stock lengths, tracks and travel.
    theta=math.radians(angle)
    x,z=-math.sin(theta),math.cos(theta)
    sign=1 if side=='.l' else -1
    t=i/36
    phase=tau*(t+(0 if sign==1 else .5))
    if angle==180:
        phase=-phase
    sweep=-STRIDE*t*x
    pose=Dance(a)
    pose.shift=V((.016*math.cos(phase-.2)+.43*sweep,-.069-.013*math.cos(2*phase-.4),-.045*math.sin(2*tau*t)*z))
    pose.solve(side,sign,V((sign*TRACK+sweep,.150,-STRIDE*t*z-.014)),0)
    thigh=pose.rotation['upperleg'+side]
    return [pose.shift,thigh,thigh.inverted()@pose.rotation['lowerleg'+side]]
def state(angle,side,t):
    i=math.floor(t*36)
    return blend(key(angle,side,i),key(angle,side,i+1),t*36-i)
def sample(yaw,n,side,t):
    step=360/n
    j=math.floor(yaw/step)
    h=yaw/step-j
    m,u,v=blend(state(step*j,side,t),state(step*(j+1),side,t),h)
    a,b,c=[rest[k+side].translation for k in ('upperleg','lowerleg','foot')]
    return (a+m+u@((b-a)+v@(c-b)))*.87
with (out/'alternative.csv').open('w',newline='') as stream:
    log=csv.writer(stream)
    log.writerow(['nodes','yaw','side','maxMM','phase','elapsedBase','elapsedFast'])
    for n in (8,16):
        worst=0
        for j in range(128):
            yaw=j*360/128
            angle=math.radians(yaw)
            travel=V((-math.sin(angle),0,math.cos(angle)))
            for side in ['.l','.r']:
                start=sample(yaw,n,side,-.05)
                errors=[]
                for i in range(21):
                    t=i*.005
                    p=sample(yaw,n,side,t-.05)
                    errors.append((p-start+travel*(1.71072*t)).length*1000)
                k=errors.index(max(errors))
                log.writerow([n,yaw,side,max(errors),((.95 if side=='.l' else .45)+k*.005)%1,k*.005*1.71072/3.1,k*.005*1.71072/3.41])
                worst=max(worst,max(errors))
        print('nodes',n,'worst',worst)

