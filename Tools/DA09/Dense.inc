    private long _ticks;
    private void Populate(int count)
    {
        Aim();
        var registry = _game.Enemies.Registry;
        while (registry.AliveCount < count)
        {
            int i = registry.AliveCount;
            float a = i * 2.4f;
            float r = 2.1f + i % 4;
            var at = new V3(Mathf.Sin(a) * r, 0f, Mathf.Cos(a) * r);
            var agent = _game.Enemies.Spawn(new ContentId("enemy.frog"), _player.Position.ToNum() + at);
            agent.Health.MaxHp.Base = 100000;
            agent.Health.Heal(100000);
        }
        Assert.That(registry.AliveCount, Is.EqualTo(count));
    }

    private IEnumerator Measure(string key, bool moving)
    {
        var camera = Camera.main;
        var old = camera.targetTexture;
        bool enabled = camera.enabled;
        camera.enabled = false;
        var rt = RenderTexture.GetTemporary(1280, 720, 24);
        camera.targetTexture = rt;
        try
        {
            using var main = ProfilerRecorder.StartNew(ProfilerCategory.Internal, "Main Thread", 256);
            using var gc = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame", 256);
            using var mem = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "Total Used Memory", 256);
            using var physics = ProfilerRecorder.StartNew(ProfilerCategory.Physics, "Physics Queries", 256);
            using var draws = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count", 256);
            using var batches = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Batches Count", 256);
            using var tris = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Triangles Count", 256);
            using var passes = ProfilerRecorder.StartNew(ProfilerCategory.Render, "SetPass Calls Count", 256);
            using var gpu = ProfilerRecorder.StartNew(ProfilerCategory.Render, "GPU Frame Time", 256);
            var cores = new long[180];
            var elapsed = new long[180];
            var waveCounts = new int[180];
            var census = new int[180];
            var cameraTicks = new long[180];
            var stats = new int[180];
            var trisVisible = new int[180];
            var setpasses = new int[180];
            var before = System.Diagnostics.Stopwatch.GetTimestamp();
            for (int i = -60; i < 180; i++)
            {
                if (moving)
                    Frames(1);
                long drawStart = System.Diagnostics.Stopwatch.GetTimestamp();
                camera.Render();
                long drawEnd = System.Diagnostics.Stopwatch.GetTimestamp();
                yield return null;
                long end = System.Diagnostics.Stopwatch.GetTimestamp();
                if (i >= 0)
                {
                    cores[i] = moving ? _ticks : -1;
                    elapsed[i] = end - before;
                    waveCounts[i] = State.InFlightCrescents.Length;
                    census[i] = _game.Enemies.Registry.AliveCount;
                    cameraTicks[i] = drawEnd - drawStart;
#if UNITY_EDITOR
                    stats[i] = UnityEditor.UnityStats.drawCalls;
                    trisVisible[i] = UnityEditor.UnityStats.triangles;
                    setpasses[i] = UnityEditor.UnityStats.setPassCalls;
#endif
                }
                before = end;
            }
            var planes = GeometryUtility.CalculateFrustumPlanes(camera);
            var renderers = camera.gameObject.scene.GetRootGameObjects()
                .SelectMany(go => go.GetComponentsInChildren<Renderer>())
                .Where(r => r.enabled && !r.forceRenderingOff && GeometryUtility.TestPlanesAABB(planes, r.bounds)).ToArray();
            var materials = renderers.SelectMany(r => r.sharedMaterials).Where(m => m != null).Distinct().Count();
            TestContext.WriteLine($"ENV {key} {SystemInfo.processorType} {SystemInfo.graphicsDeviceName} " +
                $"{SystemInfo.graphicsDeviceType} quality={QualitySettings.names[QualitySettings.GetQualityLevel()]} " +
                $"vsync={QualitySettings.vSyncCount} fps={Application.targetFrameRate} " +
                $"pipeline={UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline} " +
                $"clock={System.Diagnostics.Stopwatch.Frequency} renderers={renderers.Length} materials={materials} " +
                $"waves={State.InFlightCrescents.Length} finale={State.InFlightFinales.Length} " +
                $"trance={State.TranceRemaining} cast={_animator.GetLayerWeight(4)} barrier={State.WindBarrierRemaining} pearl={_outline.enabled}");
            TestContext.WriteLine($"DATA {key} core " + string.Join(",", cores));
            TestContext.WriteLine($"DATA {key} wall " + string.Join(",", elapsed));
            TestContext.WriteLine($"DATA {key} enemies " + string.Join(",", census));
            TestContext.WriteLine($"DATA {key} flights " + string.Join(",", waveCounts));
            TestContext.WriteLine($"DATA {key} render " + string.Join(",", cameraTicks));
            TestContext.WriteLine($"DATA {key} editorDraws " + string.Join(",", stats));
            TestContext.WriteLine($"DATA {key} editorTris " + string.Join(",", trisVisible));
            TestContext.WriteLine($"DATA {key} editorPass " + string.Join(",", setpasses));
            void Read(string field, ProfilerRecorder rec)
            {
                if (rec.Valid && rec.Count > 0)
                    TestContext.WriteLine($"DATA {key} {field} " + string.Join(",", rec.ToArray().Skip(System.Math.Max(0, rec.Count - 180)).Select(s => s.Value)));
            }
            Read("main", main);
            Read("gc", gc);
            Read("memory", mem);
            Read("queries", physics);
            Read("draws", draws);
            Read("batches", batches);
            Read("triangles", tris);
            Read("setpass", passes);
            Read("gpu", gpu);
        }
        finally
        {
            camera.targetTexture = old;
            camera.enabled = enabled;
            RenderTexture.ReleaseTemporary(rt);
        }
    }

    [UnityTest]
    public IEnumerator Dense([Values(18, 28, 40)] int count)
    {
        yield return Start("mode.sunscar");
        bool capture = !string.IsNullOrEmpty(System.Environment.GetEnvironmentVariable("SOULVAIL_CAPTURE"));
        var pool = _pool.ToArray();
        var fans = _pose.GetComponentsInChildren<MeshRenderer>().Where(r => r.name.StartsWith("WarFan.")).ToArray();
        Assert.That(fans.Length, Is.EqualTo(2));
        if (count == 18 && !capture)
        {
            foreach (var fan in fans) fan.enabled = false;
            yield return Measure("body", false);
            foreach (var fan in fans) fan.enabled = true;
            yield return Measure("armed", false);
        }
        _game.Combat.Health.SetExternalInvulnerable(true);
        _effects.Apply(new ModifyStat(PlayerStat.GrandFinaleDamage, ModifierKind.Flat, 1f), this);
        _effects.Apply(new ModifyStat(PlayerStat.WindBarrierFraction, ModifierKind.Flat, 0.15f), this);
        _effects.Apply(new CrosswindUpgrade(0.5f, 0.5f, false), this);
        _effects.Apply(new CrosswindUpgrade(0f, 0f, true), this);
        _game.Combat.Weapon.FireRate.Base = 20f;
        _world.MoveInput = V2.UnitX;
        _game.Run.MovementSkill();
        Frames(6);
        Assert.That(_outline.enabled, Is.True);
        if (count == 18 && !capture)
            yield return Measure("glide", false);
        _world.MoveInput = V2.Zero;
        Frames(49);
        Assert.That(State.WindBarrierRemaining, Is.Positive);
        Populate(count);
        _game.Read<RunSession, Soulvail.Core.Director.SpawnDirector>(_game.Run, "_director").Clear();
        _warning.Bind(_player.Position, 1.94f, 1f, true, Palette.Danger);
        _warning.Step(0.82f);
        var second = Object.Instantiate(_warning);
        try
        {
            second.OnSpawn();
            second.Bind(_player.Position + Vector3.forward, 1.5f, 1f, true, Palette.Danger);
            second.Step(0.74f);
            for (int i = 0; i < 250 && State.InFlightFinales.IsEmpty; i++)
                Frames(1);
            Assert.That(State.InFlightFinales.IsEmpty, Is.False);
            _effects.Apply(new Crosswind(), this);
            Frames(6);
            Assert.That(State.InFlightFinales.IsEmpty, Is.False);
            Assert.That(State.WindBarrierRemaining, Is.Positive);
            Assert.That(_game.Enemies.Registry.AliveCount, Is.EqualTo(count));
            Assert.That(_pool.Any(w => w.gameObject.activeSelf && w.sharedMesh.name == "Trance"), Is.True);
            yield return null;
            yield return null;
            if (capture)
            {
                BondG5Tests.Capture(_game.InScene<SkillArc>(), "Dense" + count, State);
                yield break;
            }
            yield return Measure("overlap" + count, false);
            yield return Measure("ticks" + count, true);
            Assert.That(_game.Enemies.Registry.AliveCount, Is.EqualTo(count));
            Assert.That(_pool, Is.EqualTo(pool));
        }
        finally
        {
            Object.DestroyImmediate(second.gameObject);
        }
    }
