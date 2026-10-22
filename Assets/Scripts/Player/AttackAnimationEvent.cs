using UnityEngine;

public class AttackAnimationEvents : MonoBehaviour
{
    private PlayerAttack playerAttack;

    private void Awake()
    {
        playerAttack = GetComponentInParent<PlayerAttack>();
    }

    public void DealDamage() {
        if (playerAttack != null)
        {
            playerAttack.DealDamage();
        }
    }

    public void FinishAttack()
    {
        if (playerAttack != null)
        {
            playerAttack.FinishAttack();
        }
    }
}
