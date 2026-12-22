using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class CookingPot : MonoBehaviour
{
    private BrothAnimation broth;
    public void StirSurface(Vector2? point) => broth.SetStirPoint(point);
    private void Update() => broth.Tick(currentIngredients.Count);
    private void OnDestroy() => broth?.Dispose();
    private Animator animator;  // Reference to the Animator
    public TurnManager turnManager;  // Reference to the TurnManager script

    public List<Ingredient> currentIngredients = new List<Ingredient>();
    public int maxIngredients = 5;  // Max ingredients that can be added at once
    public Player player;  // Reference to the player
    public Enemy enemy;    // Reference to the enemy

    private bool isCookingComplete = false;  // Flag to check if cooking is complete

    public SpriteRenderer timerSpriteRenderer;  // Reference to the SpriteRenderer of the timer
    public Sprite[] timerSprites;  // Array of sprites for timer (5, 4, 3, 2, 1, 0)

    private int cookingTime = 5;  // Timer value (starts at 5)

    // UI elements (assuming you're using Image components to display ingredients)
    public Image[] ingredientSlots;  // UI elements for ingredient slots
    public Sprite emptySlotSprite;  // Sprite to show when a slot is empty

    private void Start()
    {
        // Get the Animator component from the CookingPot GameObject
        animator = GetComponent<Animator>();
        broth = new BrothAnimation(GetComponent<SpriteRenderer>());

        // Ensure the timer starts at the correct sprite
        UpdateTimerSprite();

        // Initialize the ingredient slots (if necessary)
        if (ingredientSlots.Length != maxIngredients)
        {
            Debug.LogError("Ingredient slots array size does not match maxIngredients!");
        }
    }

    public bool Throwing { get; private set; }
    public bool AutoCooking { get; private set; }

    public string PlanDish(Recipe recipe, out List<Ingredient> remaining)
    {
        remaining = new List<Ingredient>();
        if (!RecipeDatabase.Instance.IsDiscovered(recipe)) return "Recipe not learned";
        if (!turnManager.CanCook || Throwing || AutoCooking) return "Wait for your turn";
        remaining.AddRange(recipe.requiredIngredients);
        foreach (var item in currentIngredients)
            if (!remaining.Remove(item)) return "Other ingredients in pot";
        if (remaining.Count > cookingTime || recipe.requiredIngredients.Length > maxIngredients)
            return "Not enough pot space";
        foreach (var item in remaining)
            if (player.inventory.Count(item) < remaining.FindAll(i => i == item).Count)
                return "Missing ingredients";
        return null;
    }

    public void CookRecipe(Recipe recipe)
    {
        if (PlanDish(recipe, out var remaining) == null)
            StartCoroutine(CookSequence(remaining));
    }

    IEnumerator CookSequence(List<Ingredient> remaining)
    {
        AutoCooking = true;
        if (floatingTextManager) floatingTextManager.BeginDish();
        Vector3 target = GetComponent<Collider2D>().bounds.center;
        foreach (var item in remaining)
        {
            if (!turnManager.CanCook || !player.inventory.HasIngredient(item))
            {
                AutoCooking = false;
                FinishCookbookMessages();
                yield break;
            }
            yield return Toss(item, target, item.icon);
        }
        AutoCooking = false;
        if (turnManager.CanCook) turnManager.EndPlayerTurn();
        else FinishCookbookMessages();
    }

    public void FinishCookbookMessages()
    {
        if (floatingTextManager) floatingTextManager.FinishMessages();
    }

    void OnDisable() => FinishCookbookMessages();

    public void ThrowIngredient(Ingredient ingredient, Vector3 target, Sprite fallbackIcon)
    {
        if (turnManager.Reading || !turnManager.CanCook || AutoCooking || Throwing || !ingredient || !enemy || player.health <= 0 ||
            currentIngredients.Count >= maxIngredients || !player.inventory.HasIngredient(ingredient)) return;
        StartCoroutine(Toss(ingredient, target, ingredient.icon ? ingredient.icon : fallbackIcon));
    }

    IEnumerator Toss(Ingredient ingredient, Vector3 target, Sprite icon)
    {
        Throwing = true;
        yield return turnManager.hands.Throw(icon, target);
        // Unlock before the fifth ingredient can automatically end this turn.
        Throwing = false;
        if (enemy && player.health > 0) AddIngredient(ingredient);
    }

    public void AddIngredient(Ingredient ingredient)
    {
        if (!turnManager.CanCook) return;
        if (currentIngredients == null)
        {
            Debug.LogError("currentIngredients list is null");
            return;
        }

        if (ingredient == null)
        {
            Debug.LogError("Ingredient is null");
            return;
        }

        // Check if the player has the ingredient before adding it
        if (!player.inventory.HasIngredient(ingredient))
        {
            Debug.Log($"Player does not have {ingredient.ingredientName}. Ingredient cannot be added.");
            return;  // Prevent adding the ingredient if it's not in the player's inventory
        }

        if (currentIngredients.Count < maxIngredients)
        {
            if (!player.inventory.Use(ingredient)) return;
            currentIngredients.Add(ingredient);
            broth.Splash();
            foreach (var foe in turnManager.Enemies) foe.CountIngredient();
            ingredient.ApplyEffect(player, enemy);
            if (floatingTextManager && ingredient.PreviewKeyword != CookingKeyword.None)
                floatingTextManager.ShowIngredient(ingredient, transform.position, player.SatiationMultiplier);
            Debug.Log($"Ingredient {ingredient.ingredientName} added and effect applied!");

            // Trigger AddIngredient animation (can be customized)
            animator.SetTrigger("AddIngredient");  // Trigger the animation

            // Decrease the cooking time and update the timer sprite
            // The final toss can fill the enemy before the normal end-turn guard.
            if (!turnManager.Retarget() && RecipeDatabase.Instance.GetMatchingRecipe(currentIngredients))
            {
                TriggerEndCooking();
                FinishCookbookMessages();
            }
            else DecreaseCookingTime();

            // Update the ingredient slots UI
            UpdateIngredientSlots();



        }
        else
        {
            Debug.Log("Pot is full! Prepare your dish.");
        }
    }

    // Method to decrease cooking time and update the sprite
    private void DecreaseCookingTime()
    {
        // Decrease the cooking time by 1
        cookingTime--;

        // Make sure the timer doesn't go below 0
        if (cookingTime < 0)
        {
            cookingTime = 0;
        }

        // Update the sprite to reflect the new cooking time
        UpdateTimerSprite();

        // If the timer reaches 0, trigger end cooking and switch turns
        if (cookingTime == 0 && !AutoCooking)
        {
            EndPlayerTurn();
        }
    }

    // Method to update the timer sprite based on cooking time
    private void UpdateTimerSprite()
    {
        if (cookingTime >= 0 && cookingTime < timerSprites.Length)
        {
            timerSpriteRenderer.sprite = timerSprites[cookingTime];  // Set the sprite based on the timer value
        }
    }

    // Method to handle the end cooking process (triggered by various conditions)
    private void TriggerEndCooking()
    {
        Debug.Log("TriggerEndCooking() called.");  // ✅ Log to confirm this method runs

        if (!isCookingComplete)
        {
            isCookingComplete = true;  // Mark cooking as complete

            // Reset animation triggers
            animator.ResetTrigger("AddIngredient");
            animator.SetTrigger("EndCooking");
            if (currentIngredients.Count > 0) broth.Boil();

            Debug.Log("Calling AttemptToCreateRecipe()...");  // ✅ Log before calling

            // Check if a recipe exists
            AttemptToCreateRecipe();
        }
    }


    // Method to check if the current ingredients match a recipe and apply special effects if they do
    private void AttemptToCreateRecipe()
    {
        Debug.Log("Attempting to create a recipe...");

        if (currentIngredients.Count == 0)
        {
            Debug.Log("No ingredients in the pot. Recipe check skipped.");
            return;
        }

        Recipe matchingRecipe = RecipeDatabase.Instance.FinishDish(currentIngredients, out bool discovered);
        if (floatingTextManager)
            floatingTextManager.ShowDish(GetComponent<SpriteRenderer>(), matchingRecipe, discovered);
        if (matchingRecipe != null)
        {
            Debug.Log($"Created recipe: {matchingRecipe.recipeName}!");
            ApplyRecipeEffects(matchingRecipe);
        }
        else
        {
            Debug.Log("No recipe found. Ingredients were already processed individually.");
        }

        // Clear the pot after processing
        currentIngredients.Clear();
    }



    // Method that applies the special effects of a successfully created recipe
    private void ApplyRecipeEffects(Recipe recipe)
    {
        Debug.Log($"Applying special effects for recipe: {recipe.recipeName}");

        enemy.Feed((recipe.DishSatiation + player.ConsumeHearty()) * player.SatiationMultiplier);
        player.GainCalcium(recipe.calcium);
        enemy.ApplyWilt(recipe.wilt);
        player.GainHearty(recipe.hearty);
        enemy.AddSpicy(recipe.spicy);

        if (recipe.healing > 0) player.Heal(recipe.healing);
        recipe.ApplySpecial(player, enemy);
        if (recipe.appliesSlowSatiation) enemy.AddSlowSatiation(5, 3);
    }

    // Reference to the FloatingTextManager
    public FloatingTextManager floatingTextManager;

    // This method can be hooked to the End Turn button or some other event
    public void OnEndTurn()
    {
        Debug.Log("Player ended their turn. Running OnEndTurn()...");

        // Run cooking even if fewer than max ingredients were placed
        TriggerEndCooking();
        FinishCookbookMessages();

        // Optionally, other end turn logic can be placed here
    }

    // Reset cooking state at the end of the turn
    public void ResetCookingState()
    {
        // Reset the isCookingComplete flag and clear the ingredients
        isCookingComplete = false;
        currentIngredients.Clear();  // Clear the ingredients from the pot

        // Reset the cooking time to 5 and update the sprite
        cookingTime = 5;
        UpdateTimerSprite();

        // Reset the "AddIngredient" trigger in the Animator to prepare for next turn
        animator.ResetTrigger("AddIngredient");

        // Optionally, trigger an animation to reset the pot's visual state if needed
        animator.SetTrigger("ResetPot");  // Trigger the animation (if you have one)

        // Update the ingredient slots UI after reset
        UpdateIngredientSlots();
    }

    // Method to end the player's turn when the timer hits 0
    private void EndPlayerTurn()
    {
        // Notify the TurnManager to end the player's turn and switch to enemy
        turnManager.EndPlayerTurn();
    }

    // Method to update the ingredient slots UI
    private void UpdateIngredientSlots()
    {
        // Clear ingredient slot UI images
        for (int i = 0; i < ingredientSlots.Length; i++)
        {
            if (i < currentIngredients.Count)
            {
                // Assuming ingredient has a sprite for UI
                ingredientSlots[i].sprite = currentIngredients[i].icon;  // Use ingredient icon
            }
            else
            {
                // Empty slot
                ingredientSlots[i].sprite = emptySlotSprite;
            }
        }
    }

    // Method to remove an ingredient (optional for UI updates or ingredient removal)
    public void RemoveIngredient(Ingredient ingredient)
    {
        if (currentIngredients.Contains(ingredient))
        {
            currentIngredients.Remove(ingredient);
            UpdateIngredientSlots();  // Update the UI slots after removal
        }
    }
}
