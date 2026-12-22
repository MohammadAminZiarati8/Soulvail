    [Test]
    public void RemainingActionsAndTransitions()
    {
        string run = Environment.GetEnvironmentVariable("DA06_LABEL");
        if (run != "Seven" && run != "Flight" && run != "Refine" && run != "FinalBake" && run != "MotionBake")
            Assert.Ignore("Export in Seven only");
        string dir = Directory.CreateDirectory(Path.Combine(_out, run)).FullName;
        _stream = new BinaryWriter(new System.IO.Compression.GZipStream(File.Create(Path.Combine(dir, "baked.gz")),
            System.IO.Compression.CompressionLevel.Fastest));
        _samples = new StreamWriter(Path.Combine(dir, "samples.csv"));
        _samples.WriteLine("study,frame,time,outside,ankleL,ankleR,phase,guard,x,z,length,authored,yaw,speed,weight,glide,strike,cast,flinch,death");
        for (int variant = 0; variant < 30; variant++)
        {
            bool death = variant >= 26;
            bool finale = variant == 24 || variant == 25;
            bool air = variant < 24 || variant == 25 || variant >= 28;
            bool hit = variant >= 16 && variant < 24;
            string shot = variant switch
            {
                8 or 12 or 16 => "Right Slash",
                9 or 13 or 17 => "Left Slash",
                10 or 14 or 18 => "Twin Slash A",
                11 or 19 => "Twin Slash B",
                15 or 20 => "Trance Opening",
                21 => "Crosswind",
                22 or 24 or 25 => "Grand Finale",
                _ => "",
            };
            bool cast = shot == "Crosswind";
            float start = variant < 12 ? 0.06f : variant < 16 ? 0.48f : variant == 24 ? 0.25f / 1.4f : 0.27f;
            float limit = death ? 2.2f : finale ? 0.98f : 0.68f;
            var times = new SortedSet<float>();
            for (int j = 0; j <= Mathf.CeilToInt(limit * 120); j++)
                times.Add(j / 120f);
            foreach (float t in death ? new[] { 0.075f, 0.1083333f, 0.15f, 0.34f, 0.475f, 1f, 1.342f, 1.42f, 1.5f, 1.8f, 2.05f }
                : new[] { 0.03333333f, 0.05f, 0.125f, 0.25833333f, 0.525f, 0.55f, 0.375f, 0.48f, 0.5f, 0.59f, start, 0.36f })
                for (int j = -4; j <= 4; j++)
                    times.Add(t + j / 600f);
            _anim.Rebind();
            int index = 0;
            foreach (float t in times)
            {
                float yaw = 45 * (variant % 8) + (variant < 8 ? 0 : (variant % 2 == 0 ? 720 : -720) * Mathf.Min(0.5f, t));
                float speed = variant == 26 || variant == 24 ? 0 : variant % 2 == 0 ? 3.1f : 3.41f;
                Vector3 line = Heading(yaw);
                float factor = Mathf.Sqrt(speed * 0.6f / Travel);
                float at = death ? (variant == 29 ? 0.48f : 0.27f) : t;
                float fly = air ? Mathf.SmoothStep(0, 1, Mathf.Min(at / 0.05f, 1 - (at - 0.5f) / 0.09f)) : 0;
                float phase = variant / 32f + (death ? 0 : t * speed / Travel);
                _anim.Play("Base Layer.Locomotion", 0, phase);
                _anim.SetFloat("MoveX", line.x * factor);
                _anim.SetFloat("MoveZ", line.z * factor);
                _anim.SetFloat("GlideX", line.x);
                _anim.SetFloat("GlideZ", line.z);
                _anim.SetFloat("Wind Glide Time", Mathf.Min(1, at * 2));
                _anim.SetLayerWeight(2, fly);
                float f = cast ? Mathf.Min(30, t < 0.375f ? t * 22 / 0.375f : 22 + (t - 0.375f) * 80)
                    : Mathf.Clamp01(0.25f + 1.4f * (t - start)) * 60;
                float weight = shot.Length == 0 ? 0 : Mathf.SmoothStep(0, 1, cast ? Mathf.Min(t / .09f, (.475f - t) / .1f)
                    : Mathf.Min(f / 6, 1 - (t - start - .75f / 1.4f) / .26f));
                if (shot.Length > 0)
                {
                    _anim.Play((cast ? "Crosswind." : "Fan Strikes.") + shot, cast ? 4 : 3, 0);
                    _anim.SetFloat(shot + " Time", f / (cast ? 30 : 60));
                    _anim.SetLayerWeight(cast ? 4 : 3, weight);
                }
                _anim.SetLayerWeight(5, hit && t >= .22f && t < .47f ? 1 : 0);
                _anim.SetFloat("Flinch Time", Mathf.Clamp01((t - .22f) / .25f));
                _anim.SetLayerWeight(6, death ? Mathf.SmoothStep(0, 1, t / .15f) : 0);
                _anim.SetFloat("Death Time", Mathf.Clamp01(t / 1.8f));
                _anim.Update(0);
                float key = death ? Mathf.Min(108, t * 60) : shot.Length == 0 ? Mathf.Min(30, at * 60) : f;
                _details = FormattableString.Invariant($",{key:R},{yaw:R},{speed:R},{weight:R},{fly:R},{_anim.GetLayerWeight(3):R},{_anim.GetLayerWeight(4):R},{_anim.GetLayerWeight(5):R},{_anim.GetLayerWeight(6):R}");
                Bake($"{variant}-{(death ? "Death" : shot.Length == 0 ? "Glide" : shot)}", index++, t);
            }
        }
    }
