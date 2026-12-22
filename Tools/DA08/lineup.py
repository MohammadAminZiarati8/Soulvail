"""Opt-in real Boot, selection, Run wrapper, camera and enemy lineup."""
from review import root,out,lane,assets,marker,space
assert marker.read_text()==str(root)
space(1.7)
source=assets/'Tests/PlayMode/MatchedDA08.cs'
dest=source.with_name('LineupDA08.cs')
assert not dest.exists()
s=source.read_text().replace('MatchedDA08','LineupDA08')
s=s[:s.index('    private IEnumerator Start')]+s[s.index('    private void Aim()'):s.index('            _warning.Bind(start')]
s=s.replace('AttackReview([Values','Lineup([Values("ranger","beastmaster","dervish")] string hero, [Values')
s=s.replace('        yield return Start(mode);','''        yield return _game.Boot(new ContentId(mode), new ContentId("character." + hero));
        yield return _game.StartSeeded(1, 17);
        yield return _game.Until(() => State.Time >= 2.15f, "complete stage arrival");
        yield return null;
        _game.Resolve<RunPause>().Pause(PauseReason.Menu);
        _player = _game.Resolve<PlayerView>();
        _animator = _player.GetComponentInChildren<Animator>();
        foreach (var b in _player.GetComponentsInChildren<MonoBehaviour>())
            if (b is DervishAnimatorView or RangerAnimatorView or BeastmasterAnimatorView)
                b.enabled = false;
        _animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        _animator.Rebind();
        _animator.Update(0f);
        _animator.speed = 0;''')
s=s.replace('        Aim();','        Aim();\n        mode += "-" + hero;')
s=s[:s.index('                if (!full &&')]+s[s.index('                System.IO.File.AppendAllText(System.IO.Path.Combine(output, "frames.csv")'):]
s=s.replace('{_animator.GetLayerWeight(3):R},{_animator.GetLayerWeight(4):R}', '0,0')
s+='''
            for (int k = 0; k < 24; ++k)
            {
                _player.transform.rotation = Quaternion.Euler(0, k * 15, 0);
                if (hero == "dervish")
                {
                    _animator.SetFloat("MoveZ", 1f);
                    _animator.Play("Base Layer.Locomotion", 0, k / 24f);
                }
                _animator.Update(0f);
                yield return null;
                yield return null;
                Save("yaw" + k, 1920, false);
                if (k % 6 == 0)
                    foreach (int width in new[] { 1280, 1920, 2340 })
                        Save("full" + k, width, true);
            }
        }
        finally
        {
            canvas.renderMode = savedMode;
            canvas.worldCamera = savedCam;
            canvas.planeDistance = plane;
        }
    }
}
'''
assert 'Start(mode)' not in s and s.count('private void Aim')==1
dest.write_text(s,newline='\n')
