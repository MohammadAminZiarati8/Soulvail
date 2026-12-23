using System;

namespace Soulvail.Core.Save;

public enum SaveStatus
{
    Invalid, // A default result must fail closed.
    Loaded,
    Missing,
    Corrupt,
    Unsupported,
    Unavailable,
    RecoveryRequired
}

/// <summary>Missing alone authorizes initialization. A failed read never supplies a fallback.</summary>
public readonly struct SaveRead<T> where T : struct
{
    private readonly T _value;

    private SaveRead(SaveStatus status, T value, string diagnostic)
    {
        Status = status;
        _value = value;
        Diagnostic = diagnostic;
    }

    public SaveStatus Status { get; }
    public string Diagnostic { get; }
    public bool HasValue => Status == SaveStatus.Loaded;
    public bool Resolved => HasValue || Status == SaveStatus.Missing;
    public T Value => HasValue ? _value : throw new InvalidOperationException($"{Status} — {Diagnostic}");

    public static SaveRead<T> Loaded(T value) => new(SaveStatus.Loaded, value, null);
    public static SaveRead<T> Missing => new(SaveStatus.Missing, default, null);

    public static SaveRead<T> Failed(SaveStatus status, string reason)
    {
        if (status is SaveStatus.Loaded or SaveStatus.Missing)
            throw new ArgumentOutOfRangeException(nameof(status));

        return new SaveRead<T>(status, default, reason);
    }
}
