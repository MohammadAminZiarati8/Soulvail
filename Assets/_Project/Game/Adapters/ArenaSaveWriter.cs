using System;
using System.IO;
using System.Threading.Tasks;
using Soulvail.Core.Content;
using Soulvail.Core.Ports;
using Soulvail.Core.Run;
using Soulvail.Core.Save;
using Soulvail.Game.Composition;

namespace Soulvail.Game.Adapters;

/// <summary>Boot owns the single outstanding boundary, including the frozen intent after
/// a failed replacement. Callers hold simulation until acknowledgement or Retry.</summary>
public sealed class ArenaSaveWriter
{
    private readonly ISaveStore _store;
    private readonly ProfileStore _profiles;
    private readonly SavedArena _saved;
    private readonly ContentCatalog _catalog;
    private ArenaSnapshot? _pending;
    private bool _busy;
    private ArenaRecorder _recorder;
    private bool _liveBoundary;
    private System.Numerics.Vector3 _position;
    private Task<bool> _ordered = Task.FromResult(true);

    public event Action Changed;
    public bool Busy => _busy;
    internal bool ProfilePending => _profiles.IsDirty;
    internal event Action ProfileChanged
    {
        add => _profiles.PersistenceChanged += value;
        remove => _profiles.PersistenceChanged -= value;
    }

    // Only the acknowledged receipt may drive payment labels, even while replacing the profile.
    internal ArenaReceipt? Receipt(ArenaStamp expected)
    {
        var progress = _profiles.Persisted?.Arena;
        return progress?.Lineage == expected.Lineage && progress.SettledSequence == expected.Sequence &&
            progress.Receipt?.AttemptId == expected.AttemptId ? progress.Receipt : null;
    }

    internal bool CanDouble(ArenaSnapshot terminal) =>
        ArenaSettlement.Eligible(_profiles.Current, terminal, _catalog) &&
        _profiles.Current.Shards <= int.MaxValue - terminal.Totals.BaseDue;

    internal bool CanRetry(ArenaSnapshot terminal)
    {
        var profile = _profiles.Current;
        if (!_profiles.ArenaUnlocked || !Receipt(terminal.Stamp).HasValue ||
            !ArenaRecorder.SupportsHero(_catalog, terminal.HeroId) ||
            !RunLaunch.CanUseArena(_catalog, profile, _saved))
            return false;
        RunCharacter.RequireOwned(_catalog, profile, terminal.HeroId);
        return true;
    }

    public bool RequiresRetry => !_busy && LastError != null && (_saved.Held ||
        Committed is ArenaState.Terminal or ArenaState.Bound or ArenaState.Prepared);
    // A write starts at capture. Suspension joins the existing work, including
    // profile edits queued behind it, without scheduling a second replacement.
    public Task<bool> FlushPending() => !_busy && _profiles.IsDirty ? Drain(_ordered) : _ordered;

    // Home never invents a mid-wave checkpoint. Check the acknowledged predecessor again
    // after joining any outstanding journal/profile work, including a lost acknowledgement.
    public async Task<bool> ConfirmHome(ArenaSnapshot expected)
    {
        if (!await FlushPending() || State != ArenaState.Active || !_saved.Value.Matches(expected))
            return false;
        await _profiles.RequireCurrentDisk();
        var disk = await _store.LoadArena();
        return disk.HasValue && expected.Matches(disk.Value) && State == ArenaState.Active &&
            !_profiles.IsDirty && expected.Matches(_saved.Value);
    }

    private async Task<bool> Drain(Task<bool> boundary)
    {
        if (!await boundary)
            return false;
        return await _profiles.LastWrite;
    }

    public void Detach(ArenaRecorder owner)
    {
        if (_recorder == owner)
            _recorder = null;
    }

    public ArenaSaveWriter(ISaveStore store, ProfileStore profiles, SavedArena saved, ContentCatalog catalog)
    {
        _store = store;
        _profiles = profiles;
        _saved = saved;
        _catalog = catalog;
    }

    public Exception LastError { get; private set; }
    public ArenaState State => _saved.Held || !_profiles.IsReady ? ArenaState.Blocked : Committed;
    private ArenaState Committed => _saved.Status is SaveStatus.Missing or SaveStatus.Loaded
        ? ArenaSettlement.Inspect(_profiles.Persisted.Value, _saved.IsPresent ? _saved.Value : null, _catalog)
        : ArenaState.Blocked;

    public Task<bool> Prepare(ContentId hero, int seed, Guid attempt)
    {
        if (State is not (ArenaState.Empty or ArenaState.Retired) || _profiles.IsDirty)
            return Task.FromResult(false);
        using var events = new DomainEventHub();
        return Commit(ArenaRecorder.Prepare(_catalog, _profiles.Persisted.Value.Arena,
            attempt, hero, new SeededRandom(seed), events));
    }

    public Task<bool> CommitBoundary(ArenaRecorder recorder, System.Numerics.Vector3 position)
    {
        if (!recorder.NeedsCapture || _busy || _saved.Held || !_saved.IsPresent ||
            !recorder.Accepted.Matches(_saved.Value))
            return Task.FromResult(false);
        _recorder = recorder;
        _liveBoundary = true;
        _position = position;
        return Retry();
    }

    public Task<bool> Commit(ArenaSnapshot next)
    {
        if (_busy || _saved.Held || !_profiles.IsReady)
            return Task.FromResult(false);
        var state = Committed;
        if (state is not (ArenaState.Empty or ArenaState.Retired or ArenaState.Active) ||
            !next.CanReplace(_saved.IsPresent ? _saved.Value : null) ||
            ArenaSettlement.Inspect(_profiles.Persisted.Value, next, _catalog) == ArenaState.Blocked)
            return Task.FromResult(false);
        try
        {
            next.ValidateContent(_catalog);
        }
        catch (ArgumentException error)
        {
            LastError = error;
            return Task.FromResult(false);
        }
        _pending = next;
        return Retry();
    }

