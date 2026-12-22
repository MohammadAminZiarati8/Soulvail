    [Test]
    public void LiveSweep_MaskedComboWithCastAndRetarget()
    {
        if (System.Environment.GetEnvironmentVariable("DA06_LABEL") != "Live")
            Assert.Ignore("Opt-in full geometry trace");
        var folder = System.IO.Directory.CreateDirectory(System.IO.Path.Combine(System.Environment.GetEnvironmentVariable("DA06_OUT"), "Live")).FullName;
        using var output = new System.IO.BinaryWriter(new System.IO.Compression.GZipStream(
            System.IO.File.Create(System.IO.Path.Combine(folder, "baked.gz")), System.IO.Compression.CompressionLevel.Fastest));
        using var samples = new System.IO.StreamWriter(System.IO.Path.Combine(folder, "samples.csv"));
        samples.WriteLine("study,frame,time,outside,ankleL,ankleR,phase,guard,x,z,length,authored,yaw,speed,weight");
        var skin = _view.GetComponentInChildren<SkinnedMeshRenderer>();
        var verts = new List<Vector3>();
        // The shipping mesh is CPU-unreadable in PlayMode. Use the audited import's
        // rigid vertices, transformed by each live fan on every sample.
        var source = _bones["WarFan.l"].GetComponent<MeshFilter>().sharedMesh;
        Assert.That(_bones["WarFan.r"].GetComponent<MeshFilter>().sharedMesh, Is.EqualTo(source));
        var prop = new Vector3[source.vertexCount];
        using (var data = new System.IO.BinaryReader(System.IO.File.OpenRead(
            System.IO.Path.Combine(System.Environment.GetEnvironmentVariable("DA06_OUT"), "B.fan"))))
        {
            Assert.That(data.ReadInt32(), Is.EqualTo(prop.Length));
            int indexCount = data.ReadInt32();
            Assert.That(indexCount, Is.EqualTo((int)source.GetIndexCount(0)));
            data.BaseStream.Seek(indexCount * sizeof(int), System.IO.SeekOrigin.Current);
            for (int i = 0; i < prop.Length; i++)
                prop[i] = new Vector3(data.ReadSingle(), data.ReadSingle(), data.ReadSingle());
        }
        var mesh = new Mesh();
        void Write(Vector3 p)
        {
            output.Write(p.x);
            output.Write(p.y);
            output.Write(p.z);
        }
        BeginDraw();
        string key = "Right Slash";
        bool first = false;
        _hub.Subscribe<TranceStarted>(e => { first = true; if (e.ReplacementStroke.HasValue) key = "Trance Opening"; });
        _hub.Subscribe<CrescentStarted>(e =>
        {
            key = e.Stroke switch
            {
                CrescentStroke.Right => "Right Slash",
                CrescentStroke.Left => "Left Slash",
                CrescentStroke.TwinB => "Twin Slash B",
                _ => first ? "Trance Opening" : "Twin Slash A",
            };
        });
        _hub.Subscribe<CrescentReleased>(e => { if (e.Wave.Source == CrescentSource.Trance) first = false; });
        var root = _view.transform;
        var fans = new[] { _bones["WarFan.l"], _bones["WarFan.r"] };
        var bones = skin.bones;
        const float delta = 1f / 120;
        for (int i = 0; i < 980; i++)
        {
            if (i == 9 || i == 417)
                _effects.Apply(new Crosswind(), this);
            _world.MoveInput = i < 35 || i >= 890 ? V2.Zero : i % 60 < 30 ? V2.UnitX : -V2.UnitX;
            _world.Enemies[0].Position = i % 160 < 80 ? V3.UnitZ : -V3.UnitZ;
            _world.Enemies[0].BehindCover = i >= 870;
            Frame(delta);
            // The empty fixture has gravity but no floor. Rebase only during
            // BakeMesh to avoid subtracting two large world coordinates.
            Vector3 position = _player.transform.position;
            int outside = 0;
            try
            {
                _player.transform.position = Vector3.zero;
                var matrix = root.worldToLocalMatrix * skin.transform.localToWorldMatrix;
                skin.BakeMesh(mesh, true);
                mesh.GetVertices(verts);
                var bounds = skin.localBounds;
                foreach (var v in verts)
                {
                    if (!bounds.Contains(v))
                        outside++;
                    Write(matrix.MultiplyPoint3x4(v));
                }
                foreach (var fan in fans)
                {
                    matrix = root.worldToLocalMatrix * fan.localToWorldMatrix;
                    foreach (var v in prop)
                        Write(matrix.MultiplyPoint3x4(v));
                    Write(matrix.MultiplyPoint3x4(Vector3.zero));
                    Write(matrix.MultiplyVector(Vector3.right).normalized);
                    Write(matrix.MultiplyVector(Vector3.up).normalized);
                    Write(matrix.MultiplyVector(Vector3.forward).normalized);
                }
                foreach (var bone in bones)
                    Write(root.InverseTransformPoint(bone.position));
            }
            finally
            {
                _player.transform.position = position;
            }
            var state = _animator.GetCurrentAnimatorStateInfo(0);
            bool casting = _animator.GetLayerWeight(4) > 0;
            string shot = casting ? "Crosswind" : key;
            float frame = _animator.GetFloat(shot + " Time") * (casting ? 30 : 60);
            samples.WriteLine(System.FormattableString.Invariant(
                $"{shot},{i},{_run.State.Time:R},{outside},{root.InverseTransformPoint(_bones["foot.l"].position).x:R},{root.InverseTransformPoint(_bones["foot.r"].position).x:R},{state.normalizedTime:R},{_animator.GetFloat("Guard"):R},{_animator.GetFloat("MoveX"):R},{_animator.GetFloat("MoveZ"):R},{state.length:R},{frame:R},{root.eulerAngles.y:R},{_player.Velocity.magnitude:R},{_animator.GetLayerWeight(casting ? 4 : 3):R}"));
        }
        Object.DestroyImmediate(mesh);
        Assert.That(_shots.Count, Is.GreaterThanOrEqualTo(9));
        Assert.That(_animator.GetLayerWeight(4), Is.Zero);
        Assert.That(_animator.GetLayerWeight(_layer), Is.Zero);
    }

    [Test]
    public void LiveSweep_FourChargesReturnToRight() => LastTwin_OnlyFinaleTurnsThenRightOnBeat(false);

    [Test]
    public void DestroyDuringCast_DetachesClearFromSurvivingAnimator()
    {
        BeginDraw();
        _effects.Apply(new Crosswind(), this);
        for (int i = 0; i < 16; i++)
            Frame(0.01f);
        int layer = _animator.GetLayerIndex(DervishAnimatorView.CastLayer);
        Assert.That(_animator.GetLayerWeight(layer), Is.EqualTo(1f));
        Object.DestroyImmediate(_view);
        // A leaked StageCleared subscription would reset both sentinel weights.
        _animator.SetLayerWeight(layer, 0.75f);
        _animator.SetLayerWeight(_layer, 0.25f);
        _hub.Publish(new StageCleared(1, V3.Zero, default));
        Assert.That(_animator.GetLayerWeight(layer), Is.EqualTo(0.75f));
        Assert.That(_animator.GetLayerWeight(_layer), Is.EqualTo(0.25f));
        Assert.That(_shots, Is.Empty);
    }
