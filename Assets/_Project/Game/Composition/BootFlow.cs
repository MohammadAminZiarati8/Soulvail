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

/// <summary>The profile is shared. Each launch waits only for its own slot.</summary>
public sealed class BootFlow : IStartable, IDisposable
{
    private readonly SceneLoader _loader;
    private readonly ISaveStore _store;
    private readonly ProfileStore _profiles;
    private readonly SavedRun _savedRun;
    private readonly SavedArena _arena;
    private readonly ArenaSaveWriter _writer;
    private int _attempt;
    private readonly TableLocalizer _localizer;
    private readonly ContentCatalog _catalog;
    private MobilePresentation _mobile;
    private bool _started;
    private bool _disposed;
    private bool _leaving;

    public BootFlow(SceneLoader loader, ISaveStore store, ProfileStore profiles, SavedRun savedRun,
        TableLocalizer localizer, ContentCatalog catalog, SavedArena arena = null, ArenaSaveWriter writer = null)
    {
        _arena = arena ?? new SavedArena();
        _writer = writer ?? new ArenaSaveWriter(store, profiles, _arena, catalog);
        _loader = loader ?? throw new ArgumentNullException(nameof(loader));
        _store = store ?? throw new ArgumentNullException(nameof(store));
        _profiles = profiles ?? throw new ArgumentNullException(nameof(profiles));
        _savedRun = savedRun ?? throw new ArgumentNullException(nameof(savedRun));
        _localizer = localizer ?? throw new ArgumentNullException(nameof(localizer));
        _catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
    }

    public bool CampaignReady => Ready && !_savedRun.Blocked;
    public bool Loading { get; private set; }
    public bool Ready { get; private set; }
    public SaveStatus ProfileStatus { get; private set; }
    public SaveStatus ArenaStatus => _arena.Status;
    public SaveStatus RunStatus { get; private set; }
    public Task Attempt { get; private set; } = Task.CompletedTask;
    public event Action Changed;

    public void Start()
    {
        if (_started || _disposed)
            return;

        _started = true;
        Time.timeScale = 1f;
        if (Application.platform == RuntimePlatform.Android)
        {
            _mobile = new MobilePresentation(MobilePresentation.Classify(
                SystemInfo.systemMemorySize, SystemInfo.processorCount, SystemInfo.graphicsShaderLevel));
            _mobile.Apply(SceneManager.GetActiveScene());
            Application.focusChanged += OnFocus;
        }
        else
            Application.targetFrameRate = 60;
        SceneManager.sceneLoaded += OnSceneLoaded;
        Retry();
    }

    public void Dispose()
    {
        _disposed = true;
        SceneManager.sceneLoaded -= OnSceneLoaded;
        Application.focusChanged -= OnFocus;
    }

    public void Retry()
    {
        if (_disposed || !_started || Loading || Ready)
            return;

        _savedRun.Block();
        _arena.Apply(default);
        Loading = true;
        Attempt = Load(++_attempt);
        if (Loading)
            Changed?.Invoke();
    }

    private async Task Load(int attempt)
    {
        // Start all three reads before awaiting any of them.
        Task<SaveRead<PlayerProfile>> profileTask = Read(_store.LoadProfile);
        Task<SaveRead<RunSnapshot>> runTask = Read(_store.LoadRun);
        var arenaTask = Read(_store.LoadArena);
        var profile = await profileTask;
        if (_disposed || attempt != _attempt)
            return;

        if (profile.HasValue && profile.Value.Version != PlayerProfile.CurrentVersion)
            profile = SaveRead<PlayerProfile>.Failed(SaveStatus.Invalid, "Unmigrated profile.");

        ProfileStatus = profile.Status;
        if (!profile.Resolved)
            Debug.LogError($"Could not load the player profile ({profile.Status}) — {profile.Diagnostic}");

        // Only a bound profile can have an eligible Arena save. Legacy initialization must
        // still wait for the Campaign proof before committing the one-time upgrade.
        var arena = LoadArena(arenaTask, profile, attempt);
        var run = await runTask;
        if (_disposed || attempt != _attempt)
            return;

        if (run.HasValue)
        {
            try
            {
                RunInstaller.ValidateCheckpoint(_catalog, run.Value);
                if (profile.Resolved)
                    RunCharacter.RequireOwned(_catalog, profile.HasValue ? profile.Value : PlayerProfile.Default,
                        run.Value.CharacterId);
            }
            catch (Exception error)
            {
                run = SaveRead<RunSnapshot>.Failed(SaveStatus.Invalid, error.Message);
            }
        }

        RunStatus = run.Status;
        if (!run.Resolved)
            Debug.LogError($"Could not load the run in progress ({run.Status}) — {run.Diagnostic}");

        if (profile.Resolved && run.Resolved)
        {
            if (!Ready)
            {
                profile = await _profiles.Prepare(profile, run, _catalog);
                if (_disposed || attempt != _attempt)
                    return;
                ProfileStatus = profile.Status;
                if (!profile.Resolved)
                    Debug.LogError($"Could not load the player profile ({profile.Status}) — {profile.Diagnostic}");
            }
            if (profile.Resolved)
            {
                _savedRun.Apply(run);
                Publish(profile.Value);
            }
        }

        Loading = false;
        Changed?.Invoke();
        await arena;
    }

    private async Task LoadArena(Task<SaveRead<ArenaSnapshot>> task, SaveRead<PlayerProfile> profile, int attempt)
    {
        var read = await task;
        if (_disposed || attempt != _attempt)
            return;

        if (read.HasValue)
        {
            try
            {
                read.Value.ValidateContent(_catalog);
                // A prepared file acquires ownership at boot. Prove the exact
                // opening is playable before either half of the binding changes.
                if (read.Value.Phase == ArenaPhase.Prepared)
                    RunInstaller.ValidateOpening(_catalog, new Core.Run.ArenaScore(read.Value).Open(read.Value.Build));
            }
            catch (Exception error)
            {
                read = SaveRead<ArenaSnapshot>.Failed(SaveStatus.Invalid, error.Message);
            }
        }
        if (!read.Resolved)
            Debug.LogWarning($"Could not load Arena ({read.Status}) — {read.Diagnostic}");

        _arena.Apply(read);
        if (read.Resolved && profile.HasValue)
        {
            var state = ArenaSettlement.Inspect(Ready ? _profiles.Current : profile.Value,
                read.HasValue ? read.Value : null, _catalog);
            if (state != ArenaState.Blocked)
            {
                Publish(profile.Value);
                if (state is ArenaState.Prepared or ArenaState.Bound or ArenaState.Terminal)
                    await _writer.Retry();
            }
        }
        if (_disposed || attempt != _attempt)
            return;
        if (Ready || !Loading)
            Changed?.Invoke();
    }

    private void Publish(PlayerProfile profile)
    {
        if (Ready)
            return;

        if (!string.IsNullOrEmpty(profile.Locale))
            _localizer.SetLocale(profile.Locale);
        _profiles.Initialize(profile);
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

    private void OnFocus(bool focused)
    {
        if (focused && Time.timeScale > 0)
            _mobile?.RefreshRate();
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        _mobile?.Apply(scene);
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
