using Soulvail.Core.Events;
using UnityEngine;
using UnityEngine.UI;

namespace Soulvail.Game.Presentation
{
    /// <summary>A broad blade and a narrow fletched dart. Mixed bearings show both.</summary>
    public sealed class ArrivalMarker : MaskableGraphic
    {
        public ArenaApproach Approach { get; private set; }

        internal static ArrivalMarker Create(RectTransform parent)
        {
            var root = new GameObject(nameof(ArrivalMarker), typeof(RectTransform), typeof(CanvasRenderer));
            root.SetActive(false);
            root.transform.SetParent(parent, false);
            var view = root.AddComponent<ArrivalMarker>();
            view.rectTransform.sizeDelta = new Vector2(56, 44);
            view.raycastTarget = false;
            return view;
        }

        internal void Place(Vector2 point, Vector2 bearing, ArenaApproach approach, float scale)
        {
            if (Approach != approach)
            {
                Approach = approach;
                SetVerticesDirty();
            }
            rectTransform.localPosition = point;
            rectTransform.localScale = Vector3.one * scale;
            rectTransform.localRotation = Quaternion.Euler(0, 0, Vector2.SignedAngle(Vector2.up, bearing));
            if (!gameObject.activeSelf)
                gameObject.SetActive(true);
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            bool melee = (Approach & ArenaApproach.Melee) != 0;
            bool ranged = (Approach & ArenaApproach.Ranged) != 0;
            if (melee)
            {
                float x = ranged ? -11 : 0;
                Bar(x, -7, 6, 13, 13, Palette.Ink);
                Bar(x, 6, 20, 13, 0, Palette.Ink);
                Bar(x, -10, -16, 5, 5, Palette.Ink);
                Bar(x, -4, -10, 14, 14, Palette.Ink);
                Bar(x, 0, 5, 10, 10, Palette.Danger);
                Bar(x, 5, 16, 10, 0, Palette.Danger);
                Bar(x, 0, -6, 10, 10, Palette.Danger);
                Bar(x, -6, -8, 11, 11, Palette.HudText);
            }
            if (ranged)
            {
                float x = melee ? 13 : 0;
                Bar(x, -14, 7, 5, 5, Palette.Ink);
                Bar(x, 0, 21, 12, 0, Palette.Ink);
                Bar(x, -19, -7, 11, 5, Palette.Ink);
                Bar(x, -12, 6, 2, 2, Palette.HudText);
                Bar(x, 3, 16, 8, 0, Palette.Danger);
                Bar(x, -16, -9, 7, 3, Palette.Danger);
            }

            void Bar(float x, float y, float top, float first, float last, Color32 tint)
            {
                int i = mesh.currentVertCount;
                mesh.AddVert(new Vector3(x - first, y), tint, Vector2.zero);
                mesh.AddVert(new Vector3(x + first, y), tint, Vector2.zero);
                mesh.AddVert(new Vector3(x - last, top), tint, Vector2.zero);
                mesh.AddVert(new Vector3(x + last, top), tint, Vector2.zero);
                mesh.AddTriangle(i, i + 2, i + 1);
                mesh.AddTriangle(i + 1, i + 2, i + 3);
            }
        }
    }
}
