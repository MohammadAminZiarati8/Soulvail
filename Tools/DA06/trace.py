"""Plot the measured event and pose clocks from the PlayMode log."""
from gallery import *
data=list(csv.reader((out/'Motion2-timeline.csv').open()))
im=board(1400,1030,'DA06    /    Core events and Animator layers',
         'PLAYMODE TRACE    •    Seconds on the run clock    /    Strike weight in cyan    /    Cast weight in amber    /    Vertical marks are releases')
draw=ImageDraw.Draw(im)
sets=[('MovingCast_RestoresPendingPhaseAndReleasesOnce(1','Hold before Right    /    R1 diagonals then resumed cut',1.98,2.69),
      ('CrosswindWithoutTarget','No target    /    cast cancels without a release',1.98,2.62),
      ('ThresholdDuringDraw','Lower threshold during draw    /    loss, retry, three charges and Right',4.2,7.36),
      ('SteeringAndPointBlankReversals_MatchEveryRelease(20.0f_0.05','20/s    /    50 ms stress    /    same-tick release and start',2.04,2.62)]
for j,(prefix,title,a,b) in enumerate(sets):
    rows=[r for r in data if r[0].startswith(prefix) and a<=float(r[2])<=b]
    top=94+j*234
    label(im,29,top,title,20)
    def x(t):return 65+(float(t)-a)*1270/(b-a)
    draw.rectangle((65,top+62,1335,top+175),fill='#242e3e')
    for k in range(6):
        t=a+(b-a)*k/5
        label(im,x(t)-18,top+182,f'{t:.2f}',15)
    for i,c in [(19,'#80e5df'),(20,'#f3bb76')]:
        path=[(x(r[2]),top+170-100*float(r[i])) for r in rows if r[1]=='pose']
        draw.line(path,fill=c,width=3)
    for r in rows:
        if r[1] not in ('release','fizzle','cast'):continue
        u=x(r[2])
        word=r[6] if r[1]=='release' else r[1]
        if r[5]=='Crosswind':
            if word=='Left':continue
            word='2 diagonals'
        draw.line((u,top+62,u,top+175),fill='#fbf4df' if r[1]=='release' else '#94a1ba')
        label(im,u-27,top+37,word,15)
save(im,'Trace')
