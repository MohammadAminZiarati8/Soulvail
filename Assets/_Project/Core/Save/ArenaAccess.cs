using Soulvail.Core.Content;

namespace Soulvail.Core.Save;

public static class ArenaAccess
{
    public const int BossStage = 5;
    public static readonly ContentId Jungle = new("mode.jungle");
    internal static readonly ContentId CroakerBody = new("enemy.croaker");
    private static readonly ContentId Croaker = new("boss.croaker");

    public static bool HasCroaker(ModeSpec mode) =>
        mode.Id == Jungle && mode.Progression == ModeProgression.Campaign &&
        mode.TryGetBossFor(BossStage, out ContentId boss) && boss == Croaker;

    // TestStart.At requests a refill with these two sentinels. An ordinary recorder saves actual HP.
    public static bool IsTestStart(in RunSnapshot run) =>
        run.PlayerHp == float.MaxValue && run.PlayerShield == float.MaxValue;

    // Called only on upgrade after BootFlow has validated the whole checkpoint through RunSession.
    public static bool HasLegacyProof(ContentCatalog catalog, PlayerProfile profile, RunSnapshot? validatedRun)
    {
        if (!catalog.TryGetMode(Jungle, out ModeSpec mode) || !HasCroaker(mode))
            return false;

        for (int i = 0; i < profile.FinishedModeIds.Count; i++)
            if (profile.FinishedModeIds[i] == Jungle)
                return true;

        int best = profile.BestStage(Jungle);
        return best > BossStage && mode.HasStage(best) ||
            validatedRun is RunSnapshot run && run.ModeId == Jungle && run.StageIndex > BossStage &&
            mode.HasStage(run.StageIndex) && run.PlayerHp > 0 && !IsTestStart(run);
    }
}
