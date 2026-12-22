        var results = _game.InScene<RunEndPresenter>();
        if (air)
            _effects.Apply(new ModifyStat(PlayerStat.GrandFinaleDamage, ModifierKind.Flat, 1f), this);
        _effects.Apply(new ModifyStat(PlayerStat.WindBarrierFraction, ModifierKind.Flat, 0.15f), this);
        _pose.enabled = false;
        int finale = -1;
        bool paid = false;
        using var payout = _game.Hub.Subscribe<ShardsAwarded>(_ => paid = true);
        _game.Combat.Weapon.FireRate.Base = 1.4f;
        for (int tick = 0; tick < 900; tick++)
        {
            if (tick == 12 || tick == 270)
                _game.Run.MovementSkill();
            if (tick == 280)
                _effects.Apply(new Crosswind(), this);
            _world.MoveInput = tick >= 12 && tick < 62 || tick >= 270 && tick < 320
                ? ((tick < 62 ? tick - 12 : tick - 270) < 25 ? V2.UnitX : -V2.UnitX) : V2.Zero;
            if (tick == 90)
                _game.Combat.ApplyDamage(3f, State.Time);
            if (tick == 155)
                _game.Combat.ApplyDamage(State.WindBarrierRemaining + 3f, State.Time);
            if (tick == 226)
                _game.Combat.ApplyPulse(3f, State.Time);
            _animator.speed = 1;
            Frames(1);
            _animator.speed = 0;
            if (finale < 0 && _shots.Count(s => s.Source == CrescentSource.Trance) >= 3)
                finale = tick;
            if (tick % 4 == 0 || tick == finale || tick == 299 || tick == 317)
                yield return Record("run" + tick, tick % 40 == 0 || tick == finale || tick == 16 || tick == 299 || tick == 317);
            if (finale >= 0 && tick > finale + 80)
                break;
        }
        Assert.That(finale, Is.Positive);
        if (air)
        {
            _world.MoveInput = V2.UnitX;
            _game.Run.MovementSkill();
            Frames(22);
            Assert.That(State.IsGliding && !State.HasGlideProtection, Is.True);
        }
        Assert.That(_game.Combat.ApplyDamage(10000f, State.Time).Killed, Is.True);
        for (int tick = 1; tick <= 220; tick++)
        {
            _animator.speed = 1;
            Frames(1);
            _animator.speed = 0;
            if (tick == 1)
            {
                Assert.That(paid, Is.True);
                Assert.That(_batch.vertexCount, Is.Zero);
            }
            if (tick % 4 == 0 || tick is 1 or 15 or 34 or 142 or 205 or 206)
                yield return Record("fall" + tick, tick is 1 or 15 or 34 or 100 or 142 or 180 or 204 or 206 or 220);
            if (tick == 204)
                Assert.That(results.IsShown, Is.False);
        }
        Assert.That(results.IsShown, Is.True);
        yield return _game.Home();
        Assert.That(_pose == null, Is.True);
        yield return null;
        var menu = _game.InScene<TabBar>().GetComponentInParent<Canvas>().rootCanvas;
        var observer = new GameObject("Home capture").AddComponent<Camera>();
        observer.enabled = false;
        observer.clearFlags = CameraClearFlags.SolidColor;
        var target = RenderTexture.GetTemporary(1280, 720, 24);
        var active = RenderTexture.active;
        var original = menu.renderMode;
        var previous = menu.worldCamera;
        float oldPlane = menu.planeDistance;
        observer.targetTexture = target;
        menu.renderMode = RenderMode.ScreenSpaceCamera;
        menu.worldCamera = observer;
        menu.planeDistance = 1;
        Canvas.ForceUpdateCanvases();
        observer.Render();
        RenderTexture.active = target;
        var home = new Texture2D(1280, 720, TextureFormat.RGB24, false);
        home.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
        menu.renderMode = original;
        menu.worldCamera = previous;
        menu.planeDistance = oldPlane;
        RenderTexture.active = active;
        observer.targetTexture = null;
        RenderTexture.ReleaseTemporary(target);
        Object.DestroyImmediate(observer.gameObject);
        System.IO.File.WriteAllBytes(System.IO.Path.Combine(output, mode + "-Home.png"), home.EncodeToPNG());
        Object.DestroyImmediate(home);
        yield return _game.StartSeeded(1, 17);
        Assert.That(State.TranceRemaining, Is.Zero);
        Assert.That(State.IsGliding, Is.False);
        Assert.That(_game.Resolve<PlayerView>().GetComponentInChildren<DervishAnimatorView>().PresentingDeath, Is.False);

        IEnumerator Record(string key, bool full)
        {
            follow.enabled = false;
            follow.enabled = true;
            _warning.Bind(_player.Position, 1, 1, true, Palette.Danger);
            _warning.Step(0.82f);
            yield return null;
            yield return null;
            if (System.Environment.GetEnvironmentVariable("DA06_LABEL") == "Home")
                yield break;
            var panel = results.GetComponentInParent<Canvas>().rootCanvas;
            var panelMode = panel.renderMode;
            var panelCamera = panel.worldCamera;
            float depth = panel.planeDistance;
            if (results.IsShown)
            {
                panel.renderMode = RenderMode.ScreenSpaceCamera;
                panel.worldCamera = cam;
                panel.planeDistance = cam.nearClipPlane + 0.5f;
            }
            Save(key, 1920, false);
            if (full)
                foreach (int width in new[] { 1280, 1920, 2340 })
                    Save("full" + key, width, true);
            panel.renderMode = panelMode;
            panel.worldCamera = panelCamera;
            panel.planeDistance = depth;
        }
    }
}
