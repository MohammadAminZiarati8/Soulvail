"""Report the exact sampled minimum for each labeled view, including ties."""
from stage import out,root,wide
import csv,shutil
from PIL import Image,ImageDraw,ImageFont
def panel(tag,folder,entries):
    sheet=Image.new('RGB',(1492,112+270*((len(entries)+1)//2)),'#191a25')
    draw=ImageDraw.Draw(sheet)
    def title(x,y,t,size=18,c='#f5ebe1'):
        draw.text((x,y),t,font=ImageFont.truetype('C:/Windows/Fonts/segoeuib.ttf',size),fill=c)
    title(20,12,'Selected extrema    /    Detail, profile, 57°',30)
    title(20,60,tag+'    /    Studio projections in Blender    /    Measured gaps at Run 0.87    /    Grip close-ups use oblique views',18,'#eba6a4')
    for j,(key,name,mm,r) in enumerate(entries):
        x,y=17+736*(j%2),111+(j//2)*270
        title(x,y,f'{name}   /   {mm:.3f} mm')
        title(x+395,y,f"{r['study']}  ·  {r['frame']}  ·  {float(r['time']):.4f} s",16,'#eba6a4')
        for k in range(3):
            with Image.open(out/folder/f'{key}-{k}.png') as src:
                f=src.resize((232,232),Image.Resampling.LANCZOS)
                box=Image.new('RGB',f.size,'#dad9de')
                box.paste(f,mask=f.getchannel('A'))
                sheet.paste(box,(x+k*240,y+30))
    path=out/'Gallery'/('Unity-Extrema.png' if folder=='UnityWorst' else 'Extrema.png')
    path.parent.mkdir(exist_ok=True)
    sheet.save(path)
    shutil.copyfile(path,root/'art/Dervish/Review'/(('DA05-16-' if wide else 'DA05-')+path.name))
if __name__=='__main__':
    entries=[]
    captions=['Left toe','Right toe','Boots','Cuffs','Rear panel, right boot','Right fan, lower ribbon','Right fan, head','Left cap, hand','Right cap, hand','Projected X gap','Left heel','Right heel']
    for i,r in enumerate(csv.DictReader((out/'Unity/extrema.csv').open())):
        entries.append((str(i),captions[i],float(r['runMM']),r))
    panel('UNITY BAKEMESH','UnityWorst',entries)

