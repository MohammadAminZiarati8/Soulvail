#:property PublishAot=false

using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;

const string TimeManagerPath = "ProjectSettings/TimeManager.asset";

try
{
    bool checkOnly = args.FirstOrDefault() == "--check";
    bool restoreTimeManager = args.FirstOrDefault() == "--restore-time-manager";
    string[] command = checkOnly || restoreTimeManager ? args[1..] : args;
    string[] fixtures = command.Skip(1).ToArray();
    if (!(checkOnly && command.Length == 0) &&
        (command.Length < 2 || command[0] is not ("EditMode" or "PlayMode") ||
         fixtures.Any(name => !Regex.IsMatch(name, @"\A[A-Za-z_]\w*(?:[.+][A-Za-z_]\w*)*\z")) ||
         fixtures.Distinct(StringComparer.Ordinal).Count() != fixtures.Length))
    {
        throw new InvalidOperationException(
            "Usage: dotnet run --file Tools/UnityChecks.cs -- [--check|--restore-time-manager] EditMode|PlayMode Fixture [Fixture ...]\n" +
            "Pass --check alone to verify Editor discovery.");
    }

    string project = Directory.GetCurrentDirectory();
    string versionFile = Path.Combine(project, "ProjectSettings", "ProjectVersion.txt");
    var versionMatch = Regex.Match(File.ReadAllText(versionFile), @"(?m)^m_EditorVersion:[ \t]*(\d+\.\d+\.\d+[abfp]\d+)[ \t]*\r?$");
    if (!versionMatch.Success || !Directory.Exists(Path.Combine(project, "Assets")))
    {
        throw new InvalidOperationException("Run from the Unity project root with a valid ProjectSettings/ProjectVersion.txt.");
    }

    string version = versionMatch.Groups[1].Value;
    string editor = FindEditor(version);
    Console.WriteLine($"Project requires Unity {version}. Editor: {editor}");
    if (checkOnly)
    {
        return 0;
    }

    if (File.Exists(Path.Combine(project, "Temp", "UnityLockfile")))
    {
        throw new InvalidOperationException("The project has an Editor lock. Use an unlocked worktree.");
    }

    byte[]? originalTimeManager = restoreTimeManager ? ReadCleanTimeManager() : null;
    string output = Path.Combine(project, "Logs", "UnityChecks", Guid.NewGuid().ToString("N"));
    Directory.CreateDirectory(output);
    string resultPath = Path.Combine(output, "results.xml");
    string logPath = Path.Combine(output, "editor.log");

    // Unity applies the regex to full NUnit names, including the test method.
    string filter = string.Join("|", fixtures.Select(name =>
        (name.Contains('.') ? "^" : @"(?:^|\.)") + Regex.Escape(name) + @"(?:[.(]|$)"));
    var start = new ProcessStartInfo(editor) { UseShellExecute = false, WorkingDirectory = project };
    string[] arguments =
    [
        "-batchmode", "-forgetProjectPath", "-projectPath", project, "-runTests",
        "-testPlatform", command[0], "-testFilter", filter, "-testResults", resultPath, "-logFile", logPath
    ];
    foreach (string argument in arguments)
    {
        start.ArgumentList.Add(argument);
    }

    Console.WriteLine($"Editor log: {logPath}\nNUnit XML: {resultPath}");
    DateTimeOffset launchTime = DateTimeOffset.FromUnixTimeSeconds(DateTimeOffset.UtcNow.ToUnixTimeSeconds());
    using var process = Process.Start(start) ?? throw new InvalidOperationException("Unity Editor did not start.");
    process.WaitForExit();

    try
    {
        if (process.ExitCode != 0)
        {
            Console.Error.WriteLine($"Unity Editor exited with code {process.ExitCode}.");
        }

        if (!File.Exists(logPath))
        {
            throw new InvalidOperationException("Unity Editor produced no log.");
        }

        if (File.ReadLines(logPath).Any(line => Regex.IsMatch(line,
            @"\berror CS\d+\b|Scripts have compiler errors|Compilation failed", RegexOptions.IgnoreCase)))
        {
            throw new InvalidOperationException("Unity reported a compilation error. See the Editor log.");
        }

        bool passed = CheckResults(resultPath, launchTime, fixtures);
        return passed && process.ExitCode == 0 ? 0 : 1;
    }
    finally
    {
        if (originalTimeManager != null)
        {
            RestoreTimeManager(originalTimeManager, output);
        }
    }
}
catch (Exception error) when (error is IOException or UnauthorizedAccessException or
    InvalidOperationException or ArgumentException or System.ComponentModel.Win32Exception or XmlException)
{
    Console.Error.WriteLine(error.Message);
    return 1;
}

static byte[] ReadCleanTimeManager()
{
    var status = new ProcessStartInfo("git")
    {
        UseShellExecute = false,
        RedirectStandardOutput = true,
        ArgumentList = { "status", "--porcelain", "--", TimeManagerPath }
    };
    using var git = Process.Start(status) ?? throw new InvalidOperationException("Git did not start.");
    string changes = git.StandardOutput.ReadToEnd();
    git.WaitForExit();
    if (git.ExitCode != 0 || changes.Length != 0)
    {
        throw new InvalidOperationException($"Refusing to start Unity. {TimeManagerPath} must be clean in the index and working tree.");
    }

    return File.ReadAllBytes(TimeManagerPath);
}

