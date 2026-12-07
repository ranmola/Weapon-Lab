using UnityEngine;
using UnityEngine.UI;
namespace WeaponLab
{
    // Align visible glyph geometry rather than the font's line box.
    [DefaultExecutionOrder(700)]
    public sealed class ShopLetteringLayout : MonoBehaviour
    {
        public SceneShop world;
        public Text goldLabel;
        public RectTransform goldIcon;
        public Transform[] refreshScreenCenters;
        public Transform exitFaceCenter, exitArrowLeft;

        private static bool GlyphBounds(Text text, out Bounds bounds)
        {
            bounds = new Bounds();
            var vertices = text.cachedTextGenerator.verts;
            bool found = false;
            for (int i = 0; i + 3 < vertices.Count; i += 4)
            {
                if ((vertices[i].position - vertices[i + 2].position).sqrMagnitude < .001f) continue;
                for (int j = 0; j < 4; j++)
                {
                    Vector3 position = text.transform.TransformPoint(vertices[i + j].position / text.pixelsPerUnit);
                    if (!found) { bounds = new Bounds(position, Vector3.zero); found = true; }
                    else bounds.Encapsulate(position);
                }
            }
            return found;
        }

        private void LateUpdate()
        {
            if (goldLabel.isActiveAndEnabled && GlyphBounds(goldLabel, out var goldBounds))
            {
                Vector3 target = goldIcon.TransformPoint(new Vector3(goldIcon.rect.xMax + 8, 0, 0));
                goldLabel.transform.position += new Vector3(target.x - goldBounds.min.x, target.y - goldBounds.center.y, 0);
            }
            if (!world.scenery.activeInHierarchy) return;
            for (int i = 0; i < 6; i++)
            {
                var label = world.signs[i];
                var textRenderer = label.GetComponent<MeshRenderer>();
                var icon = world.targets[i].Find("PriceSymbol");
                if (string.IsNullOrEmpty(label.text) || textRenderer.bounds.size.x <= 0 || icon == null) continue;
                var iconRenderer = icon.GetComponent<Renderer>();
                bool available = label.text != "已售出" && label.text != "暂无商品";
                iconRenderer.enabled = available;
                float iconWidth = available ? iconRenderer.bounds.size.x : 0;
                float textWidth = textRenderer.bounds.size.x;
                float gap = available ? .07f : 0;
                Vector3 center = world.targets[i].TransformPoint(new Vector3(0, .44f, 0));
                float left = center.x - (iconWidth + gap + textWidth) * .5f;
                if (available)
                    icon.position += new Vector3(left + iconWidth * .5f - iconRenderer.bounds.center.x, center.y - iconRenderer.bounds.center.y, 0);
                label.transform.position += new Vector3(left + iconWidth + gap + textWidth * .5f - textRenderer.bounds.center.x, center.y - textRenderer.bounds.center.y, 0);
            }
            for (int i = 0; i < world.refreshButtons.Length; i++)
            {
                var button = world.refreshButtons[i];
                if (refreshScreenCenters != null && i < refreshScreenCenters.Length && refreshScreenCenters[i] != null)
                {
                    var parent = (RectTransform)button.transform.parent;
                    if (RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, Camera.main.WorldToScreenPoint(refreshScreenCenters[i].position), null, out var point))
                        ((RectTransform)button.transform).anchoredPosition = point;
                }
                var text = button.GetComponentInChildren<Text>();
                if (text.isActiveAndEnabled && GlyphBounds(text, out var bounds))
                    text.transform.position += button.transform.position - bounds.center;
            }
            if (exitFaceCenter != null && exitArrowLeft != null)
            {
                var label = world.signs[8];
                var bounds = label.GetComponent<MeshRenderer>().bounds;
                float right = exitFaceCenter.position.x * 2 - exitArrowLeft.position.x;
                label.transform.position += new Vector3(right - bounds.size.x * .5f - bounds.center.x, exitFaceCenter.position.y - bounds.center.y, 0);
            }
        }
    }
}
