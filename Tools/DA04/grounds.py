"""Native crops, full context and warning coverage from paired staged Run frames."""
from boards import *
places=['jungle','sunscar']
versions=['Before','After']
records=[]
for w,h in [(1280,720),(1920,1080),(2340,1080)]:
    head=page(1360,2072,f'Run    /    {w} × {h}','Staged Unity    /    57°    /    16 m    /    60° short FOV    /    0.87    /    1:1 crops, clockwise headings from front')
    lineup=page(1620,1120,f'Enemy and warning comparison    /    {w} × {h}','Unity PlayMode   /   Frog, Ranger, Dervish, Beastmaster, frog   /   1:1 pixels    /    Centre warning has a 1 m radius')
    for j,place in enumerate(places):
        text(head,28,112+j*967,('Jungle','The Sunscar')[j],25,ACC,True)
        text(lineup,28,110+j*495,('Jungle','The Sunscar')[j],23,ACC,True)
        for k,version in enumerate(versions):
            sheet=Image.new('RGB',(6*212,4*220),BG)
            for i,angle in enumerate(['ground','danger']+list(range(0,360,15))):
                path=OUT/version/f'{place}-{w}-{angle}.png'
                with Image.open(path) as src:
                    assert src.size==(w,h)
                    cr=src.crop((w//2-104,h//2-127,w//2+104,h//2+65))
                    a=np.asarray(cr,dtype=int)
                    if i==0:ground=a;continue
                    if i==1:
                        ring=a
                        warn=np.max(abs(ring-ground),axis=2)>12
                        rim=warn&(ring[:,:,0]-ring[:,:,1]>125)
                        continue
                    if angle==0:
                        crop=src.crop((w//2-370,h//2-127,w//2+370,h//2+76))
                        lineup.paste(crop,(28+784*k,184+495*j))
                        text(lineup,28+784*k,151+495*j,'D13   /   Frame zero' if not k else 'DA04   /   Peaceful carry')
                    if angle in (90,180,270):
                        lineup.paste(cr,(28+784*k+(angle//90-1)*251,399+495*j))
                        text(lineup,28+784*k+(angle//90-1)*251,588+495*j,str(angle)+'°',16)
                    mask=np.max(abs(a-ring),axis=2)>12
                    yy,xx=np.nonzero(mask)
                    def covered(m):return round(100*(mask&m).sum()/m.sum(),2) if m.any() else None
                    records.append((version,place,w,angle,np.ptp(xx)+1,np.ptp(yy)+1,mask.sum(),warn.sum(),covered(warn),rim.sum(),covered(rim)))
                    x,y=angle//15%6*212,angle//90*220
                    sheet.paste(cr,(x,y))
                    text(sheet,x,y+193,str(angle)+'°',16)
            sheet.save(OUT/version/f'grid-{place}-{w}.png')
            if k:head.paste(sheet,(35,164+j*967))
    save(head,'Headings-'+str(w))
    save(lineup,'Native-'+str(w))
with (OUT/'pixels.csv').open('w',newline='') as stream:
    csv.writer(stream).writerows([['version','ground','width','angle','pxWidth','pxHeight','area','warning','coveredPct','rim','rimCoveredPct'],*records])
grid('FullFrames','Campaign grounds','Unity PlayMode    /    Full frames, HUD excluded    /    Native PNGs in Before and After    /    2340 uses its own render target',
     [(f'{place}    /    {w}',OUT/'After'/f'{place}-{w}-0') for w in [1280,1920,2340] for place in places],2,910,512)

