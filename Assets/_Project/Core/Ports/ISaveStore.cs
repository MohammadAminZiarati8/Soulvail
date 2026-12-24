using System.Threading.Tasks;
using Soulvail.Core.Save;

namespace Soulvail.Core.Ports;

/// <summary>
/// Persistence. Core defines the DTOs and this port; the adapter owns the medium — a JSON file
/// under <c>persistentDataPath</c> today (M2-13b), a server behind it later. See AR §10.3 and
/// <see href="../../../../Docs/adr/0007-save-store-async-local-first-versioned.md">ADR-0007</see>.
/// </summary>
/// <remarks>
/// <para>
/// <b>Async from day one, with a synchronous first adapter.</b> Nothing here awaits anything and
/// the local write is a file write; the point is that the day <c>SyncingSaveStore</c> wraps the
/// local one — write locally, push in the background, reconcile on launch — not one signature
/// moves. A launched game's saves are a contract, and so is the shape of the port that reads them.
/// </para>
/// <para>
/// <b>No parameter is taken by <c>in</c>, deliberately, despite both DTOs being structs.</b> An
/// <c>async</c> method cannot have a by-ref parameter, so <c>SaveRun(in RunSnapshot)</c> would
/// compile today only because the first adapter is synchronous, and would refuse the first
/// implementation that reaches for <c>async</c> — which is exactly the implementation ADR-0007
/// says is coming. Two struct copies a stage cost nothing; a port that cannot be implemented
/// asynchronously costs a signature change on a shipped save format. <see cref="IRandom.Restore"/>
/// <em>is</em> <c>in</c>, because it is a core call no async implementation is imaginable for.
/// </para>
/// </remarks>
public interface ISaveStore
{
    Task<SaveRead<PlayerProfile>> LoadProfile();

    /// <summary>Writes <paramref name="profile"/>, replacing whatever was stored.</summary>
    Task SaveProfile(PlayerProfile profile);

    Task<SaveRead<RunSnapshot>> LoadRun();

    /// <summary>
    /// Writes <paramref name="run"/>, replacing whatever was stored. One run is kept, never a
    /// history: a resume offers the run that was interrupted, and there is no second one to choose
    /// between.
    /// </summary>
    Task SaveRun(RunSnapshot run);

    /// <summary>
    /// Forgets the stored run, so that nothing is offered to resume. Succeeds when there was
    /// nothing to forget — a run is cleared on death and on a completed descent, and neither
    /// caller can know whether a snapshot was ever written.
    /// </summary>
    Task ClearRun();

    Task<SaveRead<ArenaSnapshot>> LoadArena();

    /// <summary>Create a prepared attempt or advance the same attempt by exactly one revision.</summary>
    Task SaveArena(ArenaSnapshot snapshot);

    /// <summary>Retire only the matching terminal after settlement. Missing is already clear.</summary>
    Task ClearArena(ArenaStamp expected);
}
