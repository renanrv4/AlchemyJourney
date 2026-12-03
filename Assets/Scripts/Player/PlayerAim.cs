using UnityEngine;
using UnityEngine.InputSystem;

// Mira compartilhada entre a espada e os poderes. Fica no Player.
// Teclado e poderes: inimigo mais próximo > direção do movimento.
// O cursor só é usado pelo clique da espada.
public class PlayerAim : MonoBehaviour
{
    public Vector2 MovementDirection { get; private set; } = Vector2.right;

    private Camera cam;

    private void Start()
    {
        cam = Camera.main;
    }

    public void SetMovementDirection(Vector2 direction)
    {
        if (direction.sqrMagnitude < 0.01f)
            return;

        MovementDirection = direction.normalized;
    }

    // ---------- mouse (só o clique da espada) ----------

    public Vector2 CursorDirection()
    {
        if (cam == null || Mouse.current == null)
            return MovementDirection;

        Vector2 screen = Mouse.current.position.ReadValue();
        Vector2 world = cam.ScreenToWorldPoint(new Vector3(screen.x, screen.y, -cam.transform.position.z));
        Vector2 direction = world - (Vector2)transform.position;
        return direction.sqrMagnitude > 0.01f ? direction.normalized : MovementDirection;
    }

    // ---------- mira automática ----------

    public bool TryFindNearestEnemy(float range, out Enemy nearest)
    {
        nearest = null;
        float best = range * range;
        Vector2 origin = transform.position;

        foreach (Enemy enemy in Enemy.Active)
        {
            if (enemy == null || enemy.IsDead)
                continue;

            float sqr = ((Vector2)enemy.transform.position - origin).sqrMagnitude;

            if (sqr < best && sqr > 0.0001f)
            {
                best = sqr;
                nearest = enemy;
            }
        }

        return nearest != null;
    }

    // direção: inimigo mais próximo dentro de 'range' > movimento
    public Vector2 GetAutoAimDirection(float range)
    {
        if (TryFindNearestEnemy(range, out Enemy enemy))
            return ((Vector2)enemy.transform.position - (Vector2)transform.position).normalized;

        return MovementDirection;
    }

    // ponto no chão: centro do grupo mais denso de inimigos dentro de 'range' > à frente do movimento
    public Vector2 GetAutoAimPoint(float range, float clusterRadius = 1.6f)
    {
        Vector2 origin = transform.position;
        float rangeSqr = range * range;
        float clusterSqr = clusterRadius * clusterRadius;

        int bestCount = 0;
        float bestDistSqr = float.MaxValue;
        Vector2 best = origin + MovementDirection * range;

        foreach (Enemy a in Enemy.Active)
        {
            if (a == null || a.IsDead)
                continue;

            Vector2 pa = a.transform.position;
            float distSqr = (pa - origin).sqrMagnitude;
            if (distSqr > rangeSqr)
                continue;

            // quantos inimigos estão perto deste, e o centro deles
            int count = 0;
            Vector2 sum = Vector2.zero;
            foreach (Enemy b in Enemy.Active)
            {
                if (b == null || b.IsDead)
                    continue;

                Vector2 pb = b.transform.position;
                if ((pb - pa).sqrMagnitude <= clusterSqr)
                {
                    count++;
                    sum += pb;
                }
            }

            // mais inimigos ganha; empate: o grupo mais perto do jogador
            if (count > bestCount || (count == bestCount && distSqr < bestDistSqr))
            {
                bestCount = count;
                bestDistSqr = distSqr;
                best = sum / count;
            }
        }

        // o centro do grupo pode passar um pouco do alcance
        return origin + Vector2.ClampMagnitude(best - origin, range);
    }
}