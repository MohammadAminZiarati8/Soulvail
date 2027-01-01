using UnityEngine;
using UnityEngine.UI;
using static Soulvail.Game.Views.ArenaCues;

namespace Soulvail.Game.Presentation
{
    /// <summary>Small, outlined silhouettes. One canvas graphic for the icon, count and ally pip together.</summary>
    public sealed class ModifierMarker : MaskableGraphic
    {
        private Glyph _icon;
        private int _stacks;
        private bool _recipient;
        public int EnemyId { get; private set; }

        internal static ModifierMarker Create(RectTransform parent)
        {
            var root = new GameObject(nameof(ModifierMarker), typeof(RectTransform), typeof(CanvasRenderer));
            root.transform.SetParent(parent, false);
            root.transform.SetAsFirstSibling();
            var marker = root.AddComponent<ModifierMarker>();
            marker.raycastTarget = false;
            marker.canvasRenderer.SetAlpha(0);
            return marker;
        }

        internal void Hide()
        {
            if (EnemyId == 0)
                return;
            EnemyId = 0;
            canvasRenderer.SetAlpha(0);
        }

        internal void Show(in Frame frame, Rect rect, float scale)
        {
            if (EnemyId == 0)
                canvasRenderer.SetAlpha(1);
            EnemyId = frame.Id;
            rectTransform.localPosition = rect.center;
            rectTransform.localScale = Vector3.one * scale;
            if (_icon == frame.Style.Icon && _stacks == frame.Style.Stacks && _recipient == frame.Recipient)
                return;
            _icon = frame.Style.Icon;
            _stacks = frame.Style.Stacks;
            _recipient = frame.Recipient;
            rectTransform.sizeDelta = rect.size / scale;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            float x = -rectTransform.sizeDelta.x / 2;
            if (_icon == Glyph.Swords)
            {
                x += 23;
                Bevel(23, 23, Palette.Ink);
                Bevel(20, 20, new Color32(255, 74, 56, 255));
                Bevel(17, 17, new Color32(85, 16, 29, 255));
                Sword(-1);
                Sword(1);
                x += 23;
            }
            else if (_icon == Glyph.Ember)
            {
                x += 20;
                Bevel(20, 20, Palette.Ink);
                Color32 coal = new(255, 87, 30, 255);
                Bevel(17, 17, _stacks == 5 ? coal : new Color32(135, 49, 27, 255));
                Bevel(14, 14, Palette.Ink);
                Quad(new(-10, 4), new(10, 7), new(-8, -8), new(8, -8), coal);
                Quad(new(-3, 13), new(-3, 13), new(-7, 0), new(7, 0), coal);
                Quad(new(-6, -6), new(6, -6), new(0, -12), new(0, -12), coal);
                Quad(new(2, 5), new(2, 5), new(-5, -8), new(5, -8), Palette.HudText);
                x += 20;
            }
            else if (_icon == Glyph.Bomb)
            {
                x += 22;
                Bevel(22, 22, Palette.Ink);
                Bevel(19, 19, new Color32(255, 88, 42, 255));
                Box(-5, 6, 4, 11);
                Quad(new(0, 12), new(8, 16), new(0, 8), new(8, 12), Palette.Ink);
                Quad(new(-6, 7), new(4, 7), new(-13, 1), new(11, 1), Palette.Ink);
                Quad(new(-13, 1), new(11, 1), new(-13, -9), new(11, -9), Palette.Ink);
                Quad(new(-13, -9), new(11, -9), new(-6, -15), new(4, -15), Palette.Ink);
                Quad(new(-7, 3), new(-3, 3), new(-11, -3), new(-7, -3), Palette.HudText);
                Box(8, 6, 12, 18);
                Box(4, 10, 16, 14);
                x += 22;
            }
            else if (_icon == Glyph.Pennant)
            {
                x += 22;
                Bevel(22, 22, Palette.Ink);
                Bevel(19, 19, Palette.EnemyBar);
                Bevel(16, 16, Palette.Ink);
                Box(-11, -13, -7, 13);
                // Forked fly and a full-height pole remain legible on a small screen.
                Quad(new(-7, 11), new(14, 11), new(-7, 3), new(7, 3), Palette.HudText);
                Quad(new(-7, 3), new(7, 3), new(-7, -5), new(14, -5), Palette.HudText);
                x += 22;
            }
            else if (_icon != Glyph.None)
            {
                x += 17;
                Bevel(17, 18, Palette.Ink);
                Bevel(14, 15, _icon == Glyph.Healing ? Palette.Available : Palette.KindPassive);
                Bevel(12, 13, Palette.Ink);
                if (_icon == Glyph.Bolt)
                {
                    Quad(new(1, 12), new(8, 12), new(-9, -2), new(-1, -2), Palette.HudText);
                    Quad(new(1, 3), new(9, 3), new(-6, -12), new(-4, -12), Palette.HudText);
                }
                else if (_icon is Glyph.Plus or Glyph.Healing)
                {
                    Quad(new(-10, 3), new(10, 3), new(-10, -3), new(10, -3), Palette.Available);
                    Quad(new(-3, 10), new(3, 10), new(-3, -10), new(3, -10), Palette.Available);
                }
                else
                {
                    Quad(new(-10, 8), new(10, 8), new(-8, -4), new(8, -4), Palette.EnemyBar);
                    Quad(new(-8, -4), new(8, -4), new(0, -11), new(0, -11), Palette.EnemyBar);
                    Box(-2, -3, 2, 6, true);
                }
                x += 17;
            }
            if (_stacks > 0)
            {
                float half = _icon == Glyph.Ember ? 16 : 12;
                x += half;
                Bevel(half, _icon == Glyph.Ember ? 20 : 16, Palette.Ink);
                if (_stacks == 1)
                {
                    Box(-2, -10, 3, 10);
                    Box(-6, 3, 0, 8);
                }
                else
                {
                    if (_stacks != 4)
                    {
                        Box(-7, 6, 7, 10);
                        Box(-7, -10, 7, -6);
                    }
                    Box(-7, -2, 7, 2);
                    float top = _stacks >= 4 ? -7 : 2;
                    float bottom = _stacks == 2 ? -7 : 2;
                    Box(top, 1, top + 5, 10);
                    Box(bottom, -10, bottom + 5, -1);
                    if (_stacks == 4)
                        Box(2, 0, 7, 10);
                }
                x += half;
            }
            if (_recipient)
            {
                x += 13;
                Wing(13, 8, Palette.Ink);
                Wing(10, 4, Palette.EnemyBar);
            }

            void Sword(int side)
            {
                Vector2 Point(float along, float across) => new(side * (along + across), along - across);
                Color32 hilt = new(255, 180, 95, 255);
                Quad(Point(-15, -1.5f), Point(-15, 1.5f), Point(-7, -1.5f), Point(-7, 1.5f), hilt);
                Quad(Point(-8, -3), Point(-8, 3), Point(10, -3), Point(10, 3), Palette.Ink);
                Quad(Point(-7, -2), Point(-7, 2), Point(10, -2), Point(10, 2), Color.white);
                Quad(Point(10, -2), Point(10, 2), Point(14, 0), Point(14, 0), Color.white);
                Quad(Point(-10, -5), Point(-10, 5), Point(-7, -5), Point(-7, 5), hilt);
            }
            void Wing(float w, float h, Color tint)
            {
                for (int i = -1; i <= 1; i += 2)
                    Quad(new(0, 3 + h), new(i * w, -4 + h), new(0, 3 - h), new(i * w, -4 - h), tint);
            }

            void Bevel(float w, float h, Color tint)
            {
                Quad(new(-w + 5, h), new(w - 5, h), new(-w, h - 5), new(w, h - 5), tint);
                Quad(new(-w, h - 5), new(w, h - 5), new(-w, 5 - h), new(w, 5 - h), tint);
                Quad(new(-w, 5 - h), new(w, 5 - h), new(5 - w, -h), new(w - 5, -h), tint);
            }

            void Box(float l, float b, float r, float t, bool dark = false) =>
                Quad(new(l, t), new(r, t), new(l, b), new(r, b), dark ? Palette.Ink : Palette.HudText);

            void Quad(Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color32 tint)
            {
                int start = mesh.currentVertCount;
                Vector2 offset = new(x, 0);
                mesh.AddVert(a + offset, tint, default);
                mesh.AddVert(b + offset, tint, default);
                mesh.AddVert(c + offset, tint, default);
                mesh.AddVert(d + offset, tint, default);
                mesh.AddTriangle(start, start + 1, start + 2);
                mesh.AddTriangle(start + 2, start + 1, start + 3);
            }
        }
    }
}
