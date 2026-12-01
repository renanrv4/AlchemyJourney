
using UnityEngine;

public class BasicEnemy : Enemy
{
    protected override void Start()
    {
        baseHealth = 100f;
        moveSpeed = 2f;
        contactDamage = 8;

        base.Start();
    }
}
