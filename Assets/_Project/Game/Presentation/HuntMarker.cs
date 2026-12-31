using UnityEngine;
using UnityEngine.UI;

namespace Soulvail.Game.Presentation
{
    /// <summary>Two scoped, non-interactive target pins. ThreatArrows supplies only living marked rentals.</summary>
    public sealed class HuntMarker : MaskableGraphic
    {
        private HudPresenter _hud;
        public int EnemyId { get; private set; }

        internal static HuntMarker Create(RectTransform parent)
        {
            var root = new GameObject(nameof(HuntMarker), typeof(RectTransform), typeof(CanvasRenderer));
            root.SetActive(false);
            root.transform.SetParent(parent, false);
            var marker = root.AddComponent<HuntMarker>();
            marker._hud = parent.GetComponentInParent<HudPresenter>();
            marker.raycastTarget = false;
            marker.rectTransform.sizeDelta = new Vector2(56, 56);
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
            Vector2 feet = Point(position);
            Vector2 bar = Point(position + Vector3.up * 2.1f);
            Vector2 tip = bar + Vector2.up * (48 * scale);
            Vector2 screenCentre = parent.InverseTransformPoint(root.TransformPoint(root.rect.center));
            Vector2 offset = feet - screenCentre;
            bool outside = !rect.Contains(feet);
            if (outside)
                tip = rect.center + offset / Mathf.Max(Mathf.Abs(offset.x) / (rect.width * .5f),
                    Mathf.Abs(offset.y) / (rect.height * .5f));

            // Only edge pins need a second lane behind focus and arrival arrows. Applying
            // that inset on the floor pushes pins over other bodies as the camera returns.
            float margin = outside ? Mathf.Max(100 * scale, 56 + 34 * scale) : 36 * scale;
            float left = rect.xMin + margin, right = rect.xMax - margin;
            float bottom = rect.yMin + margin, top = rect.yMax - margin - (outside ? 64 * scale : 0);
            tip.x = Mathf.Clamp(tip.x, left, right);
            tip.y = AboveControls(tip);
            if (!outside)
            {
                Vector2 player = _hud == null ? screenCentre : Point(_hud.ArenaPlayerPosition + Vector3.up);
                bool overBar = Mathf.Abs(tip.x - bar.x) < 70 * scale &&
                    tip.y < bar.y + 40 * scale && tip.y > feet.y - 36 * scale;
                if (overBar || (tip - player).sqrMagnitude < 72 * 72 * scale * scale)
                {
                    // Fan away from the player, with room for an Elite badge beside the health bar.
                    float side = (feet.x < player.x ? -96 : 96) * scale;
                    if (feet.x + side < left || feet.x + side > right)
                        side = -side;
                    tip = new Vector2(feet.x + side, (feet.y + bar.y) * .5f);
                    tip.y = AboveControls(tip);
                }
            }
            if (other != null && other.EnemyId > 0)
            {
                Vector2 first = other.rectTransform.localPosition;
                float gap = 68 * scale;
                if ((tip - first).sqrMagnitude < gap * gap)
                {
                    // Fan along the edge where possible. Never push the second pin back under a thumb.
                    Vector2 vertical = new(tip.x, first.y + (tip.y < first.y ? -gap : gap));
                    if (Mathf.Abs(offset.x) > Mathf.Abs(offset.y) && AboveControls(vertical) == vertical.y)
                        tip = vertical;
                    else
                    {
                        float side = tip.x < first.x ? -gap : gap;
                        if (first.x + side < left || first.x + side > right)
                            side = -side;
                        tip.x = first.x + side;
                        tip.y = AboveControls(tip);
                    }
                }
            }
            Vector2 toTarget = outside ? offset : (feet + bar) * .5f - tip;
            float pulse = 1 + .1f * Mathf.Cos((_hud == null ? 0 : _hud.ArenaCombatSeconds) * 3 * Mathf.PI);
            rectTransform.localPosition = tip;
            rectTransform.localScale = Vector3.one * (scale * pulse);
            rectTransform.localRotation = Quaternion.Euler(0, 0, Vector2.SignedAngle(Vector2.down, toTarget));

            float AboveControls(Vector2 point)
            {
                // The six-skill arc extends further left than the movement button.
                float clearance = point.x > rect.xMax - 345 * scale ? 335 :
                    point.x < rect.xMin + 240 * scale ? 240 : 0;
                return Mathf.Clamp(point.y, Mathf.Min(top, Mathf.Max(bottom, rect.yMin + clearance * scale)), top);
            }
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            // A white bullseye and a broad, dark-edged pointer remain distinct from the
            // thin threat chevrons and the cyan held-focus reticle without relying on hue.
            Chevron(-9, 23, 16, Palette.Ink);
            Chevron(-9, 19, 8, Palette.Danger);
            Diamond(20, Palette.Ink);
            Diamond(15, Palette.HudText);
            Diamond(9, Palette.Ink);
            Diamond(5, Palette.Danger);

            void Diamond(float radius, Color32 colour)
            {
                int start = mesh.currentVertCount;
                mesh.AddVert(new Vector3(0, 7 + radius), colour, Vector2.zero);
                mesh.AddVert(new Vector3(radius, 7), colour, Vector2.zero);
                mesh.AddVert(new Vector3(0, 7 - radius), colour, Vector2.zero);
                mesh.AddVert(new Vector3(-radius, 7), colour, Vector2.zero);
                mesh.AddTriangle(start, start + 1, start + 2);
                mesh.AddTriangle(start, start + 2, start + 3);
            }

            void Chevron(float y, float width, float stroke, Color32 colour)
            {
                int start = mesh.currentVertCount;
                for (int i = -1; i <= 1; i++)
                {
                    float mid = y + (i == 0 ? -10 : 9);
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
