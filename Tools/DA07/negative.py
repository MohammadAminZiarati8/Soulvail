from lane import out,src,subprocess,sys
import csv
dst=out/'Negative'
dst.mkdir(exist_ok=True)
data=(out/'Study'/'palette.bin').read_bytes()[:42*12*4]
(dst/'palette.bin').write_bytes(data*4)
(dst/'palette.csv').write_text('study,frame,time\nControl,0,0\n'+''.join(f'Negative {j},0,0\n' for j in range(3)))
subprocess.run([sys.executable,'-B',src/'geometry.py','Negative'],check=True)
def rows(name):return list(csv.DictReader((dst/'Blender'/(name+'.csv')).open()))
a,b=rows('clearance'),rows('floor')
for i in range(4):print(i,a[i]['Fan.l/Fan.r'],b[i]['driftL'],b[i]['pivotL'],b[i]['fanR'])
assert float(a[0]['Fan.l/Fan.r'])>0 and float(a[1]['Fan.l/Fan.r'])==0 and float(b[2]['driftL'])>.1 and float(b[3]['fanR'])<0
