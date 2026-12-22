    [Test]
    public void ReactionFilter([Values("idle", "run", "draw", "cut", "cast", "glide", "finale")] string phase,
        [Values("direct", "blocked", "shield", "overflow", "periodic")] string kind)
    {
        _world.Enemies[0].Position = V3.UnitZ * 4;
        if (phase == "finale")
            _effects.Apply(new ModifyStat(PlayerStat.GrandFinaleDamage, ModifierKind.Flat, 1f), this);
        BeginDraw();
        if (phase == "idle" || phase == "run")
        {
            _world.Enemies[0].BehindCover = true;
            if (phase == "run")
                _world.MoveInput = V2.UnitX;
            for (int i = 0; i < 80; i++)
                Frame(0.01f);
        }
        if (phase == "cast")
        {
            _effects.Apply(new Crosswind(), this);
            for (int i = 0; i < 16; i++)
                Frame(0.01f);
            Assert.That(_animator.GetLayerWeight(4), Is.Positive);
        }
        if (phase == "cut")
            for (int i = 0; i < 16; i++)
                Frame(0.01f);
        if (phase == "glide")
        {
            _world.MoveInput = V2.UnitX;
            _run.MovementSkill();
            for (int i = 0; i < 18; i++)
                Frame(0.01f);
            Assert.That(_run.State.IsGliding && !_run.State.HasGlideProtection, Is.True);
        }
        if (phase == "finale")
        {
            for (int i = 0; i < 560 && _finaleId < 0; i++)
                Frame(0.01f);
            Assert.That(_finaleId, Is.Positive);
        }
        if (kind == "shield" || kind == "overflow")
            _combat.Health.GrantShield(kind == "shield" ? 6f : 2f, this);
        if (kind == "blocked")
            _combat.Health.SetExternalInvulnerable(true);
        var hit = kind == "periodic" ? _combat.ApplyPulse(5, _run.State.Time) : _combat.ApplyDamage(5, _run.State.Time);
        Assert.That(hit.ToHp, Is.EqualTo(kind is "shield" or "blocked" ? 0f : kind == "overflow" ? 3f : 5f));
        for (int i = 1; i <= 27; i++)
        {
            Frame(0.01f);
            bool recoil = i < 25 && (kind is "direct" or "overflow");
            Assert.That(_animator.GetLayerWeight(5), Is.EqualTo(recoil ? 1f : 0f));
            if (i == 6)
            {
                var before = _bones["head"].position;
                _view.Step(0);
                _animator.Update(0);
                Assert.That(Vector3.Distance(before, _bones["head"].position), Is.LessThan(0.001f));
            }
        }
        if (kind == "direct")
        {
            for (int i = 0; i < 50; i++)
                Frame(0.01f);
            Assert.That(_combat.ApplyDamage(2, _run.State.Time).ToHp, Is.Positive);
            Frame(0.01f);
            Assert.That(_animator.GetLayerWeight(5), Is.EqualTo(1));
        }
    }

    [Test]
    public void ChargePairs([Values(3, 4)] int charges, [Values(false, true)] bool finale)
    {
        if (charges == 4)
            _effects.Apply(new ModifyStat(PlayerStat.TranceShots, ModifierKind.Flat, 1f), this);
        if (finale)
            _effects.Apply(new ModifyStat(PlayerStat.GrandFinaleDamage, ModifierKind.Flat, 1f), this);
        int rings = 0;
        _hub.Subscribe<GrandFinaleStarted>(_ => rings++);
        BeginDraw();
        int last = 5 + charges;
        float fired = 0;
        for (int i = 0; i < 850 && _shots.Count <= last; i++)
        {
            int before = _shots.Count;
            Frame(0.01f);
            if (before == last - 1 && _shots.Count == last)
            {
                fired = _run.State.Time;
                Assert.That(_run.State.TranceRemaining, Is.Zero);
                Assert.That(_shots[^1].Source, Is.EqualTo(CrescentSource.Trance));
                Assert.That(_shots[^1].Stroke, Is.EqualTo(charges == 3 ? CrescentStroke.Twin : CrescentStroke.TwinB));
                Assert.That(_finaleId, Is.EqualTo(finale ? _shots[^1].ReleaseId : -1));
                // Remove the target from this wave's path after the real cut.
                _world.Enemies[0].Position = V3.UnitX * 5;
            }
        }
        Assert.That(rings, Is.EqualTo(finale ? 1 : 0));
        Assert.That(_shots.Count, Is.EqualTo(last + 1));
        Assert.That(_shots[^1].Stroke, Is.EqualTo(CrescentStroke.Right));
        Assert.That(_run.State.Time - fired, Is.EqualTo(Period).Within(0.011f));
        Assert.That(Mathf.DeltaAngle(_view.transform.localEulerAngles.y, 0), Is.EqualTo(0f).Within(.01f));
    }
