using UnityEngine;
using UnityEngine.UI;

namespace SnakeApple.Presentation.UI
{
    // Popup overlays live inside the safe area (so their cards avoid the notch and the banner), but their dim layer
    // has to cover the whole screen. This redraws the overlay's Image as a flat quad over the entire root canvas and
    // widens its tap blocking to match, without touching the RectTransform the popup is laid out in.
    [RequireComponent(typeof(Image))]
    public sealed class FullScreenDim : BaseMeshEffect
    {
        private const float Bleed = 4f; // canvas units past each screen edge, hides rounding seams

        private readonly Vector3[] corners = new Vector3[4];
        private Rect cover;

        public static void Attach(GameObject overlay)
        {
            if (overlay == null) return;
            var image = overlay.GetComponent<Image>();
            if (image == null || overlay.GetComponent<FullScreenDim>() != null) return;
            image.sprite = null; // the built-in UI sprite has soft rounded edges
            overlay.AddComponent<FullScreenDim>();
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            Refresh();
        }

        private void LateUpdate()
        {
            Refresh(); // the safe area moves when the banner loads or the screen changes
        }

        private void Refresh()
        {
            if (graphic == null || graphic.canvas == null) return;
            var next = ScreenRectInLocalSpace();
            var own = graphic.rectTransform.rect;
            // Negative padding grows the raycast area: left, bottom, right, top.
            var padding = new Vector4(next.xMin - own.xMin, next.yMin - own.yMin,
                own.xMax - next.xMax, own.yMax - next.yMax);
            if (graphic.raycastPadding != padding) graphic.raycastPadding = padding;
            if (next == cover) return;
            cover = next;
            graphic.SetVerticesDirty();
        }

        private Rect ScreenRectInLocalSpace()
        {
            ((RectTransform)graphic.canvas.rootCanvas.transform).GetWorldCorners(corners);
            Vector2 min = transform.InverseTransformPoint(corners[0]);
            Vector2 max = transform.InverseTransformPoint(corners[2]);
            return Rect.MinMaxRect(min.x - Bleed, min.y - Bleed, max.x + Bleed, max.y + Bleed);
        }

        public override void ModifyMesh(VertexHelper vh)
        {
            if (!IsActive() || graphic == null || graphic.canvas == null) return;
            var area = ScreenRectInLocalSpace();
            Color32 color = graphic.color;
            vh.Clear();
            vh.AddVert(new Vector3(area.xMin, area.yMin), color, Vector2.zero);
            vh.AddVert(new Vector3(area.xMin, area.yMax), color, Vector2.up);
            vh.AddVert(new Vector3(area.xMax, area.yMax), color, Vector2.one);
            vh.AddVert(new Vector3(area.xMax, area.yMin), color, Vector2.right);
            vh.AddTriangle(0, 1, 2);
            vh.AddTriangle(2, 3, 0);
        }
    }
}
