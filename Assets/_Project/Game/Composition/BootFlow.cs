using System;
using System.Threading.Tasks;
using Soulvail.Core.Content;
using Soulvail.Core.Ports;
using Soulvail.Core.Save;
using Soulvail.Game.Adapters;
using UnityEngine;
using UnityEngine.SceneManagement;
using VContainer.Unity;

namespace Soulvail.Game.Composition;

/// <summary>One boot-lifetime barrier. Never publish half of a launch or reload over live edits.</summary>
public sealed class BootFlow : IStartable, IDisposable
{
    private readonly SceneLoader _loader;
    private readonly ISaveStore _store;
    private readonly ProfileStore _profiles;
    private readonly SavedRun _savedRun;
    private readonly TableLocalizer _localizer;
    private readonly ContentCatalog _catalog;
    private bool _started;
    private bool _disposed;
    private bool _leaving;

    public BootFlow(SceneLoader loader, ISaveStore store, ProfileStore profiles, SavedRun savedRun,
        TableLocalizer localizer, ContentCatalog catalog)
    {
        _loader = loader ?? throw new ArgumentNullException(nameof(loader));
        _store = store ?? throw new ArgumentNullException(nameof(store));
        _profiles = profiles ?? throw new ArgumentNullException(nameof(profiles));
        _savedRun = savedRun ?? throw new ArgumentNullException(nameof(savedRun));
        _localizer = localizer ?? throw new ArgumentNullException(nameof(localizer));
        _catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
    }

    public bool Loading { get; private set; }
    public bool Ready { get; private set; }
    public SaveStatus ProfileStatus { get; private set; }
    public SaveStatus RunStatus { get; private set; }
    public Task Attempt { get; private set; } = Task.CompletedTask;
    public event Action Changed;

    public void Start()
    {
        if (_started || _disposed)
            return;

        _started = true;
        Application.targetFrameRate = 60;
        Time.timeScale = 1f;
        SceneManager.sceneLoaded += OnSceneLoaded;
        Retry();
    }

    public void Dispose()
    {
        _disposed = true;
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    public void Retry()
    {
        if (_disposed || !_started || Loading || Ready)
            return;

        Loading = true;
        Attempt = Load();
        if (Loading)
            Changed?.Invoke();
    }

    private async Task Load()
    {
        // Start both before awaiting either. Resume on Unity's context even for worker completions.
        Task<SaveRead<PlayerProfile>> profileTask = Read(_store.LoadProfile);
        Task<SaveRead<RunSnapshot>> runTask = Read(_store.LoadRun);
        var profile = await profileTask;
        var run = await runTask;
        if (_disposed)
            return;

        if (profile.HasValue && profile.Value.Version != PlayerProfile.CurrentVersion)
            profile = SaveRead<PlayerProfile>.Failed(SaveStatus.Invalid, "Unmigrated profile.");

        if (run.HasValue)
        {
            try
            {
                RunInstaller.ValidateCheckpoint(_catalog, run.Value);
            }
            catch (Exception error)
            {
                run = SaveRead<RunSnapshot>.Failed(SaveStatus.Invalid, error.Message);
            }
        }

        if (profile.Resolved && run.Resolved)
        {
            profile = await _profiles.Prepare(profile, run, _catalog);
            if (_disposed)
                return;
        }

        ProfileStatus = profile.Status;
        RunStatus = run.Status;
        Loading = false;
        if (!profile.Resolved || !run.Resolved)
        {
            if (!profile.Resolved)
                Debug.LogError($"Could not load the player profile ({profile.Status}) — {profile.Diagnostic}");
            if (!run.Resolved)
                Debug.LogError($"Could not load the run in progress ({run.Status}) — {run.Diagnostic}");
            Changed?.Invoke();
            return;
        }

        if (run.HasValue)
            _savedRun.Set(run.Value);
        else
            _savedRun.Clear();

        if (profile.HasValue && !string.IsNullOrEmpty(profile.Value.Locale))
            _localizer.SetLocale(profile.Value.Locale);
        _profiles.Initialize(profile.Value);
        Ready = true;
        Changed?.Invoke();
        if (_loader.Active == SceneLoader.Boot)
            LeaveBoot();
    }

    private static async Task<SaveRead<T>> Read<T>(Func<Task<SaveRead<T>>> load) where T : struct
    {
        try
        {
            return await load();
        }
        catch (Exception error)
        {
            return SaveRead<T>.Failed(SaveStatus.Unavailable, error.Message);
        }
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name == SceneLoader.Boot && Ready)
            LeaveBoot();
    }

    private async void LeaveBoot()
    {
        if (_leaving)
            return;

        _leaving = true;
        try
        {
            await _loader.LoadAsync(SceneLoader.Menu);
        }
        catch (Exception error)
        {
            Debug.LogException(error);
        }
        finally
        {
            _leaving = false;
        }
    }
}
