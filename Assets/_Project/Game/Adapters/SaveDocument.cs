using System;
using System.IO;
using System.Text.RegularExpressions;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Soulvail.Core.Content;
using Soulvail.Core.Save;

namespace Soulvail.Game.Adapters;

// JsonUtility writes the original mirrors. On input it silently supplies zeroes for absent
// keys and coerces mismatched types. Require the fields belonging to the source version.
internal sealed class SaveDocument
{
    // Json.NET also accepts JavaScript extensions (single quotes, comments, octal
    // numbers and trailing commas). Reject those before a permissive parse can change
    // a wallet value. JsonTextReader still owns document structure and escaping.
    private const string StringToken = @"""(?>[^""\\\x00-\x1F]+|\\(?:[""\\/bfnrt]|u[0-9a-fA-F]{4}))*""";
    private const string NumberToken = @"-?(?:0|[1-9][0-9]*)(?:\.[0-9]+)?(?:[eE][+-]?[0-9]+)?";
    private const string Tokens = @"\A(?>[ \t\r\n{}\[\]:]+|,(?![ \t\r\n]*[}\]])|" + StringToken
        + "|(?:" + NumberToken + @"|true|false|null)(?=[ \t\r\n,}\]]|\z))*\z";

    private readonly JObject _fields;

    public SaveDocument(string json, int maximum)
    {
        if (!Regex.IsMatch(json, Tokens, RegexOptions.CultureInvariant))
            throw new JsonReaderException("Invalid JSON token.");

        using var reader = new JsonTextReader(new StringReader(json)) { DateParseHandling = DateParseHandling.None };
        _fields = JObject.Load(reader, new JsonLoadSettings
        {
            DuplicatePropertyNameHandling = DuplicatePropertyNameHandling.Error
        });
        if (reader.Read())
            throw new JsonReaderException("Unexpected data after save.");

        Version = (int)Require("version", JTokenType.Integer);
        if (Version < 1 || Version > maximum)
            throw new NotSupportedException($"Unsupported save version {Version}.");
    }

    public int Version { get; }

    private SaveDocument(JObject fields, int version)
    {
        _fields = fields;
        Version = version;
    }

    public SaveDocument Child(string key) => new((JObject)Require(key, JTokenType.Object), Version);

    public T[] ArrayOf<T>(string key, int maximum, Func<SaveDocument, T> decode)
    {
        var rows = (JArray)Require(key, JTokenType.Array);
        if (rows.Count > maximum)
            throw Invalid(key);
        var result = new T[rows.Count];
        for (int i = 0; i < result.Length; i++)
            result[i] = rows[i] is JObject row ? decode(new SaveDocument(row, Version)) : throw Invalid(key);
        return result;
    }

    public long Long(string key) => (long)Require(key, JTokenType.Integer);

    public T Choice<T>(string key) where T : struct, Enum =>
        Enum.TryParse(Text(key), out T choice) && Enum.GetName(typeof(T), choice) == Text(key)
            ? choice : throw Invalid(key);

    public int Integer(string key, int since = 1, int fallback = 0) =>
        Version < since ? fallback : (int)Require(key, JTokenType.Integer);

    public ulong Stream(string key) => (ulong)Require(key, JTokenType.Integer);

    public bool Flag(string key, int since = 1) =>
        Version >= since && (bool)Require(key, JTokenType.Boolean);

    public float Number(string key, int since = 1)
    {
        if (Version < since)
            return 0f;
        return (float)Double(key);
    }

    public double Double(string key) => _fields[key]?.Type is JTokenType.Integer or JTokenType.Float
        ? (double)_fields[key] : throw Invalid(key);

    public string Text(string key, int since = 1) =>
        Version < since ? string.Empty : (string)Require(key, JTokenType.String);

    public ContentId Id(string key) => new(Text(key));

    public ContentId Selection(string key) =>
        Text(key, 5) is { Length: > 0 } id ? new ContentId(id) : default;

    public ContentId[] Ids(string key, int since, bool slots = false, int maximum = 4096)
    {
        if (Version < since)
            return Array.Empty<ContentId>();

        var values = (JArray)Require(key, JTokenType.Array);
        if (values.Count > maximum)
            throw Invalid(key);
        var ids = new ContentId[values.Count];
        for (int i = 0; i < ids.Length; i++)
        {
            if (values[i].Type != JTokenType.String)
                throw Invalid(key);

            string value = (string)values[i];
            if (!slots || value.Length != 0)
                ids[i] = new ContentId(value);
        }

        return ids;
    }

    public ModeBest[] BestStages()
    {
        if (Version < 5)
            return Array.Empty<ModeBest>();

        ContentId[] ids = Ids("bestStageModeIds", 5);
        var stages = (JArray)Require("bestStages", JTokenType.Array);
        if (stages.Count != ids.Length)
            throw Invalid("bestStages");

        var rows = new ModeBest[ids.Length];
        for (int i = 0; i < rows.Length; i++)
        {
            if (stages[i].Type != JTokenType.Integer)
                throw Invalid("bestStages");
            rows[i] = new ModeBest(ids[i], (int)stages[i]);
        }

        return rows;
    }

    public ArenaProgress Arena()
    {
        if (Version < 6)
            return ArenaProgress.Empty;

        ContentId[] heroes = Ids("arenaHeroIds", 6, maximum: 256);
        var waves = (JArray)Require("arenaBestWaves", JTokenType.Array);
        if (waves.Count != heroes.Length)
            throw Invalid("arenaBestWaves");
        var rows = new ArenaBest[heroes.Length];
        for (int i = 0; i < rows.Length; i++)
        {
            if (waves[i].Type != JTokenType.Integer)
                throw Invalid("arenaBestWaves");
            rows[i] = new ArenaBest(heroes[i], (int)waves[i]);
        }

        Guid attempt = Guid.ParseExact(Text("arenaReceiptAttempt"), "N");
        string hero = Text("arenaReceiptHero");
        int wave = Integer("arenaReceiptWave");
        int paid = Integer("arenaBasePaid");
        bool bonus = Flag("arenaBonusClaimed");
        ArenaReceipt? receipt = null;
        if (attempt != Guid.Empty)
            receipt = new ArenaReceipt(attempt, new ContentId(hero), wave, paid, bonus);
        else if (hero.Length != 0 || wave != 0 || paid != 0 || bonus)
            throw Invalid("arenaReceiptAttempt");

        int seed = Integer("testStartSeed");
        bool excluded = Flag("hasTestStartSeed");
        if (!excluded && seed != 0)
            throw Invalid("testStartSeed");

        return new ArenaProgress(Guid.ParseExact(Text("lineage"), "N"), Flag("arenaUnlocked"), rows,
            Guid.ParseExact(Text("arenaActiveAttempt"), "N"),
            (long)Require("arenaSettledSequence", JTokenType.Integer), receipt, excluded ? seed : null);
    }

    public bool Has(string key) => _fields.ContainsKey(key);

    private JToken Require(string key, JTokenType type) =>
        _fields[key]?.Type == type ? _fields[key] : throw Invalid(key);

    private static FormatException Invalid(string key) => new($"Missing or invalid field '{key}'.");
}
