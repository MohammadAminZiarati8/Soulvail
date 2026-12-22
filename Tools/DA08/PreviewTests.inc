    [Test]
    public void Heroes_LeavesRoomForBothFansAndRestoresStandardFraming()
    {
        var look = AssetDatabase.LoadAssetAtPath<CharacterDefinition>("Assets/_Project/Data/Characters/Dervish.asset").ToLook();
        var camera = StageCamera;
        _preview.Resize(1024, 1024);
        var original = camera.projectionMatrix;
        _preview.ShowInHeroes(look);
        var body = _preview.Body;
        var animator = body.GetComponent<Animator>();
        var fans = body.GetComponentsInChildren<MeshFilter>();
        Assert.That(fans.Length, Is.EqualTo(2));
        Assert.That(body.transform.localScale, Is.EqualTo(Vector3.one * 0.66f));
        Assert.That(camera.fieldOfView, Is.EqualTo(28f).Within(0.001f));
        foreach (var sample in new[] { (145, 280), (144, 75), (48, 5), (127, 300), (3, 200) })
        {
            _preview.Rotate(sample.Item2 - body.transform.localEulerAngles.y);
            animator.Play("Base Layer.Locomotion", 0, sample.Item1 / 192f);
            animator.Update(0f);
            var mesh = new Mesh();
            try
            {
                var skin = body.GetComponentInChildren<SkinnedMeshRenderer>();
                skin.BakeMesh(mesh, true);
                var points = mesh.vertices.Select(skin.transform.TransformPoint).Concat(
                    fans.SelectMany(fan => fan.sharedMesh.vertices.Select(fan.transform.TransformPoint)));
                float margin = 1;
                foreach (var point in points)
                {
                    Vector3 pixel = camera.WorldToViewportPoint(point);
                    margin = Mathf.Min(margin, Mathf.Min(Mathf.Min(pixel.x, 1 - pixel.x), Mathf.Min(pixel.y, 1 - pixel.y)));
                }
                Assert.That(margin, Is.GreaterThan(0.02f), sample.ToString());
            }
            finally
            {
                Object.DestroyImmediate(mesh);
            }
        }

        _preview.Resize(500, 291);
        Assert.That(camera.projectionMatrix.m11 / camera.projectionMatrix.m00, Is.EqualTo(500f / 291).Within(0.001f));
        _preview.Resize(1024, 1024);
        _preview.Show(_look);
        Assert.That(camera.projectionMatrix, Is.EqualTo(original));
        _preview.ShowInHeroes(look);
        _preview.Hide();
        Assert.That(camera.projectionMatrix, Is.EqualTo(original));
        _preview.Show(look);
        Assert.That(camera.projectionMatrix, Is.EqualTo(original));
    }
