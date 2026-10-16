
using UnityEngine;

public class PlayerAttack : MonoBehaviour
{
    [Header("Attack Settings")]
    [SerializeField] private float attackInterval = 5.5f;
    [SerializeField] private string attackState = "SwordCut";

    [Header("References")]
    [SerializeField] private GameObject attackPivot;
    [SerializeField] private GameObject attackObject;
    [SerializeField] private Animator attackAnimator;
    [SerializeField] private SpriteRenderer attackRenderer;

    private float attackTimer;
    private bool isAttacking;
    private int facingDirection = 1;
    private Vector3 rightPosition;
    private Vector3 originalPivotScale;

    private void Start()
    {
        rightPosition = attackPivot.transform.localPosition;
        attackObject.SetActive(false);
        attackTimer = attackInterval;
        originalPivotScale = attackPivot.transform.localScale;
        UpdateAttackDirection();
    }

    public void SetFacingDirection(float direction)
    {
        if (Mathf.Approximately(direction, 0f)) return;

        int newDir = direction > 0 ? 1 : -1;
        if (newDir == facingDirection) return;
        facingDirection = newDir;
        UpdateAttackDirection();
    }

    private void UpdateAttackDirection()
    {
        Vector3 pos = rightPosition;
        pos.x = Mathf.Abs(rightPosition.x) * facingDirection;
        attackPivot.transform.localPosition = pos;

        attackRenderer.flipX = facingDirection < 0;
    }

    private void Update()
    {
        if (isAttacking)
            return;

        attackTimer -= Time.deltaTime;

        if (attackTimer <= 0f)
        {
            StartAttack();
            attackTimer = attackInterval;
        }
    }

    private void StartAttack()
    {
        isAttacking = true;

        UpdateAttackDirection();

        attackObject.SetActive(true);
        attackAnimator.Play(attackState, 0, 0f);
    }

    public void FinishAttack()
    {
        attackObject.SetActive(false);
        isAttacking = false;
    }
}
