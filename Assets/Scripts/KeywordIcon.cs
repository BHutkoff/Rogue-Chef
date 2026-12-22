using UnityEngine;
using UnityEngine.UI;

// Pixel rows run from top to bottom. Each occupied pixel is a solid quad.
[ExecuteAlways]
public class KeywordIcon : MaskableGraphic
{
    public CookingKeyword keyword;

    public void SetKeyword(CookingKeyword value)
    {
        if (keyword == value) return;
        keyword = value;
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        switch (keyword)
        {
        case CookingKeyword.HEAL: Paint(mesh, "deff99", "589625",
            "..###..###..", ".#112##112#.", "#1ww1111112#", "#1w11111112#",
            "#1111111112#", "#1111111122#", ".#11111122#.", "..#111122#..",
            "...#1122#...", "....#22#....", ".....##....."); break;
        case CookingKeyword.SATIATION: Paint(mesh, "ffe069", "be4824",
            "...#...#....", "..#w#.#w#...", "...#w#.#w#..", "....#...#...",
            ".##########.", "#h11111111h#", ".#hhhhhhhh#.", ".#11111112#.",
            "..#111112#..", "...#2222#...", "..#hhhhhh#..", "...######..."); break;
        case CookingKeyword.CALCIUM: Paint(mesh, "b6f7ff", "3755ac",
            ".....##.....", "...##ww##...", ".##wwhhww##.", "#wwhh11hhww#",
            "#wh111111h2#", "#wh111111h2#", "#wh111112h2#", ".#h1111222#.",
            ".#wh1122h2#.", "..#wh22h2#..", "...#whh2#...", "....#w2#....", ".....##....."); break;
        case CookingKeyword.HEARTY: Paint(mesh, "fff7a0", "b77d19",
            ".....##.....", "....#hh#....", ".##.#h1#.##.", "#hh##11##hh#",
            "#h11#22#11h#", ".#11#11#11#.", "###2#11#2###", "#hh1#11#1hh#",
            "#h11#11#11h#", ".#12#11#21#.", "..###11###..", "....#12#....", "....#12#...."); break;
        case CookingKeyword.WILT: Paint(mesh, "83d978", "185330",
            "....#####...", "..##hh111#..", ".#h11###11#.", ".#11#...#1#.",
            ".#12#..##12#", ".#12#.#hh12#", ".#12##hh112#", "..###hh1122#",
            "...#hh1122#.", "..#hh1122#..", "..#112###...", ".#12##......", ".###........"); break;
        case CookingKeyword.SPICY: Paint(mesh, "ffb249", "b71635",
            "......#.....", ".....#1#....", ".....#11#...", "..#.#111#...",
            ".#1##1112#..", ".#111h112#.#", "#211hh11112#", "#21hhh11112#",
            "#21hwhh1122#", ".#1hwwhh12#.", ".#21hhhh22#.", "..#222122#..", "...######..."); break;
        }
    }

    protected void Paint(VertexHelper mesh, string light, string dark, params string[] rows)
    {
        Color a = keyword.Tint();
        ColorUtility.TryParseHtmlString("#" + light, out var b);
        ColorUtility.TryParseHtmlString("#" + dark, out var c);
        var rect = rectTransform.rect;
        float step = Mathf.Min(rect.width, rect.height) / 16;
        for (int y = 0; y < rows.Length; y++)
        for (int x = 0; x < rows[y].Length; x++)
        {
            char p = rows[y][x];
            if (p == '.') continue;
            Color tint = p == '1' ? a : p == 'h' ? b : p == '2' ? c :
                p == 'w' ? Color.white : new Color32(40, 15, 46, 255);
            Color32 rgba = color * tint;
            float u = rect.center.x + (x - rows[0].Length * .5f) * step;
            float v = rect.center.y + (rows.Length * .5f - y - 1) * step;
            int i = mesh.currentVertCount;
            mesh.AddVert(new Vector3(u, v), rgba, Vector2.zero);
            mesh.AddVert(new Vector3(u, v + step), rgba, Vector2.zero);
            mesh.AddVert(new Vector3(u + step, v + step), rgba, Vector2.zero);
            mesh.AddVert(new Vector3(u + step, v), rgba, Vector2.zero);
            mesh.AddTriangle(i, i+1, i+2);
            mesh.AddTriangle(i, i+2, i+3);
        }
    }
}
