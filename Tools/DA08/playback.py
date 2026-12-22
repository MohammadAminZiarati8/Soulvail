"""Assemble unretouched camera crops on the original 40 ms cadence."""
from media import out, gallery, label, paste, board, bg, ink, muted, accent, Image
from stream import Pair,movie
import csv,sys,hashlib
import numpy as np
from pathlib import Path
assert __debug__
names=('D13','DA07','DA08')
tags=('EffectsCleanD13','EffectsCleanDA07','EffectsFixed')
folder=out/'VisualReview'


def action(g):
    frames=Pair()
    for tick in range(0,641,4):
        name=f'mode.{g}-air-1920-run{tick}.png'
        frame=Image.new('RGB',(962,646),bg)
        label(frame,(12,6),f'{g.title()}   /   PlayMode and matching studio pose     •     {10+10*tick:,} ms',19,ink,True)
        for j,tag in enumerate(tags):
            x=8+316*j
            label(frame,(x,36),names[j],18,accent,True)
            paste(frame,out/tag/name,(x,65),box=(145,145,455,437))
            paste(frame,out/tag/('studio-'+name),(x+14,361),(282,282))
        frames.append(frame)
    for suffix,ms in [('',40),('-quarter',160)]:
        key=g.title()+suffix
        assert not (gallery/(key+'.webp')).exists()
        movie(key,frames,ms)


def warning():
    frames=Pair()
    for tick in range(428,553,4):
        im=Image.new('RGB',(962,596),bg)
        label(im,(12,6),f'Waves over a warning     •     Jungle above, The Sunscar below     •     {10+10*tick:,} ms',19,ink,True)
        for j,tag in enumerate(tags):
            x=8+316*j
            label(im,(x,36),names[j],18,accent,True)
            for i,g in enumerate(('jungle','sunscar')):
                paste(im,out/tag/f'mode.{g}-1920-t{tick}.png',(x,65+266*i),box=(145,155,455,417))
        frames.append(im)
    for suffix,ms in [('',40),('-quarter',160)]:
        assert not (gallery/('Waves'+suffix+'.webp')).exists()
        movie('Waves'+suffix,frames,ms)


def lineup(*versions):
    for tag in versions:
        group=out/('EffectsLine'+tag)
        hashes=dict(csv.reader((group/'hashes.csv').open()))
        assert len(hashes)==216
        for n,h in hashes.items():
            assert hashlib.sha256((group/n).read_bytes()).hexdigest()==h,n
            with Image.open(group/n) as img:
                img.load()
                assert img.size==((600,620) if 'yaw' in n else (int(n.split('-')[2]),720 if '-1280-' in n else 1080))
        data=list(csv.reader((group/'frames.csv').open()))
        assert len(data)==216
        for n,frame,clock,x,z,yaw,*values in data:
            assert abs(float(x))<.001 and abs(float(z)+(8.161925 if 'jungle' in n else 14.1516342))<.001
            assert float(values[-1])==60
            k=int(n.split('-')[-1].removeprefix('yaw').removeprefix('full')[:-4])
            assert abs((float(yaw)-k*15+180)%360-180)<.001
    sheet=board(1278,890,'Run lineup    /    Fixed depth','Native 1080p crops   •   57° pitch, 16 m   •   Frog at +3.2 m   •   Stationary controls and Dervish stride at 0°, 90°')
    rows=[('ranger','Fixed','Ranger'),('beastmaster','Fixed','Beastmaster')]+[('dervish',t,t) for t in versions[:3]]
    for j,(hero,tag,title) in enumerate(rows):
        x=16+250*j
        label(sheet,(x,94),'DA08' if title=='Fixed' else title,18,accent,True)
        for i,(g,k) in enumerate((('jungle',0),('sunscar',6))):
            paste(sheet,out/('EffectsLine'+tag)/f'mode.{g}-{hero}-1920-yaw{k}.png',(x,130+376*i),box=(178,64,422,435))
    sheet.save(folder/'Lineup.png')


if __name__=='__main__':
    globals()[sys.argv[1]](*sys.argv[2:])
