    [UnityTest]
    public IEnumerator AttackReview([Values("mode.jungle", "mode.sunscar")] string mode)
    {
        yield return Start(mode);
        // Repeat the measured D13 control placement even if seeded arrival overshoots a tick.
        _player.Teleport(new Vector3(0, _player.Position.y, mode == "mode.jungle" ? -8.161925f : -14.1516342f));
        Aim();
        var output = System.IO.Path.Combine(System.Environment.GetEnvironmentVariable("DA06_OUT"),
            System.Environment.GetEnvironmentVariable("DA06_LABEL"));
        System.IO.Directory.CreateDirectory(output);
        var cam = Camera.main;
        var follow = cam.GetComponent<FollowCamera>();
        follow.enabled = false;
        follow.enabled = true;
        var start = _player.Position;
        Assert.That(cam.fieldOfView, Is.EqualTo(60).Within(0.01f));
        Assert.That(cam.transform.eulerAngles.x, Is.EqualTo(57).Within(0.01f));
        Assert.That(Vector3.Distance(start, cam.transform.position), Is.EqualTo(16).Within(0.03f));
        var arc = _game.InScene<SkillArc>();
        var canvas = arc.GetComponentInParent<Canvas>().rootCanvas;
        bool hudOnly = System.Environment.GetEnvironmentVariable("DA06_LABEL").StartsWith("Hud");
        var savedMode = canvas.renderMode;
        var savedCam = canvas.worldCamera;
        float plane = canvas.planeDistance;
        int contacts = 0;
        using var hit = _game.Hub.Subscribe<CrescentHit>(_ => contacts++);
        var origin = State.Time;
        void Save(string key, int width, bool full)
        {
            if (hudOnly && !full)
                return;
            int height = width == 1280 ? 720 : 1080;
            var target = RenderTexture.GetTemporary(width, height, 24);
            var active = RenderTexture.active;
            var old = cam.targetTexture;
            var rect = full ? new Rect(0, 0, width, height) : new Rect(width / 2 - 300, height / 2 - 310, 600, 620);
            var texture = new Texture2D((int)rect.width, (int)rect.height, TextureFormat.RGB24, false);
            try
            {
                cam.targetTexture = target;
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = cam;
                canvas.planeDistance = cam.nearClipPlane + 1;
                Canvas.ForceUpdateCanvases();
                arc.Refresh();
                Canvas.ForceUpdateCanvases();
                cam.Render();
                RenderTexture.active = target;
                texture.ReadPixels(rect, 0, 0);
                string name = $"{mode}-{width}-{key}.png";
                System.IO.File.WriteAllBytes(System.IO.Path.Combine(output, name), texture.EncodeToPNG());
                System.IO.File.AppendAllText(System.IO.Path.Combine(output, "frames.csv"), System.FormattableString.Invariant(
                    $"{name},{Time.frameCount},{State.Time - origin:R},{_player.Position.x:R},{_player.Position.z:R},{_player.transform.eulerAngles.y:R},{_player.Velocity.magnitude:R},{_animator.GetCurrentAnimatorStateInfo(0).normalizedTime:R},{_shots.Count},{contacts},{State.FlowPoints},{State.TranceRemaining},{_animator.GetLayerWeight(3):R},{_animator.GetLayerWeight(4):R},{cam.fieldOfView}\n"));
            }
            finally
            {
                cam.targetTexture = old;
                canvas.renderMode = savedMode;
                canvas.worldCamera = savedCam;
                canvas.planeDistance = plane;
                Canvas.ForceUpdateCanvases();
                arc.Refresh();
                RenderTexture.active = active;
                RenderTexture.ReleaseTemporary(target);
                Object.DestroyImmediate(texture);
            }
        }
        try
        {
            _warning.Bind(start, 1, 1, true, Palette.Danger);
            _warning.Step(0.82f);
            _animator.enabled = false;
            _pose.enabled = false;
            var renderers = _pose.GetComponentsInChildren<Renderer>();
            var shown = renderers.Select(r => r.enabled).ToArray();
            foreach (var r in renderers)
                r.enabled = false;
            _warning.gameObject.SetActive(false);
            yield return null;
            yield return null;
            Save("ground", 1920, false);
            _warning.gameObject.SetActive(true);
            yield return null;
            yield return null;
            Save("danger", 1920, false);
            for (int i = 0; i < renderers.Length; i++)
                renderers[i].enabled = shown[i];
            _animator.enabled = true;
            _animator.Rebind();
            _animator.speed = 0;
            var facing = _player.transform.rotation;
            foreach (string key in new[] { "Right Slash", "Left Slash", "Twin Slash A", "Twin Slash B", "Trance Opening", "Crosswind" })
            {
                bool cast = key == "Crosswind";
                int layer = cast ? 4 : 3;
                for (int k = 0; k < 24; k++)
                {
                    _player.transform.rotation = Quaternion.Euler(0, k * 15, 0);
                    _animator.SetFloat("MoveZ", 1);
                    _animator.Play("Base Layer.Locomotion", 0, k / 24f);
                    _animator.SetLayerWeight(layer, 1);
                    _animator.Play((cast ? "Crosswind." : "Fan Strikes.") + key, layer, 0);
                    _animator.SetFloat(key + " Time", cast ? 22f / 30 : 0.25f);
                    _animator.Update(0);
                    yield return null;
                    yield return null;
                    Save(key.Replace(' ', '_') + "-" + k, 1920, false);
                }
                _animator.SetLayerWeight(layer, 0);
            }
            _player.transform.rotation = facing;
            _animator.speed = 1;
            _animator.Rebind();
            _animator.Update(0);
            _effects.Apply(new CrosswindUpgrade(0.5f, 0.5f, false), this);
            _effects.Apply(new CrosswindUpgrade(0f, 0f, true), this);
            _world.TraceWaveCover = (from, to, width) => _blocked && from.X > start.x + 0.7f ? 0f : null;
            for (int tick = 0; tick < 840; tick++)
            {
                _world.MoveInput = tick < 205 || tick >= 715 ? V2.Zero : tick % 80 < 40 ? V2.UnitX : -V2.UnitX;
                if (tick == 215 || tick == 650)
                {
                    _blocked = tick == 650;
                    _effects.Apply(new Crosswind(), this);
                }
                if (tick == 300 || tick == 450 || tick == 580)
                    _body.transform.position = start + (tick == 300 ? Vector3.right : tick == 450 ? Vector3.back : Vector3.forward) * 3.2f;
                _animator.speed = 1;
                Frames(1);
                _animator.speed = 0;
                _warning.Bind(_player.Position, 1, 1, true, Palette.Danger);
                _warning.Step(0.82f);
                if (tick % 4 != 0 && tick != 234 && tick != 252)
                    continue;
                follow.enabled = false;
                follow.enabled = true;
                yield return null;
                yield return null;
                Save("t" + tick, 1920, false);
                if (tick % 60 == 0 || tick == 234 || tick == 252)
                    foreach (int width in new[] { 1280, 1920, 2340 })
                        Save("full" + tick, width, true);
            }
            Assert.That(contacts, Is.Positive);
            Assert.That(_shots.Count(s => s.Source == CrescentSource.Trance), Is.GreaterThanOrEqualTo(3));
        }
        finally
        {
            canvas.renderMode = savedMode;
            canvas.worldCamera = savedCam;
            canvas.planeDistance = plane;
        }
    }
}
