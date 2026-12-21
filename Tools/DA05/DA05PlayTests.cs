#if UNITY_EDITOR
using System.Collections;
using System.IO;
using NUnit.Framework;
using Soulvail.Core.Content;
using Soulvail.Core.Events;
using V3 = System.Numerics.Vector3;
using Soulvail.Core.Run;
using Soulvail.Game.Adapters;
using Soulvail.Game.Composition;
using Soulvail.Game.Presentation;
using Soulvail.Game.Views;
using Soulvail.Tests.PlayMode.Support;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using VContainer.Unity;

namespace Soulvail.Tests.PlayMode;

[PrebuildSetup(typeof(SaveShelter))]
[PostBuildCleanup(typeof(SaveShelter))]
public sealed class DA05PlayTests
{
    private float _scale;
    private string _dir;


    [UnitySetUp]
    public IEnumerator SetUp()
    {
        _scale=Time.timeScale;

        _dir=Path.Combine(System.Environment.GetEnvironmentVariable("DA05_OUT"),System.Environment.GetEnvironmentVariable("DA05_LABEL"));
        Directory.CreateDirectory(_dir);
        VContainerSettings.Instance.GetOrCreateRootLifetimeScopeInstance();
        yield return null;
    }

    [UnityTearDown]
    public IEnumerator Restore() => BootSmokeTests.RestoreMenu(_scale);

    [UnityTest]
    public IEnumerator Jungle() => Review("jungle");

    [UnityTest]
    public IEnumerator Sunscar() => Review("sunscar");

