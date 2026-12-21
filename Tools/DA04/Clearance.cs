#:property PublishAot=false
// Standalone .NET 10 offline analysis of Unity BakeMesh output.
using V = System.Numerics.Vector3;
using System.Globalization;
CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
var dir = Path.GetFullPath("Builds/DA04");
var names = File.ReadAllLines(Path.Combine(dir, "surfaces.txt"));
(int n, int[] t, V[] p) Read(string file)
{
    using var r = new BinaryReader(File.OpenRead(Path.Combine(dir, "B." + file)));
    int n = r.ReadInt32(), m = r.ReadInt32();
    return (n, Enumerable.Range(0, m).Select(_ => r.ReadInt32()).ToArray(), Enumerable.Range(0, n).Select(_ => new V(r.ReadSingle(), r.ReadSingle(), r.ReadSingle())).ToArray());
}
var body = Read("body");
var fan = Read("fan");
var parts = new Dictionary<string, List<int>>();
void Part(string name, int index)
{
    if (!parts.TryGetValue(name, out var list))
        parts[name] = list = new();
    list.Add(index);
}
for (int i = 0; i < body.t.Length; i += 3)
{
    var a = names[body.t[i]].Split(" / ");
    string group = a[0], label = a[1];
    Part(group, i);
    if (group.StartsWith("Hand") || group.StartsWith("Arm") || group.StartsWith("Leg") || group == "Hair" || group == "Wrap" || group == "Head")
        Part(group + "." + label, i);
}
int stride = fan.n + 4;
var indices = body.t.Concat(fan.t.Select(x => x + body.n)).Concat(fan.t.Select(x => x + body.n + stride)).ToArray();
var pairs = new List<(string, string)>();
foreach (string s in new[] { ".l", ".r" })
{
    string opp = s == ".l" ? ".r" : ".l";
    int off = body.t.Length + (s == ".l" ? 0 : fan.t.Length);
    for (int i = 0; i < fan.t.Length; i += 3)
    {
        var p = fan.t[i..(i + 3)].Select(j => fan.p[j]).ToArray();
        Part("Fan" + s, i + off);
        string key = p.All(v => Math.Abs(v.Z) > .117f && Math.Abs(v.X) < .016f) ? "Handle" :
            p.Max(v => v.Length()) > .065f ? "WebBlade" : p.Max(v => v.Length()) > .04f ? "Cap" : "Pin";
        Part(key + s, i + off);
    }
    foreach (string group in new[] { "Head", "Hair.High tail", "Hair.High knot", "Hair.Upper ribbon", "Hair.Lower ribbon", "Torso", "Wrap", "Arm" + s, "Arm" + opp, "Leg" + s, "Boot" + s, "Hand" + opp })
        pairs.Add(("Fan" + s, group));
    foreach (string group in new[] { "Leg" + opp, "Boot" + opp, "Head.Headband", "Head.Cheek lock", "Head.Cheek lock.001", "Wrap.Hip sundial", "Arm" + s + ".Deltoid" })
        pairs.Add(("Fan" + s, group));
    pairs.Add(("Arm" + s, "Hair"));
    pairs.Add(("Arm" + s, "Hand" + opp));
    pairs.Add(("Arm" + s + ".Bracer", "Head"));
    pairs.Add(("Arm" + s + ".Bracer", "Wrap.Hip sundial"));
    pairs.Add(("Arm" + s + ".Deltoid", "Head.Headband"));
    pairs.Add(("Hand" + s, "Wrap.Hip sundial"));
    pairs.Add(("Leg" + s + ".Shin", "Boot" + opp));
    foreach (string group in new[] { "Long tail", "Short tail", "Back panel", "Under panel" })
        pairs.Add(("Boot" + s, "Wrap." + group));
    foreach (string group in new[] { "WebBlade", "Cap" })
        pairs.Add((group + s, "Hand" + s));
    foreach (string group in new[] { "Curl 1", "Curl 2", "Curl 3", "Curl 4" })
        pairs.Add(("Handle" + s, "Hand" + s + "." + group));
    foreach (string group in new[] { "Head", "Hair", "Torso", "Wrap" })
        pairs.Add(("Hand" + s, group));
    pairs.Add(("Arm" + s + ".Binding", "Head"));
    pairs.Add(("Arm" + s + ".Binding", "Hair"));
    pairs.Add(("Arm" + s + ".Binding", "Torso"));
    pairs.Add(("Arm" + s + ".Binding", "Wrap"));
    pairs.Add(("Arm" + s + ".Binding", "Hand" + s));
    pairs.Add(("Arm" + s + ".Bracer", "Hand" + s + ".Glove"));
    pairs.Add(("Arm" + s + ".Deltoid", "Arm" + s + ".Bracer"));
    pairs.Add(("Arm" + s + ".Deltoid", "Torso"));
    pairs.Add(("Leg" + s + ".Linen cuff", "Boot" + opp));
    pairs.Add(("Leg" + s + ".Linen cuff", "Leg" + s + ".Trouser"));
    pairs.Add(("Leg" + s + ".Shin", "Boot" + s));
}
pairs.AddRange(new[] { ("Arm.l", "Arm.r"), ("Boot.l", "Boot.r"), ("Leg.l.Linen cuff", "Leg.r.Linen cuff"), ("Hand.l", "Hand.r"), ("Fan.l", "Fan.r"), ("Hair.High tail", "Wrap"), ("Wrap.Long tail", "Boot.l"), ("Wrap.Short tail", "Boot.l"), ("Wrap.Back panel", "Boot.r"), ("Arm.l.Deltoid", "Head.Veil"), ("Arm.r.Deltoid", "Head.Veil") });
var lines = File.ReadAllLines(Path.Combine(dir, "samples.csv")).Skip(1).ToArray();
var floats = File.ReadAllBytes(Path.Combine(dir, "baked.bin"));
int count = body.n + 2 * stride + 40;
if (floats.Length != lines.Length * count * 12) throw new InvalidDataException();
var reports = new string[lines.Length];
Parallel.For(0, lines.Length, new ParallelOptions { MaxDegreeOfParallelism = 6 }, k =>
{
    var points = System.Runtime.InteropServices.MemoryMarshal.Cast<byte, V>(floats.AsSpan(k * count * 12, count * 12)).ToArray();
    var triangles = new Tri[indices.Length / 3];
    for (int i = 0; i < indices.Length; i += 3)
        triangles[i / 3] = new(points[indices[i]], points[indices[i + 1]], points[indices[i + 2]]);
    var trees = new Dictionary<string, Node>();
    Node Tree(string name)
    {
        if (!trees.TryGetValue(name, out var node))
            trees[name] = node = new Node(parts[name].Select(i => triangles[i / 3]).ToArray(), 0, parts[name].Count);
        return node;
    }
    var result = new List<string>();
    foreach (var (a, b) in pairs)
    {
        var best = float.PositiveInfinity;
        Tree(a).Check(Tree(b), ref best);
        result.Add(MathF.Sqrt(best).ToString("G8"));
    }
    reports[k] = lines[k] + "," + string.Join(",", result);
});
File.WriteAllLines(Path.Combine(dir, "clearance.csv"), new[] { "study,frame,time,outside,ankleL,ankleR," + string.Join(",", pairs.Select(p => p.Item1 + "/" + p.Item2)) }.Concat(reports));

