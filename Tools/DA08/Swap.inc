    [UnityTest]
    public IEnumerator GlidePearl_FollowsTemporarySkinAndRestoration()
    {
        yield return Start("mode.jungle");
        var skin = _outline.transform.parent.GetComponent<SkinnedMeshRenderer>();
        var original = skin.sharedMesh;
        var paint = skin.sharedMaterial;
        var rim = _outline.sharedMaterial;
        var replacement = Object.Instantiate(original);
        var alternate = Object.Instantiate(paint);
        var look = ScriptableObject.CreateInstance<PathLook>();
        var swap = new PathLook.MaterialSwap();
        void Set(object target, string field, object value) =>
            target.GetType().GetField(field, BindingFlags.NonPublic | BindingFlags.Instance).SetValue(target, value);
        Set(swap, "_renderer", skin.name);
        Set(swap, "_material", alternate);
        Set(swap, "_mesh", replacement);
        Set(look, "_materials", new[] { swap });
        var view = _pose.gameObject.AddComponent<PathLookView>();
        void Check(Mesh mesh, Material material)
        {
            _wind.Draw();
            Assert.That(skin.sharedMesh, Is.SameAs(mesh));
            Assert.That(skin.sharedMaterial, Is.SameAs(material));
            Assert.That(_outline.sharedMesh, Is.SameAs(mesh));
            Assert.That(_outline.sharedMaterial, Is.SameAs(rim));
            Assert.That(_outline.rootBone, Is.SameAs(skin.rootBone));
            Assert.That(_outline.bones, Is.EqualTo(skin.bones));
            Assert.That(_outline.localBounds, Is.EqualTo(skin.localBounds));
            Assert.That(_outline.enabled, Is.EqualTo(State.HasGlideProtection));
        }
        try
        {
            Check(original, paint);
            view.Apply(look, false);
            _world.MoveInput = V2.UnitX;
            _game.Run.MovementSkill();
            Frames(1);
            Assert.That(State.HasGlideProtection, Is.True);
            Check(replacement, alternate);
            view.Apply(null, false);
            Check(original, paint);
            view.Apply(look, true);
            Check(replacement, alternate);
            Frames(15);
            Assert.That(State.HasGlideProtection, Is.False);
            view.Dispose();
            Check(original, paint);
        }
        finally
        {
            view.Dispose();
            Object.DestroyImmediate(view);
            Object.DestroyImmediate(look);
            Object.DestroyImmediate(alternate);
            Object.DestroyImmediate(replacement);
        }
    }