    private IEnumerator Review(string place)
    {
        var game=new AxeMasterCampaignDriver();
        yield return game.Boot(new ContentId("mode."+place),new ContentId("character.dervish"));
        yield return game.StartSeeded(1,17);
        yield return game.Until(()=>game.State.Time>=2.15f,"arrival");
        yield return null;
        game.Resolve<RunPause>().Pause(PauseReason.Menu);
        var player=game.Resolve<PlayerView>();
        var at=player.Position;
        var cam=Camera.main;
        var follow=cam.GetComponent<FollowCamera>();
        follow.enabled=false;
        follow.enabled=true;
        var original=player.GetComponentInChildren<DervishAnimatorView>();
        original.gameObject.SetActive(false);
        var ring=Object.Instantiate(game.Read<RunScope,TelegraphRingView>(game.InScene<RunScope>(),"_telegraphRingPrefab"));
        ring.OnSpawn();
        ring.Bind(at,1f,1f,true,Palette.Danger);
        ring.Step(.82f);
        foreach (int side in new[]{-1,1})
            game.Enemies.Spawn(new ContentId("enemy.frog"),at.ToNum()+System.Numerics.Vector3.UnitX*side*4.65f);
        GameObject Spawn(string path,float x)
        {
            var obj=Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/"+path+".prefab"),at+Vector3.right*x,Quaternion.Euler(0,180,0));
            foreach(var script in obj.GetComponentsInChildren<MonoBehaviour>()) script.enabled=false;
            foreach(var animator in obj.GetComponentsInChildren<Animator>())
            {
                animator.cullingMode=AnimatorCullingMode.AlwaysAnimate;
                animator.Update(0);
                animator.enabled=false;
            }
            return obj;
        }
        var a=Spawn("Player/Bodies/Ranger",-3);
        var b=Spawn("Characters/Beastmaster",3);
        var d=Spawn("Characters/Dervish",0);
        var driver=new GameObject("Review inputs").AddComponent<PlayerView>();
        driver.Teleport(at+Vector3.up*50);
        using var events=new DomainEventHub();
        var view=d.GetComponent<DervishAnimatorView>();
        view.Construct(events,driver,null);
        yield return null;
        Assert.That(cam.fieldOfView,Is.EqualTo(60).Within(.01f));
        Assert.That(cam.transform.eulerAngles.x,Is.EqualTo(57).Within(.01f));
        Assert.That(Vector3.Distance(at,cam.transform.position),Is.EqualTo(16).Within(.03f));
        foreach(int width in new[]{1280,2340,1920})
        {
            int height=width==1280?720:1080;
            var target=RenderTexture.GetTemporary(width,height,24);
            var shot=new Texture2D(width,height,TextureFormat.RGB24,false);
            var old=cam.targetTexture;
            var active=RenderTexture.active;
            try
            {
                cam.targetTexture=target;
                void Save(string key)
                {
                    cam.Render();
                    RenderTexture.active=target;
                    shot.ReadPixels(new Rect(0,0,width,height),0,0);
                    File.WriteAllBytes(Path.Combine(_dir,$"{place}-{width}-{key}.png"),shot.EncodeToPNG());
                    File.AppendAllText(Path.Combine(_dir,"frames.csv"),System.FormattableString.Invariant($"{place},{width},{height},{key},{Time.frameCount},{game.State.Time},{cam.fieldOfView},{cam.transform.position},{at}\n"));
                }
                d.SetActive(false);
                ring.gameObject.SetActive(false);
                yield return null;
                yield return null;
                Save("ground");
                ring.gameObject.SetActive(true);
                yield return null;
                yield return null;
                Save("danger");
                d.SetActive(true);
                var walk=d.GetComponent<Animator>();
                walk.enabled=true;
                walk.speed=0;
                walk.Rebind();
                for(int angle=0;angle<360;angle+=15)
                {
                    d.transform.rotation=Quaternion.Euler(0,180+angle,0);
                    float phase=angle/360f;
                    float weight=Mathf.SmoothStep(0,1,Mathf.Clamp01(Mathf.Min(phase*0.552f/.18f,(1-phase)*0.552f/.26f)));
                    walk.SetFloat("MoveX",0);
                    walk.SetFloat("MoveZ",1);
                    walk.SetFloat("MoveSpeed",.6f/.552f);
                    walk.SetFloat("Guard",weight);
                    walk.SetLayerWeight(1,weight);
                    walk.Play("Base Layer.Locomotion",0,phase);
                    walk.Play("Upper Body.Guard",1,phase*.552f/2.4f);
                    walk.Update(0);
                    // The resident drawer caches rigid props until the next render frame.
                    yield return null;
                    yield return null;
                    Save(angle.ToString());
                }
                if (width==1920)
                {
                    // The view consumes real PlayerView inputs while the lineup stays at fixed depth.
                    // Advance in 120 Hz increments and retain a native crop at 30 Hz.
                    var crop=new Texture2D(820,280,TextureFormat.RGB24,false);
                    walk.Rebind();
                    walk.Update(0);
                    for(int i=0;i<360;i++)
                    {
                        const float dt=1f/120;
                        float t=i*dt;
                        float yaw=720*Mathf.Clamp(t-.86f,0,.5f)-720*Mathf.Clamp(t-1.6f,0,.5f);
                        float speed=(t<1.53f?3.1f:3.41f)*Mathf.Clamp01(Mathf.Min((t-.53f)/.06f,(2.57f-t)/.08f));
                        bool guard=i>=8 && i<42 || i>=54 && i<117 || i>=160 && i<212 || i>=229 && i<314;
                        events.Publish(new TargetChanged(guard?4:-1,false,false,-1));
                        Vector3 aim=Quaternion.Euler(0,180+yaw,0)*Vector3.forward;
                        driver.Apply(new PlayerMoveIntent(new V3(0,0,-speed),new V3(aim.x,0,aim.z)),dt);
                        d.transform.rotation=driver.transform.rotation;
                        walk.speed=1;
                        view.Step(dt);
                        walk.Update(0);
                        walk.Update(dt);
                        walk.speed=0;
                        if(i%4!=0) continue;
                        yield return null;
                        yield return null;
                        cam.Render();
                        RenderTexture.active=target;
                        crop.ReadPixels(new Rect(550,400,820,280),0,0);
                        File.WriteAllBytes(Path.Combine(_dir,$"{place}-motion-{i}.png"),crop.EncodeToPNG());
                        File.AppendAllText(Path.Combine(_dir,"motion.csv"),System.FormattableString.Invariant($"{place},{i},{t},{speed},{yaw},{walk.GetFloat("Guard")},{walk.GetCurrentAnimatorStateInfo(0).normalizedTime},{Time.frameCount}\n"));
                    }
                    Object.Destroy(crop);
                }
            }
            finally
            {
                cam.targetTexture=old;
                RenderTexture.active=active;
                RenderTexture.ReleaseTemporary(target);
                Object.Destroy(shot);
            }
        }
        Object.DestroyImmediate(ring.gameObject);
        Object.DestroyImmediate(driver.gameObject);
        foreach(var o in new[]{a,b,d}) Object.DestroyImmediate(o);
    }
}
#endif
