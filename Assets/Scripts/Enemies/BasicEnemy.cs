
using UnityEngine;

public class BasicEnemy : Enemy
{
    protected override void Start()
    {
        baseHealth = 100f;
        moveSpeed = 2f;
        contactDamage = 10;

        base.Start();
    }
}
