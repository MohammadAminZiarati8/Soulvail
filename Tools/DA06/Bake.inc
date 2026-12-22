    [Test]
    public void MaskedSweeps()
    {
        if (Environment.GetEnvironmentVariable("DA06_LABEL") != "Probe")
            Assert.Ignore("Export in Probe only");
        string dir = Directory.CreateDirectory(Path.Combine(_out, "Unity")).FullName;
        _stream = new BinaryWriter(new System.IO.Compression.GZipStream(File.Create(Path.Combine(dir, "baked.gz")),
            System.IO.Compression.CompressionLevel.Fastest));
        _samples = new StreamWriter(Path.Combine(dir, "samples.csv"));
        _samples.WriteLine("study,frame,time,outside,ankleL,ankleR,phase,guard,x,z,length,authored,yaw,speed,weight");
        var control = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Prefab), _player.transform);
        var clean = control.GetComponent<Animator>();
        clean.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        clean.Rebind();
        clean.Update(0);
        var baseline = control.GetComponentsInChildren<Transform>().ToDictionary(t => t.name);
        var lower = _skin.bones.Where(t => t.name.StartsWith("foot") || t.name.StartsWith("lowerleg")
            || t.name.StartsWith("upperleg") || t.name == "hips" || t.name.Contains("tab")).ToArray();
        foreach (string key in new[] { "Right Slash", "Left Slash", "Twin Slash A", "Twin Slash B", "Trance Opening", "Crosswind" })
        {
            bool cast = key == "Crosswind";
            int layer = _anim.GetLayerIndex(cast ? "Crosswind" : "Fan Strikes");
            foreach (int kind in new[] { 0, 1, 2, 3, 4 })
            {
                string study = key + "-" + kind;
                float speed = kind == 0 ? 0 : kind <= 2 ? 3.1f : 3.41f;
                float limit = cast ? 0.475f : 1f / 1.4f;
                var times = new SortedSet<float>();
                for (int j = 0; j <= Mathf.CeilToInt((limit + 0.28f) * 120); j++)
                    times.Add(j / 120f);
                foreach (float landmark in cast ? new[] { 0.375f * 0.53f, 0.375f, 0.475f }
                    : new[] { 0.25f / 1.4f, 0.1f / 1.4f, 0.35f / 1.4f, 0.43f / 1.4f })
                    for (int offset = -5; offset <= 5; offset++)
                        times.Add(landmark + offset / 600f);
                int i = 0;
                foreach (float t in times)
                {
                    float v = speed * (kind < 3 ? 1 : Mathf.Clamp01(Mathf.Min(t / 0.06f, (limit - t) / 0.08f)));
                    float yaw = kind == 1 ? 45 : kind == 2 ? 180 : (kind == 3 ? -1 : 1) * 720 * Mathf.Min(0.5f, t);
                    Vector3 line = Heading(yaw) * Mathf.Sqrt(v * 0.6f / Travel);
                    float phase = t * speed / Travel;
                    float guard = Mathf.SmoothStep(0, 1, 1 - Mathf.Clamp01((t - limit) / 0.26f));
                    float f = cast ? Mathf.Min(30, t <= 0.375f ? t * 22 / 0.375f : 22 + (t - 0.375f) * 80)
                        : Mathf.Min(60, t * 84);
                    float weight = kind == 0 && t <= limit ? 1 : Mathf.SmoothStep(0, 1, Mathf.Clamp01(
                        Mathf.Min(t / (cast ? 0.09f : 0.075f), cast ? (limit - t) / 0.1f : 1 - (t - limit) / 0.26f)));
                    foreach (var a in new[] { clean, _anim })
                    {
                        a.SetFloat("MoveX", line.x);
                        a.SetFloat("MoveZ", line.z);
                        a.SetFloat("Guard", guard);
                        a.SetLayerWeight(1, guard);
                        a.Play("Base Layer.Locomotion", 0, phase);
                        a.Play("Upper Body.Guard", 1, t / 2.4f);
                        if (a == _anim)
                        {
                            a.Play((cast ? "Crosswind." : "Fan Strikes.") + key, layer, 0);
                            a.SetFloat(key + " Time", f / (cast ? 30 : 60));
                            a.SetLayerWeight(layer, weight);
                        }
                        a.Update(0);
                    }
                    foreach (var b in lower)
                    {
                        Assert.That(Vector3.Distance(b.position, baseline[b.name].position), Is.LessThan(0.00001f), b.name);
                        Assert.That(Quaternion.Angle(b.rotation, baseline[b.name].rotation), Is.LessThan(0.1f), b.name);
                    }
                    _details = FormattableString.Invariant($",{f:R},{yaw:R},{v:R},{weight:R}");
                    Bake(study, i++, t);
                }
                Assert.That(_anim.GetLayerWeight(layer), Is.Zero);
            }
        }
    }

    private string _details;
