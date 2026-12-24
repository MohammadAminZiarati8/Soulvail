using System;
using System.Collections.Generic;
using System.IO;
using Soulvail.Game.Adapters;
using UnityEngine;
using UnityEngine.TestTools;
using Process = System.Diagnostics.Process;

namespace Soulvail.Tests.PlayMode.Support;

/// <summary>
/// Park the machine's saves before Boot constructs its store and restore them after leaving Play.
/// Unity constructs separate setup and cleanup instances across a domain reload. Its process
/// survives that reload, so a second setup must refuse a live owner, even from another Editor.
/// </summary>
/// <remarks>
/// Keep both attributes on every fixture. Assembly attributes need a UnityEditor.TestRunner
/// reference that this assembly does not have. SaveShelterTests checks the fixture list.
/// </remarks>
public sealed class SaveShelter : IPrebuildSetup, IPostBuildCleanup
{
    public const string FolderName = "PlayModeShelter";
    private const string AbsentSuffix = ".absent";
    private const string OwnerFile = "owner.pid";

    private readonly string _directory;
    private readonly string _shelter;
    private readonly string _owner;
    private readonly string[] _names =
    {
        LocalJsonSaveStore.RunFileName, LocalJsonSaveStore.ProfileFileName, LocalJsonSaveStore.ArenaFileName,
    };
    private readonly string[] _suffixes = { "", ".tmp", ".bak", ".backup" };
    private bool _canCleanActive;

    public SaveShelter()
        : this(Application.persistentDataPath)
    {
        _canCleanActive = true; // Unity's separate post-build instance.
    }

    /// <summary>Failure simulations always supply a disposable directory.</summary>
    public SaveShelter(string directory)
    {
        if (string.IsNullOrWhiteSpace(directory))
            throw new ArgumentException("A shelter needs the save directory.", nameof(directory));

        _directory = directory;
        _shelter = Path.Combine(directory, FolderName);
        _owner = Path.Combine(_shelter, OwnerFile);
    }

    private IEnumerable<string> Paths()
    {
        foreach (string name in _names)
            foreach (string suffix in _suffixes)
                yield return name + suffix;
    }

    public void Setup()
    {
        if (Directory.Exists(_shelter))
        {
            if (HasLiveOwner())
                throw new InvalidOperationException($"A PlayMode run already owns {_shelter}.");

            Debug.LogWarning($"A PlayMode run left the saves sheltered in {_shelter}. Recovering before setup.");
            Restore(recovering: true);
        }

        Directory.CreateDirectory(_shelter);
        using var process = Process.GetCurrentProcess();
        using (var stream = File.Open(_owner, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            stream.Write(BitConverter.GetBytes(process.Id), 0, sizeof(int));
        _canCleanActive = true;

        try
        {
            foreach (string name in Paths())
            {
                string live = Path.Combine(_directory, name);
                string kept = Path.Combine(_shelter, name);
                if (IsFile(live))
                    File.Move(live, kept);
                else
                    File.Create(kept + AbsentSuffix).Dispose();
            }
        }
        catch
        {
            // A failed setup may never receive Unity's post-build callback.
            Restore(recovering: true);
            throw;
        }
    }

    public void Cleanup()
    {
        if (!Directory.Exists(_shelter))
            return;

        bool active = HasLiveOwner();
        if (active && !_canCleanActive)
            throw new InvalidOperationException($"Another shelter owns {_shelter}.");

        Restore(recovering: !active);
    }

    private bool HasLiveOwner()
    {
        if ((File.GetAttributes(_shelter) & FileAttributes.ReparsePoint) != 0)
            throw new IOException($"Refusing to follow a linked shelter: {_shelter}.");

        if (!IsFile(_owner))
            return false; // Legacy shelter or interruption before the first move.

        byte[] bytes = File.ReadAllBytes(_owner);
        if (bytes.Length < sizeof(int))
            return false; // Interrupted claim, before any move.
        if (bytes.Length != sizeof(int) || BitConverter.ToInt32(bytes, 0) <= 0)
            throw new IOException($"Invalid shelter owner in {_owner}.");

        int pid = BitConverter.ToInt32(bytes, 0);
        using var current = Process.GetCurrentProcess();
        if (pid == current.Id)
            return true;

        try
        {
            using var other = Process.GetProcessById(pid);
            if (!other.HasExited)
                throw new InvalidOperationException($"Process {pid} still owns {_shelter}.");
        }
        catch (ArgumentException)
        {
            // The previous Editor exited without cleanup.
        }

        return false;
    }

    private void Restore(bool recovering)
    {
        string conflicts = null;
        foreach (string name in Paths())
        {
            string kept = Path.Combine(_shelter, name);
            string absent = kept + AbsentSuffix;
            bool present = IsFile(kept);
            bool missing = IsFile(absent);
            if (!present && !missing)
                continue; // Never moved, or already restored before interruption.
            if (present && missing || missing && new FileInfo(absent).Length != 0)
                throw new IOException($"Ambiguous shelter record for {name}.");

            string live = Path.Combine(_directory, name);
            if (IsFile(live))
            {
                if (recovering)
                {
                    // Ordinary Play may have written progress after an Editor crash.
                    if (conflicts == null)
                    {
                        conflicts = Directory.CreateDirectory(_shelter + "-recovered-" + Guid.NewGuid().ToString("N")).FullName;
                        Debug.LogWarning($"Preserving conflicting live files in {conflicts}.");
                    }
                    File.Move(live, Path.Combine(conflicts, name));
                }
                else
                    File.Delete(live);
            }

            // Consume each record last. A retry can finish even after removing a test file.
            if (present)
                File.Move(kept, live);
            else
                File.Delete(absent);
        }

        File.Delete(_owner);
        _canCleanActive = false;
        Directory.Delete(_shelter); // Never recursively remove unknown entries.
    }

    private static bool IsFile(string path)
    {
        // File.Exists also returns false for access errors. Never record those as absence.
        try
        {
            if ((File.GetAttributes(path) & (FileAttributes.Directory | FileAttributes.ReparsePoint)) != 0)
                throw new IOException($"Expected a regular file at {path}.");
            return true;
        }
        catch (FileNotFoundException)
        {
            return false;
        }
    }
}