readonly record struct Tri(V A, V B, V C)
{
    public V Center => A + B + C;
    public V Min => V.Min(A, V.Min(B, C));
    public V Max => V.Max(A, V.Max(B, C));
    private static float Segment(V a, V b, V p, V q)
    {
        var d = b - a;
        var e = q - p;
        var r = a - p;
        float x = d.LengthSquared(), y = e.LengthSquared(), z = V.Dot(d, e), u = V.Dot(d, r), v = V.Dot(e, r);
        float det = x * y - z * z;
        float s = det > 0 ? Math.Clamp((z * v - u * y) / det, 0, 1) : 0;
        float t = Math.Clamp((z * s + v) / y, 0, 1);
        s = Math.Clamp((z * t - u) / x, 0, 1);
        return (r + d * s - e * t).LengthSquared();
    }
    private bool Inside(V p, V n) => V.Dot(V.Cross(B - A, p - A), n) >= 0 && V.Dot(V.Cross(C - B, p - B), n) >= 0 && V.Dot(V.Cross(A - C, p - C), n) >= 0;
    private void Edge(V a, V b, ref float best)
    {
        var n = V.Cross(B - A, C - A);
        float h = V.Dot(a - A, n), k = V.Dot(b - A, n);
        if (h * k <= 0 && h != k && Inside(a + (b - a) * (h / (h - k)), n))
        { best = 0; return; }
        if (Inside(a, n))
            best = Math.Min(best, h * h / n.LengthSquared());
    }
    public void Check(Tri o, ref float best)
    {
        o.Edge(A, B, ref best);
        o.Edge(B, C, ref best);
        o.Edge(C, A, ref best);
        Edge(o.A, o.B, ref best);
        Edge(o.B, o.C, ref best);
        Edge(o.C, o.A, ref best);
        if (best == 0)
            return;
        for (int i = 0; i < 3; i++)
        {
            var a = i == 0 ? A : i == 1 ? B : C;
            var b = i == 0 ? B : i == 1 ? C : A;
            best = Math.Min(best, Segment(a, b, o.A, o.B));
            best = Math.Min(best, Segment(a, b, o.B, o.C));
            best = Math.Min(best, Segment(a, b, o.C, o.A));
        }
    }
}

sealed class Node
{
    private readonly V _min, _max;
    private readonly Tri _tri;
    private readonly Node? _a, _b;
    private readonly int _n;
    public Node(Tri[] arr, int start, int n)
    {
        _n = n;
        _tri = arr[start];
        _min = _tri.Min;
        _max = _tri.Max;
        if (n == 1)
            return;
        for (int i = start + 1; i < start + n; i++)
        { _min = V.Min(_min, arr[i].Min); _max = V.Max(_max, arr[i].Max); }
        var d = _max - _min;
        int axis = d.X > d.Y && d.X > d.Z ? 0 : d.Y > d.Z ? 1 : 2;
        Array.Sort(arr, start, n, Comparer<Tri>.Create((a, b) => a.Center[axis].CompareTo(b.Center[axis])));
        _a = new(arr, start, n / 2);
        _b = new(arr, start + n / 2, n - n / 2);
    }
    private float Gap(Node o) => V.Max(V.Zero, V.Max(_min - o._max, o._min - _max)).LengthSquared();
    public void Check(Node o, ref float best)
    {
        if (Gap(o) >= best)
            return;
        if (_n < o._n)
        { o.Check(this, ref best); return; }
        if (_n == 1)
        { _tri.Check(o._tri, ref best); return; }
        var a = _a!;
        var b = _b!;
        if (a.Gap(o) > b.Gap(o))
            (a, b) = (b, a);
        a.Check(o, ref best);
        b.Check(o, ref best);
    }
}
