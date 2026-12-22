    [Test]
    public void DA08Menu([Values(1280, 1920, 2340)] int width, [Values(false, true)] bool owned,
        [Values(false, true)] bool pseudo)
    {
        string label = Environment.GetEnvironmentVariable("DA08_LABEL");
        if (string.IsNullOrEmpty(label))
            Assert.Ignore("Opt-in review");
        string folder = System.IO.Path.Combine(System.IO.File.ReadAllText("DA08.marker"), "Builds", "DA08");
        Assert.That(System.IO.Path.GetFullPath("."), Is.EqualTo(System.IO.Path.Combine(folder, "Lane")));
        Assert.That(label, Does.Match("^[a-zA-Z0-9]+$"));
        string output = System.IO.Path.Combine(folder, label);
        System.IO.Directory.CreateDirectory(output);
        int height = width == 1280 ? 720 : 1080;
        var observer = new GameObject("DA08 UI").AddComponent<Camera>();
        _made.Add(observer.gameObject);
        observer.enabled = false;
        observer.clearFlags = CameraClearFlags.SolidColor;
        observer.scene = _scene;
        var target = RenderTexture.GetTemporary(width, height, 24);
        var previous = RenderTexture.active;
        var texture = new Texture2D(width, height, TextureFormat.RGB24, false);
        _made.Add(texture);
        var canvas = _tab.GetComponentInParent<Canvas>(true).rootCanvas;
        var scaler = canvas.GetComponent<CanvasScaler>();
        scaler.enabled = false;
        observer.targetTexture = target;
        canvas.renderMode = RenderMode.ScreenSpaceCamera;
        canvas.worldCamera = observer;
        canvas.planeDistance = 1;
        canvas.scaleFactor = height / (width == 2340 ? 411f : 460f);
        try
        {
            Canvas.ForceUpdateCanvases();
            var hero = Character(DervishPath);
            var english = AssetDatabase.LoadAssetAtPath<LocalizationTable>(EnglishPath);
            var table = AssetDatabase.LoadAssetAtPath<LocalizationTable>(LocalisationSweepTests.PseudoPath);
            _localizer = new TableLocalizer(new[] { english, table }, pseudo ? LocalisationSweepTests.PseudoLocale : "");
            _looks = new CharacterLookBook(new Dictionary<ContentId, CharacterLook>
            {
                [Ranger] = LookOf(RangerPath),
                [Beastmaster] = LookOf(BeastmasterPath),
                [hero.Id] = LookOf(DervishPath),
            });
            var roster = new ClassSelectRoster(new[] { Ranger, Beastmaster, hero.Id });
            _profiles.Adopt(PlayerProfile.Default.WithSelection(Ranger, Jungle).WithUnlocked(
                owned ? new[] { Beastmaster, hero.Id } : new[] { Beastmaster }));
            _menu.Construct(_pending, _saved, _loader, _localizer,
                Catalog(Character(RangerPath), Character(BeastmasterPath), hero), _profiles, roster, _preview, _looks);
            typeof(MenuPresenter).GetMethod("OnEnable", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(_menu, null);
            OpenInfo();
            Canvas.ForceUpdateCanvases();
            _strip.Tiles[2].Button.onClick.Invoke();
            Assert.That(_strip.Tiles[2].Lock.gameObject.activeSelf, Is.EqualTo(!owned));
            var stage = (RawImage)new SerializedObject(_tab).FindProperty("_stagePreview").objectReferenceValue;
            var camera = _preview.GetComponentInChildren<Camera>(true);
            camera.scene = _scene;
            camera.enabled = false;
            var pointer = new PointerEventData(EventSystem.current)
            {
                pointerPress = stage.gameObject,
                delta = new Vector2(-90f / HeroesTabPresenter.DegreesPerPixel, 0)
            };
            var anim = _preview.Body.GetComponent<Animator>();
            anim.Rebind();
            anim.Update(0f);
            string key = $"{width}-{(owned ? "owned" : "locked")}-{(pseudo ? "pseudo" : "en")}";
            _tab.OnBeginDrag(pointer);
            for (int angle = 0; angle < 360; angle += 90)
            {
                Assert.That(Mathf.Abs(Mathf.DeltaAngle(_preview.Body.transform.eulerAngles.y, angle)), Is.LessThan(0.01f));
                camera.Render();
                Canvas.ForceUpdateCanvases();
                observer.Render();
                RenderTexture.active = target;
                texture.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                System.IO.File.WriteAllBytes(System.IO.Path.Combine(output, $"{key}-{angle}.png"), texture.EncodeToPNG());
                var rect = RectTransformUtility.PixelAdjustRect(_strip.Tiles[2].Portrait.rectTransform, canvas);
                System.IO.File.AppendAllText(System.IO.Path.Combine(output, "layouts.csv"), FormattableString.Invariant(
                    $"{key},{angle},{_preview.Texture.width},{_preview.Texture.height},{rect.width * canvas.scaleFactor},{rect.height * canvas.scaleFactor},{camera.aspect},{camera.fieldOfView}\n"));
                if (label.StartsWith("MenuB") && owned && !pseudo)
                {
                    float original = camera.fieldOfView;
                    try
                    {
                        camera.fieldOfView = 29.5f;
                        var projection = camera.projectionMatrix;
                        projection.m12 -= 68f / 1024;
                        camera.projectionMatrix = projection;
                        camera.Render();
                        observer.Render();
                        RenderTexture.active = target;
                        texture.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                        System.IO.File.WriteAllBytes(System.IO.Path.Combine(output, $"study-{key}-{angle}.png"), texture.EncodeToPNG());
                    }
                    finally
                    {
                        camera.ResetProjectionMatrix();
                        camera.fieldOfView = original;
                    }
                }
                _tab.OnDrag(pointer);
            }
            _tab.OnEndDrag(pointer);
            Assert.That(Mathf.Abs(Mathf.DeltaAngle(_preview.Body.transform.eulerAngles.y, 0)), Is.LessThan(0.01f));
        }
        finally
        {
            RenderTexture.active = previous;
            observer.targetTexture = null;
            RenderTexture.ReleaseTemporary(target);
        }
    }
