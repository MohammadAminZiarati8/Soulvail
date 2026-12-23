using System.Collections.Generic;
using Soulvail.Game.Presentation;
using UnityEngine;

namespace Soulvail.Game.Views;

/// <summary>Reusable strip buffer. All moving strands, rings and flecks share one draw.</summary>
internal sealed class WindMesh
{
    private readonly List<Vector3> _points = new(8192);
    private readonly List<Color> _colors = new(8192);
    private readonly List<int> _indices = new(32768);
    internal Vector3 Eye { get; set; }

    internal WindMesh(Vector3 eye) => Eye = eye;
    internal int Count => _points.Count;

    internal void Upload(Mesh mesh)
    {
        mesh.Clear();
        if (Count == 0)
            return;
        mesh.SetVertices(_points);
        mesh.SetColors(_colors);
        mesh.SetTriangles(_indices, 0);
        _points.Clear();
        _colors.Clear();
        _indices.Clear();
    }

    private void Vertex(Vector3 point, Color tint, float alpha, int rows, bool join)
    {
        int i = Count;
        _points.Add(point);
        tint.a = alpha;
        _colors.Add(tint);
        if (!join)
            return;
        _indices.Add(i - rows - 1);
        _indices.Add(i - 1);
        _indices.Add(i);
        _indices.Add(i);
        _indices.Add(i - rows);
        _indices.Add(i - rows - 1);
    }

    // One thin lip, a hard cutting edge and a translucent wake.
    internal void Edge(Vector3 point, Vector3 back, float alpha, bool join)
    {
        Vertex(point, Palette.Player, alpha, 6, false);
        Vertex(point + back * 0.18f, Palette.Player, alpha, 6, join);
        Vertex(point + back * 0.23f, Color.white, alpha, 6, join);
        Vertex(point + back * 0.58f, Color.white, alpha, 6, join);
        Vertex(point + back, new Color(0.73f, 0.83f, 0.96f), alpha * 0.58f, 6, join);
        Vertex(point + back * 2.45f, Color.white, 0f, 6, join);
    }

    // A dark teal lip keeps the intersecting edges legible over white hit flashes.
    internal void CutEdge(Vector3 point, Vector3 back, float alpha, bool join)
    {
        Vertex(point - back * 0.26f, new Color(0.01f, 0.12f, 0.19f), alpha * 0.9f, 6, false);
        Vertex(point, Palette.Player, alpha, 6, join);
        Vertex(point + back * 0.28f, Color.white, alpha, 6, join);
        Vertex(point + back * 0.64f, Color.white, alpha, 6, join);
        Vertex(point + back, Palette.Player, alpha, 6, join);
        Vertex(point + back * 2.1f, Palette.Player, 0f, 6, join);
    }

    internal void Thread(Vector3 point, Vector3 tangent, float width, float alpha, bool join)
    {
        Vector3 side = Vector3.Cross(tangent, Eye).normalized * width;
        Vertex(point - side, Palette.Player, alpha * 0.7f, 4, false);
        Vertex(point - side * 0.52f, Color.white, alpha, 4, join);
        Vertex(point + side * 0.38f, Color.white, alpha, 4, join);
        Vertex(point + side, Color.white, 0f, 4, join);
    }

    internal void Streak(Vector3 centre, Vector3 axis, float width, float alpha)
    {
        Thread(centre - axis, axis, 0f, 0f, false);
        Thread(centre, axis, width, alpha, true);
        Thread(centre + axis, axis, 0f, 0f, true);
    }

    internal void Star(Vector3 point, float size, float alpha)
    {
        Streak(point, Vector3.right * size, size * 0.22f, alpha);
        Streak(point, Vector3.forward * size, size * 0.22f, alpha);
    }

    internal void Dust(Vector3 centre, float radius, float alpha)
    {
        var tint = new Color(0.82f, 0.68f, 0.5f);
        for (int i = 0; i <= 8; i++)
        {
            float a = i * Mathf.PI / 4;
            Vertex(centre, tint, alpha, 2, false);
            Vertex(centre + new Vector3(Mathf.Cos(a), 0.4f * Mathf.Sin(a), Mathf.Sin(a)) * radius,
                tint, 0f, 2, i != 0);
        }
    }

    internal void Arc(Vector3 centre, Vector3 x, Vector3 z, float radius, float start, float sweep,
        float width, float alpha, int steps = 24)
    {
        for (int i = 0; i <= steps; i++)
        {
            float t = (float)i / steps;
            float a = start + sweep * t;
            float taper = Mathf.Sin(t * Mathf.PI);
            Vector3 radial = x * Mathf.Cos(a) + z * Mathf.Sin(a);
            Thread(centre + radial * radius, z * Mathf.Cos(a) - x * Mathf.Sin(a),
                width * taper, alpha, i > 0);
        }
    }
}
