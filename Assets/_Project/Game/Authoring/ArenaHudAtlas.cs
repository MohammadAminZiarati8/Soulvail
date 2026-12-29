using System;
using UnityEngine;
using UnityEngine.UI;

namespace Soulvail.Game.Authoring
{
    /// <summary>Matching art for the Arena's bars, status rows and controls. Unknown art stays intact.</summary>
    public sealed class ArenaHudAtlas : ScriptableObject
    {
        [SerializeField] private Sprite[] _sources;
        [SerializeField] private Sprite[] _packed;

        [SerializeField] private Sprite _solid;

        public Sprite For(Sprite source)
        {
            if (!source)
                return source;
            int index = Array.IndexOf(_sources, source);
            return index < 0 ? source : _packed[index];
        }

        internal void Apply(Transform root, bool packSolidFills = false)
        {
            foreach (Image image in root.GetComponentsInChildren<Image>(true))
            {
                if (image.sprite && image.type != Image.Type.Tiled)
                    image.sprite = For(image.sprite);
                else if (packSolidFills && !image.sprite && image.type == Image.Type.Simple)
                    image.sprite = _solid;
            }
        }
    }
}
