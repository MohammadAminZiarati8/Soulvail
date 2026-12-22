    private void CompareExposure(Camera cam, Rect rect, Texture2D texture, string output, string name)
    {
        var all = texture.GetPixels32();
        var magic = _pool.Select(m => (Renderer)m.GetComponent<MeshRenderer>())
            .Concat(new Renderer[] { _wind.GetComponent<MeshRenderer>(), _outline }).Distinct().ToArray();
        var body = _pose.GetComponentsInChildren<Renderer>(true).Except(magic).ToArray();
        var group = magic.Concat(body).ToArray();
        var flags = group.Select(r => r.forceRenderingOff).ToArray();
        var warningWasActive = _warning.gameObject.activeSelf;
        Color32[] Read()
        {
            cam.Render();
            RenderTexture.active = cam.targetTexture;
            texture.ReadPixels(rect, 0, 0);
            return texture.GetPixels32();
        }
        try
        {
            foreach (var renderer in magic)
                renderer.forceRenderingOff = true;
            var model = Read();
            foreach (var renderer in body)
                renderer.forceRenderingOff = true;
            var danger = Read();
            _warning.gameObject.SetActive(false);
            var ground = Read();
            bool Changed(Color32 a, Color32 b) =>
                Math.Abs(a.r - b.r) > 12 || Math.Abs(a.g - b.g) > 12 || Math.Abs(a.b - b.b) > 12;
            int[] counts = new int[10];
            for (int y = 244; y < 436; ++y)
                for (int x = 196; x < 404; ++x)
                {
                    int i = y * 600 + x;
                    if (!Changed(danger[i], ground[i]))
                        continue;
                    bool rim = danger[i].r - danger[i].g > 125;
                    void Record(int index)
                    {
                        counts[index]++;
                        if (rim)
                            counts[index + 5]++;
                    }
                    Record(0);
                    if (Changed(all[i], danger[i]))
                        Record(1);
                    if (Changed(model[i], danger[i]))
                        Record(2);
                    if (Changed(model[i], all[i]))
                        Record(3);
                    if (!Changed(model[i], danger[i]) && Changed(all[i], danger[i]))
                        Record(4);
                }
            System.IO.File.AppendAllText(System.IO.Path.Combine(output, "exposure.csv"),
                name + "," + string.Join(",", counts) + "\n");
        }
        finally
        {
            _warning.gameObject.SetActive(warningWasActive);
            for (int i = 0; i < group.Length; i++)
                group[i].forceRenderingOff = flags[i];
        }
    }
