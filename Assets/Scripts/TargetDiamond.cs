using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Spin a faceted gold diamond around its vertical axis, alongside the rendered name.
[ExecuteAlways]
public sealed class TargetDiamond : MaskableGraphic
{
    TMP_Text label;
    int frame = -1;
    protected override void OnEnable()
    {
        base.OnEnable();
        label = transform.parent.GetComponent<TMP_Text>();
        raycastTarget = false;
    }

    void LateUpdate()
    {
        if (!label) return;
        var bounds = label.textBounds;
        if (bounds.size.x > 0)
        {
            Vector2 point = new Vector2(bounds.min.x - rectTransform.rect.width * .5f - 2, bounds.center.y);
            if (rectTransform.anchoredPosition != point) rectTransform.anchoredPosition = point;
        }
        if (!Application.IsPlaying(gameObject)) return;
        int next = (int)(Time.unscaledTime * 18f) % 24;
        if (frame == next) return;
        frame = next;
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        var rect = rectTransform.rect;
        float angle = Mathf.Max(0, frame) * Mathf.PI / 12;
        float w = rect.width * .5f * (.24f + .76f * Mathf.Abs(Mathf.Cos(angle)));
        float h = rect.height * .5f;
        void Face(Vector2 a, Vector2 b, Vector2 c, Color32 tint)
        {
            int i = mesh.currentVertCount;
            mesh.AddVert(a, tint, Vector2.zero);
            mesh.AddVert(b, tint, Vector2.zero);
            mesh.AddVert(c, tint, Vector2.zero);
            mesh.AddTriangle(i, i + 1, i + 2);
        }
        Vector2 top = Vector2.up * h, left = Vector2.left * w;
        Color32 edge = new Color32(55, 20, 39, 255);
        Face(left, top, -left, edge);
        Face(left, -left, -top, edge);
        top *= .78f;
        left *= .78f;
        var mid = left * (.7f * Mathf.Sin(angle));
        Face(left, top, mid, new Color32(255, 252, 190, 255));
        Face(mid, top, -left, new Color32(255, 208, 60, 255));
        Face(left, mid, -top, new Color32(255, 163, 34, 255));
        Face(mid, -left, -top, new Color32(208, 86, 24, 255));
    }
}
