#:property PublishAot=false

using System.Security.Cryptography;

const string Asset = "ProjectSettings/TimeManager.asset";
const string Snapshot = "Logs/UnityChecks/TimeManager.snapshot";

try
{
    if (args.Length != 1 || args[0] is not ("capture" or "restore"))
    {
        throw new InvalidOperationException("Usage: dotnet run --file Tools/UnityTimeManagerCleanup.cs -- capture|restore");
    }

    if (args[0] == "capture")
    {
        byte[] original = File.ReadAllBytes(Asset);
        if (original.Length == 0)
        {
            throw new InvalidOperationException($"Cannot capture empty {Asset}.");
        }

        Directory.CreateDirectory("Logs/UnityChecks");
        // Never replace an outstanding snapshot from an interrupted check.
        using var snapshot = File.Open(Snapshot, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        snapshot.Write(SHA256.HashData(original));
        snapshot.Write(original);
        Console.WriteLine($"Captured {Asset} in {Snapshot}.");
        return 0;
    }

    Restore(ReadSnapshot());
    File.Delete(Snapshot);
    Console.WriteLine($"Verified original bytes of {Asset} and removed {Snapshot}.");
    return 0;
}
catch (Exception error) when (error is IOException or UnauthorizedAccessException or InvalidOperationException)
{
    Console.Error.WriteLine($"TimeManager cleanup failed: {error.Message}");
    return 1;
}

static ReadOnlySpan<byte> ReadSnapshot()
{
    ReadOnlySpan<byte> saved = File.ReadAllBytes(Snapshot);
    const int size = SHA256.HashSizeInBytes;
    if (saved.Length <= size || !saved[..size].SequenceEqual(SHA256.HashData(saved[size..])))
    {
        throw new InvalidOperationException($"Invalid snapshot: {Snapshot}");
    }

    return saved[size..];
}

static bool IsUnityBackfill(ReadOnlySpan<byte> original, ReadOnlySpan<byte> current)
{
    // Unity 6000.3.23f1 backfills only the scalar timestep (Docs/Traps.md).
    ReadOnlySpan<byte> scalar = "\n  Fixed Timestep: 0.02\n"u8;
    ReadOnlySpan<byte> backfill =
        "\n  serializedVersion: 2\n  Fixed Timestep:\n"u8 +
        "    m_Count: 2822399\n    m_Rate:\n"u8 +
        "      m_Denominator: 1\n      m_Numerator: 141120000\n"u8;
    int start = original.IndexOf(scalar);
    if (start < 0)
    {
        return false;
    }

    byte[] expected = [.. original[..start], .. backfill, .. original[(start + scalar.Length)..]];
    return current.SequenceEqual(expected);
}

static void Restore(ReadOnlySpan<byte> original)
{
    // Keep the file exclusively open from comparison through readback.
    using var asset = File.Open(Asset, FileMode.Open, FileAccess.ReadWrite, FileShare.None);
    byte[] current = new byte[asset.Length];
    asset.ReadExactly(current);
    if (current.AsSpan().SequenceEqual(original))
    {
        return;
    }

    if (!IsUnityBackfill(original, current))
    {
        throw new InvalidOperationException($"Unexpected changes in {Asset}. Preserving the file and {Snapshot}.");
    }

    asset.Position = 0;
    asset.Write(original);
    asset.SetLength(original.Length);
    asset.Flush();
    asset.Position = 0;
    Span<byte> restored = current.AsSpan(0, original.Length);
    asset.ReadExactly(restored);
    if (asset.Length != original.Length || !restored.SequenceEqual(original))
    {
        throw new IOException($"Could not verify restored bytes of {Asset}.");
    }
}
