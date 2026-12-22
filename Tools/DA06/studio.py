"""Headless Workbench comparisons. Reuse DA05's matched D13 scene setup only."""
from pathlib import Path
src=Path(__file__).resolve().parent
code=(src.parent/'DA05/render.py').read_text()
code=code[:code.index('for j,act in enumerate')].replace('Builds/DA05','Builds/DA06').replace("'DA05'","'DA06'").replace('DA05-Motion','DA06-Motion')
code=code.replace('dest=out/tag',"assert out.resolve()==out\ndest=out/'Studio'/tag").replace('dest.mkdir(exist_ok=True)','dest.mkdir(exist_ok=True,parents=True)')
exec(code)
s.display.render_aa='8'
acts6=['Right Slash','Left Slash','Twin Slash A','Twin Slash B','Trance Opening','Crosswind']
for j,act in enumerate(acts6):
    cut=22 if j==5 else 15
    for t in (cut-2,cut,cut+2,*([11.66] if j==5 else [])):
        for v,(yaw,tilt) in enumerate([(0,3),(90,2),(0,57)]):
            draw(f'{j}-{t}-{v}',act,t,yaw,tilt,width=3.12,size=384)
    if tag=='DA06':
        for k,side in enumerate('lr'):
            for t in [cut]:
                arm.animation_data.action=acts[act]
                s.frame_set(t)
                center=bpy.data.objects['WarFan.'+side].matrix_world.translation.copy()
                draw(f'grip{j}-{side}',act,t,32 if k==0 else -32,30,center,.68,320)
for j,act in enumerate(acts6):
    # 30 Hz wall clock samples. Crosswind's hold and unwind use separate slopes.
    count=15 if j==5 else 22
    for i in range(count):
        u=i/30
        t=min(30,22*u/.375 if u<=.375 else 22+8*(u-.375)/.1) if j==5 else min(60,60*1.4*u)
        for v,(yaw,tilt) in enumerate([(14,6),(0,57)]):
            draw(f't{j}-{i}-{v}',act,t,yaw,tilt,width=3.12,size=264)
