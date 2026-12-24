using System;
using Soulvail.Core.Save;

namespace Soulvail.Game.Composition;

/// <summary>Terminal and unbound attempts are evidence, never empty slots.</summary>
public sealed class SavedArena
{
    private ArenaSnapshot? _value;
    internal bool Held { get; set; }

    public SaveStatus Status { get; private set; }
    public bool IsPresent => _value.HasValue;
    public ArenaSnapshot Value => _value ?? throw new InvalidOperationException("No Arena snapshot loaded.");

    internal void Apply(SaveRead<ArenaSnapshot> read)
    {
        Status = read.Status;
        _value = read.HasValue ? read.Value : null;
    }
}
