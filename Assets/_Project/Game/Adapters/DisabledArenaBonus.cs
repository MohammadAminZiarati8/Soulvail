using System.Threading;
using System.Threading.Tasks;
using Soulvail.Core.Save;

namespace Soulvail.Game.Adapters;

public sealed class DisabledArenaBonus : IArenaBonusSource
{
    public ArenaOffer Offer(ArenaStamp result) => ArenaOffer.Unavailable;

    public Task<(ArenaStamp, ArenaBonus)> Request(ArenaStamp result, CancellationToken cancellation) =>
        Task.FromResult((result, ArenaBonus.Unavailable));
}
