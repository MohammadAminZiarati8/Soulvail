using System;
using System.Collections.Generic;
using Soulvail.Core.Content;
using Soulvail.Game.Views;
using UnityEngine;

// File-scoped, unlike CharacterDefinition beside it: neither type here derives from
// UnityEngine.Object, so Unity's script importer never has to find them and the block-namespace
// rule of Traps §5 does not apply. EnemyLook.cs's split, for the same reason.
namespace Soulvail.Game.Authoring;

/// <summary>
/// What one class looks like in a run: the body it wears (RS-02b) and the shot it fires (RS-02c).
/// Game side only — a model is not core's business (AR §3), and a <c>CharacterSpec</c> names none.
/// </summary>
/// <remarks>
/// <para>
/// <b>A prefab, where <see cref="EnemyLook"/> is a tint and a scale.</b> Enemies share one pooled
/// body and are told apart by per-instance properties (GD §11.3); a class is one body standing for
/// the whole run, raised once, so it can be a model of its own with its own controller and its own
/// animator view.
/// </para>
/// <para>
/// <b><c>default(CharacterLook)</c> is the default look, and that is the difference from
/// <see cref="EnemyLook"/> worth knowing.</b> An enemy's struct default is an invisible body, which
/// is why its book returns a named default on a miss. Here a null body already means "the run's
/// default body" — <c>RunScope</c>'s <c>_defaultBody</c> — and a null projectile "the run's default
/// shot", so a miss can return the struct default and mean exactly that.
/// </para>
/// </remarks>
public readonly struct CharacterLook
{
    /// <param name="body">
    /// The body prefab a run of this class wears, raised under the player at the start of the run.
    /// Null is not an error: it is the run's default body.
    /// </param>
    /// <param name="projectile">
    /// The prefab this class's shots fly, if its weapon shoots. Null is not an error: its shots fly
    /// the run's default bolt, as an enemy's do. Optional, so a look that names only a body is
    /// written as it was before RS-02c.
    /// </param>
    /// <param name="volleyProjectile">
    /// The prefab a Volley's arrows fly (RS-07b). Null is not an error: a volley flies
    /// <paramref name="projectile"/>, as every volley did before.
    /// </param>
    public CharacterLook(
        GameObject body,
        ProjectileView projectile = null,
        ContentId volleyNode = default,
        Sprite emblem = null,
        Sprite spaceIcon = null,
        LocKey spaceNameKey = default,
        LocKey spaceDescriptionKey = default,
        Sprite portrait = null,
        LocKey attackNameKey = default,
        LocKey attackDescriptionKey = default,
        ProjectileView volleyProjectile = null,
        PetView pet = null,
        PetView boar = null,
        MeshFilter crescent = null,
        AnimationClip stride = null,
        GameObject strideRig = null)
    {
        Body = body;
        Projectile = projectile;
        VolleyNode = volleyNode;
        Emblem = emblem;
        SpaceIcon = spaceIcon;
        SpaceNameKey = spaceNameKey;
        SpaceDescriptionKey = spaceDescriptionKey;
        Portrait = portrait;
        AttackNameKey = attackNameKey;
        AttackDescriptionKey = attackDescriptionKey;
        VolleyProjectile = volleyProjectile;
        Pet = pet;
        Boar = boar;
        Crescent = crescent;
        Stride = stride;
        StrideRig = strideRig;
    }

    public MeshFilter Crescent { get; }
    public AnimationClip Stride { get; }
    public GameObject StrideRig { get; }

    /// <summary>The body prefab, or null for the run's default body.</summary>
    /// <remarks>
    /// Read with Unity's <c>==</c>, never <c>is null</c>: a prefab deleted from the project is a live
    /// reference that only the engine's operator calls null.
    /// </remarks>
    public GameObject Body { get; }

    public PetView Pet { get; }

    /// <summary>BT-07b: the boar's body, or null for a class with no boar (it then wears <see cref="Pet"/>).</summary>
    public PetView Boar { get; }

    /// <summary>The shot prefab, or null for the run's default shot.</summary>
    /// <remarks>
    /// Read with Unity's <c>==</c> for <see cref="Body"/>'s reason. Read by <c>ProjectileViews</c>
    /// on every shot the player fires, which is why it is the component the pool hands out rather
    /// than a <see cref="GameObject"/> to look it up on.
    /// </remarks>
    public ProjectileView Projectile { get; }

    /// <summary>
    /// The shot a Volley's arrows fly, or null for <see cref="Projectile"/> (RS-07b). Read with
    /// Unity's <c>==</c> for <see cref="Body"/>'s reason.
    /// </summary>
    public ProjectileView VolleyProjectile { get; }

    /// <summary>
    /// The tree node the HUD draws this class's volley as, or <c>default</c> for none (UI-01e).
    /// </summary>
    /// <remarks>
    /// <b>Authored, not inferred.</b> The volley is a counter on the class's weapon, and which node
    /// turns it on is the tree's business; inferring the picture from <em>"the first taken node that
    /// moves <c>VolleyEvery</c>"</em> would read effects to decide an icon. So the class names the
    /// node, and <c>AutoCastRow</c> asks <c>SkillIconBook</c> for its icon.
    /// </remarks>
    public ContentId VolleyNode { get; }

    /// <summary>
    /// The emblem on the class plate under the tree (UI-04c), or null for none: the plate then shows the
    /// class name alone. Read with Unity's <c>==</c> for <see cref="Body"/>'s reason.
    /// </summary>
    public Sprite Emblem { get; }

    /// <summary>
    /// The icon of the class's Space move — the Ranger's Roll — on the class page's skill strip
    /// (UI-05d), or null for the placeholder. Read with Unity's <c>==</c> for <see cref="Body"/>'s reason.
    /// </summary>
    public Sprite SpaceIcon { get; }

    /// <summary>
    /// What the Space move is called, or <c>default</c> for unnamed. The move's numbers are core's
    /// (<c>MovementSkillSpec</c>) and carry no text, so its words are authored here, beside its icon.
    /// </summary>
    public LocKey SpaceNameKey { get; }

    /// <summary>The Space move's one line, or <c>default</c> for none.</summary>
    public LocKey SpaceDescriptionKey { get; }

    /// <summary>
    /// The class's avatar, a baked render of its body or a painted one put in its place (UI-12a), or
    /// null for none: the screens then fall back to <see cref="Emblem"/>. Read with Unity's <c>==</c>
    /// for <see cref="Body"/>'s reason.
    /// </summary>
    public Sprite Portrait { get; }

    /// <summary>
    /// What the basic attack is called on the hero page (UI-12c), or <c>default</c> for none: the page
    /// then draws no attack entry. Authored here, beside the Space move's, for its reason.
    /// </summary>
    public LocKey AttackNameKey { get; }

    /// <summary>The basic attack's one line, or <c>default</c> for none.</summary>
    public LocKey AttackDescriptionKey { get; }
}

