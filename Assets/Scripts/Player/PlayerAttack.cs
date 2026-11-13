
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PlayerAttack : MonoBehaviour
{
    [Header("Attack Settings")]
    [SerializeField] private float attackInterval = 5.5f;
    [SerializeField] private string attackState = "SwordCut";
    [SerializeField] private float damageDelay = 0.2f;
    [SerializeField] private float attackDuration = 0.6f;

    [Header("References")]
    [SerializeField] private GameObject attackPivot;
    [SerializeField] private GameObject attackObject;
    [SerializeField] private Animator attackAnimator;
    [SerializeField] private SpriteRenderer attackRenderer;

    [Header("Damage Settings")]
    [SerializeField] private float damage = 30f;
    [SerializeField] private LayerMask enemyLayers;

    private Collider2D attackCollider;
    private readonly List<Collider2D> hitTargets = new List<Collider2D>();

    private float attackTimer;
    private bool isAttacking;
    private int facingDirection = 1;
    private Vector3 rightPosition;

    private void Start()
    {
        rightPosition = attackPivot.transform.localPosition;

        attackObject.SetActive(false);
        attackTimer = attackInterval;

        attackCollider = attackObject.GetComponent<Collider2D>();

        if (attackCollider == null)
            Debug.LogError("AttackObject needs a Collider2D component.");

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
        StartCoroutine(AttackRoutine());
    }

    private IEnumerator AttackRoutine()
    {
        // Aguarda o momento do impacto
        yield return new WaitForSeconds(damageDelay);

        DealDamage();

        // Aguarda o restante da animação
        yield return new WaitForSeconds(
            Mathf.Max(0f, attackDuration - damageDelay)
        );

        attackObject.SetActive(false);
        isAttacking = false;
    }

    public void DealDamage()
    {
        if (attackCollider == null) {
            return;
        }

        ContactFilter2D filter = new ContactFilter2D();
        filter.SetLayerMask(enemyLayers);
        filter.useTriggers = true;

        hitTargets.Clear();

        attackCollider.Overlap(filter, hitTargets);
        foreach (Collider2D target in hitTargets)
        {
            Enemy enemy = target.GetComponentInParent<Enemy>();

            if (enemy != null)
                enemy.TakeDamage(damage);
        }
    }
}
