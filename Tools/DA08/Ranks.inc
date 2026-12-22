    private System.IO.StreamWriter _writer;
    private string _key;
    private int _waves;
    private int _cross;
    private int _hits;
    private int _casts;
    private float _deadline;
    private int _lastId;

    private void Trace(string key, CrescentWave wave = default)
    {
        if (_animator == null)
            return;
        var s = _run.State;
        float Layer(int layer) => _animator.GetLayerWeight(layer);
        _writer.WriteLine(System.FormattableString.Invariant(
            $"{_key},{key},{s.Time:R},{_deadline:R},{wave.ReleaseId},{wave.Source},{wave.Stroke},{wave.HalfWidth:R},{wave.Damage:R},{wave.Range:R},{wave.Speed:R},{wave.HitLimit},{wave.Direction.X:R},{wave.Direction.Z:R},{wave.Origin.X:R},{wave.Origin.Z:R},{s.FlowPoints},{s.TranceRemaining},{_waves},{_hits},{_casts},{s.InFlightCrescents.Length},{s.InFlightFinales.Length},{s.HasGlideProtection},{s.GlideProgress:R},{s.WindBarrierRemaining:R},{s.PlayerHp:R},{Layer(2):R},{Layer(3):R},{Layer(4):R},{Layer(5):R},{Layer(6):R},{_animator.GetFloat("Crosswind Time"):R},{_view.DeathAge:R},{_view.transform.localEulerAngles.y:R},{_animator.GetCurrentAnimatorStateInfo(0).normalizedTime:R}"));
    }

    [UnityTest]
    public IEnumerator RankSweep()
    {
        string label = System.Environment.GetEnvironmentVariable("DA08_LABEL");
        string folder = System.IO.Path.Combine(System.IO.File.ReadAllText("DA08.marker"), "Builds", "DA08");
        Assert.That(System.IO.Path.GetFullPath("."), Is.EqualTo(System.IO.Path.Combine(folder, "Lane")));
        Assert.That(label, Does.Match("^Effects[A-Za-z0-9]+$"));
        var path = System.IO.Path.Combine(folder, label + "-ranks.csv");
        Assert.That(System.IO.File.Exists(path), Is.False);
        using var output = new System.IO.StreamWriter(path);
        _writer = output;
        _writer.WriteLine("key,event,time,deadline,id,source,stroke,halfWidth,damage,range,speed,hitsAllowed,dirX,dirZ,originX,originZ,flow,charges,waves,hits,casts,flights,rings,protected,progress,barrier,hp,glide,strike,cast,flinch,death,castPhase,deathAge,yaw,phase");
        foreach (int branch in new[] { 0, 1, 2, 3 })
        foreach (int tier in new[] { 1, 2, 3 })
        foreach (bool auto in new[] { false, true })
        foreach (float rate in new[] { 1.4f, 1.6f, 2f, 20f })
        foreach (int ms in new[] { 5, 10, 25, 50 })
        {
            _key = System.FormattableString.Invariant($"{branch}-{tier}-{auto}-{rate}-{ms}");
            try
            {
                Case(branch, tier, auto, rate, ms / 1000f);
            }
            finally
            {
                if (_run != null && _run.IsRunning)
                    _run.End();
                if (_player != null)
                    Object.DestroyImmediate(_player.gameObject);
                _hub?.Dispose();
                _writer.Flush();
            }
            if (ms == 50)
                yield return null;
        }
    }

    private void Case(int branch, int tier, bool auto, float rate, float dt)
    {
        var mode = AxeMasterCampaignDriver.Jungle;
        _hub = new DomainEventHub();
        var random = new SeededRandom(17);
        _intents = new IntentBuffer();
        _run = new RunSession(_game.Catalog, random, _hub, _intents, new RunRecorder(random, new UnityClock(), _hub), 64, 28, 32);
        var plan = new SpawnPlan(Enumerable.Range(0, 3).Select(i =>
            new SpawnPlan.Entry(new ContentId("enemy.frog"), new V3((i - 1) * .4f, 0, 3))).ToArray());
        var snapshot = new TestStart(_game.Catalog).At(mode, _hero, 17, random.Capture(), 24);
        _run.Start(new RunConfig(mode, _hero, 17, 24, plan, snapshot));
        var state = _run.State;
        _combat = _game.Read<RunState, PlayerCombat>(state, "Combat", true);
        _combat.Weapon.FireRate.Base = rate;
        _combat.Health.SetExternalInvulnerable(true);
        var enemies = _game.Read<RunState, EnemySystem>(state, "Enemies", true);
        _world = new WorldSnapshot(64);
        foreach (var target in enemies.Registry.Alive)
        {
            target.Health.MaxHp.Base = 1000000f;
            target.Health.Heal(1000000);
            _world.AddEnemy() = new EnemySense { Id = target.Id, HasLineOfSight = true, Position = target.Position };
        }
        Assert.That(_world.EnemyCount, Is.EqualTo(3), _key);
        _player = new GameObject("Rank trace").AddComponent<PlayerView>();
        _player.Teleport(Vector3.zero);
        var prefab = LifetimeScope.Find<BootScope>().Container.Resolve<CharacterLookBook>().For(_hero).Body;
        _view = Object.Instantiate(prefab, _player.transform).GetComponent<DervishAnimatorView>();
        _view.Construct(_hub, _player, _run);
        _animator = _view.GetComponent<Animator>();
        _animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        _animator.Rebind();
        _animator.Update(0);
        _lastId = _waves = _hits = _cross = _casts = 0;
        _deadline = 0;
        _hub.Subscribe<CrescentStarted>(e => { _deadline = state.Time + e.DrawSeconds; Trace("start"); });
        _hub.Subscribe<CrosswindStarted>(e => { _casts++; _deadline += e.Duration; Trace("cast"); });
        _hub.Subscribe<CrosswindEnded>(e => Trace(e.Released ? "cut" : "fizzle"));
        _hub.Subscribe<CrescentHit>(e => { _hits++; Trace("hit-" + e.ReleaseId); });
        _hub.Subscribe<CrescentReleased>(e =>
        {
            Assert.That(e.Wave.ReleaseId, Is.EqualTo(++_lastId), _key);
            _waves++;
            if (e.Wave.Source == CrescentSource.CrosswindCentre || e.Wave.Source == CrescentSource.Crosswind)
                _cross++;
            Trace("release", e.Wave);
        });
        void Step()
        {
            _intents.Clear();
            _world.Dt = dt;
            _run.Tick(_world);
            if (_intents.HasPlayerMove)
                _player.Apply(_intents.PlayerMove, dt);
            _view.Step(dt);
            _animator.Update(dt);
            Assert.That(state.InFlightCrescents.Length, Is.LessThanOrEqualTo(36), _key);
            Trace("pose");
        }
        for (int i = 0; i < Mathf.CeilToInt(2.2f / dt); i++)
            Step();
        Assert.That(_game.Catalog.TryGetTreeFor(_hero, out var tree), Is.True);
        for (int b = 0; b < 3; b++)
            if (branch == 3 || b == branch)
                for (int rank = 1; rank <= tier; rank++)
                    _run.TakeNode(tree.Branches[b].Tier(rank)[0]);
        Assert.That(state.TakenNodeCount, Is.EqualTo(branch == 3 ? 3 * tier : tier), _key);
        var wind = new ContentId("skill.dervish.crosswind");
        bool active = branch == 0 || branch == 3;
        if (active)
        {
            _run.SetAutoCast(wind, auto);
            Assert.That(state.IsAutoCast(wind), Is.EqualTo(auto));
        }
        int prior = _waves;
        Trace("rank");
        for (int i = 0; i < Mathf.RoundToInt(5f / dt); i++)
        {
            if (active && !auto && i == Mathf.RoundToInt(.2f / dt))
                _run.CastSkillNow(wind);
            if (i == Mathf.RoundToInt(.4f / dt))
                _run.MovementSkill();
            if (i == Mathf.RoundToInt(2.5f / dt))
                _combat.Weapon.FireRate.Base = rate == 20f ? 1.4f : 20f;
            _world.MoveInput = (i / Mathf.RoundToInt(.25f / dt)) % 2 == 0 ? V2.UnitX : -V2.UnitX;
            Step();
        }
        Assert.That(_waves, Is.GreaterThan(prior), _key);
        Assert.That(_hits, Is.Positive, _key);
        Assert.That(_cross, Is.EqualTo(active ? (tier == 3 ? 3 : 2) : 0), _key);
        Assert.That(_casts, Is.EqualTo(active ? 1 : 0), _key);
        _run.End();
        Assert.That(state.InFlightCrescents.IsEmpty && state.InFlightFinales.IsEmpty, Is.True, _key);
        Assert.That(state.WindBarrierRemaining, Is.Zero, _key);
        Trace("end");
    }
