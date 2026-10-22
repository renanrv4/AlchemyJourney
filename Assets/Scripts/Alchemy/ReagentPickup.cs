using UnityEngine;

// reagente que o jogador pode coletar
public class ReagentPickup : MonoBehaviour {
    [SerializeField] private ReagentType reagentType;
    [SerializeField] private int quantity = 1;

    public void Initialize(ReagentType type, int amount) {
        reagentType = type;
        quantity = amount;
    }

    // precisa configurar prefab com collider 2D e isTrigger = true e adicionar o script ReagentPickup
    private void OnTriggerEnter2D(Collider2D other) {
        Debug.Log($"Trigger detectado com: {other.name}");

        ReagentInventory inventory =
            other.GetComponentInParent<ReagentInventory>();
        if (inventory == null) {
            Debug.LogWarning("Não encontrou ReagentInventory!");
            return; 
        }

        Debug.Log($"Collected {quantity} of {reagentType}.");

        inventory.AddReagent(reagentType, quantity);
        Destroy(gameObject);
    }
}