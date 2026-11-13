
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
    private Vector2 aimDirection = Vector2.right;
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

    // compatibilidade: so esquerda/direita
    public void SetFacingDirection(float direction)
    {
        if (Mathf.Approximately(direction, 0f)) return;
        SetAimDirection(new Vector2(direction, 0f));
    }

    // para onde o ataque aponta: qualquer direcao (cima, baixo, diagonais...)
    public void SetAimDirection(Vector2 direction)
    {
        if (direction.sqrMagnitude < 0.01f) return;

        direction.Normalize();
        if ((direction - aimDirection).sqrMagnitude < 0.0001f) return;

        aimDirection = direction;
        UpdateAttackDirection();
    }

    private void UpdateAttackDirection()
    {
        // o sprite do corte aponta para a direita; para a esquerda ele e espelhado
        // (assim nunca fica de cabeca para baixo) e girado ate a direcao desejada
        float reach = Mathf.Abs(rightPosition.x);
        attackPivot.transform.localPosition = new Vector3(
            aimDirection.x * reach,
            aimDirection.y * reach + rightPosition.y,
            rightPosition.z
        );

        bool left = aimDirection.x < -0.1f;
        float angle = Mathf.Atan2(aimDirection.y, aimDirection.x) * Mathf.Rad2Deg;
        if (left) angle -= 180f;

        attackPivot.transform.localRotation = Quaternion.Euler(0f, 0f, angle);
        attackRenderer.flipX = left;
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
        Sound.Play("sword");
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
