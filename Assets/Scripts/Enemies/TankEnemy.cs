
using UnityEngine;

public class TankEnemy : Enemy
{
    protected override void Start()
    {
        baseHealth = 200f;
        moveSpeed = 1f;
        contactDamage = 20;

        base.Start();
    }
}
