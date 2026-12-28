using UnityEngine;
using UnityEngine.UI;

// File-scoped, like Palette beside it: this type derives from nothing, least of all
// UnityEngine.Object, so Unity's script importer never has to find it and Traps §5's block-namespace
// rule does not apply.
namespace Soulvail.Game.Presentation;

/// <summary>
/// Shared safe-area arithmetic in dp for the top band and the skill corner.
/// </summary>
/// <remarks>
/// <para>
/// <b>It exists because the band is placed by six components on two canvases.</b>
/// <c>HudPresenter</c> lays out the star, the ring, the bar and its numbers; <c>XpBarView</c> the
/// strip; <c>AutoCastRow</c> its cells; <c>BossBarView</c> its band; <c>PausePresenter</c> the icon,
/// on <c>Pause.prefab</c>; and UI-01d's chips hang beside it. Each keeps its own Inspector fields, the
/// doors ledger row 4 wants tunable on a device, and each field's default is a constant here. So they
/// agree by construction rather than by copied literals, which is what
/// <c>BossBarView.TopDp</c> defaulting to <c>XpBarView.HeightDp</c> did for two of them since M4-04.
/// </para>
/// <para>
/// <b>Static, and pure.</b> Constants and functions of their arguments — <c>StickShaper</c>'s
/// shape, which AR §7's ban on static <em>mutable</em> state does not reach. Nothing here reads the
/// screen: a caller measures its safe area and passes the width in, which is what lets
/// <c>HudLayoutTests</c> lay the band out at 20:9 and at 9:20 in one Editor.
/// </para>
/// </remarks>
public static class HudLayout
{
    // A desktop monitor can report 96 dpi even in a 1080p Game view. Keep the skill
    // controls legible there while retaining physical phone measurements on device.
    internal static float SkillPixelsPerDp(float dpi, Vector2 safePixels)
    {
        float measured = Controls.StickShaper.PixelsPerDp(dpi);
#if UNITY_EDITOR
        if (safePixels.x > safePixels.y && safePixels.y >= 600f)
            return Mathf.Max(measured, Mathf.Min(safePixels.y / 600f, 2f));
#endif
        return measured;
    }

    public const int MaxArcSkills = 6;
    public const float RollRightDp = 96f;
    public const float RollBottomDp = 120f;
    public const float ArcSizeDp = 52f;
    public const float ArcGapDp = 8f;
    public const float PassiveSizeDp = 28f;
    public const float StickWidthFraction = 0.45f;

