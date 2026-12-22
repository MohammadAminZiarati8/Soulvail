"""Assemble labelled contact sheets and synchronized frame sequences without retouching."""
from pathlib import Path
import math
import csv
import json
import shutil
import sys
from PIL import Image,ImageDraw,ImageFont

root=Path(__file__).resolve().parents[2]
out=root/'Builds/DA08'
gallery=out/'Gallery'
assert gallery.resolve()==gallery and shutil.disk_usage(out).free>300*2**20
gallery.mkdir(exist_ok=True)
ink='#f2f0ec'
muted='#c0c6d3'
accent='#74e6de'
bg='#141925'


def label(im,xy,text,size=19,color=ink,bold=False):
    name='segoeuib' if bold else 'segoeui'
    font=ImageFont.truetype('C:/Windows/Fonts/'+name+'.ttf',size)
    ImageDraw.Draw(im).text(xy,text,font=font,fill=color)


def board(w,h,title,caption):
    im=Image.new('RGB',(w,h),bg)
    label(im,(24,12),title,29,ink,True)
    label(im,(24,55),caption,17,muted)
    return im


def paste(im,path,xy,size=None,box=None):
    with Image.open(path) as frame:
        part=frame.crop(box) if box else frame
        if size:
            part=part.resize(size,Image.Resampling.LANCZOS)
        im.paste(part,xy,part.getchannel('A') if 'A' in part.getbands() else None)


def movie(name,frames,ms):
    file=gallery/(name+'.webp')
    frames[0].save(file,save_all=True,append_images=frames[1:],loop=0,duration=ms,quality=91,method=3)
    with Image.open(file) as im:
        duration=0
        for i in range(im.n_frames):
            im.seek(i)
            im.load()
            duration+=im.info['duration']
        assert duration==len(frames)*ms
        print(name,im.n_frames,duration)


def run():
    frames=[]
    for ground in ('jungle','sunscar'):
        for seq,ticks in [('run',range(0,641,4)),('fall',range(4,221,4))]:
            for tick in ticks:
                im=Image.new('RGB',(664,359),bg)
                label(im,(10,6),f'{ground.title()}     /     {seq}     {tick*10+(10 if seq=="run" else 0)} ms',17,ink,True)
                for j,tag in enumerate(('Before','After')):
                    x=8+326*j
                    label(im,(x,32),('D13','DA07')[j],16,accent)
                    paste(im,out/tag/f'mode.{ground}-air-1920-{seq}{tick}.png',(x,58),box=(140,125,460,421))
                frames.append(im)
    movie('Run',frames,40)
    movie('Run-quarter',frames,160)


def stage():
    settings=json.loads((out/'framing.json').read_text())
    angle="29.5"
    def path(f,y,a):
        return out/'CompareFixed'/f'{f}-{y}-{a}.png'
    _,f,y,_=settings['DA07']['WarFan.r']['bottom']
    im=board(1380,603,'Heroes    /    Right fan clearance',f'Unity CharacterStage     •     Dervish at 0.66     •     Idle frame {f}     /     {f/60:.3f} s     /     {y}°     •     1024 px square')
    for j,a in enumerate(('28','31',angle)):
        x=24+j*452
        label(im,(x,92),('Current    /    28°','Study A    /    31°','Study B    /    29.5°    +    34 px up')[j],21,accent,True)
        paste(im,path(f,y,a),(x,134),(432,432))
        value=settings[('DA07','proposal','recentred')[j]]['WarFan.r']['bottom'][0]
        label(im,(x,569),f'Lower margin    {value:+.1f} px',17,muted)
    im.save(gallery/'Framing.png')
    im=board(1264,530,'Heroes    /    Lower edge at native pixels','Unscaled crops of the same renders. The thin line marks the last row of the preview.')
    for j,a in enumerate(('28',angle)):
        x=24+j*616
        margin=settings[('DA07','recentred')[j]]['WarFan.r']['bottom'][0]
        label(im,(x,94),f'{a}°     /     {margin:+.1f} px'+('     •     34 px up' if j else ''),21,accent,True)
        paste(im,path(f,y,a),(x,142),box=(215,674,809,1024))
        ImageDraw.Draw(im).line((x,492,x+593,492),accent,width=2)
    im.save(gallery/'Edge.png')
    frames=[]
    for i in range(0,192,8):
        im=Image.new('RGB',(966,526),bg)
        for j,a in enumerate(('28',angle)):
            x=4+482*j
            label(im,(x,9),('DA07    /    28°',f'Study B    /    {a}°   +   34 px up')[j],19,accent,True)
            paste(im,path(i,i*360//192,a),(x,42),(476,476))
        frames.append(im)
    # 24 exposures in 3.2 s, 8 authoring frames per exposure.
    for stem,speed in [('Turn',1),('Turn-quarter',4)]:
        durations=[round((i+1)*3200*speed/24)-round(i*3200*speed/24) for i in range(24)]
        file=gallery/(stem+'.webp')
        frames[0].save(file,save_all=True,append_images=frames[1:],loop=0,duration=durations,quality=94)
        with Image.open(file) as im:
            assert im.n_frames==24
            for i,dt in enumerate(durations):
                im.seek(i)
                im.load()
                assert im.info['duration']==dt
    im=board(1280,627,'Heroes    /    Menu.unity','1280 × 720     •     Native stage area at 90°     •     Owned     •     English')
    for j,(d,prefix,title) in enumerate([('MenuD13','','D13'),('MenuB','','DA07'),('MenuB','study-',f'Offscreen study  /  {angle}°')]):
        x=22+416*j
        label(im,(x,91),title,20,accent,True)
        paste(im,out/d/(prefix+'1280-owned-en-90.png'),(x,130),box=(70,85,470,565))
    im.save(gallery/'Menu.png')


def portrait():
    folder=root/'Assets/_Project/Art/UI/Heroes'
    im=board(1192,535,'Portraits    /    Frame zero','Top band    60%     •     20°     •     2× supersampling     •     Small images at 92 px, matching the short 720p tile edge')
    for j,(name,path) in enumerate([('Ranger',folder/'Portrait_Ranger.png'),
                                   ('Beastmaster',folder/'Portrait_Beastmaster.png'),
                                   ('D13',folder/'Portrait_Dervish.png'),
                                   ('Staged',out/'Bake/Portrait.png')]):
        x=24+j*290
        label(im,(x,94),name,19,accent,True)
        paste(im,path,(x,130),(268,268))
        paste(im,path,(x+88,420),(92,92))
        with Image.open(path) as img:
            assert img.size==(512,512) and img.mode=='RGBA'
            alpha=img.getchannel('A')
            assert all(alpha.getpixel((x,y))==0 for x in (0,511) for y in (0,511))
            print(name,alpha.getbbox(),sum(alpha.histogram()[128:]))
    im.save(gallery/'Portraits.png')


if __name__=='__main__':
    if 'run' in sys.argv:
        run()
    if 'stage' in sys.argv:
        stage()
        portrait()
