#if UNITY_EDITOR
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Soulvail.Core.Content;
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
public sealed class DA04PlayTests
{
    private float _scale;
    private string _dir;
    private bool _control;

    [UnitySetUp]
    public IEnumerator SetUp()
    {
        _scale=Time.timeScale;
        _control=System.Environment.GetEnvironmentVariable("DA04_LABEL")=="Before";
        _dir=Path.Combine(System.Environment.GetEnvironmentVariable("DA04_OUT"),_control?"Before":"After");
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
                if(path!="Characters/Dervish" || _control)animator.Update(0);
                animator.enabled=false;
            }
            return obj;
        }
        var a=Spawn("Player/Bodies/Ranger",-3);
        var b=Spawn("Characters/Beastmaster",3);
        var d=Spawn("Characters/Dervish",0);
        yield return null;
        Assert.That(cam.fieldOfView,Is.EqualTo(60).Within(.01f));
        Assert.That(cam.transform.eulerAngles.x,Is.EqualTo(57).Within(.01f));
        Assert.That(Vector3.Distance(at,cam.transform.position),Is.EqualTo(16).Within(.03f));
        foreach(int width in new[]{1280,1920,2340})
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
                    File.AppendAllText(Path.Combine(_dir,"frames.csv"),$"{place},{width},{height},{key},{Time.frameCount},{game.State.Time},{cam.fieldOfView},{cam.transform.position},{at}\n");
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
                for(int angle=0;angle<360;angle+=15)
                {
                    d.transform.rotation=Quaternion.Euler(0,180+angle,0);
                    // The resident drawer caches rigid props until the next render frame.
                    yield return null;
                    yield return null;
                    Save(angle.ToString());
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
        foreach(var o in new[]{a,b,d}) Object.DestroyImmediate(o);
    }
}
#endif
