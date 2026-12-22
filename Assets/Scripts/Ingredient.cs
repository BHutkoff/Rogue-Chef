using UnityEngine;

public enum IngredientCategory { Fruits = 0, Protein = 1, Dairy = 2, Grains = 3, Seasonings = 4, Exotic = 5, Vegetables = 6 }
public enum CookingKeyword { HEAL, SATIATION, CALCIUM, HEARTY, WILT, None, SPICY }

public enum IngredientReduction { None, PlayerSpicy, EnemyCalcium }

public enum IngredientType
{
    Sweet,
    Spicy,
    Sour,
    Bitter,
    Savory
}

[CreateAssetMenu(fileName = "New Ingredient", menuName = "Ingredient")]
public class Ingredient : ScriptableObject
{
    public string ingredientName;  // Name of the ingredient
    public IngredientCategory category;
    public IngredientType type;    // Type of the ingredient (Sweet, Spicy, etc.)
    [Min(0)] public int keywordAmount = 1;
    [Min(0), Tooltip("Extra SPICY stacks in addition to the main keyword.")] public int spicy;
    [UnityEngine.Serialization.FormerlySerializedAs("burnDamage")] public int satiationPerTurn;
    [UnityEngine.Serialization.FormerlySerializedAs("burnDuration")] public float duration;
    public Sprite icon;
    public IngredientReduction reduction;
    public bool Reduces => reduction != IngredientReduction.None;

    public CookingKeyword Keyword => reduction == IngredientReduction.PlayerSpicy ? CookingKeyword.SPICY : type == IngredientType.Spicy ? CookingKeyword.SPICY : category switch
    {
        IngredientCategory.Fruits => CookingKeyword.HEAL,
        IngredientCategory.Protein => CookingKeyword.SATIATION,
        IngredientCategory.Dairy => CookingKeyword.CALCIUM,
        IngredientCategory.Grains => CookingKeyword.HEARTY,
        IngredientCategory.Vegetables => CookingKeyword.WILT,
        _ => CookingKeyword.None
    };

    public int Spicy => Reduces ? 0 : Mathf.Max(0, spicy) + (Keyword == CookingKeyword.SPICY ? Mathf.Max(0, keywordAmount) : 0);
    public CookingKeyword PreviewKeyword => keywordAmount > 0 && Keyword != CookingKeyword.None
        ? Keyword : Spicy > 0 ? CookingKeyword.SPICY : CookingKeyword.None;
    public int DisplayAmount(int multiplier) =>
        Keyword == CookingKeyword.SATIATION ? keywordAmount * multiplier : keywordAmount;

    public string KeywordText(int multiplier)
    {
        if (Reduces) return Keyword.Colored($" -{keywordAmount}");
        if (PreviewKeyword == CookingKeyword.None) return "";
        string heat = Spicy > 0 ? CookingKeyword.SPICY.Colored($" +{Spicy}") : "";
        if (PreviewKeyword == CookingKeyword.SPICY) return heat;
        return Keyword.Colored($" +{DisplayAmount(multiplier)}") + (Spicy > 0 ? "  " + heat : "");
    }

    public void ApplyEffect(Player player, Enemy enemy)
    {
        if (reduction == IngredientReduction.PlayerSpicy) player.RemoveSpicy(keywordAmount);
        else if (reduction == IngredientReduction.EnemyCalcium)
        {
            foreach (var target in Object.FindObjectsByType<Enemy>()) target.RemoveCalcium(keywordAmount);
        }
        else if (keywordAmount > 0)
        {
            switch (Keyword)
            {
                case CookingKeyword.HEAL: player.Heal(keywordAmount); break;
                case CookingKeyword.SATIATION: enemy.Feed(DisplayAmount(player.SatiationMultiplier)); break;
                case CookingKeyword.CALCIUM: player.GainCalcium(keywordAmount); break;
                case CookingKeyword.HEARTY: player.GainHearty(keywordAmount); break;
                case CookingKeyword.WILT: enemy.ApplyWilt(keywordAmount); break;
            }
        }
        enemy.AddSpicy(Spicy);
        if (satiationPerTurn > 0) enemy.AddSlowSatiation(satiationPerTurn, duration);
    }
}
