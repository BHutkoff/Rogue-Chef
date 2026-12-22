using UnityEngine;

public static class KeywordColors
{
    public static string Hex(this CookingKeyword keyword) => keyword switch
    {
        CookingKeyword.SPICY => "#FF4949",
        CookingKeyword.CALCIUM => "#54ADFF",
        CookingKeyword.WILT => "#329653",
        CookingKeyword.HEARTY => "#FFE33D",
        CookingKeyword.HEAL => "#ACF943",
        CookingKeyword.SATIATION => "#FFA836",
        _ => "#FFCD72"
    };

    public static Color Tint(this CookingKeyword keyword)
    {
        ColorUtility.TryParseHtmlString(keyword.Hex(), out var color);
        return color;
    }

    public static string Colored(this CookingKeyword keyword, string suffix = "") =>
        $"<color={keyword.Hex()}>{keyword}{suffix}</color>";
}
