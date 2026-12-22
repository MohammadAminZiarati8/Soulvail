        _contacts = _lastId = 0;
        _deadline = 0;
        _log = System.IO.Path.Combine(System.Environment.GetEnvironmentVariable("DA06_OUT"),
            System.Environment.GetEnvironmentVariable("DA06_LABEL") + "-timeline.csv");
        _hub.Subscribe<CrescentStarted>(e => { _deadline = _run.State.Time + e.DrawSeconds; Trace("start"); });
        _hub.Subscribe<CrosswindStarted>(e => { _deadline += e.Duration; Trace("cast"); });
        _hub.Subscribe<CrosswindEnded>(e => Trace(e.Released ? "cast-cut" : "fizzle"));
        _hub.Subscribe<CrescentHit>(e => { _contacts++; Trace("hit-" + e.ReleaseId); });
        _hub.Subscribe<CrescentReleased>(e =>
        {
            Assert.That(e.Wave.ReleaseId, Is.EqualTo(++_lastId));
            Trace("release", e.Wave);
        });
