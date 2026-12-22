using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "NewRecipe", menuName = "Cooking/Recipe")]
public class Recipe : ScriptableObject
{
    [SerializeField, HideInInspector] string discoveryId;
    public string DiscoveryId => discoveryId;

#if UNITY_EDITOR
    // Duplicated recipe assets need their own identity, independent of display names.
    void OnValidate()
    {
        string path = UnityEditor.AssetDatabase.GetAssetPath(this);
        if (!string.IsNullOrEmpty(path))
            discoveryId = UnityEditor.AssetDatabase.AssetPathToGUID(path);
    }
#endif
    public string recipeName;  // Name of the recipe
    public Sprite recipeIcon;  // Optional UI icon
    public Ingredient[] requiredIngredients;  // List of required ingredients
    public int BaseSatiation => requiredIngredients?.Length switch
    {
        2 => 3,
        3 => 5,
        4 => 7,
        5 => 10,
        _ => 0
    };

    public int DishSatiation => BaseSatiation + satiation;
    [TextArea(2, 5), Tooltip("Additional unique effects. Use uppercase keywords for automatic coloring.")]
    public string effectDescription;
    public bool triggerSpicy;
    public bool doubleSpicy;
    public bool doubleNextTurn;
    [Min(0)] public int removeSpicy;
    public bool clearSpicy;

    public void ApplySpecial(Player player, Enemy enemy)
    {
        if (clearSpicy || removeSpicy > 0)
            player.RemoveSpicy(clearSpicy ? player.Spicy : removeSpicy);
        if (doubleNextTurn) player.QueueDoubleSatiation();
        if (!triggerSpicy && !doubleSpicy) return;

        // Resolve a bonus tick separately from normal digestion and stack decay.
        if (triggerSpicy) player.TakeDamage(player.Spicy);
        if (doubleSpicy) player.AddSpicy(player.Spicy);
        foreach (var target in Object.FindObjectsByType<Enemy>())
        {
            if (target != enemy && !target.Hungry) continue;
            if (triggerSpicy) target.Feed(target.Spicy);
            if (doubleSpicy) target.AddSpicy(target.Spicy);
        }
    }

    public string SpecialDescription
    {
        get
        {
            string detail = effectDescription ?? "";
            foreach (CookingKeyword keyword in System.Enum.GetValues(typeof(CookingKeyword)))
                if (keyword != CookingKeyword.None)
                    detail = System.Text.RegularExpressions.Regex.Replace(detail, $@"\b{keyword}\b", keyword.Colored());
            var lines = new List<string>();
            string heat = CookingKeyword.SPICY.Colored();
            if (triggerSpicy) lines.Add($"Trigger {heat} on both sides now. Keep all stacks.");
            if (doubleSpicy) lines.Add($"Double {heat} on both sides. No extra tick.");
            if (doubleNextTurn) lines.Add($"Next turn, double direct satiation from ingredients, dishes and spent {CookingKeyword.HEARTY.Colored()}.");
            if (clearSpicy) lines.Add($"Remove all your {heat}.");
            else if (removeSpicy > 0) lines.Add($"Remove up to {removeSpicy} of your {heat} stacks.");
            if (!string.IsNullOrWhiteSpace(detail)) lines.Add(detail);
            return string.Join("\n", lines);
        }
    }

    // Special effects
    [UnityEngine.Serialization.FormerlySerializedAs("damage")] public int satiation;
    public int healing;  // Healing effect
    [Min(0)] public int calcium;
    [Min(0)] public int wilt;
    [Min(0)] public int spicy;
    [Tooltip("Granted after serving, for the following recipe."), Min(0)] public int hearty;
    [UnityEngine.Serialization.FormerlySerializedAs("appliesBurn")] public bool appliesSlowSatiation;
}
