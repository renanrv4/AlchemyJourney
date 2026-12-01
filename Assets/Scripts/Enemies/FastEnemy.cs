
using UnityEngine;

public class FastEnemy : Enemy
{
    protected override void Start()
    {
        baseHealth = 60f;
        moveSpeed = 4f;
        contactDamage = 4;

        base.Start();
    }
}
