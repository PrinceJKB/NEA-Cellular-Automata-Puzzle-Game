using UnityEngine;

// Eternal ember is used in the level editor so that the fire seen in 
// levels doesnt die out over time
public class EternalEmber : PowderSolid
{
    public EternalEmber(int x, int y) : base(x, y)
    { 
        Name = "Fire";
        onFire = true;
        frictionFactor = 1f;
        inertialResistance = 0.99f;
        Health = Random.Range(0, 100) + 200;
        fireDamage = 0;
        fireResistance = 0;
    }

    public override bool ActOnOtherParticles(CellSpace cellSpace, Particle neighbour)
    {
        if (neighbour.coolingFactor != 0)
        {
            neighbour.RecieveHeat(cellSpace, spreadHeatDamage);
            RecieveCooling(cellSpace, neighbour.coolingFactor);
            return true;
        }
        return false;
    }
    public override void SpawnSparkIfOnFire(CellSpace cellSpace)
    {
        if (!onFire) return;
        Particle neighbor = cellSpace.GetParticleAt(GetPositionX(), GetPositionY() + 1);
        if (neighbor != null && neighbor is EmptySpace)
        {
            cellSpace.SpawnParticleByType(ParticleType.SPARK, GetPositionX(), GetPositionY() + 1);
        }
    }
    public override bool RecieveCooling(CellSpace cellSpace, int cooling)
    {
        if (Random.value > 0.7) Die(cellSpace);
        return true;
    }
}