    /// <summary>Offsets from the safe bottom-right, before mirroring. The stick owns the other 45%.</summary>
    public readonly struct SkillCorner
    {
        private const float MinTouch = 48f;
        private readonly bool _compact;
        private readonly bool _tall;
        private readonly float _width;
        private readonly float _top;
        private readonly float _pitch;
        private readonly float _passivePitch;
        private readonly float _edgeGap;
        private readonly int _count;

        public Vector2 Roll { get; }
        public float RollSize { get; }
        public float ActiveSize { get; }
        public float PassiveSize { get; }

        private readonly bool _rideGrid;
        public Vector2 Ride => _rideGrid ? Cell(1, 0) : new Vector2(-172f, 34f);

        public SkillCorner(Vector2 safeDp, int count, bool ride = false)
        {
            _count = count;
            _width = safeDp.x * (1f - StickWidthFraction);
            float height = safeDp.y - BossTopDp - BossBarView.HeightDp - GapDp;
            _tall = safeDp.y > safeDp.x && height >= RollBottomDp + (count - 1) * (ArcSizeDp + ArcGapDp) + ArcSizeDp / 2f;
            // On short phones wrap the second bottom row up the outside edge, freeing
            // space to lower the movement button without shrinking the active hit boxes.
            // With two circles on the return side, reserve room for both beside Wild Swap.
            bool narrow = !_tall && count >= 5 && _width < 252f;
            _compact = height < 210f || narrow;
            // At 432 dp safe width, four 48 dp targets and two 20 dp passives leave
            // just over 5 dp for margins and gaps in the top row.
            _edgeGap = narrow && count == MaxArcSkills ? 1f : GapDp;
            // Five passive rows with four gaps and two 6 dp insets. At six actives the
            // top row also needs room for four touch targets beside two passive columns.
            float passiveRoom = (height - 28f) / 5f;
            if (count == MaxArcSkills)
                passiveRoom = Mathf.Min(passiveRoom, (_width - 4f * MinTouch - 24f) / 2f);
            PassiveSize = _compact ? Mathf.Clamp(passiveRoom, 20f, 24f) : PassiveSizeDp;
            // Once the icons reach their minimum, tighten the gaps between the five rows.
            _passivePitch = Mathf.Min(PassiveSize + _edgeGap, (height - 6f - PassiveSize) / 4f);
            RollSize = _compact ? Mathf.Clamp(height - 90f, MinTouch, narrow ? 56f : 72f) : 72f;
            // The compact bottom row ends beside Wild Swap, so it can drop below the row's
            // top edge when the safe height barely fits two 48 dp targets.
            float rollTop = Mathf.Min(PassiveSize + 10f + RollSize, height - MinTouch - GapDp);
            Roll = _compact
                ? new Vector2(narrow ? -100f : -104f, rollTop - RollSize / 2f)
                : new Vector2(-RollRightDp, Mathf.Min(RollBottomDp, height - 98f));
            ActiveSize = _compact || (!_tall && _width < 290f) ? MinTouch : ArcSizeDp;
            _top = Mathf.Min(height - ActiveSize / 2f, Roll.y + 104f);
            _pitch = ActiveSize + ArcGapDp;

            // Short screens fit two rows of four targets above the passive strip.
            _rideGrid = ride && (height < 220f || _width < 290f);
            if (_rideGrid)
            {
                PassiveSize = Mathf.Clamp(Mathf.Min((_width - 12f) / 11f, height - 99f), 20f, PassiveSizeDp);
                ActiveSize = RollSize = Mathf.Clamp(Mathf.Min((_width - 16f) / 4f, (height - PassiveSize - 3f) / 2f), MinTouch, ArcSizeDp);
                _pitch = ActiveSize + Mathf.Clamp((height - PassiveSize - 2f * ActiveSize) / 3f, 1f, ArcGapDp);
                Roll = default;
                Roll = Cell(0, 0);
            }
        }

        private Vector2 Cell(int column, int row)
        {
            return new Vector2(-ActiveSize / 2f - GapDp - column * _pitch,
                PassiveSize + 2f + ActiveSize / 2f + row * _pitch);
        }

        public Vector2 ArcCentreDp(int index)
        {
            if (_rideGrid)
                return index < 4 ? Cell(index, 1) : Cell(index - 2, 0);

            // Keep the original tall arc where a narrow viewport actually has room for it.
            if (_tall && _count > 1)
            {
                float t = 1f - (float)index / (_count - 1);
                return Roll + new Vector2(-76f * Mathf.Sqrt(1f - t * t), Mathf.Max(76f, (_count - 1) * _pitch) * t);
            }

            if (_count <= 2)
                return index == 0 ? new Vector2(Roll.x, Mathf.Min(_top, Roll.y + 76f)) : Roll + Vector2.left * 76f;

            // A shallow curve over the movement button turns down at its far end. The
            // fifth and sixth slots use the return side instead of extending into the boss.
            int columns = _count == MaxArcSkills ? 4 : 3;
            float end = Mathf.Min(_width - ActiveSize / 2f - _edgeGap, 112f + (columns - 1) * _pitch);
            float sideClearance = _compact ? 2f * PassiveSize + 3f * _edgeGap : PassiveSize + 14f;
            float start = Mathf.Clamp(end - (columns - 1) * (ActiveSize + GapDp), sideClearance + ActiveSize / 2f, -Roll.x);
            float bend = Mathf.Max(0f, _top - Roll.y - 44f);
            if (index >= columns)
                return new Vector2(-end + (index - columns) * _pitch, _top - bend - _pitch);

            float progress = (float)index / (columns - 1);
            return new Vector2(-Mathf.Lerp(start, end, progress), _top - bend * progress * progress);
        }

        public Vector2 PassiveCentreDp(int index)
        {
            if (_rideGrid)
                return new Vector2(-(PassiveSize + 1f) * (index + 0.5f), PassiveSize * 0.5f);

            int columns = _compact ? 3 : 4;
            int bottom = _compact ? columns : 2 * columns;
            int side = _compact ? 2 : 1;
            int column = index < bottom ? index % columns : (index - bottom) % side;
            int row = index < bottom ? index / columns : bottom / columns + (index - bottom) / side;
            float inset = PassiveSize / 2f + (_compact ? 1.5f * _edgeGap : 8f);
            return new Vector2(-inset - column * _passivePitch, inset + row * _passivePitch);
        }
    }

    /// <summary>From the safe area's left and right edges to the first piece, in dp.</summary>
    public const float MarginDp = 12f;

    /// <summary>The XP strip's track, across the very top of the safe area. Its fill is GD §16.1's 4 dp.</summary>
    public const float StripHeightDp = 8f;

