"""Private opt-in DA08 camera, DA09 crowd, timings and Unity tests."""
from studio import *
from threading import Event
from concurrent.futures import ThreadPoolExecutor
from collections import defaultdict
import io,csv,time,zlib
import numpy as np
from PIL import Image

def digest(data):
    return hashlib.sha256(data).hexdigest()

# Retain the Unity PNG SHA and verify every lossless delta against the original RGB.
inputs={root/'Builds/DA08/DA08-Complete.zip':None}
frames=(root/'Tools/DA09/frames.py').read_text()
exec(frames[frames.index('def pixels('):frames.index("if __name__")])

def group(tag,line=False):
    return Frames(('EffectsLine' if line else 'EffectsClean')+tag,
                  ('EffectsLine' if line else 'EffectsClean' if tag=='D13' else 'Effects')+
                  ('D13' if tag=='D13' else 'Integrated'))

def install_game():
    ready()
    for part in ('CleanDA08','LineupDA08','Support/LineupDriverDA08','GalleryDA08','BossDA08','LifecycleDA08','RankDA08','DenseDA09'):
        p='Tests/PlayMode/'+part+'.cs'
        s=source(p) if part!='DenseDA09' else (prior/'DA09Dense.cs.txt').read_text()
        if part=='CleanDA08':
            s=s.replace('if (tick % 60 == 0 || tick == 234','if (tick is 496 or 500 or 568 || tick % 60 == 0 || tick == 234')
        if part=='LineupDA08':
            s=s.replace('_animator = _player.GetComponentInChildren<Animator>();',
                'var dancer = _player.GetComponentInChildren<DervishAnimatorView>(); if (dancer != null) '+apply('dancer')+
                ' _animator = _player.GetComponentInChildren<Animator>();')
        elif part=='RankDA08':
            s=s.replace('_view.Construct(_hub, _player, _run);',apply('_view')+' _view.Construct(_hub, _player, _run);')
        elif part=='BossDA08':
            s=s.replace('yield return _game.StartSeeded(stage, 17);',
                'yield return _game.StartSeeded(stage, 17); '+apply('_game.Resolve<PlayerView>().GetComponentInChildren<DervishAnimatorView>()'))
        elif part!='Support/LineupDriverDA08':
            line='_pose = _player.GetComponentInChildren<DervishAnimatorView>();'
            assert line in s
            s=s.replace(line,line+' '+apply('_pose'))
        (assets/p).write_text(s)

def park():
    ready()
    # Only the disposable project contains these scripts. Park them outside Assets.
    folder=out/'Parked'
    folder.mkdir()
    with zipfile.ZipFile(archive) as z:
        for name in z.namelist()+['Tests/PlayMode/DenseDA09.cs']:
            p=assets/name
            if (root/'Assets/_Project'/name).exists() or not p.exists():continue
            for f in [p,p.with_suffix('.cs.meta')]:
                if f.exists():
                    assert f.resolve().is_relative_to(assets)
                    f.rename(folder/f.name)
    sync()

def execute(key):
    if key=='on':
        install()
        install_game()
    elif key=='off':park()
    elif key in ('clean','line','menu'):
        g=Frames('MenuLook','MenuIntegrated') if key=='menu' else group('B02',key=='line')
        env={} if key=='line' else dict(SOULVAIL_CAPTURE=str(out/'EffectsCleanB02Gallery'))
        stop=Event()
        with ThreadPoolExecutor(max_workers=1) as pool:
            task=pool.submit(g.pack,stop)
            try:
                if key=='menu':run('MenuLook','EditMode','DA08Menu',minimum=155)
                else:run(g.dest.name,'PlayMode',*(['LineupDA08'] if key=='line' else ['CleanDA08','GalleryDA08']),envextra=env,minimum=180)
            finally:
                stop.set()
                task.result()
    elif key=='ranks':
        run('EffectsRanksB02','PlayMode','RankDA08','BossDA08.SunscarWarnings','BossDA08.JungleBoss',
            'LifecycleDA08.DanceAndFinale',envextra=dict(SOULVAIL_CAPTURE=str(out/'EffectsRanksB02Gallery')),minimum=180)
    elif key=='crowd':
        run('Crowd','PlayMode','DenseDA09',envextra=dict(SOULVAIL_CAPTURE=str(out/'Crowd')),minimum=135)
    elif key=='profile':
        run('Draws11','PlayMode','DenseDA09',minimum=155)
    elif key=='control':
        ready()
        (assets/'Tests/PlayMode/DenseDA09.cs').write_text((prior/'DA09Dense.cs.txt').read_text())
        run('Control11','PlayMode','DenseDA09',minimum=120)
    elif key=='margin':
        run('ApprovedLook','DA08Stage.Run',minimum=155)
    elif key=='profileIO':
        run('ProfileIO','EditMode','DervishUnlockTests.ProfileV5_ReloadPreservesExistingFieldsAndDervishOwnership',minimum=135)
    elif key in ('focus','again'):
        filters=json.loads((prior/'DA09Focus.json').read_text())['args'][-1].split(';')
        run('Focus' if key=='focus' else 'FocusAgain','EditMode',*filters,'BladedancerLookTests',minimum=135)
    elif key=='edit':
        run('FinalEdit','EditMode',minimum=135)
    elif key=='play':
        run('Play','PlayMode','DervishVisualTests','DervishMotionTests','WindGlideMotionTests','AxeMasterVisualTests','AxeMasterPoolStressTests','RunBodyTests','BeastmasterEntryTests','AxeMasterCheckpointTests','AxeMasterPauseTests','DervishCampaignTests',minimum=135)
    elif key=='campaign':
        run('Campaign','PlayMode','DervishCampaignTests')
    elif key=='fullplay':
        run('FullPlay','PlayMode')
    else:raise ValueError(key)

if __name__=='__main__':
    for key in sys.argv[1:]:
        execute(key)
