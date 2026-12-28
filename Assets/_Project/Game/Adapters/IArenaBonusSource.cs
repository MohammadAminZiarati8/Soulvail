using System.Threading;
using System.Threading.Tasks;
using Soulvail.Core.Save;

namespace Soulvail.Game.Adapters;

public enum ArenaOffer { Unavailable, Reward, Supporter }

/// <summary>Supporter requires confirmed ownership. Echo the verified identity, never the active slot.</summary>
public interface IArenaBonusSource
{
    ArenaOffer Offer(ArenaStamp result);
    Task<(ArenaStamp Result, ArenaBonus Decision)> Request(ArenaStamp result, CancellationToken cancellation);
}
