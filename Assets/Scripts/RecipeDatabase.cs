using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class RecipeDatabase : MonoBehaviour
{
    [SerializeField] List<Recipe> allRecipes = new List<Recipe>();

    public static RecipeDatabase Instance { get; private set; }
    const string KeyPrefix = "RogueChef.Cookbook.v1.";
    readonly HashSet<string> known = new HashSet<string>();
    public IEnumerable<Recipe> DiscoveredRecipes => allRecipes.Where(IsDiscovered);
    public bool IsDiscovered(Recipe recipe) => recipe && known.Contains(recipe.DiscoveryId);

    void Awake()
    {
        if (Instance && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        var ids = new HashSet<string>();
        foreach (var recipe in allRecipes)
        {
            if (!recipe || string.IsNullOrWhiteSpace(recipe.DiscoveryId) || !ids.Add(recipe.DiscoveryId))
            {
                Debug.LogError("Cookbook has a missing recipe or duplicate discovery ID.", this);
                continue;
            }
            if (PlayerPrefs.GetInt(KeyPrefix + recipe.DiscoveryId, 0) == 1)
                known.Add(recipe.DiscoveryId);
        }
    }

    public Recipe GetMatchingRecipe(List<Ingredient> ingredients)
    {
        if (ingredients == null || ingredients.Count == 0 || ingredients.Any(i => !i)) return null;
        // Compare exact quantities independent of the order ingredients entered the pot.
        var counts = ingredients.GroupBy(i => i).ToDictionary(g => g.Key, g => g.Count());
        return allRecipes.FirstOrDefault(recipe => recipe && recipe.requiredIngredients != null &&
            recipe.requiredIngredients.Length == ingredients.Count &&
            recipe.requiredIngredients.GroupBy(i => i).All(g =>
                g.Key && counts.TryGetValue(g.Key, out int count) && count == g.Count()));
    }

    public Recipe FinishDish(List<Ingredient> ingredients, out bool discovered)
    {
        discovered = false;
        var recipe = GetMatchingRecipe(ingredients);
        if (!recipe || string.IsNullOrWhiteSpace(recipe.DiscoveryId) || !known.Add(recipe.DiscoveryId))
            return recipe;

        discovered = true;
        PlayerPrefs.SetInt(KeyPrefix + recipe.DiscoveryId, 1);
        PlayerPrefs.Save();
        return recipe;
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;

    }
}
