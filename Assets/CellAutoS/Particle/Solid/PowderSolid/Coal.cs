using UnityEngine;

public class Coal : PowderSolid
{
    public Coal(int x, int y) : base(x, y)
    {
        Name = "Coal";
        frictionFactor = 0.009f;
        OGfrictionFactor = frictionFactor;
        inertialResistance = 0.3f;
        fireResistance = 50;
        Health = 500;
        spreadHeatDamage = 5;
        fireDamage = 1;
    }

    public override void SpawnSparkIfOnFire(CellSpace cellSpace)
    {
        if (Random.value > 0.2) return;
        base.SpawnSparkIfOnFire(cellSpace);
    }
}
