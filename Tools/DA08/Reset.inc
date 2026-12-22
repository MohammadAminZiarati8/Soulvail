    [UnityTest]
    public IEnumerator GlidePearl_DisableAndReset([Values(false, true)] bool disable)
    {
        yield return Start("mode.jungle");
        var skin = _outline.transform.parent.GetComponent<SkinnedMeshRenderer>();
        var original = skin.sharedMesh;
        var replacement = Object.Instantiate(original);
        try
        {
            _game.Run.MovementSkill();
            Frames(1);
            Assert.That(State.HasGlideProtection && _outline.enabled, Is.True);
            if (disable)
            {
                _wind.enabled = false;
                Assert.That(_outline.enabled, Is.False, "Pearl still visible while wind is disabled");
                skin.sharedMesh = replacement;
                _wind.enabled = true;
                Assert.That(_outline.sharedMesh, Is.SameAs(replacement), "Activation retained old mesh");
                _wind.Draw();
                Assert.That(_outline.enabled, Is.EqualTo(State.HasGlideProtection));
            }
            else
            {
                skin.sharedMesh = replacement;
                _wind.Draw();
                Assert.That(_outline.sharedMesh, Is.SameAs(replacement));
            }
            skin.sharedMesh = original;
            _game.Run.End();
            Assert.That(_outline.enabled, Is.False);
            Assert.That(_outline.sharedMesh, Is.SameAs(original), "Reset retained the temporary mesh");
            Assert.That(_outline.localBounds, Is.EqualTo(skin.localBounds));
            Assert.That(_batch.vertexCount, Is.Zero);
        }
        finally
        {
            skin.sharedMesh = original;
            _wind.enabled = true;
            Object.DestroyImmediate(replacement);
        }
    }
