"""Headless Workbench comparisons. Reuse DA05's matched D13 scene setup only."""
from pathlib import Path
src=Path(__file__).resolve().parent
code=(src.parent/'DA05/render.py').read_text()
code=code[:code.index('for j,act in enumerate')].replace('Builds/DA05','Builds/DA07').replace("'DA05'","'DA07'").replace('DA05-Motion','DA07-Motion')
code=code.replace('dest=out/tag',"assert out.resolve()==out\ndest=out/'Studio'/tag").replace('dest.mkdir(exist_ok=True)','dest.mkdir(exist_ok=True,parents=True)')
exec(code)
s.display.render_aa='8'
names=['Wind Glide','Glide Left','Glide Right','Glide Back','Grand Finale','Flinch','Death']
for j,act in enumerate(names):
    if j<6 and "fall" in sys.argv:continue
    count=[15,15,15,15,22,8,55][j]
    for i in range(count):
        frame=min(acts[act].frame_range[1],i*(2.8 if j==4 else 2))
        for v,(yaw,tilt) in enumerate([(0,3),(90,4),(0,57)]):
            draw(f'{j}-{i}-{v}',act,frame,yaw,tilt,(.42 if j==6 else 0,0,1.15),3.97 if j==6 else 3.32,288)
    if tag=='DA07':
        for frame in ([9,42,59,80.5,90,108] if j==6 else [2,7] if j==5 else [15]):
            arm.animation_data.action=acts[act]
            s.frame_set(int(frame),subframe=frame-int(frame))
            for k,side in enumerate('lr'):
                center=bpy.data.objects['WarFan.'+side].matrix_world.translation.copy()
                draw(f'grip{j}-{frame}-{side}',act,frame,32 if k==0 else -32,30,center,1.15,360)
