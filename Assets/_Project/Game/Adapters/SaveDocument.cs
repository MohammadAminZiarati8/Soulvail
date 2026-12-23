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

    public int Integer(string key, int since = 1, int fallback = 0) =>
        Version < since ? fallback : (int)Require(key, JTokenType.Integer);

    public ulong Stream(string key) => (ulong)Require(key, JTokenType.Integer);

    public bool Flag(string key, int since = 1) =>
        Version >= since && (bool)Require(key, JTokenType.Boolean);

    public float Number(string key, int since = 1)
    {
        if (Version < since)
            return 0f;
        if (_fields[key]?.Type is not (JTokenType.Integer or JTokenType.Float))
            throw Invalid(key);

        return (float)_fields[key];
    }

    public string Text(string key, int since = 1) =>
        Version < since ? string.Empty : (string)Require(key, JTokenType.String);

    public ContentId Id(string key) => new(Text(key));

    public ContentId Selection(string key) =>
        Text(key, 5) is { Length: > 0 } id ? new ContentId(id) : default;

    public ContentId[] Ids(string key, int since, bool slots = false)
    {
        if (Version < since)
            return Array.Empty<ContentId>();

        var values = (JArray)Require(key, JTokenType.Array);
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

    public bool Has(string key) => _fields.ContainsKey(key);

    private JToken Require(string key, JTokenType type) =>
        _fields[key]?.Type == type ? _fields[key] : throw Invalid(key);

    private static FormatException Invalid(string key) => new($"Missing or invalid field '{key}'.");
}
