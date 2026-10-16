using UnityEngine;

public class AttackAnimationEvents : MonoBehaviour
{
    private PlayerAttack playerAttack;

    private void Awake()
    {
        playerAttack = GetComponentInParent<PlayerAttack>();
    }

    public void FinishAttack()
    {
        if (playerAttack != null)
        {
            playerAttack.FinishAttack();
        }
    }
}
