using UnityEngine;

[CreateAssetMenu(
    fileName = "NewAlchemyRecipe",
    menuName = "Alchemy/Recipe"
)]
public class AlchemyRecipe : ScriptableObject
{
    public string recipeName;

    public ReagentType firstReagent;
    public int firstAmount = 1;

    public ReagentType secondReagent;
    public int secondAmount = 1;

    public GameObject weaponPrefab;
}
