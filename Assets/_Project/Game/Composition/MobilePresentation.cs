using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Soulvail.Game.Composition;

/// <summary>Android presentation policy. Neither the simulation nor its capacities depend on it.</summary>
public sealed class MobilePresentation
{
    public enum Tier { Low, Mid, High }

    public Tier Quality { get; }

    public MobilePresentation(Tier quality) => Quality = quality;

    // Reported RAM excludes OS reservations. Allow headroom on nominal 6/10 GB devices.
    // Unknown capabilities and older graphics drivers get the conservative profile.
    public static Tier Classify(int memoryMb, int cores, int shaderLevel)
    {
        if (memoryMb < 5000 || cores < 6 || shaderLevel < 45)
            return Tier.Low;

        return memoryMb >= 9000 && cores >= 8 && shaderLevel >= 50 ? Tier.High : Tier.Mid;
    }

    public int FrameRate(bool powerSave) => powerSave || Quality == Tier.Low ? 30 : 60;

    public void RefreshRate() => Application.targetFrameRate = FrameRate(Time.timeScale == 0 || PowerSave());

    public void Apply(Scene scene)
    {
        RefreshRate();
        if (!scene.isLoaded)
            return;

        bool lit = false;
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            foreach (Light light in root.GetComponentsInChildren<Light>(true))
            {
                light.shadows = LightShadows.None;
                if (Quality == Tier.Low || lit || light.type != LightType.Directional)
                    light.enabled = false;
                else if (light.isActiveAndEnabled)
                    lit = true;
            }
        }

        // Without the key light keep the atlas colours legible under a constant sky.
        if (Quality == Tier.Low && scene == SceneManager.GetActiveScene())
        {
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = Color.white * 1.25f;
            RenderSettings.ambientEquatorColor = Color.white * .8f;
            RenderSettings.ambientGroundColor = Color.white * .55f;
        }
    }

    private static bool PowerSave()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        try
        {
            using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
            using var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
            using var power = activity.Call<AndroidJavaObject>("getSystemService", "power");
            return power != null && power.Call<bool>("isPowerSaveMode");
        }
        catch (AndroidJavaException)
        {
            return true;
        }
#else
        return false;
#endif
    }
}
