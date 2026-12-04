using System; 
using UnityEngine;

// regra do drop
[Serializable]
public class ReagentDrop {
    public ReagentType reagentType; 
    public int minQuantity = 1; 
    public int maxQuantity = 2; 
    [Range(0f, 1f)]
    public float dropChance = 1f;
    [UnityEngine.Tooltip("Se este drop falhar, o próximo do mesmo reagente (de qualquer inimigo) sai garantido. Usado no Ouro do chefão.")]
    public bool guaranteeAfterMiss;
}