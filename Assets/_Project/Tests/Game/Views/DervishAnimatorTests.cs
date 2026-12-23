using System.Linq;
using NUnit.Framework;
using Soulvail.Core.Events;
using Soulvail.Core.Run;
using Soulvail.Game.Adapters;
using Soulvail.Game.Views;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using V3 = System.Numerics.Vector3;

namespace Soulvail.Tests.Game.Views;

[TestFixture]
public sealed class DervishAnimatorTests
{
    private const float Speed = 3.1f;
    private const string Prefab = "Assets/_Project/Prefabs/Characters/Dervish.prefab";
    private PlayerView _player;
    private Animator _animator;
    private DervishAnimatorView _view;
    private DomainEventHub _hub;
    private int _upper;

    [SetUp]
    public void SetUp()
    {
        _player = new GameObject("Dervish footwork").AddComponent<PlayerView>();
        _player.Teleport(Vector3.zero);
        var body = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Prefab), _player.transform);
        _animator = body.GetComponent<Animator>();
        _view = body.GetComponent<DervishAnimatorView>();
        _hub = new DomainEventHub();
        _view.Construct(_hub, _player, null);
        _animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        _animator.Rebind();
        _animator.Update(0f);
        _upper = _animator.GetLayerIndex(DervishAnimatorView.UpperBodyLayer);
        Assert.That(_upper, Is.GreaterThan(0));
    }

    [TearDown]
    public void TearDown()
    {
        Object.DestroyImmediate(_player.gameObject);
        _hub.Dispose();
    }

    [Test]
    public void GenericTakes_BindToTheApprovedHierarchyWithoutEventsOrIK()
    {
        var controller = (AnimatorController)_animator.runtimeAnimatorController;
        Assert.That(_animator.applyRootMotion, Is.False);
        Assert.That(_animator.isHuman, Is.False);
        foreach (var layer in controller.layers)
        {
            Assert.That(layer.iKPass, Is.False);
            Assert.That(layer.stateMachine.defaultState.iKOnFeet, Is.False);
        }
        var cuts = controller.layers.Single(l => l.name == DervishAnimatorView.CastLayer)
            .stateMachine.states.Single(s => s.state.name == "Thousand Cuts").state;
        Assert.That(cuts.motion, Is.EqualTo(AssetDatabase.LoadAssetAtPath<AnimationClip>(
            "Assets/_Project/Animation/Clips/A_ThousandCuts.fbx")));
        Assert.That(cuts.motion.name, Is.EqualTo("Thousand Cuts"));
        Assert.That(controller.animationClips.Distinct().Count(), Is.EqualTo(31));
        Assert.That(controller.layers.Length, Is.EqualTo(7));
        Assert.That(controller.layers[3].avatarMask.name, Is.EqualTo("AM_DervishStrike"));
        Assert.That(controller.layers[5].avatarMask.name, Is.EqualTo("AM_DervishFlinch"));
        var strikes = controller.layers.Single(l => l.name == DervishAnimatorView.StrikeLayer);
        var actions = strikes.stateMachine.states.Select(s => s.state).ToArray();
        Assert.That(actions.Select(s => s.name), Is.EquivalentTo(new[]
            { "Right Slash", "Left Slash", "Twin Slash A", "Twin Slash B", "Trance Opening", "Grand Finale" }));
        var glide = controller.layers.Single(l => l.name == DervishAnimatorView.GlideLayer);
        var cast = controller.layers.Single(l => l.name == DervishAnimatorView.CastLayer);
        var flinch = controller.layers.Single(l => l.name == DervishAnimatorView.FlinchLayer);
        var death = controller.layers.Single(l => l.name == DervishAnimatorView.DeathLayer);
        Assert.That(flinch.blendingMode, Is.EqualTo(AnimatorLayerBlendingMode.Additive));
        Assert.That(death.avatarMask, Is.Null);
        var wings = glide.stateMachine.defaultState;
        var tree = (BlendTree)wings.motion;
        Assert.That(tree.children.Select(c => c.motion.name), Is.EquivalentTo(new[]
            { "Wind Glide", "Glide Left", "Glide Right", "Glide Back" }));
        Assert.That(wings.timeParameterActive, Is.True);
        Assert.That(wings.timeParameter, Is.EqualTo("Wind Glide Time"));
        Assert.That(cast.avatarMask, Is.EqualTo(strikes.avatarMask));
        Assert.That(cast.stateMachine.defaultState.name, Is.EqualTo("Crosswind"));
        var singles = actions.Append(cast.stateMachine.defaultState).Append(flinch.stateMachine.defaultState)
            .Append(death.stateMachine.defaultState).ToArray();
        foreach (var action in singles)
        {
            Assert.That(action.motion.name, Is.EqualTo(action.name));
            Assert.That(action.iKOnFeet, Is.False);
            Assert.That(action.timeParameterActive, Is.True);
            Assert.That(action.timeParameter, Is.EqualTo(action.name + " Time"));
        }
        foreach (AnimationClip clip in controller.animationClips.Distinct())
        {
            float frames = clip.name switch
            {
                "Flinch" => 15,
                "Death" => 108,
                "Crosswind" => 30,
                "Thousand Cuts" => 25,
                "Peaceful Idle" => 192,
                "Combat Idle" => 144,
                _ when clip.name.Contains("Glide") => 30,
                _ when clip.name.StartsWith("Run") => 36,
                _ => 60,
            };
            Assert.That(clip.length * 60, Is.EqualTo(frames).Within(0.001f));
            Assert.That(clip.frameRate, Is.EqualTo(60));
            if (clip == cuts.motion)
            {
                var curves = AnimationUtility.GetCurveBindings(clip);
                TestContext.WriteLine($"Thousand Cuts bindings={curves.Length}");
                var mask = cast.avatarMask;
                for (int i = 0; i < mask.transformCount; i++)
                {
                    if (!mask.GetTransformActive(i))
                        continue;
                    string path = mask.GetTransformPath(i);
                    Assert.That(curves.Count(c => c.path == path && c.propertyName.StartsWith("m_LocalRotation.")),
                        Is.EqualTo(4), path);
                }
            }
            else if (!clip.name.Contains("Glide") && clip.name != "Flinch" && clip.name != "Death")
                Assert.That(AnimationUtility.GetCurveBindings(clip).Length, Is.EqualTo(401));
            Assert.That(clip.events, Is.Empty, clip.name);
            bool oneShot = clip == cuts.motion || singles.Any(a => a.motion == clip) || tree.children.Any(c => c.motion == clip);
            Assert.That(clip.isLooping, Is.EqualTo(!oneShot), clip.name);
            foreach (string path in AnimationUtility.GetCurveBindings(clip).Select(b => b.path).Distinct())
            {
                if (path.Length > 0)
                    Assert.That(_view.transform.Find(path), Is.Not.Null, path);
            }
        }
    }

    [Test]
    public void DirectHpLoss_RecoilsAboveTheStrideAndGivesBackEveryBone()
    {
        var control = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Prefab), _player.transform);
        using var events = new DomainEventHub();
        var view = control.GetComponent<DervishAnimatorView>();
        var animator = control.GetComponent<Animator>();
        view.Construct(events, _player, null);
        animator.cullingMode = _animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        animator.Rebind();
        animator.Update(0f);
        var expected = control.GetComponentsInChildren<Transform>().ToDictionary(t => t.name);
        var actual = _view.GetComponentsInChildren<Transform>().Where(t => t != _view.transform).ToArray();
        Target(1);
        events.Publish(new TargetChanged(1, false, false, -1));
        float head = 0f, chest = 0f, hair = 0f, sash = 0f;
        for (int i = 0; i < 80; i++)
        {
            Move(Vector3.right * Speed, Vector3.forward);
            if (i == 25)
                _hub.Publish(new PlayerDamaged(2f, 4f, 0.96f, 0f, false));
            const float dt = 1f / 60f;
            view.Step(dt);
            animator.Update(dt);
            _view.Step(dt);
            _animator.Update(dt);
            foreach (Transform bone in actual)
            {
                float delta = Quaternion.Angle(bone.localRotation, expected[bone.name].localRotation);
                if (i < 25 || i >= 40)
                    Assert.That(delta, Is.LessThan(0.1f), $"{bone.name} frame {i}");
                else if (bone.name == "head")
                    head = Mathf.Max(head, delta);
                else if (bone.name == "chest")
                    chest = Mathf.Max(chest, delta);
                else if (bone.name.StartsWith("Ponytail"))
                    hair = Mathf.Max(hair, delta);
                else if (bone.name.StartsWith("Longsash"))
                    sash = Mathf.Max(sash, delta);
                else if (!bone.name.Contains("ribbon"))
                    Assert.That(delta, Is.LessThan(0.1f), bone.name);
            }
        }
        Assert.That(head, Is.InRange(9f, 25f));
        Assert.That(chest, Is.InRange(7f, 15f));
        Assert.That(hair, Is.GreaterThan(4f));
        Assert.That(sash, Is.GreaterThan(4f));
    }

    [Test]
    public void Death_BothOpenEdgesMeetTheFloorBeforeTheFallAndStayInHand()
    {
        var fans = new[] { Bone("WarFan.l"), Bone("WarFan.r") };
        var blades = fans.Select(f => f.GetComponentInChildren<MeshFilter>()).ToArray();
        var vertices = blades.Select(b => b.sharedMesh.vertices).ToArray();
        _hub.Publish(new PlayerDied(0f));
        _hub.Publish(new RunEnded(0f));
        for (int frame = 1; frame <= 120; frame++)
        {
            Advance(1f / 60f);
            for (int i = 0; i < fans.Length; i++)
            {
                Assert.That(fans[i].localPosition.sqrMagnitude, Is.LessThan(0.000001f));
                float tip = vertices[i].Min(v => blades[i].transform.TransformPoint(v).y);
                Assert.That(tip, Is.GreaterThan(-0.005f), $"fan {i}, frame {frame}");
                if (frame >= 60)
                    Assert.That(tip, Is.LessThan(0.01f), $"fan {i}, frame {frame}");
            }
        }
    }

    [Test]
    public void StrikeMask_AddsOnlyTheFreeSashToTheGuard()
    {
        var layers = ((AnimatorController)_animator.runtimeAnimatorController).layers;
        var mask = layers.Single(l => l.name == DervishAnimatorView.StrikeLayer).avatarMask;
        var guard = layers[_upper].avatarMask;
        Assert.That(mask.transformCount, Is.EqualTo(guard.transformCount));
        for (int i = 0; i < mask.transformCount; i++)
        {
            string path = guard.GetTransformPath(i);
            Assert.That(mask.GetTransformPath(i), Is.EqualTo(path));
            Assert.That(mask.GetTransformActive(i), Is.EqualTo(guard.GetTransformActive(i) || path.Contains("/Longsash")), path);
        }
    }

    [Test]
    public void Mask_OnlySpineAndDescendantsIncludingBothSlots()
    {
        var controller = (AnimatorController)_animator.runtimeAnimatorController;
        AvatarMask mask = controller.layers[_upper].avatarMask;
        var paths = Enumerable.Range(0, mask.transformCount).ToDictionary(mask.GetTransformPath, mask.GetTransformActive);
        Transform spine = Bone("spine");
        foreach (Transform bone in Bone("Rig_Medium").GetComponentsInChildren<Transform>())
        {
            if (bone.name.StartsWith("WarFan."))
                continue;

            string path = AnimationUtility.CalculateTransformPath(bone, _view.transform);
            Assert.That(paths[path], Is.EqualTo(bone.IsChildOf(spine)), path);
        }
    }

    [TestCase(0, "Running_A", 1)]
    [TestCase(180, "Running_A", -1)]
    [TestCase(90, "Running_Strafe_Right", 1)]
    [TestCase(-90, "Running_Strafe_Left", 1)]
    [TestCase(45, "Run Forward Right", 1)]
    [TestCase(-45, "Run Forward Left", 1)]
    [TestCase(135, "Run Back Right", 1)]
    [TestCase(-135, "Run Back Left", 1)]
    [TestCase(22.5f, "Run Bearing 0225", 1)]
    [TestCase(67.5f, "Run Bearing 0675", 1)]
    [TestCase(112.5f, "Run Bearing 1125", 1)]
    [TestCase(157.5f, "Run Bearing 1575", 1)]
    [TestCase(202.5f, "Run Bearing 2025", 1)]
    [TestCase(247.5f, "Run Bearing 2475", 1)]
    [TestCase(292.5f, "Run Bearing 2925", 1)]
    [TestCase(337.5f, "Run Bearing 3375", 1)]
    public void LocalStride_AlternatesPlantedFeetAtHeroSpeed(float yaw, string name, int playback)
    {
        // Face +X so that world velocity and controller inputs differ.
        Vector3 velocity = Quaternion.Euler(0, 90 + yaw, 0) * Vector3.forward * Speed;
        Move(velocity, Vector3.right);
        Target(3);
        Advance(0.2f);
        var direction = new Vector2(_animator.GetFloat("MoveX"), _animator.GetFloat("MoveZ"));
        var tree = (BlendTree)((AnimatorController)_animator.runtimeAnimatorController).layers[0].stateMachine.defaultState.motion;
        var child = tree.children.Single(c => Vector2.Distance(c.position, direction) < 0.001f);
        Assert.That(child.motion.name, Is.EqualTo(name));
        Assert.That(child.timeScale, Is.EqualTo(playback));

        // Measure the actual controller, including reverse playback and the upper layer.
        // Over the middle of support the ankle stays level and cancels capsule travel.
        float cycle = _animator.GetCurrentAnimatorStateInfo(0).length;
        Assert.That(cycle * Speed, Is.EqualTo(1.71072f).Within(0.001f));
        foreach (string side in new[] { ".l", ".r" })
        {
            Transform foot = Bone("foot" + side);
            _animator.Play("Base Layer.Locomotion", 0, side == ".l" ? 0.95f : 0.45f);
            _animator.Update(0f);
            Vector3 start = foot.position;
            Assert.That(start.y - _player.transform.position.y, Is.EqualTo(0.13050f).Within(0.002f));
            float dt = cycle * 0.1f;
            Advance(dt);
            Assert.That((foot.position - start + velocity * dt).magnitude, Is.LessThan(0.006f), side);
        }
    }

    [Test]
    public void Running_BootsStaySeparateAndClearTheFloorThroughTurns()
    {
        Transform left = Bone("foot.l");
        Transform right = Bone("foot.r");
        var skin = _view.GetComponentInChildren<SkinnedMeshRenderer>();
        var bones = skin.bones;
        var weights = skin.sharedMesh.boneWeights;
        int[] boots = Enumerable.Range(0, weights.Length)
            .Where(i => bones[weights[i].boneIndex0].name.StartsWith("foot.") ||
                bones[weights[i].boneIndex0].name.StartsWith("toes.")).ToArray();
        int[] leftBoot = boots.Where(i => bones[weights[i].boneIndex0].name.EndsWith(".l")).ToArray();
        int[] rightBoot = boots.Except(leftBoot).ToArray();
        var mesh = new Mesh();
        float floor = float.MaxValue;
        float gap = float.MaxValue;
        try
        {
            // One cycle on each bearing, then turn at the motor's 720 degrees/s limit.
            for (int i = 0; i < 8 * 36 + 60; i++)
            {
                bool turning = i >= 8 * 36;
                float angle = turning ? (i - 8 * 36) * 12f : i / 36 * 45f;
                Move(Quaternion.Euler(0, angle, 0) * Vector3.forward * Speed, Vector3.forward);
                Advance(turning ? 1f / 60f : 1.71072f / Speed / 36f);
                if (i < 36)
                    Assert.That(right.position.x - left.position.x, Is.EqualTo(0.16632f).Within(0.003f));

                skin.BakeMesh(mesh, false);
                Vector3[] points = mesh.vertices;
                foreach (int j in boots)
                {
                    points[j] = skin.transform.TransformPoint(points[j]) - _player.Position;
                    floor = Mathf.Min(floor, points[j].y);
                }
                gap = Mathf.Min(gap, rightBoot.Min(j => points[j].x) - leftBoot.Max(j => points[j].x));
            }
            TestContext.WriteLine($"Minimum sole height {floor:F5} m, boot gap {gap:F5} m");
            Assert.That(floor, Is.GreaterThanOrEqualTo(0f));
            Assert.That(gap, Is.Positive);
        }
        finally
        {
            Object.DestroyImmediate(mesh);
        }
    }

    [Test]
    public void Idle_BreathesAndLowersTheHipsIntoAnAsymmetricGuard()
    {
        Transform hips = Bone("hips");
        Transform left = Bone("handslot.l");
        Transform right = Bone("handslot.r");
        float standing = hips.position.y;
        Vector3 chest = Bone("chest").position;
        Assert.That(left.position.y, Is.LessThan(0.62f));
        Assert.That(right.position.y, Is.LessThan(0.62f));
        Advance(0.8f);
        Assert.That(Mathf.Abs(hips.position.x), Is.GreaterThan(0.015f));
        Assert.That(Vector3.Distance(Bone("chest").position, chest), Is.GreaterThan(0.01f));

        Target(0);
        Advance(0.25f);
        Assert.That(hips.position.y, Is.LessThan(standing - 0.03f));
        Assert.That(right.position.y, Is.GreaterThan(Bone("head").position.y - 0.12f));
        Assert.That(left.position.y, Is.LessThan(right.position.y - 0.2f));
        Target(-1);
        Advance(0.3f);
        Assert.That(right.position.y, Is.LessThan(0.62f));
    }

    [Test]
    public void MovingTargetChange_RaisesBothFansWithoutRestartingOrOverridingTheStride()
    {
        Move(Vector3.left * Speed, Vector3.forward);
        Advance(0.25f);
        Transform left = Bone("handslot.l");
        Transform right = Bone("handslot.r");
        Transform hips = Bone("hips");
        Vector3 lowLeft = left.position - hips.position;
        Vector3 lowRight = right.position - hips.position;
        Assert.That(Mathf.Max(lowLeft.z, lowRight.z), Is.LessThan(-0.08f));

        float phase = _animator.GetCurrentAnimatorStateInfo(0).normalizedTime;
        Target(4);
        Advance(0.09f);
        Assert.That(_animator.GetLayerWeight(_upper), Is.InRange(0.4f, 0.6f));
        float halfRaised = right.position.y - hips.position.y;
        Target(7);
        Advance(0.1f);
        Assert.That(_animator.GetLayerWeight(_upper), Is.EqualTo(1f));
        Assert.That(left.position.y - hips.position.y, Is.GreaterThan(lowLeft.y + 0.05f));
        Assert.That(halfRaised, Is.InRange(lowRight.y + 0.05f, right.position.y - hips.position.y - 0.05f));
        Assert.That(_animator.GetCurrentAnimatorStateInfo(0).normalizedTime, Is.GreaterThan(phase + 0.3f));

        Transform foot = Bone("foot.l");
        Vector3 planted = foot.position;
        _animator.SetLayerWeight(_upper, 0f);
        _animator.Update(0f);
        Assert.That(Vector3.Distance(foot.position, planted), Is.LessThan(0.001f));
        Assert.That(right.position.y - hips.position.y, Is.LessThan(halfRaised));
        _hub.Publish(new StageCleared(1, V3.Zero, default));
        Advance(0.3f);
        Assert.That(_animator.GetLayerWeight(_upper), Is.Zero);
    }

    [Test]
    public void TurnAtCoreLimit_KeepsTheRootStillAndBothGripsContinuousAtRunPitch()
    {
        Transform root = Bone("root");
        Transform[] slots = { Bone("handslot.l"), Bone("handslot.r") };
        Transform[] fans = { Bone("WarFan.l"), Bone("WarFan.r") };
        Quaternion camera = Quaternion.Inverse(Quaternion.Euler(57f, 0f, 0f));
        var previous = new Vector2[2];
        Target(2);
        for (int i = 0; i <= 30; i++)
        {
            Move(Vector3.forward * Speed, Quaternion.Euler(0f, i * 12f, 0f) * Vector3.forward);
            Advance(1f / 60f);
            Vector3 origin = _player.transform.position;
            Assert.That(Vector3.Distance(root.position, origin), Is.LessThan(0.001f));
            Assert.That(Quaternion.Angle(_view.transform.localRotation, Quaternion.identity), Is.LessThan(0.01f));
            for (int hand = 0; hand < slots.Length; hand++)
            {
                Assert.That(fans[hand].parent, Is.EqualTo(slots[hand]));
                Assert.That(Vector3.Distance(fans[hand].position, slots[hand].position), Is.LessThan(0.001f));
                Vector2 projected = camera * (fans[hand].position - origin);
                if (i > 0)
                    Assert.That(Vector2.Distance(projected, previous[hand]), Is.LessThan(0.224f), $"frame {i}");
                previous[hand] = projected;
            }
        }
    }

    [TestCase(BladeGesture.Fan, 1)]
    [TestCase(BladeGesture.Fan, 2)]
    [TestCase(BladeGesture.Fan, 3)]
    [TestCase(BladeGesture.Fan, 4)]
    [TestCase(BladeGesture.Summon, 1)]
    [TestCase(BladeGesture.Summon, 2)]
    [TestCase(BladeGesture.Summon, 3)]
    [TestCase(BladeGesture.Cuts, 1)]
    [TestCase(BladeGesture.Cuts, 2)]
    [TestCase(BladeGesture.Cuts, 3)]
    public void BladeActions_PreserveSupportAtAllHeadings(BladeGesture gesture, int rank)
    {
        bool fan = gesture == BladeGesture.Fan;
        bool cuts = gesture == BladeGesture.Cuts;
        _view.GetComponent<PathLookView>().Apply(AssetDatabase.LoadAssetAtPath<Soulvail.Game.Authoring.PathLook>(
            "Assets/_Project/Data/Paths/BladedancerLook.asset"), false);
        int layer = _animator.GetLayerIndex(DervishAnimatorView.CastLayer);
        _animator.Play(cuts ? "Crosswind.Thousand Cuts" : fan ? "Crosswind.Crosswind" : "Crosswind.Dancing Blades", layer);
        _animator.SetLayerWeight(layer, 1f);
        var feet = new[] { Bone("foot.l"), Bone("foot.r") };
        float drift = 0f, trackError = 0f;
        int sample = rank;
        void Step(Vector3 direction, float speed, float dt)
        {
            Move(direction * speed, Vector3.forward);
            _player.transform.position = Vector3.zero;
            float t = sample++ % 38 / 37f;
            _animator.SetFloat("Crosswind Time", cuts ? 19f / 25f * t : fan ? 22f / 30f * t : Mathf.SmoothStep(0.54f, 0.13f, t));
            Advance(dt);
        }

        foreach (float speed in new[] { 3.1f, 3.41f })
        {
            float cycle = 1.71072f / speed;
            for (int heading = 0; heading < 128; heading++)
            {
                var direction = Quaternion.Euler(0, heading * 360f / 128, 0) * Vector3.forward;
                Target(heading % 16 < 8 ? 2 : -1);
                Step(direction, speed, 0.31f);
                if (heading % 4 == 0)
                {
                    _animator.Play("Base Layer.Locomotion", 0, 0);
                    for (int i = 0; i <= 72; i++)
                    {
                        Step(direction, speed, i == 0 ? 0f : cycle / 72);
                        if (heading == 0)
                            trackError = Mathf.Max(trackError, Mathf.Abs(feet[1].position.x - feet[0].position.x - 0.16632f));
                    }
                }
                for (int foot = 0; foot < 2; foot++)
                {
                    _animator.Play("Base Layer.Locomotion", 0, foot == 0 ? 0.95f : 0.45f);
                    _animator.Update(0f);
                    Vector3 start = feet[foot].position;
                    for (int i = 1; i <= 20; i++)
                    {
                        Step(direction, speed, cycle * 0.005f);
                        Vector3 travel = direction * (speed * cycle * 0.005f * i);
                        drift = Mathf.Max(drift, (feet[foot].position - start + travel).magnitude);
                    }
                }
            }
        }
        for (int i = 0; i < 60; i++)
            Step(Quaternion.Euler(0, i * 12f, 0) * Vector3.forward, Speed, 1f / 60f);
        TestContext.WriteLine($"gesture={gesture} rank={rank} drift={drift:R} trackError={trackError:R}");
        Assert.That(drift, Is.LessThan(0.006f));
        Assert.That(trackError, Is.LessThan(0.003f));
    }

    private Transform Bone(string name) => _view.GetComponentsInChildren<Transform>().Single(t => t.name == name);

    private void Target(int id) => _hub.Publish(new TargetChanged(id, false, false, -1));

    private void Move(Vector3 velocity, Vector3 facing) => _player.Apply(new PlayerMoveIntent(
        new V3(velocity.x, 0f, velocity.z), new V3(facing.x, 0f, facing.z)), 1f / 60f);

    private void Advance(float dt)
    {
        _view.Step(dt);
        _animator.Update(0f);
        _animator.Update(dt);
    }
}
