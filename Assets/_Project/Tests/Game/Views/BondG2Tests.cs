using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Soulvail.Core.Content;
using Soulvail.Game.Authoring;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Soulvail.Tests.Game.Views;

public sealed class BondG2Tests
{
    private const string Root = "Assets/_Project/";
    private const string Clips = Root + "Animation/Clips/SoulBond/";
    private const string Guardian = Root + "Art/Pets/Guardian.fbx";
    private HoundFormDefinition _forms;
    private readonly List<GameObject> _instances = new();

    [SetUp]
    public void Load()
    {
        _forms = AssetDatabase.LoadAssetAtPath<HoundFormDefinition>(Root + "Data/Paths/SoulBondForms.asset");
        Assert.That(_forms, Is.Not.Null);
        Assert.That(_forms.TryResolve(new ContentId("pet.hound"), out _), Is.False);
    }

    [TearDown]
    public void Release()
    {
        foreach (var instance in _instances)
            Object.DestroyImmediate(instance);
        _instances.Clear();
    }

    private HoundFormDefinition.Form Form(string role)
    {
        Assert.That(_forms.TryResolve(new ContentId("hound." + role.ToLowerInvariant()), out var form), Is.True);
        return form;
    }

    private Animator Spawn(string role)
    {
        var prefab = role == "Rider" ? _forms.RiderPrefab : Form(role).Prefab;
        var animator = Object.Instantiate(prefab);
        _instances.Add(animator.gameObject);
        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        animator.Update(0f);
        return animator;
    }

    [TestCase("Wild", 41)]
    [TestCase("Dire", 56)]
    [TestCase("Fenrir", 79)]
    [TestCase("Rider", 21)]
    public void EveryState_ResolvesToItsSourceAndFitsTheAnimatedBounds(string role, int count)
    {
        var animator = Spawn(role);
        Assert.That(animator.avatar.isValid && !animator.avatar.isHuman && !animator.applyRootMotion, Is.True);
        string source = role switch
        {
            "Wild" => Guardian,
            "Rider" => Clips + "Rider.fbx",
            _ => Root + "Art/Pets/Evolution/" + role + ".fbx"
        };
        Assert.That(AssetDatabase.GetAssetPath(animator.avatar), Is.EqualTo(source));
        Assert.That(animator.transform.localScale, Is.EqualTo(Vector3.one));
        var controller = (AnimatorController)animator.runtimeAnimatorController;
        Assert.That(controller.name, Is.EqualTo("AC_Bond" + role));
        var machine = controller.layers.Single().stateMachine;
        Assert.That(machine.defaultState.name, Is.EqualTo(role == "Rider" ? "RideIdle" : "Idle"));
        Assert.That(machine.states.Length, Is.EqualTo(count));
        var expected = new Dictionary<string, AnimationClip>();
        void Include(string path, string prefix)
        {
            foreach (var clip in AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>())
            {
                if (clip.name.StartsWith("__"))
                    continue;
                string name = clip.name.Split('.').Last();
                if (name is "HeavyBite" or "Victory" or "Mourning")
                    continue;
                expected.Add(prefix + name, clip);
                if (prefix == "" && name is "Bite" or "BiteLeft" or "BiteRight")
                    expected.Add(name.Replace("Bite", "Prepare"), clip);
            }
        }
        if (role == "Wild")
            Include(Guardian, "");
        if (role != "Rider")
            Include(Clips + "Actions_" + role + ".fbx", "");
        if (role == "Fenrir")
            Include(Clips + "Mount.fbx", "Ride");
        if (role == "Rider")
            Include(Clips + "Rider.fbx", "Ride");
        Assert.That(machine.states.Select(s => s.state.name), Is.EquivalentTo(expected.Keys));
        var skins = animator.GetComponentsInChildren<SkinnedMeshRenderer>();
        Assert.That(skins.Length, Is.EqualTo(role == "Rider" ? 7 : 1));
        foreach (var skin in skins)
        {
            Assert.That(skin.sharedMaterials.Length, Is.EqualTo(skin.sharedMesh.subMeshCount));
            string paint = role switch { "Wild" => "M_Hound", "Rider" => "M_Beastmaster", _ => "M_Bond" };
            Assert.That(skin.sharedMaterials.All(m => m && m.name == paint), Is.True, skin.name);
        }
        var mesh = new Mesh();
        var points = new List<Vector3>();
        try
        {
            foreach (var child in machine.states)
            {
                var state = child.state;
                string name = state.name;
                Assert.That(state.motion == expected[name], Is.True, name);
                Assert.That(state.transitions, Is.Empty);
                if (name.StartsWith("Prepare"))
                {
                    Assert.That(state.timeParameterActive && state.timeParameter == "Preparation", Is.True);
                    animator.SetFloat("Preparation", 0.2f);
                }
                else
                    Assert.That(state.speedParameterActive && state.speedParameter == "Rate", Is.True);
                foreach (float phase in new[] { 0f, 0.25f, 0.5f, 0.75f, 1f })
                {
                    Play(animator, name, phase);
                    Assert.That(animator.transform.localPosition, Is.EqualTo(Vector3.zero));
                    Assert.That(Quaternion.Angle(Quaternion.identity, animator.transform.localRotation), Is.LessThan(0.01f));
                    foreach (var skin in skins)
                    {
                        Assert.That(skin.sharedMaterial && skin.rootBone && skin.sharedMesh, Is.True);
                        skin.BakeMesh(mesh, true);
                        mesh.GetVertices(points);
                        var matrix = skin.rootBone.worldToLocalMatrix * skin.transform.localToWorldMatrix;
                        var bounds = skin.localBounds;
                        Assert.That(points.All(v => bounds.Contains(matrix.MultiplyPoint3x4(v))), Is.True, role + name);
                    }
                }
            }
        }
        finally { Object.DestroyImmediate(mesh); }
    }

