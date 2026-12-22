using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Reserve one em in the label so the pixel glyph follows TMP alignment and auto-sizing.
[ExecuteAlways]
public sealed class AttackIndicator : KeywordIcon
{
    [SerializeField] TMP_Text label;
    const string Marker = "<alpha=#00>M<alpha=#FF>";
    bool buff;
    bool pending, nextBuff;
    Vector2 offset;
    float iconSize;

    public static string Describe(Attack attack, int perHit)
    {
        if (attack == null) return "Rest";
        string text = attack.attackName;
        if (attack.damage > 0)
        {
            text += $" {perHit}{Marker}";
            if (attack.HitCount > 1) text += $" x {attack.HitCount}";
        }
        else if (attack.nextHitBonus > 0) text += $" +{attack.nextHitBonus}{Marker}";
        if (attack.spicy > 0) text += $" +{attack.spicy} {CookingKeyword.SPICY.Colored()}";
        return text;
    }

    protected override void OnEnable()
    {
        base.OnEnable();
        if (label)
        {
            label.OnPreRenderText += Align;
            label.SetVerticesDirty();
        }
    }

    protected override void OnDisable()
    {
        if (label) label.OnPreRenderText -= Align;
        base.OnDisable();
    }

    void Align(TMP_TextInfo info)
    {
        int start = label.text.IndexOf(Marker, System.StringComparison.Ordinal);
        if (start >= 0)
        {
            int index = start + Marker.IndexOf('M');
            for (int i = 0; i < info.characterCount; i++)
            {
                var ch = info.characterInfo[i];
                if (ch.index != index) continue;
                nextBuff = start > 0 && label.text.LastIndexOf('+', start) >= 0;
                iconSize = ch.pointSize * 1.14f;
                offset = new Vector2((ch.origin + ch.xAdvance) * .5f, ch.baseLine + ch.pointSize * .35f);
                pending = true;
                return;
            }
        }
        iconSize = 0;
        pending = true;
    }

    // Avoid changing the UI hierarchy during TMP's canvas rebuild.
    void LateUpdate()
    {
        if (!pending) return;
        pending = false;
        if (buff != nextBuff) { buff = nextBuff; SetVerticesDirty(); }
        rectTransform.sizeDelta = Vector2.one * iconSize;
        rectTransform.anchoredPosition = offset;
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        if (buff)
            Paint(mesh, "ffe875", "d77826",
                ".....##.....","....#ww#....","...#whhh#...","..#whhhhh#..",
                ".#whhhhhhh#.","#whhhhhhhh2#","####hhh2####","...#hhh2#...",
                "...#hhh2#...","...#2222#...","...######...","...#hhh2#...","...######...");
        else
            Paint(mesh, "ff8872", "da3047",
                "........####",".......#hww#","......#hww2#",".....#hww2##",
                "....#hww2#..",".#.#hww2#...","#h#hww2#....",".#hhw2#.....",
                "..#hh#......",".#2#hh#.....","#2#.#h#.....","##...#......");
    }
}