    /// <summary>
    /// The top of the row under the strip: the star's, the pause button's and the stage chip's. Five dp
    /// clear of the strip.
    /// </summary>
    public const float RowTopDp = 13f;

    /// <summary>The level star, square. The row's centre line is half of it below <see cref="RowTopDp"/>.</summary>
    public const float StarSizeDp = 44f;

    /// <summary>The gap between two pieces of the row, in dp.</summary>
    public const float GapDp = 4f;

    /// <summary>The health bar's height, centred on the star's centre line.</summary>
    public const float BarHeightDp = 22f;

    // Inside the eight dp between health and the status row, with a clear pixel at either edge.
    public const float FlowHeightDp = 6f;
    public const float FlowGapDp = 1f;
    public const float TranceBadgeDp = 28f;
    public const float TranceNumberDp = 19f;

    /// <summary>The health bar's left edge: one gap past the star. The skill row's left edge too.</summary>
    public const float BarLeftDp = MarginDp + StarSizeDp + GapDp;

    /// <summary>
    /// The skill row's top: 8 dp under the bar, which sits on the star's centre line (UI-01b rule 12).
    /// </summary>
    /// <remarks>
    /// Eight rather than UI-01b's six since UI-01d: the stage chip's bottom edge is 53 dp down, and at
    /// 9:20 a long row reaches the chip's column, so the row starts clear of it.
    /// </remarks>
    public const float SkillRowTopDp = RowTopDp + ((StarSizeDp - BarHeightDp) * 0.5f) + BarHeightDp + 8f;

    /// <summary>A status icon's side (MK-05); the row sits at <see cref="SkillRowTopDp"/>.</summary>
    public const float StatusSizeDp = 24f;

    /// <summary>The gap between two status icons.</summary>
    public const float StatusGapDp = 4f;

    /// <summary>Status <paramref name="index"/>'s left edge, the first flush with the HP bar.</summary>
    public static float StatusLeftDp(int index) => BarLeftDp + (index * (StatusSizeDp + StatusGapDp));

    /// <summary>The widest the health bar is ever drawn — the owner's starting size.</summary>
    public const float BarMaxWidthDp = 240f;

    /// <summary>The narrowest, on a safe area too small for the row, where it gives way to the chips.</summary>
    public const float BarMinWidthDp = 120f;

    /// <summary>
    /// What the right-hand end of the row keeps for itself, in dp from the safe area's right edge: the
    /// 12 dp margin, the 44 dp pause button, a 6 dp gap, UI-01d's 80 dp stage chip and an 8 dp gap
    /// before the bar.
    /// </summary>
    public const float RightReserveDp = 150f;

    /// <summary>The pause button, square, <see cref="MarginDp"/> in and <see cref="RowTopDp"/> down (UI-01d).</summary>
    public const float PauseSizeDp = 44f;

    /// <summary>The stage chip's width: room for <em>Wave 5/5</em> at 14 dp.</summary>
    public const float ArenaChipWidthDp = 142f;
    public const float StageChipWidthDp = 80f;

    /// <summary>The stage chip's height: two lines, on the star's centre line.</summary>
    public const float StageChipHeightDp = 36f;

    /// <summary>The stage chip's right edge, in from the safe area's: past the pause button and a 6 dp gap.</summary>
    public const float StageChipRightDp = MarginDp + PauseSizeDp + 6f;

    /// <summary>The stage chip's top, which puts its centre on the row's centre line.</summary>
    public const float StageChipTopDp = RowTopDp + ((StarSizeDp - StageChipHeightDp) * 0.5f);

    /// <summary>The enemies-left chip's width.</summary>
    public const float EnemiesChipWidthDp = 48f;

    /// <summary>The enemies-left chip's height.</summary>
    public const float EnemiesChipHeightDp = 22f;

    /// <summary>The enemies-left chip's right edge, in from the safe area's: centred under the pause button.</summary>
    public const float EnemiesChipRightDp = MarginDp + ((PauseSizeDp - EnemiesChipWidthDp) * 0.5f);

    /// <summary>The enemies-left chip's top: one gap under the pause button.</summary>
    public const float EnemiesChipTopDp = RowTopDp + PauseSizeDp + GapDp;

    /// <summary>
    /// Where the right-hand column's switched-off readouts hang, the Essence counter and the Veilrot
    /// meter: under the boss band's row, where nothing else is (UI-01d rule 8).
    /// </summary>
    public const float EconomyTopDp = 124f;

    /// <summary>
    /// The top band's floor. Nothing in the band reaches lower: the skill row's pips, the lowest piece,
    /// end at 93.
    /// </summary>
    public const float BandBottomDp = 96f;

