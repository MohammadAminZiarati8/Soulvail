using UnityEngine;
using UnityEngine.UI;

namespace Soulvail.Game.Presentation
{
    /// <summary>Two scoped, non-interactive chevrons. The wave owns identity even while a view is missing.</summary>
    public sealed class HuntMarker : MaskableGraphic
    {
        public int EnemyId { get; private set; }

        internal static HuntMarker Create(RectTransform parent)
        {
            var root = new GameObject(nameof(HuntMarker), typeof(RectTransform), typeof(CanvasRenderer));
            root.SetActive(false);
            root.transform.SetParent(parent, false);
            var marker = root.AddComponent<HuntMarker>();
            marker.raycastTarget = false;
            marker.rectTransform.sizeDelta = new Vector2(40, 40);
            return marker;
        }

        internal void Hide()
        {
            EnemyId = 0;
            if (gameObject.activeSelf)
                gameObject.SetActive(false);
        }

        internal void Track(int id, Vector3 position, Camera camera, RectTransform parent, HuntMarker other)
        {
            EnemyId = id;
            if (!gameObject.activeSelf)
                gameObject.SetActive(true);

            // Project into the whole canvas first. The arrow root already accounts for
            // safe insets and top bars, so using its width as the viewport drifts at the edges.
            var root = (RectTransform)canvas.rootCanvas.transform;
            Vector2 Point(Vector3 world)
            {
                Vector3 v = camera.WorldToViewportPoint(world);
                Vector2 p = root.rect.min + Vector2.Scale(root.rect.size, v);
                if (v.z <= 0)
                    p = root.rect.center - (p - root.rect.center).normalized * root.rect.width;
                return parent.InverseTransformPoint(root.TransformPoint(p));
            }
            var rect = parent.rect;
            float scale = Mathf.Clamp(root.rect.height / 720f, .65f, 2f);
            float margin = 30 * scale;
            Vector2 feet = Point(position);
            Vector2 bar = Point(position + Vector3.up * 2.1f);
            Vector2 tip = bar + Vector2.up * (38 * scale);
            Vector2 offset = feet - rect.center;
            if (!rect.Contains(feet))
                tip = rect.center + offset / Mathf.Max(Mathf.Abs(offset.x) / (rect.width * .5f),
                    Mathf.Abs(offset.y) / (rect.height * .5f));

            float left = rect.xMin + margin, right = rect.xMax - margin;
            float bottom = rect.yMin + margin, top = rect.yMax - margin;
            tip.x = Mathf.Clamp(tip.x, left, right);
            tip.y = Mathf.Clamp(tip.y, bottom, top);
            // When the header clips the vertical stack, point from beside the enemy
            // instead of clamping the tip onto its health bar or Elite badge.
            if (Mathf.Abs(tip.x - bar.x) < 70 * scale &&
                tip.y < bar.y + 30 * scale && tip.y > feet.y - 36 * scale)
            {
                tip.x = feet.x + (feet.x < rect.center.x ? 84 : -84) * scale;
                tip.y = Mathf.Clamp((feet.y + bar.y) * .5f, bottom, top);
            }
            // The six-skill arc extends further left than the single movement button.
            if (tip.x > right - 315 * scale)
                tip.y = Mathf.Max(tip.y, Mathf.Min(top, rect.yMin + 335 * scale));
            if (tip.x < left + 210 * scale)
                tip.y = Mathf.Max(tip.y, Mathf.Min(top, rect.yMin + 240 * scale));
            if (other != null && other.EnemyId > 0)
            {
                Vector2 first = other.rectTransform.localPosition;
                if ((tip - first).sqrMagnitude < 44 * 44 * scale * scale)
                    tip.x = first.x + (first.x + 46 * scale <= right ? 46 : -46) * scale;
            }
            Vector2 toTarget = (feet + bar) * .5f - tip;
            rectTransform.localPosition = tip;
            rectTransform.localScale = Vector3.one * scale;
            rectTransform.localRotation = Quaternion.Euler(0, 0, Vector2.SignedAngle(Vector2.down, toTarget));
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Chevron(7, 18, 12, Palette.Ink);
            Chevron(-6, 18, 12, Palette.Ink);
            Chevron(7, 15, 6, Palette.HudText);
            Chevron(-6, 15, 6, Palette.Danger);

            void Chevron(float y, float width, float stroke, Color32 colour)
            {
                int start = mesh.currentVertCount;
                for (int i = -1; i <= 1; i++)
                {
                    float mid = y + (i == 0 ? -5 : 5);
                    mesh.AddVert(new Vector3(i * width, mid + stroke / 2), colour, Vector2.zero);
                    mesh.AddVert(new Vector3(i * width, mid - stroke / 2), colour, Vector2.zero);
                }
                for (int i = start; i < start + 4; i += 2)
                {
                    mesh.AddTriangle(i, i + 2, i + 1);
                    mesh.AddTriangle(i + 1, i + 2, i + 3);
                }
            }
        }
    }
}
