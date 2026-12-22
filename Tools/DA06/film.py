from gallery import *
order=[r for r in csv.DictReader((out/'Transitions/palette.csv').open()) if r['heading']=='180']
frames=[]
for i,r in enumerate(order[::4]):
    key='Crosswind' if r['castFrame'] else r['study'][:-4]
    if float(r['time'])>=5.375:key='Guard recovery'
    im=board(1190,431,'DA06    /    '+key+f"    /    {float(r['time']):.2f} s",
             'BLENDER    •    Matched retreat and attack study    /    Simulated layer weights and camera orbit    /    30 fps')
    for j,v in enumerate(['D13','DA06','D13','DA06']):
        tile(im,v,f'sequence{i}-{j//2}',9+j*295,80,290,'#c7cdd8' if j%2==0 else '#e4e6e8')
        label(im,18+j*295,380,v+('    /    57°' if j>=2 else '    /    Oblique'))
    ImageDraw.Draw(im).rectangle((9,418,9+1175*(i+1)/165,422),fill='#8ddeda')
    frames.append(im)
movie(frames,'Combo',1000/30)