    /// <summary>Where the boss band hangs: one gap under the top band.</summary>
    public const float BossTopDp = BandBottomDp + GapDp;

    /// <summary>The widest the boss band is ever drawn — the owner's starting size.</summary>
    public const float BossMaxWidthDp = 400f;

    public static float PairedBossWidth(float safeWidthDp) =>
        Mathf.Max(0, (BossWidth(safeWidthDp, BossMaxWidthDp * 1.25f) - GapDp) * .5f);

    /// <summary>The point badge's diameter, on the star's upper-right corner (UI-03b).</summary>
    public const float PointBadgeSizeDp = 20f;

    /// <summary>
    /// How far the badge hangs past the star's right edge. Less than <see cref="GapDp"/>, so it never
    /// reaches the bar; its top is the star's, so it never reaches the strip.
    /// </summary>
    public const float PointBadgeOverhangDp = 3f;

    /// <summary>The "LEVEL UP!" toast's width.</summary>
    public const float LevelUpToastWidthDp = 200f;

    /// <summary>The toast's height.</summary>
    public const float LevelUpToastHeightDp = 32f;

    /// <summary>How far above the safe area's centre the toast's centre sits.</summary>
    public const float LevelUpToastRiseDp = 56f;

    /// <summary>
    /// How wide the health bar is, given the safe area: the room between its left edge and the right
    /// cluster, between <see cref="BarMinWidthDp"/> and <paramref name="maxDp"/>.
    /// </summary>
    /// <param name="safeWidthDp">The safe area's width.</param>
    /// <param name="leftDp">Where the bar's left edge is, from the safe area's left edge.</param>
    /// <param name="maxDp">The widest it may be — the Inspector's width.</param>
    /// <param name="rightReserveDp">What the right-hand end of the row keeps.</param>
    /// <returns>
    /// The width in dp. A <paramref name="maxDp"/> that is not a usable width is read as
    /// <see cref="BarMaxWidthDp"/>, and a non-finite measurement — the safe area, the left edge or the
    /// reserve — answers that ceiling outright: a bar at its authored width is a better failure than a
    /// NaN rect, which never renders again (AR §18.3).
    /// </returns>
    public static float BarWidth(float safeWidthDp, float leftDp, float maxDp, float rightReserveDp)
    {
        float max = float.IsFinite(maxDp) && maxDp > 0f ? maxDp : BarMaxWidthDp;

        if (!float.IsFinite(safeWidthDp) || !float.IsFinite(leftDp) || !float.IsFinite(rightReserveDp))
        {
            return max;
        }

        float room = safeWidthDp - leftDp - rightReserveDp;

        return Mathf.Clamp(room, Mathf.Min(BarMinWidthDp, max), max);
    }

    /// <summary>
    /// How wide the boss band is, given the safe area: at most <paramref name="maxDp"/>, and inside the
    /// two margins.
    /// </summary>
    /// <returns>The width in dp, never below 0. A non-finite argument answers 0.</returns>
    public static float BossWidth(float safeWidthDp, float maxDp)
    {
        if (!float.IsFinite(safeWidthDp) || !float.IsFinite(maxDp))
        {
            return 0f;
        }

        return Mathf.Max(0f, Mathf.Min(maxDp, safeWidthDp - (2f * MarginDp)));
    }

    /// <summary>
    /// Scales a sliced image's borders with its rect's height, so a rounded end stays round at any size.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>The art is about twice the size it is drawn at, and not by a fixed amount.</b> A sliced
    /// image draws its borders at <c>border ÷ (sprite ppu ÷ canvas reference ppu × multiplier)</c>
    /// canvas units, so a 259 px frame whose ends are 130 px would draw 130-unit ends on a 22-unit bar.
    /// Setting the multiplier to <c>sprite height ÷ rect height</c> draws the ends at the bar's own
    /// scale, which is the scale <c>UI_v2/mockup_hud.py</c> composed the approved mockup at.
    /// </para>
    /// <para>
    /// A missing sprite, a rect with no height yet, or a non-finite answer leaves the image alone.
    /// </para>
    /// </remarks>
    public static void FitSlices(Image image)
    {
        if (image == null || image.sprite == null || image.transform is not RectTransform rect)
        {
            return;
        }

        float height = rect.rect.height;
        float multiplier = height > 0f ? image.sprite.rect.height / height : 0f;

        if (!float.IsFinite(multiplier) || multiplier <= 0f || Mathf.Approximately(image.pixelsPerUnitMultiplier, multiplier))
        {
            return;
        }

        image.pixelsPerUnitMultiplier = multiplier;
    }
}
