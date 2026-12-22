"""Build matched PlayMode evidence from original captures only."""
from sheets import board,paste,label,ink,muted,accent,bg,folder,out
import csv,sys
from PIL import Image
import numpy as np
assert __debug__ and out.resolve()==out
tags=['EffectsD13','EffectsDA07','EffectsFixed']
names=['D13','DA07','DA08']
rank=['EffectsRanksD13','EffectsRanksDA07','EffectsRanksFinal']


def comparison(name,keys,g,versions=tags):
    file=folder/(name+'-'+g+'.png')
    assert not file.exists()
    sheet=board(1264,130+256*len(keys),name+'    /    '+g.title(),
        'PlayMode    •    Matched events    •    Native crops from 1920 × 1080 frames    •    Original camera')
    for j,(tag,text) in enumerate(zip(versions,names)):
        x=126+j*376
        label(sheet,(x,85),text,20,accent,True)
        for k,key in enumerate(keys):
            y=123+256*k
            if j==0:
                label(sheet,(12,y+108),key,15,muted)
            paste(sheet,out/(tag+'Gallery')/f'mode.{g}-{key}-1080.jpg',(x,y),box=(776,363,1146,615))
    sheet.save(file)


def bosses():
    sheet=board(1536,1300,'Boss warnings    /    Stage events',
        'PlayMode    •    Stage 25 on both maps and stage 30 on The Sunscar    •    Reduced full frames    •    Event timing in frames.csv')
    for j,(tag,text) in enumerate(zip(rank,names)):
        x=12+j*508
        label(sheet,(x,85),text,20,accent,True)
        for i,k in enumerate(('mode.jungle-25-boss40','mode.sunscar-25-FeatherRain','mode.sunscar-30-LungeTravel','mode.sunscar-30-SpinActive')):
            y=124+i*292
            paste(sheet,out/(tag+'Gallery')/(k+'-1080.jpg'),(x,y),(500,281))
    sheet.save(folder/'BossComparison.png')


def fall():
    from stream import Pair,movie
    shots=Pair()
    for g in ('jungle','sunscar'):
        for entry in ('ground','air'):
            for t in range(4,221,4):
                sheet=Image.new('RGB',(1018,378),bg)
                label(sheet,(10,6),f'{g.title()}   /   {entry}   •   After lethal damage   /   {10*t} ms',19,ink,True)
                for j,tag in enumerate(['EffectsCleanD13','EffectsCleanDA07','EffectsFixed']):
                    x=8+j*336
                    label(sheet,(x,35),names[j],18,accent,True)
                    paste(sheet,out/tag/f'mode.{g}-{entry}-1920-fall{t}.png',(x,64),box=(136,130,464,437))
                shots.append(sheet)
    for suffix,ms in [('',40),('-quarter',160)]:
        assert not (out/'Gallery'/('Defeat'+suffix+'.webp')).exists()
        movie('Defeat'+suffix,shots,ms)


if __name__=='__main__':
    if 'gallery' in sys.argv:
        for g in ('jungle','sunscar'):
            comparison('Shield',['Takeoff','Landing','Formation','Barrier','Ripple','Break','Expiry'],g)
            comparison('Cast',['Preparation','Crosswind1','Crosswind2','Crosswind3','RangeFade'],g)
            comparison('Dance',['Launch','Launch060','Launch200','Launch350','Twin','Trance','Finale'],g,rank)
        bosses()
    if 'fall' in sys.argv:
        fall()
