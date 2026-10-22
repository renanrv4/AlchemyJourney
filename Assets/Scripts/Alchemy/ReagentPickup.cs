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
        ReagentInventory inventory = other.GetComponent<ReagentInventory>();

        if (inventory != null) {
           return; 
        }

        inventory.AddReagent(reagentType, quantity);
        Destroy(gameObject);
    }
}