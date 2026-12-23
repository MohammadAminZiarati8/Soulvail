using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Soulvail.Game.Authoring;
using Soulvail.Game.Views;
using UnityEngine;

namespace Soulvail.Tests.PlayMode.Support;

/// <summary>Compare each new Run scope with the live DA10 rig from before the first choice.</summary>
internal sealed class DervishLookCheck
{
    private readonly AxeMasterCampaignDriver _game;
    private readonly PathLook _look;
    private readonly Mesh _body, _fan;
    private readonly Material _paint, _metal, _pearl;
    private readonly Bounds _bounds;
    private readonly string[] _paths, _bones;
    private readonly Vector3[] _scales;
    private readonly RuntimeAnimatorController _controller;

    internal DervishLookCheck(AxeMasterCampaignDriver game)
    {
        _game = game;
        var view = View;
        _look = game.Read<PathLookView, CharacterDefinition>(view, "_character").PathSlots[0].Look;
        var skin = Skin(view);
        _body = skin.sharedMesh;
        _paint = skin.sharedMaterial;
        _bounds = skin.localBounds;
        var fan = Fans(view).First();
        _fan = fan.sharedMesh;
        _metal = fan.GetComponent<MeshRenderer>().sharedMaterial;
        _pearl = Pearl.sharedMaterial;
        _controller = view.GetComponent<Animator>().runtimeAnimatorController;
        var rig = view.GetComponentsInChildren<Transform>(true);
        _paths = rig.Select(t => Path(t, view.transform)).ToArray();
        _bones = skin.bones.Select(t => Path(t, view.transform)).ToArray();
        _scales = rig.Select(t => t.localScale).ToArray();
        Check(false);
    }

    private PathLookView View => _game.Resolve<PlayerView>().GetComponentsInChildren<PathLookView>(true).Single();
    private DervishEffectsView Wind => _game.InScene<DervishEffectsView>();
    internal SkinnedMeshRenderer Pearl => _game.Read<DervishEffectsView, SkinnedMeshRenderer>(Wind, "_outline");

    private static SkinnedMeshRenderer Skin(PathLookView view) =>
        view.GetComponentsInChildren<SkinnedMeshRenderer>(true).Single(r => r.name == "Dervish_Body");

    private static MeshFilter[] Fans(PathLookView view) =>
        view.GetComponentsInChildren<MeshFilter>(true).Where(f => f.name.StartsWith("WarFan.")).ToArray();

    private static string Path(Transform bone, Transform root) =>
        bone == root ? "" : Path(bone.parent, root) + "/" + bone.name;

    internal void Check(bool dressed)
    {
        var view = View;
        var skin = Skin(view);
        Assert.That(view.IsShimmering, Is.False);
        Assert.That(_game.Read<PathLookView, IList>(view, "_originals").Count, Is.EqualTo(dressed ? 3 : 0));
        CheckEquipment(dressed);
        Assert.That(skin.HasPropertyBlock(), Is.False);
        var pearl = Pearl;
        Assert.That(pearl.enabled, Is.False);
        Assert.That(pearl.sharedMesh, Is.SameAs(skin.sharedMesh));
        Assert.That(pearl.sharedMaterial, Is.SameAs(_pearl));
        Assert.That(pearl.bones, Is.EqualTo(skin.bones));
        Assert.That(pearl.rootBone, Is.SameAs(skin.rootBone));
        Assert.That(pearl.localBounds, Is.EqualTo(_bounds));
        var animator = view.GetComponent<Animator>();
        Assert.That(animator.runtimeAnimatorController, Is.SameAs(_controller));
        foreach (string layer in new[] { DervishAnimatorView.CastLayer, DervishAnimatorView.GlideLayer,
            DervishAnimatorView.FlinchLayer, DervishAnimatorView.DeathLayer })
            Assert.That(animator.GetLayerWeight(animator.GetLayerIndex(layer)), Is.Zero, layer);

        var fans = Fans(view);
        Assert.That(fans, Has.Length.EqualTo(2));
        foreach (var side in new[] { "_left", "_right" })
        {
            var fan = fans.Single(f => f.name == (side == "_left" ? "WarFan.l" : "WarFan.r"));
            var renderer = fan.GetComponent<MeshRenderer>();
            Assert.That(renderer.HasPropertyBlock(), Is.False);
            var tracker = _game.Read<DervishEffectsView, object>(Wind, side);
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
            Assert.That(tracker.GetType().GetField("_mesh", flags).GetValue(tracker), Is.SameAs(fan.sharedMesh));
            var tip = (Vector3)tracker.GetType().GetProperty("Tip", flags).GetValue(tracker);
            Assert.That(tip, Is.EqualTo(fan.transform.TransformPoint(Vector3.right * fan.sharedMesh.bounds.min.x)));
        }
    }

    // Purchases can happen during shimmer, a cast or a hit. Check the physical rig
    // independently of the transient property blocks and animation layer weights.
    internal void CheckEquipment(bool dressed)
    {
        var view = View;
        var skin = Skin(view);
        Assert.That(view.Look, Is.SameAs(dressed ? _look : null));
        Assert.That(_game.Read<PathLookView, IList>(view, "_props"), Is.Empty);
        var rig = view.GetComponentsInChildren<Transform>(true);
        Assert.That(rig.Select(t => Path(t, view.transform)), Is.EqualTo(_paths));
        Assert.That(rig.Select(t => t.localScale), Is.EqualTo(_scales));
        Assert.That(skin.bones.Select(t => Path(t, view.transform)), Is.EqualTo(_bones));
        Assert.That(skin.sharedMesh, Is.SameAs(dressed ? _look.Materials[0].Mesh : _body));
        Assert.That(skin.sharedMaterials, Is.EqualTo(new[] { dressed ? _look.Materials[0].Material : _paint }));
        Assert.That(skin.localBounds, Is.EqualTo(_bounds));
        var fans = Fans(view);
        Assert.That(fans, Has.Length.EqualTo(2));
        foreach (var side in new[] { "_left", "_right" })
        {
            var fan = fans.Single(f => f.name == (side == "_left" ? "WarFan.l" : "WarFan.r"));
            var swap = _look.Materials.Single(m => m.Renderer == fan.name);
            var renderer = fan.GetComponent<MeshRenderer>();
            Assert.That(fan.sharedMesh, Is.SameAs(dressed ? swap.Mesh : _fan));
            Assert.That(renderer.sharedMaterials, Is.EqualTo(new[] { dressed ? swap.Material : _metal }));
        }
    }

    internal void CheckLiveChoice()
    {
        var view = View;
        Assert.That(view.IsShimmering, Is.False);
        var renderers = view.GetComponentsInChildren<Renderer>(true).Where(r => r.name != "Glide Pearl").ToArray();
        Assert.That(_game.Read<PathLookView, IList>(view, "_originals").Count, Is.EqualTo(renderers.Length));
        var block = new MaterialPropertyBlock();
        foreach (var renderer in renderers)
        {
            renderer.GetPropertyBlock(block);
            Assert.That(block.HasColor("_BaseColor"), Is.False, renderer.name);
        }
        CheckEquipment(true);
    }
}