    [TestCase("Wild", 1.8f, 2.7f)]
    [TestCase("Dire", 1.84f, 2.65f)]
    [TestCase("Fenrir", 1.84f, 2.65f)]
    public void AnchorsAndGaits_SurviveRebinding(string role, float walk, float trot)
    {
        var form = Form(role);
        var animator = Spawn(role);
        Assert.That(new[] { form.WalkSpeed, form.TrotSpeed, form.RunSpeed }, Is.EqualTo(new[] { walk, trot, 4f }));
        var spine = animator.transform.Find(form.Spine);
        Assert.That(spine.name, Is.EqualTo("Spine"));
        foreach (var path in new[] { form.Collar, form.ChestArmor, form.BackArmor, form.Saddle, form.Rider })
            Assert.That(animator.transform.Find(path).IsChildOf(spine), Is.True);
        var tack = animator.transform.Find(form.Saddle + "/Tack");
        Assert.That(tack != null, Is.EqualTo(role == "Fenrir"));
        if (tack)
        {
            Assert.That(tack.gameObject.activeSelf, Is.False);
            Assert.That(tack.localPosition, Is.EqualTo(Vector3.zero));
            Assert.That(Quaternion.Angle(tack.localRotation, Quaternion.Euler(90, 0, 0)), Is.LessThan(0.01f));
        }
        var paw = animator.GetComponentsInChildren<Transform>().Single(t => t.name == "PawF.L");
        var start = paw.position;
        Play(animator, "Run", 0.5f);
        Assert.That(Vector3.Distance(start, paw.position), Is.GreaterThan(0.02f));
        animator.Rebind();
        animator.Update(0f);
        Assert.That(animator.GetCurrentAnimatorStateInfo(0).IsName("Idle"), Is.True);
        Assert.That(Vector3.Distance(start, paw.position), Is.LessThan(0.001f));
    }

    private void Play(Animator animator, string name, float phase)
    {
        animator.Play(name, 0, phase);
        animator.Update(0f);
        Assert.That(animator.GetCurrentAnimatorStateInfo(0).IsName(name), Is.True, name);
    }

