"""Build the disposable studio, campaign and rank probes. Never write Unity code to main."""
from resume import root, old, src, out, lane, marker, assets, save, saves, space, sha
import zipfile,sys,json

space(1.0)
play=assets/'Tests/PlayMode'
with zipfile.ZipFile(out/'DA08-Review.zip') as archive:
    trace=archive.read('Harness/Tests/PlayMode/DA08Trace.cs').decode()
rank=trace[:trace.index('        // A separate run')].replace('DA08Trace','RankDA08').replace('var game =','_game =').replace('game.Boot','_game.Boot')
rank=rank[:rank.index('    private const float BaseRate')] + '''    private readonly ContentId _hero = new("character.dervish");
    private AxeMasterCampaignDriver _game;
    private DomainEventHub _hub;
    private RunSession _run;
    private PlayerCombat _combat;
    private WorldSnapshot _world;
    private IntentBuffer _intents;
    private PlayerView _player;
    private Animator _animator;
    private DervishAnimatorView _view;
    private float _timeScale;

'''+rank[rank.index('    [UnitySetUp]'):]
rank+='''    }

    [UnityTearDown]
    public IEnumerator TearDown()
    {
        yield return BootSmokeTests.RestoreMenu(_timeScale);
    }

'''+(src/'Ranks.inc').read_text()+'}\n'
boss=(root/'Assets/_Project/Tests/PlayMode/DervishCampaignTests.cs').read_text()
boss=boss[:boss.index('    private void Capture(string name)')].replace('DervishCampaignTests','BossDA08')
boss+=(src/'Boss.inc').read_text()+'}\n'
scripts={play/'RankDA08.cs':rank,play/'BossDA08.cs':boss,assets/'Editor/DA08Studio.cs':(src/'Studio.inc').read_text()}
for p,v in scripts.items():
    assert p.resolve()==p and p.is_relative_to(assets)
    if p.exists() and p.read_text()!=v:
        prev=out/(p.stem+'-'+sha(p)[:12]+'.cs.txt')
        if not prev.exists():
            prev.write_bytes(p.read_bytes())
        assert sha(prev)==sha(p)
    p.write_text(v,newline='\n')
