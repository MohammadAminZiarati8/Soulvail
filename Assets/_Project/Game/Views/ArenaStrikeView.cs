using System;
using Soulvail.Core.Events;
using Soulvail.Game.Adapters;
using Soulvail.Game.Presentation;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Soulvail.Game.Views;

/// <summary>The single strike slot owns one reusable decal, including its impact and fade.</summary>
public sealed class ArenaStrikeView : IDisposable
{
    private readonly FissureView _source;
    private readonly Transform _parent;
    private readonly IDisposable _cue, _opening;
    private Texture2D _texture;
    private Material _material;
    private readonly int _colour = Shader.PropertyToID("_BaseColor");

    public Transform Strip { get; private set; }

    public ArenaStrikeView(FissureView source, Transform parent, DomainEventHub hub)
    {
        _parent = parent;
        _source = source;
        _opening = hub.Subscribe<ArenaWaveStarted>(_ => Prepare());
        _cue = hub.Subscribe<ArenaStrikeCue>(Draw);
    }

    private void Prepare()
    {
        if (Strip != null)
            return;
        var body = new GameObject(nameof(ArenaStrikeView), typeof(MeshFilter), typeof(MeshRenderer));
        body.SetActive(false);
        Strip = body.transform;
        Strip.SetParent(_parent, false);
        body.GetComponent<MeshFilter>().sharedMesh = _source.GetComponent<MeshFilter>().sharedMesh;
        _texture = Paving();
        _material = new Material(_source.GetComponent<MeshRenderer>().sharedMaterial)
        {
            name = "Arena strike",
            renderQueue = 2990
        };
        _material.SetTexture("_BaseMap", _texture);
        var quad = body.GetComponent<MeshRenderer>();
        quad.sharedMaterial = _material;
        quad.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        quad.receiveShadows = false;
    }

    private static Texture2D Paving()
    {
        // Exact continuous border, inward notches and a split down the spine.
        // Leave the interior transparent enough for attack rings above this decal.
        const int width = 64, height = width * 4;
        var map = new Texture2D(width, height, TextureFormat.RGBA32, false)
        {
            wrapMode = TextureWrapMode.Clamp
        };
        for (int y = 0; y < height; y++)
        {
            int crack = 24 + Mathf.Abs(y % 32 - 16) + Mathf.Abs(y % 14 - 7) - 3;
            for (int x = 0; x < width; x++)
            {
                int side = Mathf.Min(x, width - x - 1);
                int edge = Mathf.Min(side, Mathf.Min(y, height - y - 1));
                bool seam = Mathf.Abs(x - crack) <= 1;
                bool tooth = side < 15 - Mathf.Abs(y % 32 - 16);
                Color ink = edge < 2 || seam ? Palette.Ink :
                    edge <= 5 || tooth ? Palette.Danger : Palette.Danger * new Color(1, 1, 1, .23f);
                map.SetPixel(x, y, ink);
            }
        }
        map.Apply(false, true);
        return map;
    }

    private void Draw(ArenaStrikeCue cue)
    {
        if (cue.Phase == StrikePhase.Hidden)
        {
            if (Strip != null)
                Strip.gameObject.SetActive(false);
            return;
        }
        Prepare();
        Strip.SetPositionAndRotation(cue.Centre.ToUnity() + Vector3.up * .045f,
            Quaternion.Euler(90, cue.Across ? 90 : 0, 0));
        Strip.localScale = new Vector3(cue.Width, cue.Length, 1);
        float t = cue.Progress;
        float gain = cue.Phase == StrikePhase.Fade ? 2 : 1 + .2f * Mathf.Sin(6 * Mathf.PI * t);
        float alpha = cue.Phase == StrikePhase.Fade ? 1 - t : .76f + .24f * t;
        _material.SetColor(_colour, new Color(gain, gain, gain, alpha));
        if (!Strip.gameObject.activeSelf)
            Strip.gameObject.SetActive(true);
    }

    public void Dispose()
    {
        _opening.Dispose();
        _cue.Dispose();
        if (Strip != null)
            Destroy(Strip.gameObject);
        Destroy(_material);
        Destroy(_texture);
    }

    private static void Destroy(Object item)
    {
        if (item == null)
            return;
        if (Application.isPlaying)
            Object.Destroy(item);
        else
            Object.DestroyImmediate(item);
    }
}