static void RestoreTimeManager(byte[] original, string output)
{
    byte[] current = File.ReadAllBytes(TimeManagerPath);
    if (current.AsSpan().SequenceEqual(original))
    {
        return;
    }

    // Unity 6000.3.23f1 reserializes the 0.02 s timestep as a rational number on exit.
    // Leave any other edits in place for inspection.
    const string serialized = """
          serializedVersion: 2
          Fixed Timestep:
            m_Count: 2822399
            m_Rate:
              m_Denominator: 1
              m_Numerator: 141120000
        """;
    string expected = Encoding.UTF8.GetString(original).Replace("\n  Fixed Timestep: 0.02\n", $"\n{serialized}\n");
    if (!current.AsSpan().SequenceEqual(Encoding.UTF8.GetBytes(expected)))
    {
        throw new InvalidOperationException($"Unexpected changes to {TimeManagerPath}. The file was left untouched.");
    }

    string replacement = Path.Combine(output, "TimeManager.asset");
    File.WriteAllBytes(replacement, original);
    File.Move(replacement, TimeManagerPath, overwrite: true);
    Console.WriteLine($"Restored {TimeManagerPath} after Unity exited.");
}

static string FindEditor(string version)
{
    if (Environment.GetEnvironmentVariable("UNITY_EDITOR_PATH") is { Length: > 0 } path)
    {
        string fullPath = Path.GetFullPath(path);
        return File.Exists(fullPath) ? fullPath :
            throw new InvalidOperationException($"UNITY_EDITOR_PATH does not exist: {fullPath}");
    }

    string candidate;
    if (OperatingSystem.IsWindows())
    {
        string programFiles = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
        candidate = Path.Combine(programFiles, "Unity", "Hub", "Editor", version, "Editor", "Unity.exe");
    }
    else if (OperatingSystem.IsLinux())
    {
        string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        candidate = Path.Combine(home, "Unity", "Hub", "Editor", version, "Editor", "Unity");
    }
    else
    {
        throw new InvalidOperationException("Set UNITY_EDITOR_PATH to the pinned Unity Editor executable.");
    }

    return File.Exists(candidate) ? candidate :
        throw new InvalidOperationException($"Unity {version} was not found at {candidate}. Set UNITY_EDITOR_PATH to the pinned Editor executable.");
}

static bool CheckResults(string path, DateTimeOffset launchTime, string[] fixtures)
{
    if (!File.Exists(path) || File.GetLastWriteTimeUtc(path) < launchTime.UtcDateTime)
    {
        throw new InvalidOperationException("Unity did not write a fresh NUnit result file.");
    }

    XElement run = XDocument.Load(path).Root ?? throw new InvalidOperationException("NUnit XML has no root.");
    if (run.Name != "test-run" ||
        !DateTimeOffset.TryParse((string?)run.Attribute("start-time"), CultureInfo.InvariantCulture,
            DateTimeStyles.AssumeUniversal, out DateTimeOffset testStart) || testStart < launchTime)
    {
        throw new InvalidOperationException("NUnit XML is invalid or predates this invocation.");
    }

    XElement[] cases = run.Descendants("test-case").ToArray();
    int passed = cases.Count(test => (string?)test.Attribute("result") == "Passed");
    int failed = cases.Count(test => (string?)test.Attribute("result") == "Failed");
    int inconclusive = cases.Count(test => (string?)test.Attribute("result") == "Inconclusive");
    int skipped = cases.Length - passed - failed - inconclusive;
    Console.WriteLine($"NUnit: {passed} passed, {failed} failed, {inconclusive} inconclusive, {skipped} skipped.");
    foreach (XElement test in cases.Where(test => (string?)test.Attribute("result") is "Failed" or "Inconclusive"))
    {
        Console.Error.WriteLine($"{test.Attribute("result")?.Value}: {test.Attribute("fullname")?.Value}");
        // The harness captures console output, while the NUnit XML stays in the worktree that ran Unity.
        XElement? failure = test.Element("failure");
        string? message = (failure ?? test.Element("reason"))?.Element("message")?.Value.Trim();
        if (!string.IsNullOrEmpty(message))
        {
            Console.Error.WriteLine(message);
        }

        string? trace = failure?.Element("stack-trace")?.Value.Trim();
        if (!string.IsNullOrEmpty(trace))
        {
            Console.Error.WriteLine(trace);
        }
    }

    bool allFixturesRan = true;
    foreach (string fixture in fixtures)
    {
        if (!cases.Any(test => MatchesFixture(test, fixture) &&
            (string?)test.Attribute("result") is "Passed" or "Failed" or "Inconclusive"))
        {
            Console.Error.WriteLine($"No tests executed for fixture {fixture}.");
            allFixturesRan = false;
        }
    }

    return allFixturesRan && failed == 0 && inconclusive == 0 && (string?)run.Attribute("result") == "Passed";
}

static bool MatchesFixture(XElement test, string fixture)
{
    string className = (string?)test.Attribute("classname") ?? "";
    return className == fixture || (!fixture.Contains('.') && className.EndsWith("." + fixture, StringComparison.Ordinal));
}
