    private float _deadline;
    private int _lastId;
    private string _log;
    private int _contacts;

    private void Trace(string key, CrescentWave wave = default)
    {
        if (_animator == null)
            return;
        var state = _run.State;
        float w = _animator.GetLayerWeight(_layer);
        float cast = _animator.GetLayerWeight(_animator.GetLayerIndex(DervishAnimatorView.CastLayer));
        System.IO.File.AppendAllText(_log, System.FormattableString.Invariant(
            $"{TestContext.CurrentContext.Test.Name.Replace(',', '_')},{key},{state.Time:R},{_deadline:R},{wave.ReleaseId},{wave.Source},{wave.Stroke},{wave.Direction.X:R},{wave.Direction.Z:R},{wave.Origin.X:R},{wave.Origin.Z:R},{wave.HalfWidth},{wave.Damage},{wave.HitLimit},{wave.Speed},{wave.Range},{state.FlowPoints},{state.TranceRemaining},{_contacts},{w:R},{cast:R},{_animator.GetFloat("Crosswind Time"):R},{_animator.GetCurrentAnimatorStateInfo(0).normalizedTime:R}\n"));
    }

    [TestCase(1, 0.08f)]
    [TestCase(2, 0.25f)]
    [TestCase(3, 0.12f)]
    public void MovingCast_RestoresPendingPhaseAndReleasesOnce(int rank, float delay)
    {
        BeginDraw();
        float start = _run.State.Time;
        _world.MoveInput = V2.UnitX;
        const float dt = 0.005f;
        for (int i = 0; i < Mathf.RoundToInt(delay / dt); i++)
            Frame(dt);
        if (rank >= 2)
            _effects.Apply(new CrosswindUpgrade(0.5f, 0.5f, false), this);
        if (rank == 3)
            _effects.Apply(new CrosswindUpgrade(0f, 0f, true), this);
        var waves = new List<CrescentWave>();
        _hub.Subscribe<CrescentReleased>(e =>
        {
            if (e.Wave.Source is CrescentSource.Crosswind or CrescentSource.CrosswindCentre)
                waves.Add(e.Wave);
        });
        int layer = _animator.GetLayerIndex(DervishAnimatorView.CastLayer);
        float phase = _animator.GetCurrentAnimatorStateInfo(0).normalizedTime;
        float held = _run.State.Time;
        _effects.Apply(new Crosswind(), this);
        for (int i = 0; i < 80 && waves.Count == 0; i++)
        {
            Frame(dt);
            if (i == 39)
            {
                Assert.That(_bones["handslot.r"].position.x, Is.LessThan(_bones["handslot.l"].position.x));
                Assert.That(_animator.GetLayerWeight(layer), Is.EqualTo(1f));
                var wrist = _bones["wrist.r"].position;
                _view.Step(0);
                _animator.Update(0);
                Assert.That(Vector3.Distance(_bones["wrist.r"].position, wrist), Is.LessThan(0.0001f));
            }
        }
        Assert.That(_run.State.Time - held, Is.EqualTo(0.375f).Within(dt + 0.0001f));
        Assert.That(waves.Count, Is.EqualTo(rank == 3 ? 3 : 2));
        Assert.That(waves.Count(w => w.Source == CrescentSource.Crosswind), Is.EqualTo(2));
        Assert.That(waves.Select(w => w.HalfWidth), Is.All.EqualTo(rank == 1 ? 0.75f : 1.25f));
        Assert.That(waves.Select(w => (w.Range, w.Speed)), Is.All.EqualTo((14f, 12f)));
        Assert.That(_animator.GetFloat("Crosswind Time"), Is.EqualTo(22f / 30).Within(0.001f));
        Assert.That(_animator.GetLayerWeight(layer), Is.EqualTo(1));
        var clip = _animator.runtimeAnimatorController.animationClips.Single(c => c.name == "Crosswind");
        clip.SampleAnimation(_reference, clip.length * 22f / 30);
        foreach (string bone in new[] { "wrist.l", "wrist.r", "Longsash1", "chest", "Ponytail2" })
            Assert.That(Quaternion.Angle(_bones[bone].localRotation, _sample[bone].localRotation), Is.LessThan(0.2f));
        Assert.That(_bones["handslot.r"].position.x - _bones["handslot.l"].position.x, Is.GreaterThan(0.5f));
        while (_shots.Count == 0 && _run.State.Time - start < 0.6f)
            Frame(dt);
        if (delay < Draw)
            Assert.That(_run.State.Time - start, Is.EqualTo(Draw + 0.375f).Within(0.006f));
        Assert.That(_shots.Single().Stroke, Is.EqualTo(CrescentStroke.Right));
        for (int i = 0; i < 22; i++)
            Frame(dt);
        Assert.That(_animator.GetLayerWeight(layer), Is.Zero);
        Assert.That(_animator.GetCurrentAnimatorStateInfo(0).normalizedTime, Is.GreaterThan(phase));
    }

    [Test]
    public void ThresholdDuringDraw_ChargesSnapshotAndSpendOnlyOnRelease()
    {
        BeginDraw();
        for (int i = 0; i < 700 && !(_run.State.FlowPoints == 4 && _deadline > _run.State.Time); i++)
            Frame(0.005f);
        Assert.That(_shots.Count, Is.EqualTo(4));
        _effects.Apply(new ModifyStat(PlayerStat.FlowThreshold, ModifierKind.Flat, -1), this);
        Assert.That(_run.State.TranceRemaining, Is.EqualTo(3));
        _world.Enemies[0].BehindCover = true;
        for (int i = 0; i < 160; i++)
            Frame(0.005f);
        Assert.That(_run.State.TranceRemaining, Is.EqualTo(3));
        _world.Enemies[0].BehindCover = false;
        _combat.Weapon.FireRate.Base = 2;
        for (int i = 0; i < 450 && _shots.Count < 8; i++)
            Frame(0.005f);
        Assert.That(_shots.Skip(4).Select(s => s.Stroke), Is.EqualTo(new[]
            { CrescentStroke.Twin, CrescentStroke.TwinB, CrescentStroke.Twin, CrescentStroke.Right }));
        Assert.That(_run.State.TranceRemaining, Is.Zero);
    }