    // The same path handles boot, a new durable boundary and an interrupted acknowledgement.
    public Task<bool> Retry() => Execute(Reconcile);

    private async Task Reconcile()
    {
        if (_recorder?.NeedsCapture == true)
            _pending = _recorder.Capture(_position);
        if (_pending.HasValue)
            await Flush();
        if (_profiles.IsDirty && !await _profiles.Retry())
            throw new IOException("Profile changes still need acknowledgement.");

        var state = Committed;
        if (state is ArenaState.Prepared or ArenaState.Terminal)
        {
            var slot = _saved.Value;
            if (!await _profiles.UpdateArena(slot, p => ArenaSettlement.Reconcile(p, slot, _catalog)))
                throw new IOException("Arena profile transition is pending.");
            state = Committed;
        }
        if (state == ArenaState.Bound)
        {
            var prepared = _saved.Value;
            _pending = new ArenaScore(prepared).Open(prepared.Build);
            await Flush();
            state = Committed;
        }
        if (state == ArenaState.Blocked)
            throw new InvalidOperationException("Arena requires recovery.");
        if (_recorder != null)
        {
            _recorder.Acknowledge(_saved.Value);
            _recorder = null;
        }
    }

    private async Task Flush()
    {
        var next = _pending.Value;
        if (_liveBoundary && next.Phase != ArenaPhase.Terminal)
            RunInstaller.ValidateOpening(_catalog, next);
        await _profiles.RequireCurrentDisk();
        if (ArenaSettlement.Inspect(_profiles.Persisted.Value, next, _catalog) is not
            (ArenaState.Prepared or ArenaState.Active or ArenaState.Terminal))
            throw new InvalidOperationException("Stale Arena intent.");

        try
        {
            ArenaSnapshot? prior = _saved.IsPresent ? _saved.Value : null;
            if (!next.CanReplace(prior))
                throw new IOException("Arena predecessor changed.");
            if (_store is IArenaBoundaryStore local)
            {
                var progress = _profiles.Persisted.Value.Arena;
                Task Save() => local.SaveBoundary(next, prior, progress);
                if (_liveBoundary)
                    await Task.Run(Save);
                else
                    await Save();
            }
            else
            {
                var current = await _store.LoadArena();
                if (current.Status == SaveStatus.Missing && !prior.HasValue ||
                    prior.HasValue && current.HasValue && current.Value.Matches(prior.Value))
                    await _store.SaveArena(next);
                else
                    throw new IOException("Arena predecessor changed.");
            }
        }
        catch
        {
            var disk = await _store.LoadArena();
            if (!disk.HasValue || !next.Matches(disk.Value))
                throw;
        }
        _saved.Apply(SaveRead<ArenaSnapshot>.Loaded(next));
        _pending = null;
        _liveBoundary = false;
    }

    public Task<bool> Bonus(ArenaStamp expected, ArenaBonus confirmation)
    {
        if (State != ArenaState.Paid || confirmation != ArenaBonus.Verified ||
            !_saved.Value.CanRetire(expected) ||
            !ArenaSettlement.Eligible(_profiles.Current, _saved.Value, _catalog))
            return Task.FromResult(false);
        var terminal = _saved.Value;
        return Execute(async () =>
        {
            var disk = await _store.LoadArena();
            if (!disk.HasValue || !terminal.Matches(disk.Value) || Committed != ArenaState.Paid)
                throw new IOException("Arena result changed before bonus verification.");
            if (!await _profiles.UpdateArena(terminal,
                p => ArenaSettlement.Bonus(p, terminal, expected, _catalog, confirmation)))
                throw new IOException("Arena bonus is pending.");
        });
    }

    public Task<bool> Retire(ArenaStamp expected)
    {
        if (State != ArenaState.Paid || !_saved.Value.CanRetire(expected))
            return Task.FromResult(false);
        return Execute(async () =>
        {
            await _profiles.RequireCurrentDisk();
            var disk = await _store.LoadArena();
            if (Committed == ArenaState.Paid && disk.Status == SaveStatus.Missing)
            {
                _saved.Apply(disk);
                return;
            }
            if (Committed != ArenaState.Paid || !disk.HasValue || !_saved.Value.Matches(disk.Value))
                throw new IOException("Arena result changed before retirement.");
            try
            {
                await _store.ClearArena(expected);
            }
            catch
            {
                if ((await _store.LoadArena()).Status != SaveStatus.Missing)
                    throw;
            }
            _saved.Apply(SaveRead<ArenaSnapshot>.Missing);
        });
    }

    private Task<bool> Execute(Func<Task> operation)
    {
        if (_busy || !_profiles.IsReady)
            return Task.FromResult(false);
        var completion = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        _ordered = completion.Task;
        return Run(operation, completion);
    }

    private async Task<bool> Run(Func<Task> operation, TaskCompletionSource<bool> completion)
    {
        _busy = _saved.Held = true;
        try
        {
            Changed?.Invoke();
            await operation();
            LastError = null;
            return true;
        }
        catch (Exception error)
        {
            LastError = error;
            return false;
        }
        finally
        {
            _busy = false;
            _saved.Held = _pending.HasValue || _recorder != null || _profiles.IsDirty && LastError != null;
            completion.SetResult(LastError == null);
            Changed?.Invoke();
        }
    }
}