/// <summary>
/// Class id → its look, built once at boot from the same definitions the <c>ContentCatalog</c> is
/// built from. The body half of a <c>CharacterDefinition</c>, kept out of core.
/// </summary>
/// <remarks>
/// <para>
/// <see cref="EnemyLookBook"/>'s shape and its rules (RS-02b rule 1), for its reason: the catalog
/// lives in core and a <see cref="GameObject"/> cannot (AR §2), so what a class <em>is</em> goes to
/// core and what it <em>looks like</em> stays here.
/// </para>
/// <para>
/// Registered as a root singleton by <c>BootInstaller</c> and resolved by <c>RunScope</c>, which
/// reads a body once, when a run raises it, and hands the book to <c>ProjectileViews</c>, which
/// reads a projectile on every shot.
/// </para>
/// </remarks>
public sealed class CharacterLookBook
{
    private readonly Dictionary<ContentId, CharacterLook> _looks;

    /// <param name="looks">
    /// Every authored look, keyed by class id. Copied; the caller's dictionary is not retained.
    /// </param>
    /// <exception cref="ArgumentNullException"><paramref name="looks"/> is null.</exception>
    /// <exception cref="ArgumentException">
    /// Two entries share an id, or an entry is keyed by <c>default(ContentId)</c>. The catalog's own
    /// rule, repeated because this is a second index over the same assets and a duplicate would
    /// otherwise keep whichever one the source enumerated last, in silence.
    /// </exception>
    public CharacterLookBook(IReadOnlyDictionary<ContentId, CharacterLook> looks)
    {
        if (looks is null)
        {
            throw new ArgumentNullException(nameof(looks));
        }

        _looks = new Dictionary<ContentId, CharacterLook>(looks.Count);

        foreach (KeyValuePair<ContentId, CharacterLook> entry in looks)
        {
            if (entry.Key.Value is null)
            {
                throw new ArgumentException(
                    "A look is keyed by default(ContentId), which names no class. Every entry " +
                    "must carry the id of the CharacterDefinition it came from.",
                    nameof(looks));
            }

            if (_looks.ContainsKey(entry.Key))
            {
                throw new ArgumentException(
                    $"Two looks are keyed '{entry.Key.Value}'. One class has one look; a duplicate " +
                    "means two definitions share an id, which ContentCatalog refuses outright.",
                    nameof(looks));
            }

            _looks.Add(entry.Key, entry.Value);
        }
    }

    /// <summary>
    /// The look authored for <paramref name="characterId"/>, or the default look — a null
    /// <see cref="CharacterLook.Body"/> — for an id nobody authored one for.
    /// </summary>
    /// <remarks>
    /// Never throws, including on <c>default(ContentId)</c>, for <see cref="EnemyLookBook.For"/>'s
    /// reason: a missing body is not worth ending a run over, and the default body is legible as the
    /// player even when it is the wrong one.
    /// </remarks>
    public CharacterLook For(ContentId characterId)
        => _looks.TryGetValue(characterId, out CharacterLook look) ? look : default;

    /// <summary>
    /// Every class's look, in no particular order: for <c>ProjectileViews</c>, which prewarms each
    /// named shot's pools while the run is composed (RS-06b).
    /// </summary>
    public IReadOnlyCollection<CharacterLook> All => _looks.Values;
}
