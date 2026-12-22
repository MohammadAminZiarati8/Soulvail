"""Re-evaluate actual Animator extrema within +/- 9 ms at 1 kHz."""
from candidate import *
import csv
ready()
folder=out/'Fine'
folder.mkdir(exist_ok=True)
sets={}
for row in csv.DictReader((out/'MotionBake/extrema.csv').open()):
    if float(row['mm'])>=9000:continue
    index=int(row['study'].split('-')[0])
    sets.setdefault(index,set()).add(float(row['time']))
lines=[]
for i,times in sorted(sets.items()):
    lines.append('                '+str(i)+' => new[] { '+', '.join(f'{v:.9f}f' for v in sorted(times))+' },')
p=lane/stage.art/'Tests/Game/Views/DA06MotionTests.cs'
old=p.read_bytes()
s=old.decode().replace('run != "MotionBake"', 'run != "Fine"')
pos=s.index('            for (int j = 0;',s.index('public void RemainingActionsAndTransitions'))
s=s[:pos]+'''            float[] centres = variant switch
            {
'''+ '\n'.join(lines)+'''
                _ => Array.Empty<float>(),
            };
            foreach (float t in centres)
                for (int j = -9; j <= 9; j++)
                    if (t + j / 1000f >= 0)
                        times.Add(t + j / 1000f);
'''+s[s.index('            _anim.Rebind();',pos):]
(folder/'DA06MotionTests.cs').write_text(s,newline='\n')
try:
    p.write_text(s,newline='\n')
    stage.main('EditMode','Fine','RemainingActionsAndTransitions')
finally:
    ready()
    p.write_bytes(old)
