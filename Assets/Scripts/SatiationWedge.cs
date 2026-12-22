using UnityEngine;
using UnityEngine.UI;

// Reshape the existing meter image without changing its transform or canvas order.
[ExecuteAlways]
public sealed class SatiationWedge : BaseMeshEffect
{
    [SerializeField, Range(0, 1)] float previewFill = .6f;
    [SerializeField, Range(0, 1)] float tipPosition = .5f;
    [SerializeField, Range(-.4f, .4f)] float topSlope = .045f;
    [SerializeField, Range(0, .35f)] float border = .09f;
    [SerializeField] Color fillColor = new Color(1, .74f, .18f);
    [SerializeField] Color rimColor = new Color32(255, 232, 186, 255);
    [SerializeField] TMPro.TMP_Text label;
    float level;

    public void SetLevel(int fullness, int capacity)
    {
        level = Mathf.Clamp01((float)fullness / capacity);
        label.text = $"SAT {fullness}/{capacity}";
        graphic.SetVerticesDirty();
    }

    public override void ModifyMesh(VertexHelper mesh)
    {
        if (!IsActive() || mesh.currentVertCount == 0) return;
        var vertex = UIVertex.simpleVert;
        mesh.PopulateUIVertex(ref vertex, 0);
        mesh.Clear();

        Rect rect = graphic.rectTransform.rect;
        Vector2 tip = new Vector2(Mathf.Lerp(rect.xMin, rect.xMax, tipPosition), rect.yMin);
        Vector2 left = new Vector2(rect.xMin, rect.yMax - rect.height * Mathf.Max(0, topSlope));
        Vector2 right = new Vector2(rect.xMax, rect.yMax + rect.height * Mathf.Min(0, topSlope));

        void Triangle(Vector2 a, Vector2 b, Vector2 c, Color color)
        {
            int start = mesh.currentVertCount;
            vertex.color = color;
            vertex.position = a;
            mesh.AddVert(vertex);
            vertex.position = b;
            mesh.AddVert(vertex);
            vertex.position = c;
            mesh.AddVert(vertex);
            mesh.AddTriangle(start, start + 1, start + 2);
        }

        // A slanted cream rim and dark track frame the honey-colored fill.
        Triangle(tip, left, right, rimColor);
        Vector2 center = (tip + left + right) / 3f;
        Triangle(Vector2.Lerp(tip, center, border), Vector2.Lerp(left, center, border),
            Vector2.Lerp(right, center, border), graphic.color);
        float amount = Application.IsPlaying(gameObject) ? level : previewFill;
        if (amount <= 0) return;
        float inset = border + .05f;

        Vector2 origin = Vector2.Lerp(tip, center, inset);
        Vector2 a = Vector2.Lerp(origin, Vector2.Lerp(left, center, inset), amount);
        Vector2 b = Vector2.Lerp(origin, Vector2.Lerp(right, center, inset), amount);
        Triangle(origin, a, b, fillColor);
        Triangle(origin, a, Vector2.Lerp(a, b, .22f), Color.Lerp(fillColor, Color.white, .45f));
    }
}
