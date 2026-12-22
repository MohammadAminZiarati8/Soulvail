    [Test]
    public void DiagonalStop_ComparePhaseAndMask()
    {
        bool detail = Environment.GetEnvironmentVariable("DA06_LABEL") == "StopDetail";
        if (!detail && Environment.GetEnvironmentVariable("DA06_LABEL") != "Probe")
            Assert.Ignore("Stop trace in Probe");
        int layer = _anim.GetLayerIndex("Crosswind");
        using var report = new StreamWriter(Path.Combine(_out, detail ? "stop-detail.csv" : "stop.csv"));
        if (detail)
        {
            string dir = Directory.CreateDirectory(Path.Combine(_out, "Stops")).FullName;
            _stream = new BinaryWriter(new System.IO.Compression.GZipStream(File.Create(Path.Combine(dir, "baked.gz")),
                System.IO.Compression.CompressionLevel.Fastest));
            _samples = new StreamWriter(Path.Combine(dir, "samples.csv"));
            _samples.WriteLine("study,frame,time,outside,ankleL,ankleR,phase,guard,x,z,length,authored,yaw,speed,weight");
        }
        report.WriteLine("clock,start,enabled,t,phase,yaw,speed,frame,weight,soleMM");
        float lowest = float.PositiveInfinity;
        foreach (bool seek in new[] { true, false })
            for (int j = 0; j < (seek ? 1 : 32); j++)
                foreach (bool cast in new[] { false, true })
                {
                    _anim.Rebind();
                    _anim.Update(0);
                    Target(true);
                    Advance(0, 0, 0, 0.32f);
                    Seek(j / 32f);
                    _anim.Play("Upper Body.Guard", 1, 0);
                    _anim.Update(0);
                    float last = 0;
                    for (int i = 0; i <= 290; i += i < 230 ? 5 : 1)
                    {
                        float t = i / 600f;
                        float speed = 3.41f * Mathf.Clamp01(Mathf.Min(t / 0.06f, (0.475f - t) / 0.08f));
                        float yaw = -720 * Mathf.Min(0.5f, t);
                        float weight = Mathf.SmoothStep(0, 1, Mathf.Clamp01(Mathf.Min(t / 0.09f, (0.475f - t) / 0.1f)));
                        float frame = t <= 0.375f ? t * 22 / 0.375f : Mathf.Min(30, 22 + (t - 0.375f) * 80);
                        if (seek)
                        {
                            Vector3 v = Heading(yaw) * Mathf.Sqrt(speed * 0.6f / Travel);
                            _anim.SetFloat("MoveX", v.x);
                            _anim.SetFloat("MoveZ", v.z);
                            _anim.SetFloat("Guard", 1);
                            _anim.SetLayerWeight(1, 1);
                            _anim.Play("Base Layer.Locomotion", 0, t * 3.41f / Travel);
                            _anim.Play("Upper Body.Guard", 1, t / 2.4f);
                        }
                        else if (t > last)
                            Advance(speed, yaw, 0, t - last);
                        last = t;
                        _anim.Play("Crosswind.Crosswind", layer, 0);
                        _anim.SetFloat("Crosswind Time", frame / 30);
                        _anim.SetLayerWeight(layer, cast ? weight : 0);
                        _anim.Update(0);
                        if (i < 230)
                            continue;
                        _skin.BakeMesh(_mesh, true);
                        _mesh.GetVertices(_points);
                        var m = _anim.transform.worldToLocalMatrix * _skin.transform.localToWorldMatrix;
                        float gap = float.PositiveInfinity;
                        foreach (var p in _points)
                            gap = Mathf.Min(gap, m.MultiplyPoint3x4(p).y * 870);
                        float phase = _anim.GetCurrentAnimatorStateInfo(0).normalizedTime;
                        report.WriteLine(System.FormattableString.Invariant(
                            $"{(seek ? "seek" : "view")},{j},{cast},{t:R},{phase:R},{yaw:R},{speed:R},{frame:R},{weight:R},{gap:R}"));
                        lowest = Mathf.Min(lowest, gap);
                        if (detail && !seek && cast)
                        {
                            _details = FormattableString.Invariant($",{frame:R},{yaw:R},{speed:R},{weight:R}");
                            Bake("Stop-" + j, i, t);
                        }
                    }
                }
        Assert.That(lowest, Is.GreaterThanOrEqualTo(0), "All sampled stops must clear the floor");
    }
