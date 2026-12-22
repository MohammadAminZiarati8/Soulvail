    [UnityTest]
    public IEnumerator JungleBoss()
    {
        const int stage = 25;
        yield return _game.Boot(AxeMasterCampaignDriver.Jungle, _hero);
        yield return _game.StartSeeded(stage, 17);
        _game.Combat.Health.SetExternalInvulnerable(true);
        Buy(3);
        _game.Run.SetAutoCast(_wind, true);
        yield return _game.Until(() => Boss(stage) != null, "spawn Jungle boss");
        var boss = Boss(stage);
        var hero = _game.Resolve<PlayerView>();
        Vector3 start = hero.Position;
        Vector3 origin = new(boss.Position.X, start.y, boss.Position.Z);
        hero.Teleport(origin + (start - origin).normalized * 5);
        Time.captureDeltaTime = 1f / 30;
        int captured = 0;
        for (int i = 0; i <= 120 && boss.IsAlive; i++)
        {
            yield return null;
            if (i == 32)
                _game.Run.MovementSkill();
            if (i % 10 == 0)
            {
                Capture("boss" + i);
                captured++;
            }
        }
        Assert.That(captured, Is.Positive);
    }

    private void Capture(string name)
    {
        var camera = Camera.main;
        Assert.That(camera.transform.eulerAngles.x, Is.EqualTo(57).Within(.01f));
        Assert.That(camera.fieldOfView, Is.EqualTo(60).Within(.01f));
        var player = _game.Resolve<PlayerView>();
        if (State.ModeId == AxeMasterCampaignDriver.Sunscar)
        {
            var storm = _game.InScene<Soulvail.Game.Arena.SunscarSandstormView>();
            Assert.That(storm.ClearRadius, Is.GreaterThanOrEqualTo(13f));
            Assert.That(storm.GetComponent<ParticleSystem>(), Is.Not.Null);
        }
        string output = System.Environment.GetEnvironmentVariable("SOULVAIL_CAPTURE");
        string folder = System.IO.Path.Combine(System.IO.File.ReadAllText("DA08.marker"), "Builds", "DA08");
        Assert.That(System.IO.Path.GetFullPath("."), Is.EqualTo(System.IO.Path.Combine(folder, "Lane")));
        Assert.That(System.IO.Path.GetDirectoryName(output), Is.EqualTo(folder));
        string key = $"{State.ModeId}-{State.StageIndex}-{name}";
        BondG5Tests.Capture(_game.InScene<SkillArc>(), key, State, false);
        var p = player.transform.position;
        System.IO.File.AppendAllText(System.IO.Path.Combine(output, "boss.csv"), System.FormattableString.Invariant(
            $"{key},{State.Time:R},{p.x:R},{p.z:R},{player.transform.eulerAngles.y:R},{Vector3.Distance(p,camera.transform.position):R},{State.InFlightCrescents.Length},{State.HasGlideProtection}\n"));
    }
