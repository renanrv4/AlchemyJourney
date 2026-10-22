using System.Collections.Generic;
using UnityEngine;

public class AlchemySystem : MonoBehaviour
{
    [SerializeField] private ReagentInventory inventory;
    [SerializeField] private AlchemyRecipe[] recipes;
    [SerializeField] private Transform weaponContainer;

    private readonly HashSet<AlchemyRecipe> unlockedRecipes =
        new HashSet<AlchemyRecipe>();

    private void OnEnable()
    {
        if (inventory != null)
            inventory.OnInventoryChanged += CheckRecipes;
    }

    private void Start()
    {
        CheckRecipes();
    }

    private void OnDisable()
    {
        if (inventory != null)
            inventory.OnInventoryChanged -= CheckRecipes;
    }

    private void CheckRecipes()
    {
        if (inventory == null || recipes == null)
            return;

        foreach (AlchemyRecipe recipe in recipes)
        {
            if (recipe == null || unlockedRecipes.Contains(recipe))
                continue;

            bool hasFirst = inventory.HasReagents(
                recipe.firstReagent,
                recipe.firstAmount
            );

            bool hasSecond = inventory.HasReagents(
                recipe.secondReagent,
                recipe.secondAmount
            );

            if (!hasFirst || !hasSecond)
                continue;

            if (recipe.weaponPrefab == null)
                continue;

            if (recipe.firstReagent == recipe.secondReagent)
            {
                if (recipe.firstAmount + recipe.secondAmount <= 0)
                    continue;

                if (!inventory.HasReagents(
                    recipe.firstReagent,
                    recipe.firstAmount + recipe.secondAmount))
                    continue;
            }

            if (recipe.firstReagent == recipe.secondReagent)
            {
                if (!inventory.ConsumeReagents(
                    recipe.firstReagent,
                    recipe.firstAmount + recipe.secondAmount))
                    continue;
            }
            else
            {
                if (!inventory.HasReagents(
                    recipe.firstReagent, recipe.firstAmount) ||
                    !inventory.HasReagents(
                    recipe.secondReagent, recipe.secondAmount))
                    continue;

                if (!inventory.ConsumeReagents(
                    recipe.firstReagent, recipe.firstAmount))
                    continue;

                if (!inventory.ConsumeReagents(
                    recipe.secondReagent, recipe.secondAmount))
                {
                    inventory.AddReagent(
                        recipe.firstReagent, recipe.firstAmount);
                    continue;
                }
            }

            GameObject weapon = Instantiate(
                recipe.weaponPrefab,
                weaponContainer != null
                    ? weaponContainer
                    : transform
            );

            unlockedRecipes.Add(recipe);

            Debug.Log($"Unlocked alchemy recipe: {recipe.recipeName}");
        }
    }
}
