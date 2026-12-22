from lane import *
def profile(tag,suffix=''):
    ready()
    assert not (lane/'DA09.marker').exists()
    p=assets/'Tests/PlayMode/DenseDA09.cs'
    assert not p.exists() or p.read_text().startswith('#if DA09_PRIVATE\n')
    code=(assets/'Tests/PlayMode/DervishVisualTests.cs').read_text().split('    private IEnumerator Capture(')[0]
    code='using Unity.Profiling;\n'+code.replace('class DervishVisualTests','class DenseDA09')
    code=code.replace('bool target = enemy == _target;', 'bool target = true;').replace('target ? _body.Position.ToNum() : V3.UnitX * 100f','enemy.Position')
    code=code.replace('_game.Run.Tick(_world);','''long begin = System.Diagnostics.Stopwatch.GetTimestamp();
                _game.Run.Tick(_world);
                _ticks = System.Diagnostics.Stopwatch.GetTimestamp() - begin;''')
    code=code.replace('Assert.That(_outline.enabled, Is.EqualTo(State.HasGlideProtection));','')
    code=code.replace('yield return BootSmokeTests.RestoreMenu(_timeScale);','''yield return BootSmokeTests.RestoreMenu(_timeScale);
        yield return UnityEngine.Resources.UnloadUnusedAssets();
        TestContext.WriteLine("UNLOAD allocated=" + UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong() +
            " reserved=" + UnityEngine.Profiling.Profiler.GetTotalReservedMemoryLong() +
            " managed=" + UnityEngine.Profiling.Profiler.GetMonoUsedSizeLong());''')
    code+= (src/'Dense.inc').read_text()+'}\n'
    p.write_text(code,newline='\n')
    (out/(tag+'Dense'+suffix+'.cs.txt')).write_bytes(p.read_bytes())
    try:
        run(tag+'Profile'+suffix,'PlayMode','DenseDA09',minimum=205)
        if ET.parse(out/(tag+'Profile'+suffix+'.xml')).getroot().get('passed')=='3':
            run(tag+'Crowd'+suffix,'PlayMode','DenseDA09',minimum=220,envextra=dict(SOULVAIL_CAPTURE=str(out/(tag+'Crowd'+suffix))))
    finally:
        ready()
        assert p.read_text()==code
        p.write_text('#if DA09_PRIVATE\n'+code+'#endif\n',newline='\n')
if __name__=='__main__':profile(*sys.argv[1:])