    [TestCase("Wild")]
    [TestCase("Dire")]
    [TestCase("Fenrir")]
    public void Interruptions_ReachTheRequestedPoseOnThisTick(string role)
    {
        var animator = Spawn(role);
        var routes = new List<(string From, string To)>
        {
            ("Idle", "Walk"), ("Walk", "Trot"), ("Trot", "Run"), ("Run", "Trot"),
            ("Run", "Stop"), ("Stop", "Idle"), ("Idle", "Pivot"), ("Pivot", "Run"),
            ("Run", "Bite"), ("Bite", "Hit"), ("Hit", "Fall"), ("Fall", "Downed"),
            ("Fall", "GetUp"), ("GetUp", "Run"), ("Pounce", "Land"), ("Land", "Bite"),
            ("Maul3", "Emergency"), ("Maul4", "Emergency"), ("Challenge", "Emergency")
        };
        foreach (var clip in animator.runtimeAnimatorController.animationClips)
            if (clip.name.Contains("To"))
                routes.Add((clip.name.Split('.').Last(), "Emergency"));

        foreach (float dt in new[] { 1f / 30, 1f / 60, 0.1f })
        {
            for (int q = 0; q < 4; q++)
            {
                foreach (var (from, to) in routes)
                {
                    Play(animator, from, q / 4f);
                    animator.Update(dt);
                    Play(animator, to, to == "Bite" ? 0.3f : 0f);
                    var state = animator.GetCurrentAnimatorStateInfo(0);
                    float frame = state.normalizedTime * state.length * 60;
                    Assert.That(frame, Is.EqualTo(to == "Bite" ? 9f : 0f).Within(0.01f), from + " -> " + to);
                    Assert.That(animator.GetCurrentAnimatorClipInfo(0).Single().clip.events, Is.Empty);
                }
                if (role == "Wild")
                    continue;
                foreach (string speed in new[] { "40", "56", "27" })
                {
                    Play(animator, speed == "27" ? "Trot" : "Run", q / 4f);
                    Play(animator, speed == "40" && q == 0 ? "Stop" : $"Brake{speed}Q{q}", 0);
                    animator.Update(dt);
                    Assert.That(animator.GetCurrentAnimatorStateInfo(0).normalizedTime * 44, Is.EqualTo(dt * 60).Within(0.01f));
                }
            }
        }
    }

    [TestCase(30)]
    [TestCase(60)]
    public void RideCuts_ShareOnePhaseIncludingHitchesAndPauses(int hz)
    {
        var mount = Spawn("Fenrir");
        var rider = Spawn("Rider");
        var states = ((AnimatorController)rider.runtimeAnimatorController).layers[0].stateMachine.states;
        Assert.That(states.Length, Is.EqualTo(21));
        foreach (var child in states)
        {
            var name = child.state.name;
            foreach (float rate in new[] { 0.8f, 1f, 1.25f })
            {
                mount.SetFloat("Rate", rate);
                rider.SetFloat("Rate", rate);
                for (int q = 0; q < 4; q++)
                {
                    Play(mount, name, q / 4f);
                    Play(rider, name, q / 4f);
                    float elapsed = 0;
                    foreach (float dt in new[] { 1f / hz, 0f, 0.1f, 1f / hz })
                    {
                        elapsed += dt;
                        mount.Update(dt);
                        rider.Update(dt);
                        var a = mount.GetCurrentAnimatorStateInfo(0);
                        var b = rider.GetCurrentAnimatorStateInfo(0);
                        float frames = child.state.motion.averageDuration * 60;
                        Assert.That((a.normalizedTime - b.normalizedTime) * frames, Is.EqualTo(0f).Within(0.01f), name);
                        Assert.That((a.normalizedTime - q / 4f) * frames, Is.EqualTo(elapsed * rate * 60).Within(0.02f), name);
                    }
                    string next = name == "RideMount" ? "RideCancelNear" : "RideCancelSeated";
                    Play(mount, next, 0);
                    Play(rider, next, 0);
                }
            }
        }
    }
}
