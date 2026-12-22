using UnityEngine;
using UnityEngine.UI;

// The transparent corners remain clickable, even at small HUD scales.
[ExecuteAlways]
public sealed class CookbookSymbol : MaskableGraphic
{
    public enum Shape { Previous, Next, Close }
    [SerializeField] Shape shape;

    static readonly string[] Arrow = {
        "....##.......",
        "...#hh#......",
        "..#hrd#......",
        ".#hrrd######.",
        "#hrrrhhhhhhh#",
        "#rrrrrrrrrrr#",
        "#drrrddddddd#",
        ".#drrd######.",
        "..#drd#......",
        "...#dd#......",
        "....##......."
    };

    static readonly string[] Cross = {
        ".##.....##.",
        "#hh#...#hh#",
        "#rrh#.#hrr#",
        ".#rrh#hrr#.",
        "..#rrrrr#..",
        "...#rrr#...",
        "..#rrrrr#..",
        ".#rrd#drr#.",
        "#rrd#.#drr#",
        "#dd#...#dd#",
        ".##.....##."
    };

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        var rows = shape == Shape.Close ? Cross : Arrow;
        int width = rows[0].Length;
        var rect = GetPixelAdjustedRect();
        float unit = Mathf.Min(rect.width / width, rect.height / rows.Length);
        for (int y = 0; y < rows.Length; y++)
        for (int x = 0; x < width; x++)
        {
            char pixel = rows[y][shape == Shape.Next ? width - 1 - x : x];
            if (pixel == '.') continue;
            Color32 ink = pixel switch
            {
                '#' => new Color32(60, 17, 38, 255),
                'h' => new Color32(255, 144, 97, 255),
                'd' => new Color32(161, 27, 51, 255),
                _ => new Color32(231, 52, 52, 255)
            };
            Color32 tint = color * (Color)ink;
            float left = rect.center.x + (x - width * .5f) * unit;
            float top = rect.center.y + (rows.Length * .5f - y) * unit;
            int start = mesh.currentVertCount;
            mesh.AddVert(new Vector3(left, top), tint, Vector2.zero);
            mesh.AddVert(new Vector3(left + unit, top), tint, Vector2.zero);
            mesh.AddVert(new Vector3(left + unit, top - unit), tint, Vector2.zero);
            mesh.AddVert(new Vector3(left, top - unit), tint, Vector2.zero);
            mesh.AddTriangle(start, start + 1, start + 2);
            mesh.AddTriangle(start, start + 2, start + 3);
        }
    }
}
