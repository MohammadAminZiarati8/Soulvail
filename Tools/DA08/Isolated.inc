    // Orthographic inspection of the same paused PlayMode pose at a fixed world azimuth.
    // The isolated camera sees the skin and equipment without the wind, floor or HUD.
    private void Studio(string output, string name, Renderer[] body)
    {
        if (!name.Contains("-air-") || name.Contains("-fall") && !name.EndsWith("0.png"))
            return;
        var objects = body.Select(r => r.gameObject).Distinct().ToArray();
        var layers = objects.Select(g => g.layer).ToArray();
        var camera = new GameObject("Inspection only").AddComponent<Camera>();
        camera.enabled = false;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(.135f, .18f, .24f);
        camera.orthographic = true;
        camera.orthographicSize = 1.77f;
        camera.cullingMask = 1 << 31;
        camera.transform.position = _player.Position + new Vector3(2.5f, 1.15f, 4.33f);
        camera.transform.rotation = Quaternion.Euler(0, 210, 0);
        var target = RenderTexture.GetTemporary(416, 416, 24);
        var active = RenderTexture.active;
        var image = new Texture2D(416, 416, TextureFormat.RGB24, false);
        try
        {
            foreach (var g in objects)
                g.layer = 31;
            camera.targetTexture = target;
            camera.Render();
            RenderTexture.active = target;
            image.ReadPixels(new Rect(0, 0, 416, 416), 0, 0);
            System.IO.File.WriteAllBytes(System.IO.Path.Combine(output, "studio-" + name), image.EncodeToPNG());
        }
        finally
        {
            for (int i = 0; i < objects.Length; ++i)
                objects[i].layer = layers[i];
            camera.targetTexture = null;
            RenderTexture.active = active;
            RenderTexture.ReleaseTemporary(target);
            Object.DestroyImmediate(image);
            Object.DestroyImmediate(camera.gameObject);
        }
    }
